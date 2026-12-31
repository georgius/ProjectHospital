using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Doctor's rounds: in the time of vanilla schedule the assigned doctor from on-call room visits his/her patients in wards, HDU and ICU
    /// and plans examinations for them (vanilla script <see cref="ProcedureScriptControlDoctorsRounds"/>).
    /// </summary>
    /// <remarks>
    /// Vanilla starts the rounds in BehaviorDoctor.UpdateStateIdle, which is replaced by the mod.
    /// </remarks>
    public static class DoctorsRoundsHelper
    {
        /// <summary>
        /// Starts the rounds when the idle doctor has a patient who was not visited today. Reading, writing of documents and resting are interrupted.
        /// </summary>
        /// <returns><c>true</c> when the rounds started.</returns>
        public static bool TryToStart(BehaviorDoctor doctor)
        {
            if ((!DayTime.Instance.IsScheduledActionTime(Schedules.Vanilla.SCHEDULE_DOCTORS_ROUNDS, false))
                || (!DoctorsRoundsHelper.IsAvailable(doctor)))
            {
                return false;
            }

            Department department = doctor.GetDepartment();

            // quick check before searching all rooms
            if ((department == null)
                || (!department.m_departmentPersistentData.m_patients.Any(p => DoctorsRoundsHelper.IsWaiting(p.GetEntity(), doctor.m_entity))))
            {
                return false;
            }

            Room room = MapScriptInterface.Instance.FindRoomWithTagInDepartmentForDoctorsRounds(department, Tags.Vanilla.PatientMedicine, doctor.m_entity);
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.DoctorsRounds);

            if ((room == null) || (procedure == null))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.m_entity.Name}, starting doctor's rounds");

            ProcedureComponent procedureComponent = doctor.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, doctor.m_entity, department, room, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            if (procedureComponent.IsBusy())
            {
                doctor.SwitchState(DoctorState.DoctorsRounds);
            }

            return true;
        }

        /// <summary>
        /// Releases the patient who waits for a doctor who is not coming. Vanilla does it when the doctor is free,
        /// but doctors in on-call rooms are never free for vanilla code (see <see cref="OnCallRoomHelper"/>).
        /// </summary>
        public static void ReleaseAbandonedPatient(HospitalizationComponent hospitalization)
        {
            if (hospitalization.m_state.m_hospitalizationState != HospitalizationState.OverridenByDoctorsRounds)
            {
                return;
            }

            bool visited = HospitalizedPatientDiagnosisHelper.IsRunning(hospitalization.m_entity)
                || HospitalizedPatientReleaseHelper.IsRunning(hospitalization.m_entity)
                || ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptControlDoctorsRounds>()
                .Any(r => (!r.IsIdle()) && (r.GetEquipment(0)?.Owner == hospitalization.m_entity));

            if (!visited)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, no doctor is coming, released");

                hospitalization.SwitchState(HospitalizationState.InBed);
            }
        }

        private static bool IsAvailable(BehaviorDoctor doctor)
        {
            Entity entity = doctor.m_entity;
            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();

            return OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!doctor.GetReserved())
                && (!doctor.GetComponent<ProcedureComponent>().IsBusy())
                && (!doctor.GetComponent<WalkComponent>().IsBusy())
                && (ConsultantActivityHelper.IsActive(entity) ? ConsultantActivityHelper.CanBeInterrupted(entity) : doctor.IsAtWorkplace(employeeComponent))
                && (!ConsultantActivityHelper.IsNeededAtDesk(entity))
                && (!NeedsHelper.HasCriticalNeedOrBreak(entity));
        }

        private static bool IsWaiting(Entity patient, Entity doctor)
        {
            BehaviorPatient behaviorPatient = patient?.GetComponent<BehaviorPatient>();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (behaviorPatient != null)
                && (hospitalization != null)
                && (behaviorPatient.m_state.m_doctor.GetEntity() == doctor)
                && (behaviorPatient.GetControlMode() == PatientControlMode.AI)
                && (!hospitalization.m_state.m_finishedDoctorsRounds)
                && hospitalization.IsFree();
        }
    }
}
