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
    }
}
