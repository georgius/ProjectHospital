using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Lab specialist (main character) writes the report of finished radiology examination at own desk (radiology on-call room).
    /// The patient already left, results are known when the report is finished. The examination room is free for other patients.
    /// Critical needs are fulfilled before the report: the need procedure temporarily takes the procedure slot of the lab specialist,
    /// this script keeps running in procedure manager and the lab specialist stays overridden by script (can not go home nor take other work).
    /// Started by <see cref="RadiologyReportHelper.StartReport"/>, which sets the examination and the patient (see <see cref="Reserve"/>).
    /// </summary>
    public class ProcedureScriptRadiologyReport : ProcedureScriptMod
    {
        public ProcedureScriptRadiologyReport()
            : base()
        {
        }

        public override void Activate()
        {
            // everything else is set by Reserve() right after the start
            this.SwitchState(ProcedureScriptRadiologyReport.STATE_FULFILLING_NEEDS);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptRadiologyReport.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            return StringTable.GetInstance().GetLocalizedText(
                (this.m_stateData.m_state == ProcedureScriptRadiologyReport.STATE_FULFILLING_NEEDS)
                    ? Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS
                    : Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT,
                StringTable.GetInstance().GetLocalizedText(this.m_stateData.m_examination.Entry));
        }

        /// <summary>
        /// Gets the examined patient, <c>null</c> when the patient does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        /// <summary>
        /// Checks whether the patient waits for results of the examination.
        /// </summary>
        public bool IsPatientWaiting()
        {
            return (!this.IsIdle()) && (this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_RESULTS_PENDING] > 0f);
        }

        /// <summary>
        /// Sets the examination and takes control of the lab specialist.
        /// </summary>
        /// <param name="resultsPending"><c>true</c> when the results are not known until the report is finished.</param>
        public void Reserve(Entity patient, GameDBExamination examination, bool resultsPending)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            // the scene has no other place for the patient, main character is the lab specialist
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.m_stateData.m_examination = examination;
            this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_RESULTS_PENDING] = resultsPending ? 1f : 0f;

            this.SendMessage(scene.MainCharacter, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            LabSpecialistState labSpecialistState = labSpecialist.GetComponent<BehaviorLabSpecialist>().m_state.m_labSpecialistState;

            if (labSpecialistState != LabSpecialistState.OverridenByProcedureScript)
            {
                // released by the game, results must not be lost
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, interrupted, state {labSpecialistState}");

                this.Finish(false);
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptRadiologyReport.STATE_FULFILLING_NEEDS:
                    this.UpdateStateFulfillingNeeds();
                    break;
                case ProcedureScriptRadiologyReport.STATE_GOING_TO_DESK:
                    this.UpdateStateGoingToDesk();
                    break;
                case ProcedureScriptRadiologyReport.STATE_WRITING_REPORT:
                    this.UpdateStateWritingReport();
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Fulfills critical needs one after another, each of them only once.
        /// </summary>
        private void UpdateStateFulfillingNeeds()
        {
            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            ProcedureComponent procedureComponent = labSpecialist.GetComponent<ProcedureComponent>();
            ProcedureScript currentScript = procedureComponent.m_state.m_currentProcedureScript.GetEntity();

            if ((currentScript != null) && (currentScript != this))
            {
                // need procedure is running
                return;
            }

            // the slot is empty after need procedure
            procedureComponent.m_state.m_currentProcedureScript = this;

            List<Need> needs = labSpecialist.GetComponent<MoodComponent>().m_state.m_needs;
            int finishedNeeds = (int)this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_FINISHED_NEEDS];

            foreach (Need need in needs.OrderByDescending(n => n.m_currentValue))
            {
                int needFlag = 1 << needs.IndexOf(need);

                if ((need.m_currentValue < Tweakable.Mod.FulfillNeedsThresholdCritical())
                    || ((finishedNeeds & needFlag) != 0)
                    || (!RadiologyReportHelper.PlanNeedProcedure(labSpecialist, need)))
                {
                    continue;
                }

                this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_FINISHED_NEEDS] = finishedNeeds | needFlag;
                return;
            }

            // own desk, it can be changed by player while fulfilling needs
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();
            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            scene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_DESK] = new EntityIDPointer<TileObject>(desk);
            scene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_CHAIR] = new EntityIDPointer<TileObject>((desk != null) ? EmployeeComponent.GetChairForItem(desk) : null);

            this.SwitchState(ProcedureScriptRadiologyReport.STATE_GOING_TO_DESK);
        }

        private void UpdateStateGoingToDesk()
        {
            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_DESK].GetEntity();
            TileObject chair = this.GetUsableChair(labSpecialist);
            bool timeout = this.m_stateData.m_timeInState > ProcedureScriptRadiologyReport.MAXIMUM_WALKING_TIME;

            if (chair != null)
            {
                if ((!ProcedureScriptHelper.GoSitOrStay(labSpecialist, chair)) && (!timeout))
                {
                    return;
                }
            }
            else if (desk != null)
            {
                if (this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_WALKING_STARTED] == 0f)
                {
                    this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_WALKING_STARTED] = 1f;
                    walkComponent.SetDestination(desk.GetDefaultUsePosition(), desk.GetFloorIndex(), MovementType.WALKING);
                    return;
                }

                if (walkComponent.IsBusy() && (!timeout))
                {
                    return;
                }
            }

            float baseTime = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.RadiologyReportMinutes() / 60f);
            float time = ProcedureScriptPatch.CalculateActionTime(
                labSpecialist, baseTime,
                labSpecialist.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION));

            this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_WRITING_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, writing report of {this.m_stateData.m_examination.Entry.DatabaseID}, patient {this.GetPatient()?.Name ?? "NULL"}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.StartWriting(false);
            this.SwitchState(ProcedureScriptRadiologyReport.STATE_WRITING_REPORT);
        }

        private void UpdateStateWritingReport()
        {
            if (!this.m_writingStarted)
            {
                // first update after loading saved game
                this.StartWriting(true);
            }

            if (this.m_stateData.m_timeInState >= this.m_stateData.m_params[ProcedureScriptRadiologyReport.PARAM_WRITING_TIME])
            {
                EmployeeComponentPatch.AddDocumentationSkillPoints(
                    this.m_stateData.m_procedureScene.MainCharacter.GetComponent<EmployeeComponent>(),
                    Tweakable.Mod.LabSpecialistExaminationDocumentationSkillPoints());

                this.Finish(true);
            }
        }

        private void StartWriting(bool afterLoad)
        {
            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            AnimModelComponent animModelComponent = labSpecialist.GetComponent<AnimModelComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_DESK].GetEntity();

            this.m_writingStarted = true;

            // screen of the computer in use, frame 1 is the default one (computer not in use)
            desk?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(UnityEngine.Random.Range(2, 5));

            if (this.IsSeated(labSpecialist))
            {
                if (afterLoad)
                {
                    animModelComponent.PlayAnimation(Animations.Vanilla.SitTypeIdle, true);
                }
                else
                {
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIn, false, true);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIdle, true, false);
                }
            }
            else if (!labSpecialist.GetComponent<WalkComponent>().IsBusy())
            {
                // no office chair at the desk
                if (desk != null)
                {
                    animModelComponent.SetDirection(desk.GetUseOrientation());
                }

                animModelComponent.PlayAnimation(Animations.Vanilla.StandIdle, true);
            }

            labSpecialist.GetComponent<SoundSourceComponent>()?.PlaySoundEvent(Sounds.Vanilla.ComputerTyping, SoundEventCategory.SFX, 1f, 0f, true, false);
        }

        private void Finish(bool releaseLabSpecialist)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity labSpecialist = scene.MainCharacter;
            Entity patient = this.GetPatient();
            bool patientWaiting = this.IsPatientWaiting();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, finished report of {this.m_stateData.m_examination.Entry.DatabaseID}, patient {patient?.Name ?? "NULL"}");

            scene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_DESK].GetEntity()?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(1);

            if (releaseLabSpecialist)
            {
                if (this.IsSeated(labSpecialist))
                {
                    AnimModelComponent animModelComponent = labSpecialist.GetComponent<AnimModelComponent>();
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, false, false);
                }

                this.SendMessage(labSpecialist, new Message(Messages.TECHNOLOGIST_FINISHED_PROCEDURE));
            }

            // the patient does not wait for this report anymore
            this.SwitchState(ProcedureScriptRadiologyReport.STATE_IDLE);

            if (patientWaiting && (patient != null))
            {
                RadiologyReportHelper.ApplyResults(patient.GetComponent<BehaviorPatient>(), this.m_stateData.m_examination.Entry);
            }
        }

        private TileObject GetUsableChair(Entity labSpecialist)
        {
            TileObject chair = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptRadiologyReport.EQUIPMENT_CHAIR].GetEntity();

            return ((chair != null) && ((chair.User == null) || (chair.User == labSpecialist))) ? chair : null;
        }

        private bool IsSeated(Entity labSpecialist)
        {
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();

            return walkComponent.IsSitting() && (!walkComponent.IsBusy());
        }

        // not saved, typing and computer are restored after loading saved game
        private bool m_writingStarted = false;

        // seconds, writing starts anywhere when the desk can not be reached
        private const float MAXIMUM_WALKING_TIME = 120f;

        private const int PARAM_WRITING_TIME = 0;
        private const int PARAM_RESULTS_PENDING = 1;
        private const int PARAM_WALKING_STARTED = 2;
        // bit for each need, for which the need procedure was already started
        private const int PARAM_FINISHED_NEEDS = 3;

        private const int EQUIPMENT_DESK = 0;
        private const int EQUIPMENT_CHAIR = 1;

        public const string STATE_FULFILLING_NEEDS = "FULFILLING_NEEDS";
        public const string STATE_GOING_TO_DESK = "GOING_TO_DESK";
        public const string STATE_WRITING_REPORT = "WRITING_REPORT";
        public const string STATE_IDLE = "IDLE";
    }
}
