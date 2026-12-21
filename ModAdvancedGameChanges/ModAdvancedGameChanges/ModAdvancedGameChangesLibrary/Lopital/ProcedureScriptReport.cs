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
    /// Lab specialist (main character) writes a report at own desk after the patient or customer left.
    /// Critical needs are fulfilled before the report: the need procedure temporarily takes the procedure slot of the lab specialist,
    /// this script keeps running in procedure manager and the lab specialist stays overridden by script (can not go home nor take other work).
    /// </summary>
    public abstract class ProcedureScriptReport : ProcedureScriptMod
    {
        public override void Activate()
        {
            // lab specialist is taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptReport.STATE_FULFILLING_NEEDS);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptReport.STATE_IDLE;
        }

        /// <summary>
        /// Gets the base time of writing in in-game minutes.
        /// </summary>
        protected abstract int GetBaseMinutes();

        /// <summary>
        /// Gets documentation skill points for the finished report.
        /// </summary>
        protected abstract int GetDocumentationSkillPoints();

        /// <summary>
        /// Gets the subject of the report for the log.
        /// </summary>
        protected abstract string GetSubject();

        /// <summary>
        /// Called when the report ended (finished or interrupted), the script is already idle.
        /// </summary>
        protected virtual void OnFinished()
        {
        }

        protected bool IsFulfillingNeeds()
        {
            return this.m_stateData.m_state == ProcedureScriptReport.STATE_FULFILLING_NEEDS;
        }

        /// <summary>
        /// Takes control of the lab specialist until the report is finished.
        /// </summary>
        public void Reserve()
        {
            this.SendMessage(this.m_stateData.m_procedureScene.MainCharacter, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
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
                // released by the game
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, interrupted, state {labSpecialistState}");

                this.Finish(false);
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptReport.STATE_FULFILLING_NEEDS:
                    this.UpdateStateFulfillingNeeds();
                    break;
                case ProcedureScriptReport.STATE_GOING_TO_DESK:
                    this.UpdateStateGoingToDesk();
                    break;
                case ProcedureScriptReport.STATE_WRITING_REPORT:
                    this.UpdateStateWritingReport();
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Fulfills critical needs one after another, each of them only once. No other need is started when the shift is over:
        /// the lab specialist goes home after the report and the next shift waits for the desk.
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
            int finishedNeeds = (int)this.m_stateData.m_params[ProcedureScriptReport.PARAM_FINISHED_NEEDS];

            bool shiftOver = BehaviorLabSpecialistPatch.IsShiftOver(labSpecialist.GetComponent<EmployeeComponent>());

            foreach (Need need in needs.OrderByDescending(n => n.m_currentValue))
            {
                if (shiftOver)
                {
                    if ((need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical()) && ((finishedNeeds & (1 << needs.IndexOf(need))) == 0))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, shift is over, skipping critical need {need.m_gameDBNeed.Entry.DatabaseID}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
                    }

                    continue;
                }

                int needFlag = 1 << needs.IndexOf(need);

                if ((need.m_currentValue < Tweakable.Mod.FulfillNeedsThresholdCritical())
                    || ((finishedNeeds & needFlag) != 0)
                    || (!ReportHelper.PlanNeedProcedure(labSpecialist, need)))
                {
                    continue;
                }

                this.m_stateData.m_params[ProcedureScriptReport.PARAM_FINISHED_NEEDS] = finishedNeeds | needFlag;
                return;
            }

            // own desk, it can be changed by player while fulfilling needs
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();
            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            scene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK] = new EntityIDPointer<TileObject>(desk);
            scene.m_equipment[ProcedureScriptReport.EQUIPMENT_CHAIR] = new EntityIDPointer<TileObject>((desk != null) ? EmployeeComponent.GetChairForItem(desk) : null);

            this.SwitchState(ProcedureScriptReport.STATE_GOING_TO_DESK);
        }

        private void UpdateStateGoingToDesk()
        {
            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity();
            TileObject chair = this.GetUsableChair(labSpecialist);
            bool timeout = this.m_stateData.m_timeInState > ProcedureScriptReport.MAXIMUM_WALKING_TIME;

            if (chair != null)
            {
                if ((!ProcedureScriptHelper.GoSitOrStay(labSpecialist, chair)) && (!timeout))
                {
                    return;
                }
            }
            else if (desk != null)
            {
                if (this.m_stateData.m_params[ProcedureScriptReport.PARAM_WALKING_STARTED] == 0f)
                {
                    this.m_stateData.m_params[ProcedureScriptReport.PARAM_WALKING_STARTED] = 1f;
                    walkComponent.SetDestination(desk.GetDefaultUsePosition(), desk.GetFloorIndex(), MovementType.WALKING);
                    return;
                }

                if (walkComponent.IsBusy() && (!timeout))
                {
                    return;
                }
            }

            float baseTime = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(this.GetBaseMinutes() / 60f);
            float time = ProcedureScriptPatch.CalculateActionTime(
                labSpecialist, baseTime,
                labSpecialist.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION));

            this.m_stateData.m_params[ProcedureScriptReport.PARAM_WRITING_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, writing report of {this.GetSubject()}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.StartWriting(false);
            this.SwitchState(ProcedureScriptReport.STATE_WRITING_REPORT);
        }

        private void UpdateStateWritingReport()
        {
            if (!this.m_writingStarted)
            {
                // first update after loading saved game
                this.StartWriting(true);
            }

            if (this.m_stateData.m_timeInState >= this.m_stateData.m_params[ProcedureScriptReport.PARAM_WRITING_TIME])
            {
                EmployeeComponentPatch.AddDocumentationSkillPoints(
                    this.m_stateData.m_procedureScene.MainCharacter.GetComponent<EmployeeComponent>(),
                    this.GetDocumentationSkillPoints());

                this.Finish(true);
            }
        }

        private void StartWriting(bool afterLoad)
        {
            Entity labSpecialist = this.m_stateData.m_procedureScene.MainCharacter;
            AnimModelComponent animModelComponent = labSpecialist.GetComponent<AnimModelComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity();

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

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, finished report of {this.GetSubject()}");

            scene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity()?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(1);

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

            this.SwitchState(ProcedureScriptReport.STATE_IDLE);

            this.OnFinished();
        }

        private TileObject GetUsableChair(Entity labSpecialist)
        {
            TileObject chair = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_CHAIR].GetEntity();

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
        // used by radiology report
        protected const int PARAM_RESULTS_PENDING = 1;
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
