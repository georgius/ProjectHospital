using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Identification of the reason why the hospitalized patient collapsed: every medical employee (doctor, nurse, lab specialist) has some medical education,
    /// so the closest free one of the whole hospital comes to the patient (<see cref="ProcedureScriptCollapseIdentification"/>), an anesthesiologist only when nobody else is free.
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

            if ((procedure == null) || (department == null))
            {
                return;
            }

            PatientOrderHelper.Add(patient, PatientWork.CollapseIdentification, e => CollapseIdentificationHelper.IsAvailable(e));

            // anesthesiologist is the last choice, his/her skill is needed for the survival of collapsed patients (see CollapseSurvivalHelper)
            Entity employee = CollapseIdentificationHelper.FindClosestEmployee(
                patient, bed, e => CollapseIdentificationHelper.IsAvailable(e), e => CollapseIdentificationHelper.IsAnesthesiologist(e) ? 1 : 0);

            if (employee == null)
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseIdentification, Hospital.Instance.m_characters);
                return;
            }

            PatientOrderHelper.Remove(patient, PatientWork.CollapseIdentification);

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

            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            behaviorPatient.m_state.m_medicalCondition.UpdatePossibleDiagnoses(patient, true);

            if (CollapseResuscitationHelper.IsHighCollapse(behaviorPatient))
            {
                // the time since the collapse lowers the chance of survival
                CollapseResuscitationHelper.Prepare(hospitalization);
                return;
            }

            // waiting for transport starts now (see CollapseTransportHelper)
            hospitalization.m_state.m_timeInState = 0f;

            CollapseTransportHelper.PrepareTransport(hospitalization);
        }

        private static bool IsAnesthesiologist(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>() != null)
                && employee.GetComponent<EmployeeComponent>().HasSkill(Skills.Vanilla.SKILL_DOC_SPEC_ANESTHESIOLOGY);
        }

        private static bool IsRunning(Entity patient)
        {
            return CollapseIdentificationHelper.GetScript(patient) != null;
        }

        /// <summary>
        /// Gets the script of the employee who identifies the reason of the collapse or stays with the patient after it, <c>null</c> when there is nobody.
        /// </summary>
        public static ProcedureScriptCollapseIdentification GetScript(Entity patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptCollapseIdentification>()
                .FirstOrDefault(s => (!s.IsIdle()) && (s.GetPatient() == patient));
        }

        /// <summary>
        /// Checks whether the employee identifies the reason of a collapse or stays with the collapsed patient.
        /// </summary>
        public static bool IsHelping(Entity employee)
        {
            ProcedureScriptCollapseIdentification script =
                employee.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptCollapseIdentification;

            return (script != null) && (!script.IsIdle());
        }

        /// <summary>
        /// Finds the available employee with the shortest way to the bed (or to the patient outside of the bed), who is not needed by another patient before this one.
        /// </summary>
        /// <param name="getOrder">Employees with a lower number are preferred before closer ones, <c>null</c> when only the distance matters.</param>
        public static Entity FindClosestEmployee(Entity patient, TileObject bed, Func<Entity, bool> isAvailable, Func<Entity, int> getOrder = null)
        {
            Entity closest = null;
            float shortest = float.MaxValue;
            int lowestOrder = int.MaxValue;
            int candidates = 0;
            bool isOutsideBed = CollapseOutsideBedHelper.IsOutsideBed(patient.GetComponent<HospitalizationComponent>());

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                if ((character == null)
                    || (!isAvailable(character))
                    || PatientOrderHelper.IsNeededByOther(patient, character))
                {
                    continue;
                }

                // negative distance = not accessible
                float distance = isOutsideBed ? WorkstationHelper.GetDistance(character, patient) : WorkstationHelper.GetDistance(character, bed);

                if (distance < 0f)
                {
                    continue;
                }

                candidates++;

                int order = (getOrder == null) ? 0 : getOrder(character);

                if ((order < lowestOrder) || ((order == lowestOrder) && (distance < shortest)))
                {
                    closest = character;
                    lowestOrder = order;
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
        /// Checks whether the doctor, nurse or lab specialist of any room has no work: idle (also reading, resting or checking supplies), or a doctor or nurse on the way to the workplace.
        /// </summary>
        /// <param name="isReturningLabSpecialistAvailable">Also a lab specialist on the way to the workplace is available.</param>
        public static bool IsAvailable(Entity employee, bool isReturningLabSpecialistAvailable = false)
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

            return ((isIdle && ConsultantActivityHelper.CanBeInterruptedByCollapse(employee))
                    || OnCallRoomHelper.IsGoingToWorkplace(employee)
                    || (isReturningLabSpecialistAvailable
                        && (labSpecialist?.m_state.m_labSpecialistState == LabSpecialistState.GoingToWorkplace)
                        && OnCallRoomHelper.IsWalkingOrStanding(employee)))
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (doctor?.CurrentPatient == null)
                && (nurse?.CurrentPatient == null)
                && (labSpecialist?.CurrentPatient == null)
                && ((labSpecialist == null) || (labSpecialist.m_state.m_currentLabProcedure.GetEntity() == null))
                && (employeeComponent.m_state.m_reservedByPatient == null)
                && string.IsNullOrEmpty(employeeComponent.m_state.m_reservedForProcedureLocID)
                && (!employee.GetComponent<ProcedureComponent>().IsBusy())
                // also fired and employees selected for training
                && (!ConsultantActivityHelper.IsNeededAtDesk(employee))
                && (!NeedsHelper.HasCriticalNeedOrBreak(employee));
        }
    }
}
