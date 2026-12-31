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
    /// Lab specialist, nurse or doctor (main character) writes a report at own desk after the patient or customer left.
    /// Critical needs are fulfilled before the report: the need procedure temporarily takes the procedure slot of the employee,
    /// this script keeps running in procedure manager and the employee stays overridden by script (can not go home nor take other work).
    /// </summary>
    public abstract class ProcedureScriptReport : ProcedureScriptMod
    {
        public override void Activate()
        {
            // employee is taken by Reserve() right after the start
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
        /// Gets the time of writing in seconds.
        /// </summary>
        protected virtual float GetWritingTime(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            return ProcedureScriptPatch.CalculateActionTime(
                employee, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(this.GetBaseMinutes() / 60f),
                employeeComponent.GetSkillLevel(EmployeeComponentPatch.GetDocumentationSkill(employeeComponent)));
        }

        /// <summary>
        /// Finds the desk for writing of the report, own desk of the employee by default. <c>null</c> when there is no desk.
        /// </summary>
        protected virtual TileObject FindDesk(Entity employee)
        {
            return employee.GetComponent<EmployeeComponent>().m_state.m_workDesk.GetEntity();
        }

        /// <summary>
        /// Gets the desk selected for the report, <c>null</c> when it was not selected yet or does not exist.
        /// </summary>
        protected TileObject GetDesk()
        {
            return this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity();
        }

        /// <summary>
        /// Checks whether the report is not needed anymore.
        /// </summary>
        protected virtual bool IsCancelled()
        {
            return false;
        }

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
        /// <param name="completed"><c>true</c> when the report was written, <c>false</c> when it was interrupted or cancelled.</param>
        protected virtual void OnFinished(bool completed)
        {
        }

        /// <summary>
        /// Gets the patient of the report, <c>null</c> when the report has no patient or the patient does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        /// <summary>
        /// Gets the full name of the patient or customer for the status, <c>null</c> when he/she does not exist anymore
        /// (e.g. pedestrian who left the map) or the report has no patient.
        /// </summary>
        protected string GetPatientName()
        {
            return this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();
        }

        /// <summary>
        /// Gets the status text: with patient name when it is known, otherwise without it.
        /// </summary>
        protected string GetStatusText(string locID, string locIDWithPatient, params string[] parameters)
        {
            string patientName = this.GetPatientName();

            if (string.IsNullOrEmpty(patientName))
            {
                return StringTable.GetInstance().GetLocalizedText(locID, parameters);
            }

            List<string> parametersWithPatient = new List<string>(parameters);
            parametersWithPatient.Add(patientName);

            return StringTable.GetInstance().GetLocalizedText(locIDWithPatient, parametersWithPatient.ToArray());
        }

        public void SetPatient(Entity patient)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            // the scene has no other place for the patient, main character is the employee
            scene.m_indistinctEmployees.Clear();

            if (patient != null)
            {
                scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));
            }
        }

        /// <summary>
        /// Checks whether critical needs are fulfilled before the report.
        /// </summary>
        protected virtual bool AreNeedsFirst()
        {
            return true;
        }

        /// <summary>
        /// Checks whether the report is not written when the employee goes to staff lunch at once (critical hunger, or critical rest need of hungry employee).
        /// </summary>
        protected virtual bool IsSkippedWhenHungry()
        {
            return false;
        }

        /// <summary>
        /// Checks whether the report is left for somebody else when the employee goes to staff lunch at once (critical hunger, or critical rest need of hungry employee).
        /// </summary>
        protected virtual bool IsHandedOverWhenHungry()
        {
            return false;
        }

        /// <summary>
        /// Finds a free employee who takes over the waiting report, <c>null</c> when there is nobody.
        /// </summary>
        protected virtual Entity FindNextWriter()
        {
            return null;
        }

        /// <summary>
        /// Checks whether the report waits until somebody takes it over, it has no main character.
        /// </summary>
        public bool IsWaitingForWriter()
        {
            return this.m_stateData.m_state == ProcedureScriptReport.STATE_WAITING_FOR_WRITER;
        }

        protected bool IsFulfillingNeeds()
        {
            return this.m_stateData.m_state == ProcedureScriptReport.STATE_FULFILLING_NEEDS;
        }

        /// <summary>
        /// Takes control of the employee until the report is finished.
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

            if (this.IsWaitingForWriter())
            {
                this.UpdateStateWaitingForWriter();
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            if (!ProcedureScriptReport.IsOverriden(employee))
            {
                // released by the game
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, interrupted, state {WorkplaceHelper.GetEmployeeStateText(employee)}");

                this.Finish(false, false);
                return;
            }

            if (this.IsCancelled())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, cancelled");

                this.Finish(true, false);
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
                case ProcedureScriptReport.STATE_LEAVING_WORKSTATION:
                    this.UpdateStateLeavingWorkstation();
                    break;
                default:
                    this.UpdateStateBeforeReport(deltaTime);
                    break;
            }
        }

        /// <summary>
        /// Updates other states of the script, which precede the report. The last of them switches to <see cref="STATE_FULFILLING_NEEDS"/>.
        /// </summary>
        protected virtual void UpdateStateBeforeReport(float deltaTime)
        {
        }

        /// <summary>
        /// Fulfills critical needs one after another, each of them only once. No other need is started when the shift is over:
        /// the employee goes home after the report and the next shift waits for the desk.
        /// </summary>
        private void UpdateStateFulfillingNeeds()
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            ProcedureScript currentScript = procedureComponent.m_state.m_currentProcedureScript.GetEntity();

            if ((currentScript != null) && (currentScript != this))
            {
                // need procedure is running
                return;
            }

            // the slot is empty after need procedure
            procedureComponent.m_state.m_currentProcedureScript = this;

            if (NeedsHelper.HasCriticalHunger(employee) || NeedsHelper.ShouldGoToLunchInsteadOfRest(employee))
            {
                if (this.IsSkippedWhenHungry())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, going to lunch, report skipped");

                    this.Finish(true, false);
                    return;
                }

                if (this.IsHandedOverWhenHungry() && (!BehaviorLabSpecialistPatch.IsShiftOver(employee.GetComponent<EmployeeComponent>())))
                {
                    this.HandOver(employee);
                    return;
                }
            }

            List<Need> needs = employee.GetComponent<MoodComponent>().m_state.m_needs;
            int finishedNeeds = (int)this.m_stateData.m_params[ProcedureScriptReport.PARAM_FINISHED_NEEDS];

            if (this.AreNeedsFirst())
            {
                if (!BehaviorLabSpecialistPatch.IsShiftOver(employee.GetComponent<EmployeeComponent>()))
                {
                    if (ReportHelper.PlanNextCriticalNeed(employee, ref finishedNeeds, "before report"))
                    {
                        this.m_stateData.m_params[ProcedureScriptReport.PARAM_FINISHED_NEEDS] = finishedNeeds;
                        return;
                    }
                }
                else
                {
                    foreach (Need need in needs.OrderByDescending(n => n.m_currentValue))
                    {
                        if ((need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical()) && ((finishedNeeds & (1 << needs.IndexOf(need))) == 0))
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, shift is over, skipping critical need {need.m_gameDBNeed.Entry.DatabaseID}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
                        }
                    }
                }
            }

            // selected after needs, own desk can be changed by player meanwhile
            TileObject desk = this.FindDesk(employee);
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            scene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK] = new EntityIDPointer<TileObject>(desk);
            scene.m_equipment[ProcedureScriptReport.EQUIPMENT_CHAIR] = new EntityIDPointer<TileObject>(((desk != null) && (!ProcedureScriptReport.IsMobileWorkstation(desk))) ? EmployeeComponent.GetChairForItem(desk) : null);

            this.SwitchState(ProcedureScriptReport.STATE_GOING_TO_DESK);
        }

        /// <summary>
        /// Releases the employee, the report waits for another one (or for the same one after lunch).
        /// </summary>
        private void HandOver(Entity employee)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, going to lunch, report of {this.GetSubject()} waits for another employee");

            employee.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript = null;
            this.m_stateData.m_procedureScene.m_patient = null;
            this.SwitchState(ProcedureScriptReport.STATE_WAITING_FOR_WRITER);

            this.SendMessage(employee, new Message(Messages.TECHNOLOGIST_FINISHED_PROCEDURE));
        }

        private void UpdateStateWaitingForWriter()
        {
            if (this.GetPatient() == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"report of {this.GetSubject()} cancelled, patient does not exist");

                // the script belongs to nobody, procedure manager removes it
                this.SwitchState(ProcedureScriptReport.STATE_IDLE);
                return;
            }

            Entity employee = this.FindNextWriter();

            if (employee == null)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, takes over report of {this.GetSubject()}");

            this.m_stateData.m_procedureScene.m_patient = employee;
            this.m_stateData.m_params[ProcedureScriptReport.PARAM_FINISHED_NEEDS] = 0f;
            this.m_stateData.m_params[ProcedureScriptReport.PARAM_WALKING_STARTED] = 0f;
            employee.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript = this;

            this.Reserve();
            this.SwitchState(ProcedureScriptReport.STATE_FULFILLING_NEEDS);
        }

        private void UpdateStateGoingToDesk()
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity();
            TileObject chair = this.GetUsableChair(employee);
            bool timeout = this.m_stateData.m_timeInState > ProcedureScriptReport.MAXIMUM_WALKING_TIME;

            if (chair != null)
            {
                if ((!ProcedureScriptHelper.GoSitOrStay(employee, chair)) && (!timeout))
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

            float time = this.GetWritingTime(employee);

            this.m_stateData.m_params[ProcedureScriptReport.PARAM_WRITING_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, writing report of {this.GetSubject()}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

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

                TileObject desk = this.GetDesk();

                if (ProcedureScriptReport.IsMobileWorkstation(desk) && this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>().IsUsing(desk))
                {
                    this.ReleaseWorkstation();
                    this.SwitchState(ProcedureScriptReport.STATE_LEAVING_WORKSTATION);
                    return;
                }

                this.Finish(true, true);
            }
        }

        /// <summary>
        /// Waits for the end of animation, then the employee can walk away.
        /// </summary>
        private void UpdateStateLeavingWorkstation()
        {
            if (!this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>().IsUsing())
            {
                this.Finish(true, true);
            }
        }

        private static bool IsMobileWorkstation(TileObject desk)
        {
            return (desk != null) && desk.HasTag(Tags.Vanilla.MobileWorkstation);
        }

        /// <summary>
        /// Releases the mobile workstation, when it is reserved or used by the employee.
        /// </summary>
        private void ReleaseWorkstation()
        {
            TileObject desk = this.GetDesk();
            UseComponent useComponent = this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>();

            // the end of use is already running after the finished report
            if (ProcedureScriptReport.IsMobileWorkstation(desk)
                && ((useComponent.m_state.m_reservedObject.GetEntity() == desk)
                    || (useComponent.IsUsing(desk) && (useComponent.m_state.m_useComponentState != UseComponentState.FINISHING))))
            {
                useComponent.Interrupt();
            }
        }

        private void StartWriting(bool afterLoad)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();
            TileObject desk = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_DESK].GetEntity();

            this.m_writingStarted = true;

            if (ProcedureScriptReport.IsMobileWorkstation(desk))
            {
                this.StartUsingWorkstation(employee, afterLoad);
                return;
            }

            this.TurnOnComputer(employee, desk);

            if (this.IsSeated(employee))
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
            else if (!employee.GetComponent<WalkComponent>().IsBusy())
            {
                // no office chair at the desk
                if (desk != null)
                {
                    animModelComponent.SetDirection(desk.GetUseOrientation());
                }

                animModelComponent.PlayAnimation(Animations.Vanilla.StandIdle, true);
            }

            employee.GetComponent<SoundSourceComponent>()?.PlaySoundEvent(Sounds.Vanilla.ComputerTyping, SoundEventCategory.SFX, 1f, 0f, true, false);
        }

        /// <summary>
        /// Animations, screen and sounds of the workstation are controlled by the game, they are saved with the game.
        /// </summary>
        private void StartUsingWorkstation(Entity employee, bool afterLoad)
        {
            if (!afterLoad)
            {
                if (employee.GetComponent<WalkComponent>().IsBusy())
                {
                    // the workstation was not reached in time
                    this.ReleaseWorkstation();
                    return;
                }

                employee.GetComponent<UseComponent>().Activate(UseComponentMode.UNTIL_INTERRUPTED);
            }

            employee.GetComponent<SoundSourceComponent>()?.PlaySoundEvent(Sounds.Vanilla.ComputerTyping, SoundEventCategory.SFX, 1f, 0f, true, false);
        }

        /// <summary>
        /// Turns on the computer with documents on the screen.
        /// </summary>
        private void TurnOnComputer(Entity employee, TileObject desk)
        {
            if (desk == null)
            {
                return;
            }

            if (!ProcedureScriptReport.IsOwnDesk(employee, desk))
            {
                // light of own desk is controlled by behavior of the employee
                desk.SetLightEnabled(true);
            }

            desk.GetComponent<AnimatedObjectComponent>()?.ForceFrame(WorkDeskComputerHelper.FrameDocuments);
        }

        /// <summary>
        /// Turns off the computer after the report. Computer at own desk is controlled by <see cref="WorkDeskComputerHelper"/>.
        /// </summary>
        private void TurnOffComputer(Entity employee, TileObject desk)
        {
            if (desk == null)
            {
                return;
            }

            if (ProcedureScriptReport.IsOwnDesk(employee, desk))
            {
                desk.GetComponent<AnimatedObjectComponent>()?.ForceFrame(WorkDeskComputerHelper.FrameDocuments);
                return;
            }

            Entity chairUser = EmployeeComponent.GetChairForItem(desk)?.User;

            if ((chairUser != null) && (chairUser != employee))
            {
                // somebody else already works there
                return;
            }

            desk.SetLightEnabled(false);
            desk.GetComponent<AnimatedObjectComponent>()?.ForceFrame(WorkDeskComputerHelper.FrameOff);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, computer turned off");
        }

        private static bool IsOwnDesk(Entity employee, TileObject desk)
        {
            return employee.GetComponent<EmployeeComponent>().m_state.m_workDesk.GetEntity() == desk;
        }

        private void Finish(bool releaseEmployee, bool completed)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity employee = scene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, {(completed ? "finished" : "stopped")} report of {this.GetSubject()}");

            if (ProcedureScriptReport.IsMobileWorkstation(this.GetDesk()))
            {
                this.ReleaseWorkstation();
            }
            else
            {
                this.TurnOffComputer(employee, this.GetDesk());
            }

            if (releaseEmployee)
            {
                if (this.IsSeated(employee))
                {
                    AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, false, false);
                }

                this.SendMessage(employee, new Message(
                    ((employee.GetComponent<BehaviorNurse>() != null) || (employee.GetComponent<BehaviorDoctor>() != null))
                        ? Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT
                        : Messages.TECHNOLOGIST_FINISHED_PROCEDURE));
            }

            this.SwitchState(ProcedureScriptReport.STATE_IDLE);

            this.OnFinished(completed);
        }

        /// <summary>
        /// Checks whether the employee is still controlled by script.
        /// </summary>
        private static bool IsOverriden(Entity employee)
        {
            return (employee.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.OverridenByProcedureScript);
        }

        private TileObject GetUsableChair(Entity employee)
        {
            TileObject chair = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptReport.EQUIPMENT_CHAIR].GetEntity();

            return ((chair != null) && ((chair.User == null) || (chair.User == employee))) ? chair : null;
        }

        private bool IsSeated(Entity employee)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();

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

        // the first index free for derived scripts
        protected const int PARAM_FIRST_FREE = 4;

        private const int EQUIPMENT_DESK = 0;
        private const int EQUIPMENT_CHAIR = 1;

        public const string STATE_FULFILLING_NEEDS = "FULFILLING_NEEDS";
        public const string STATE_WAITING_FOR_WRITER = "WAITING_FOR_WRITER";
        public const string STATE_GOING_TO_DESK = "GOING_TO_DESK";
        public const string STATE_WRITING_REPORT = "WRITING_REPORT";
        public const string STATE_LEAVING_WORKSTATION = "LEAVING_WORKSTATION";
        public const string STATE_IDLE = "IDLE";
    }
}
