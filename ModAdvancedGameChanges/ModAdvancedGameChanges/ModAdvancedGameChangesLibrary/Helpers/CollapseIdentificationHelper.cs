using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Identification of the reason why the hospitalized patient collapsed: every medical employee (doctor, nurse, lab specialist) has some medical education,
    /// so the closest free one of the whole hospital comes to the patient (<see cref="ProcedureScriptCollapseIdentification"/>).
    /// </summary>
    /// <remarks>
    /// The reason is the symptom with the procedure of the current collapse. It is hidden until it is identified, so nothing else has to be saved.
    /// </remarks>
    public static class CollapseIdentificationHelper
    {
        /// <summary>
        /// Sends the closest free medical employee to the collapsed patient, when the reason of the collapse is not known and nobody is coming yet.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            if (!CollapseHelper.IsCollapsedWithoutHelp(hospitalization))
            {
                return;
            }

            float time = hospitalization.m_state.m_timeInState;

            // search of the way is slow, once in a second is enough
            if ((int)time == (int)(time + deltaTime))
            {
                return;
            }

            Entity patient = hospitalization.m_entity;
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();

            if ((bed == null)
                || NurseAdmissionHelper.IsLeaving(patient.GetComponent<BehaviorPatient>())
                || (CollapseIdentificationHelper.GetHiddenReason(patient) == null)
                || CollapseIdentificationHelper.IsRunning(patient))
            {
                return;
            }

            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.CollapseIdentification);
            Department department = patient.GetComponent<BehaviorPatient>().GetDepartment();
            Entity employee = ((procedure != null) && (department != null)) ? CollapseIdentificationHelper.FindClosestEmployee(bed) : null;

            if (employee == null)
            {
                return;
            }

            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, employee, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptCollapseIdentification)?.Reserve(patient);
        }

        /// <summary>
        /// Gets the symptom which caused the current collapse and is not identified yet, otherwise <c>null</c>.
        /// </summary>
        public static Symptom GetHiddenReason(Entity patient)
        {
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            GameDBProcedure procedure = (behaviorPatient.m_state.m_collapseProcedure != null) ? behaviorPatient.m_state.m_collapseProcedure.Entry : null;

            return (procedure == null)
                ? null
                : behaviorPatient.m_state.m_medicalCondition.m_symptoms.LastOrDefault(s => s.m_spawned && s.m_active && s.m_hidden
                    && (s.m_symptom.Entry.CollapseProcedureRef != null)
                    && (s.m_symptom.Entry.CollapseProcedureRef.Entry == procedure));
        }

        /// <summary>
        /// The reason of the collapse is known from now.
        /// </summary>
        public static void Identify(Entity patient)
        {
            Symptom reason = CollapseIdentificationHelper.GetHiddenReason(patient);

            if (reason == null)
            {
                return;
            }

            reason.m_hidden = false;

            // waiting for transport starts now (see CollapseTransportHelper)
            patient.GetComponent<HospitalizationComponent>().m_state.m_timeInState = 0f;

            patient.GetComponent<BehaviorPatient>().m_state.m_medicalCondition.UpdatePossibleDiagnoses(patient, true);
        }

        private static bool IsRunning(Entity patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptCollapseIdentification>()
                .Any(s => (!s.IsIdle()) && (s.GetPatient() == patient));
        }

        private static Entity FindClosestEmployee(TileObject bed)
        {
            Entity closest = null;
            float shortest = float.MaxValue;
            int candidates = 0;

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                if ((character == null) || (!CollapseIdentificationHelper.IsAvailable(character)))
                {
                    continue;
                }

                // negative distance = not accessible
                float distance = WorkstationHelper.GetDistance(character, bed);

                if (distance < 0f)
                {
                    continue;
                }

                candidates++;

                if (distance < shortest)
                {
                    closest = character;
                    shortest = distance;
                }
            }

            if (closest != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"selected {closest.Name}, distance {shortest.ToString(CultureInfo.InvariantCulture)}, candidates {candidates.ToString(CultureInfo.InvariantCulture)}");
            }

            return closest;
        }

        /// <summary>
        /// Checks whether the doctor, nurse or lab specialist of any room has no work: idle (also reading or resting), or a doctor or nurse on the way to the workplace.
        /// </summary>
        private static bool IsAvailable(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();

            if ((employeeComponent == null) || ((doctor == null) && (nurse == null) && (labSpecialist == null)))
            {
                return false;
            }

            bool isIdle = (doctor?.m_state.m_doctorState == DoctorState.Idle)
                || (nurse?.m_state.m_nurseState == NurseState.Idle)
                || (labSpecialist?.m_state.m_labSpecialistState == LabSpecialistState.Idle);

            return ((isIdle
                        && (!employee.GetComponent<WalkComponent>().IsBusy())
                        && ((!ConsultantActivityHelper.IsActive(employee)) || ConsultantActivityHelper.CanBeInterrupted(employee)))
                    || OnCallRoomHelper.IsGoingToWorkplace(employee))
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (doctor?.CurrentPatient == null)
                && (nurse?.CurrentPatient == null)
                && (labSpecialist?.CurrentPatient == null)
                && ((labSpecialist == null) || (labSpecialist.m_state.m_currentLabProcedure.GetEntity() == null))
                && (employeeComponent.m_state.m_reservedByPatient == null)
                && string.IsNullOrEmpty(employeeComponent.m_state.m_reservedForProcedureLocID)
                && (!employee.GetComponent<ProcedureComponent>().IsBusy())
                && (!employee.GetComponent<UseComponent>().IsBusy())
                // also fired and employees selected for training
                && (!ConsultantActivityHelper.IsNeededAtDesk(employee))
                && (!NeedsHelper.HasCriticalNeedOrBreak(employee));
        }
    }
}
