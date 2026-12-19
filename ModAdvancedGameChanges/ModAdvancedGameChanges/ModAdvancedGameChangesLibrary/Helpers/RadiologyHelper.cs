using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Radiology examinations of clinic patients: which examinations can be done now and where the patient waits for them.
    /// The examinations are done by lab specialists of the radiology on-call room (<see cref="RadiologyOnCallRoomHelper"/>),
    /// so vanilla availability (lab specialist working in the examination room) can not be used.
    /// </summary>
    public static class RadiologyHelper
    {
        /// <summary>
        /// Checks whether the examination is done by lab specialists and the <i>Radiology</i> department can do it
        /// (always, e.g. X-ray, or as fallback of other departments, e.g. USG).
        /// </summary>
        public static bool IsRadiologyExamination(GameDBExamination examination)
        {
            if ((examination == null) || (!RadiologyHelper.IsLabSpecialistExamination(examination)))
            {
                return false;
            }

            GameDBDepartment radiology = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology);

            return ((examination.Procedure.DetachedDepartmentRef != null) && (examination.Procedure.DetachedDepartmentRef.Entry == radiology))
                || ((examination.Procedure.FallbackLabDepartmentRef != null) && (examination.Procedure.FallbackLabDepartmentRef.Entry == radiology));
        }

        public static bool IsLabSpecialistExamination(GameDBExamination examination)
        {
            return (examination.Procedure.RequiredStatLabQualificationRef != null) && (examination.Procedure.RequiredRoomTags != null);
        }

        public static bool IsRadiologyDepartment(Department department)
        {
            return (department != null)
                && (department.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));
        }

        /// <summary>
        /// Checks whether any radiology department can do the examination now, see <see cref="CanPerformExamination(Department, GameDBExamination)"/>.
        /// </summary>
        public static bool CanPerformExamination(GameDBExamination examination)
        {
            return Hospital.Instance.m_departments.Any(d => RadiologyHelper.CanPerformExamination(d, examination));
        }

        /// <summary>
        /// Checks whether the radiology department can do the examination now: it is not closed, has all required rooms,
        /// a waiting room and a valid room for the examination. Lab specialists are not checked, the patient waits for them.
        /// </summary>
        public static bool CanPerformExamination(Department department, GameDBExamination examination)
        {
            return RadiologyHelper.IsRadiologyDepartment(department)
                && RadiologyHelper.IsRadiologyExamination(examination)
                && (!department.IsClosed())
                && department.m_departmentPersistentData.m_roomsValid
                && (MapScriptInterface.Instance.FindValidRoomWithType(Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom), department) != null)
                && (MapScriptInterface.Instance.FindValidRoomWithTags(examination.Procedure.RequiredRoomTags, department) != null);
        }

        /// <summary>
        /// Checks whether the doctor of the patient can prescribe the examination (same as vanilla, patient without doctor can have any examination).
        /// </summary>
        public static bool CanDoctorPrescribe(BehaviorPatient patient, GameDBExamination examination)
        {
            Entity doctor = patient.m_state.m_doctor.GetEntity();
            DatabaseEntryRef<GameDBSkill>[] skills = examination.Procedure.RequiredSkillsToPrescribe ?? examination.Procedure.RequiredDoctorQualifications;

            return (doctor == null) || (skills == null) || doctor.GetComponent<EmployeeComponent>().HasAnySkill(skills);
        }

        private static List<GameDBExamination> GetPlannedExaminations(BehaviorPatient patient)
        {
            return patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates
                .Select(pes => pes.m_examination.Entry)
                .Where(e => e != null)
                .ToList();
        }

        /// <summary>
        /// Plans the selected radiology examination and all other available radiology examinations useful for possible diagnoses,
        /// so the patient does not return to the doctor after each of them. Examinations of more probable diagnoses go first.
        /// </summary>
        public static void PlanExaminations(BehaviorPatient patient, GameDBExamination selectedExamination)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            List<GameDBExamination> otherExaminations = ProcedureComponentPatch
                .GetSelectableExaminations(procedureComponent, medicalCondition, patient.m_state.m_department.GetEntity())
                .Where(e => (e != selectedExamination) && RadiologyHelper.IsRadiologyExamination(e))
                .OrderByDescending(e => medicalCondition.m_possibleDiagnoses
                    .Where(pd => pd.m_diagnosis.Entry.Examinations.Any(ex => ex.Entry == e))
                    .Select(pd => pd.m_probability)
                    .DefaultIfEmpty(0f)
                    .Max())
                .ToList();

            procedureComponent.PlanExamination(selectedExamination);

            foreach (GameDBExamination examination in otherExaminations)
            {
                // alternative examination could be planned in this loop
                if ((examination.AlternativeExaminationRef == null)
                    || (!procedureComponent.m_state.m_procedureQueue.HasPlannedExamination(examination.AlternativeExaminationRef.Entry)))
                {
                    procedureComponent.PlanExamination(examination);
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, planned examinations {string.Join(", ", RadiologyHelper.GetPlannedExaminations(patient).Select(e => e.DatabaseID.ToString()).ToArray())}");
        }

        /// <summary>
        /// Checks whether the last radiology examination made the diagnosis clear (one possible diagnosis or known main symptom).
        /// Clear diagnosis before radiology does not count: doctor with complicated diagnosis can send such patient to radiology,
        /// the examinations have to be done.
        /// </summary>
        public static bool IsDiagnosisFoundInRadiology(BehaviorPatient patient)
        {
            return patient.m_state.m_medicalCondition.IsClear()
                && RadiologyHelper.IsRadiologyExamination(patient.GetComponent<ProcedureComponent>().GetLastFinishedExamination());
        }

        /// <summary>
        /// Cancels planned radiology examinations of the clinic patient which are not needed or not possible anymore:
        /// all of them when the diagnosis was found (not for patients controlled by player, the player decides),
        /// and those no radiology department can do now (closed, missing room).
        /// </summary>
        public static void CancelUselessExaminations(BehaviorPatient patient)
        {
            if (patient.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                return;
            }

            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            bool diagnosed = (patient.GetControlMode() == PatientControlMode.AI)
                && ((medicalCondition.m_diagnosedMedicalCondition != null)
                    || RadiologyHelper.IsDiagnosisFoundInRadiology(patient));

            foreach (GameDBExamination examination in RadiologyHelper.GetPlannedExaminations(patient))
            {
                if (RadiologyHelper.IsRadiologyExamination(examination)
                    && (diagnosed || (!RadiologyHelper.CanPerformExamination(examination))))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, cancelled examination {examination.DatabaseID}, {(diagnosed ? "diagnosis is known" : "no radiology available")}");

                    procedureComponent.m_state.m_procedureQueue.RemovePlannedExamination(examination);
                }
            }
        }

        /// <summary>
        /// Checks whether the next step of the clinic patient is a radiology examination. Planned treatments and examinations
        /// done by the doctor go first, unless the patient is already in the radiology department.
        /// </summary>
        public static bool IsRadiologyNext(BehaviorPatient patient)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();

            if (patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                || (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count > 0))
            {
                return false;
            }

            List<GameDBExamination> examinations = RadiologyHelper.GetPlannedExaminations(patient);

            return examinations.Any(RadiologyHelper.IsRadiologyExamination)
                && (examinations.All(RadiologyHelper.IsRadiologyExamination) || RadiologyHelper.IsInRadiology(patient));
        }

        /// <summary>
        /// Checks whether the patient is in any room of a radiology department.
        /// </summary>
        public static bool IsInRadiology(BehaviorPatient patient)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>());

            return (room != null) && RadiologyHelper.IsRadiologyDepartment(room.m_roomPersistentData.m_department.GetEntity());
        }

        /// <summary>
        /// Checks whether the patient is in a waiting room of a radiology department which can do any of his/her planned examinations.
        /// </summary>
        public static bool IsInSuitableWaitingRoom(BehaviorPatient patient)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>());

            return (room != null)
                && (room.m_roomPersistentData.m_roomType.Entry == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom))
                && RadiologyHelper.CanPerformAnyExamination(room.m_roomPersistentData.m_department.GetEntity(), RadiologyHelper.GetPlannedExaminations(patient));
        }

        private static bool CanPerformAnyExamination(Department department, List<GameDBExamination> examinations)
        {
            return examinations.Any(e => RadiologyHelper.CanPerformExamination(department, e));
        }

        /// <summary>
        /// Finds the closest waiting room (same floor first) of all radiology departments which can do any planned examination of the patient.
        /// </summary>
        public static Room FindClosestWaitingRoom(BehaviorPatient patient)
        {
            GameDBRoomType waitingRoomType = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);
            List<GameDBExamination> examinations = RadiologyHelper.GetPlannedExaminations(patient);
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            Vector2i position = walkComponent.GetCurrentTile();
            int floorIndex = walkComponent.GetFloorIndex();

            return Hospital.Instance.m_departments
                .Where(d => RadiologyHelper.CanPerformAnyExamination(d, examinations))
                .SelectMany(d => MapScriptInterface.Instance.FindValidRoomsWithType(waitingRoomType, d))
                .OrderBy(r => System.Math.Abs(r.GetFloorIndex() - floorIndex))
                .ThenBy(r => (r.GetCenter().ToVector2i(false) - position).LengthSquared())
                .FirstOrDefault();
        }

        /// <summary>
        /// Sends the patient to the closest waiting room in radiology and releases his/her doctor.
        /// </summary>
        /// <returns><c>false</c> when there is no free place in the waiting room (the patient stays and has to try it again).</returns>
        public static bool GoToWaitingRoom(BehaviorPatient patient)
        {
            Room room = RadiologyHelper.FindClosestWaitingRoom(patient);
            Vector2i position = (room != null) ? MapScriptInterface.Instance.GetRandomFreePosition(room, AccessRights.PATIENT) : Vector2i.ZERO_VECTOR;

            if (position == Vector2i.ZERO_VECTOR)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, no free place in waiting room in radiology");

                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, going to waiting room in radiology");

            // any doctor can continue after radiology, except the doctor assigned by player
            patient.UnreserveEmployees(true, false, false, !patient.m_state.m_doctorAssignedByPlayer, false, false);
            patient.FreeWaitingRoom();

            patient.m_entity.GetComponent<SpeechComponent>().HideBubble();
            patient.m_state.m_waitingForPlayer = false;

            patient.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);
            patient.SwitchState(PatientState.GoingToWaitingRoom);

            return true;
        }
    }
}
