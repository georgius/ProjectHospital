using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Next place for a clinic patient without diagnosis, when there is nothing else to examine in the current department:
    /// department with the most probable diagnosis, then observation room.
    /// Also solves planned examinations of clinic patients which can not start in the office of the doctor.
    /// </summary>
    public static class NextDepartmentHelper
    {
        /// <summary>
        /// Sends the patient to the open department with working clinic which has the most probable diagnosis of the patient.
        /// Departments which have nothing to examine are skipped, the patient would only go back and forth between them.
        /// </summary>
        public static bool TryToChangeDepartment(BehaviorPatient patient)
        {
            Department currentDepartment = patient.m_state.m_department.GetEntity();
            List<PossibleDiagnosis> possibleDiagnoses = patient.m_state.m_medicalCondition.m_possibleDiagnoses;

            Department department = Hospital.Instance.m_departments
                .Where(d => (d != currentDepartment) && NextDepartmentHelper.IsClinicWorking(d))
                .Select(d => new
                {
                    Department = d,
                    Diagnoses = possibleDiagnoses.Where(pd => pd.m_diagnosis.Entry.DepartmentRef.Entry == d.GetDepartmentType()).ToList()
                })
                .Where(d => d.Diagnoses.Count > 0)
                .OrderByDescending(d => d.Diagnoses.Max(pd => pd.m_probability))
                .ThenByDescending(d => d.Diagnoses.Count)
                .Select(d => d.Department)
                // evaluated one by one, only until the first suitable department
                .FirstOrDefault(d => NextDepartmentHelper.CanContinueInDepartment(patient, d, null));

            if (department == null)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, nothing else to examine in "
                + $"{currentDepartment.GetDepartmentType().DatabaseID}, going to {department.GetDepartmentType().DatabaseID}");

            patient.UnreserveEmployees(true, false, false, true, false, false);
            patient.ChangeDepartment(department, false, false, HospitalizationLevel.NONE);

            return true;
        }

        /// <summary>
        /// Hospitalizes the patient in observation room of the emergency. Only once: patient released from observation
        /// without diagnosis would return there again and again.
        /// </summary>
        public static bool TryToHospitalizeInObservationRoom(BehaviorPatient patient)
        {
            if (patient.GetComponent<HospitalizationComponent>().m_state.m_visitedEmergency || (!ObservationHelper.IsAvailable()))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, nothing else to examine, going to observation room");

            return ObservationHelper.Hospitalize(patient);
        }

        public static bool IsClinicWorking(Department department)
        {
            return (!department.IsClosed())
                && (!department.GetDepartmentType().NoDiagnoses)
                && department.AcceptsOutpatients()
                && ((DayTime.Instance.GetShift() == Shift.DAY) ? department.HasWorkingClinic() : department.HasWorkingNightClinic());
        }

        /// <summary>
        /// Checks whether a doctor of the department would find some examination for the patient. When the doctor is known, the doctor has to be able
        /// to prescribe it and all examinations planned before have to be possible in the department. Availability is calculated
        /// for the department of the patient, so the department is replaced while the vanilla code runs.
        /// </summary>
        public static bool CanContinueInDepartment(BehaviorPatient patient, Department department, Entity doctor)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            EntityIDPointer<Department> originalDepartment = patient.m_state.m_department;
            EntityIDPointer<Entity> originalDoctor = patient.m_state.m_doctor;

            try
            {
                patient.m_state.m_department = department;
                patient.m_state.m_doctor = doctor;

                if ((doctor != null) && procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Any(
                    pe => MethodAccessHelper.CallMethod<bool>(procedureComponent, "IsProcedureImpossible", pe.m_examination.Entry.Procedure, true)))
                {
                    return false;
                }

                return procedureComponent.SelectExaminationForMedicalCondition(patient.m_state.m_medicalCondition, department, null, true) != null;
            }
            finally
            {
                patient.m_state.m_department = originalDepartment;
                patient.m_state.m_doctor = originalDoctor;

                procedureComponent.UpdateAllExaminationsForMedicalCondition(patient.m_state.m_medicalCondition, int.MaxValue, false);
            }
        }

        /// <summary>
        /// Checks whether some equipment of the examination is not in the office of the doctor at all (used or broken equipment is not missing).
        /// The clinic patient is examined only in the office of his/her doctor, so such examination can never start.
        /// </summary>
        public static bool IsEquipmentMissing(GameDBExamination examination, Entity doctor)
        {
            Room office = doctor?.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            return (office != null) && (!NextDepartmentHelper.HasEquipment(office, examination));
        }

        /// <summary>
        /// Planned examination of the clinic patient can not start, because its equipment is not in the office of the doctor
        /// (vanilla plans examinations of hidden symptoms after the diagnosis without checking equipment).
        /// Diagnosed patient goes to the department of the diagnosis, when the examination can be done there. Otherwise the examination is cancelled.
        /// For patient controlled by player the examination is only cancelled, the player decides about the department.
        /// </summary>
        public static void SolveMissingEquipment(BehaviorPatient patient, GameDBExamination examination)
        {
            Department currentDepartment = patient.m_state.m_department.GetEntity();
            GameDBMedicalCondition diagnosis = patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry;
            Department department = ((diagnosis != null) && (patient.GetControlMode() == PatientControlMode.AI))
                ? MapScriptInterface.Instance.GetDepartmentOfType(diagnosis.DepartmentRef.Entry)
                : null;

            if ((department != null) && (department != currentDepartment) && NextDepartmentHelper.CanExamineInClinic(department, examination))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, missing equipment for {examination.DatabaseID} in "
                    + $"{currentDepartment.GetDepartmentType().DatabaseID}, going to {department.GetDepartmentType().DatabaseID}");

                // planned examinations stay in the queue
                patient.UnreserveEmployees(true, false, false, true, false, false);
                patient.ChangeDepartment(department, false, false, HospitalizationLevel.NONE);

                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, missing equipment for {examination.DatabaseID} in "
                + $"{currentDepartment.GetDepartmentType().DatabaseID}, examination cancelled");

            patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.RemovePlannedExamination(examination);
        }

        /// <summary>
        /// Checks whether the department has a working clinic with a doctor on shift, who has all equipment of the examination in his/her office.
        /// </summary>
        private static bool CanExamineInClinic(Department department, GameDBExamination examination)
        {
            return NextDepartmentHelper.IsClinicWorking(department)
                && department.m_departmentPersistentData.m_doctors
                    .Select(d => d.GetEntity()?.GetComponent<EmployeeComponent>())
                    .Where(e => (e != null) && (e.m_state.m_shift == DayTime.Instance.GetShift()) && (!e.IsFired()))
                    .Select(e => e.m_state.m_homeRoom.GetEntity())
                    .Any(r => (r != null)
                        && r.m_roomPersistentData.m_roomType.Entry.AcceptsOutpatients
                        && (r.m_roomPersistentData.m_valid == RoomValidity.OK)
                        && ((examination.Procedure.RequiredRoomTags == null) || r.m_roomPersistentData.m_roomType.Entry.HasAnyTag(examination.Procedure.RequiredRoomTags))
                        && NextDepartmentHelper.HasEquipment(r, examination));
        }

        private static bool HasEquipment(Room room, GameDBExamination examination)
        {
            return (examination.Procedure.RequiredEquipment == null)
                || examination.Procedure.RequiredEquipment.All(
                    re => MapScriptInterface.Instance.FindClosestObjectWithTags(room.m_roomPersistentData.m_positionBottom, room, new string[] { re.Tag }) != null);
        }
    }
}
