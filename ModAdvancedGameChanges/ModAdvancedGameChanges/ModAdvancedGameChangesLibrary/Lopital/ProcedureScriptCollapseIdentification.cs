using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// A medical employee (main character: doctor, nurse or lab specialist) runs to the patient collapsed in bed and identifies the reason of the collapse.
    /// The patient stays collapsed. Started by <see cref="CollapseIdentificationHelper.Update"/>.
    /// </summary>
    public class ProcedureScriptCollapseIdentification : ProcedureScriptMod
    {
        public override void Activate()
        {
            // employee and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            string locID = (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT)
                ? Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_GOING_PATIENT
                : Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_EXAMINING_PATIENT;

            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { patientName ?? string.Empty });
        }

        /// <summary>
        /// Gets the collapsed patient, <c>null</c> when he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        /// <summary>
        /// Takes control of the employee and sends him/her to the patient. The patient is not changed, he/she stays collapsed.
        /// </summary>
        public void Reserve(Entity patient)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity employee = scene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, running to collapsed patient {patient.Name}");

            // the scene has no other place for the patient, main character is the employee
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            TileObject bed = patient.GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            TileObject place = bed.GetConnectedSlotObject(0) ?? bed;

            employee.GetComponent<WalkComponent>().SetDestination(place.GetDefaultUsePosition(), place.GetFloorIndex(), MovementType.RUNNING);
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            if (!ProcedureScriptCollapseIdentification.IsOverriden(employee))
            {
                // released by the game
                this.Finish(false, "interrupted");
                return;
            }

            if (this.IsCancelled())
            {
                this.Finish(true, "cancelled");
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient(employee);
                    break;
                case ProcedureScriptCollapseIdentification.STATE_EXAMINING:
                    this.UpdateStateExamining();
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateGoingToPatient(Entity employee)
        {
            if (employee.GetComponent<WalkComponent>().IsBusy())
            {
                if (this.m_stateData.m_timeInState > ProcedureScriptCollapseIdentification.MAXIMUM_WALKING_TIME)
                {
                    // the closest free employee is searched again
                    this.Finish(true, "patient not reached");
                }

                return;
            }

            TileObject bed = this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();

            animModelComponent.SetDirection(bed.GetOppositeUseOrientation());
            animModelComponent.QueueAnimation(Animations.Vanilla.StandTreatmentIn, false, true);
            animModelComponent.QueueAnimation(Animations.Vanilla.StandTreatmentIdle, true, false);

            float time = ProcedureScriptPatch.CalculateActionTime(
                employee, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.CollapseIdentificationMinutes() / 60f),
                employee.GetComponent<EmployeeComponent>().GetSkillLevel(ProcedureScriptCollapseIdentification.GetSkill(employee)));

            this.m_stateData.m_params[ProcedureScriptCollapseIdentification.PARAM_EXAMINING_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, examining collapsed patient {this.GetPatient().Name}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_EXAMINING);
        }

        private void UpdateStateExamining()
        {
            if (this.m_stateData.m_timeInState < this.m_stateData.m_params[ProcedureScriptCollapseIdentification.PARAM_EXAMINING_TIME])
            {
                return;
            }

            Entity patient = this.GetPatient();
            string reason = CollapseIdentificationHelper.GetHiddenReason(patient).m_symptom.Entry.DatabaseID.ToString();

            CollapseIdentificationHelper.Identify(patient);

            this.Finish(true, $"reason {reason}");
        }

        /// <summary>
        /// The patient died, is leaving or is not collapsed anymore, or the reason is already known.
        /// </summary>
        private bool IsCancelled()
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (hospitalization == null)
                || (!CollapseHelper.IsCollapsedWithoutHelp(hospitalization))
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || NurseAdmissionHelper.IsLeaving(patient.GetComponent<BehaviorPatient>())
                || (CollapseIdentificationHelper.GetHiddenReason(patient) == null);
        }

        private void Finish(bool releaseEmployee, string result)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            bool isExamining = this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_EXAMINING;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, identification of collapse of patient {this.GetPatient()?.Name ?? "NULL"} ended, {result}");

            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_IDLE);

            if (!releaseEmployee)
            {
                return;
            }

            if (isExamining)
            {
                // not looping, otherwise next queued animation would not start
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, false);
            }

            this.SendMessage(employee, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));

            // idle receptionist does not return alone
            WorkplaceHelper.ReturnToWorkplace(employee);
        }

        private static bool IsOverriden(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.OverridenByProcedureScript);
        }

        /// <summary>
        /// Gets the basic skill of the profession.
        /// </summary>
        private static string GetSkill(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>() != null)
                ? Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS
                : ((employee.GetComponent<BehaviorNurse>() != null)
                    ? Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE
                    : Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION);
        }

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;

        private const int PARAM_EXAMINING_TIME = 0;

        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_EXAMINING = "EXAMINING";
        public const string STATE_IDLE = "IDLE";
    }
}
