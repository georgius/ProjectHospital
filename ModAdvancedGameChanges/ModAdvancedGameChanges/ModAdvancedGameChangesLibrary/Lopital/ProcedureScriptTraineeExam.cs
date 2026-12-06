using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    public class ProcedureScriptTraineeExam : ProcedureScriptMod
    {
        public ProcedureScriptTraineeExam()
            : base()
        {
        }

        public override void Activate()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, activating script {this.m_stateData.m_scriptName}");

            // first step, trainee returns to his/her workplace
            this.SwitchState(ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptTraineeExam.STATE_IDLE;
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE:
                    this.UpdateStateGoingToWorkplace();
                    break;
                case ProcedureScriptTraineeExam.STATE_AT_WORKPLACE:
                    this.UpdateStateAtWorkplace();
                    break;
                default:
                    break;
            }
        }

        public override string GetStatusText()
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_WORKPLACE, new string[0]);
                case ProcedureScriptTraineeExam.STATE_AT_WORKPLACE:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING, new string[0]);
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM, new string[0]);
            }
        }

        // interrupted exam (going home, fulfilling needs) stays pending and is taken again before the next training
        // (see EmployeeComponentPatch.GoToTrainingPrefix), going home and fulfilling needs are handled by employee behavior
        // after the exam script is finished

        private void UpdateStateGoingToWorkplace()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (TraineeExamHelper.IsNeededGoHome(mainCharacter))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, going home");

                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return;
            }

            if (mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            // walking finished (or was lost, e.g. after loading saved game), check if trainee is at workplace
            switch (WorkplaceHelper.GoToWorkplace(mainCharacter))
            {
                case WorkplaceWalkResult.StartedWalking:
                case WorkplaceWalkResult.AlreadyWalking:
                    break;
                default:
                    // at workplace, or no workplace (trainee stays where he/she is)
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, arrived to workplace");

                    this.SwitchState(ProcedureScriptTraineeExam.STATE_AT_WORKPLACE);
                    break;
            }
        }

        private void UpdateStateAtWorkplace()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (TraineeExamHelper.IsNeededGoHome(mainCharacter))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, going home");

                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return;
            }

            // needs are checked periodically, if a need procedure is not available,
            // the trainee returns to the exam and waits until next check
            if (DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) >= ProcedureScriptTraineeExam.NEEDS_CHECK_INTERVAL_HOURS)
            {
                this.m_stateData.m_timeInState = 0f;

                if (TraineeExamHelper.IsNeededFulfillNeeds(mainCharacter))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, fulfilling needs");

                    this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                    return;
                }
            }
        }

        // when the exam is passed (not interrupted), TraineeExamHelper.ClearExamPending() has to be called

        private const float NEEDS_CHECK_INTERVAL_HOURS = 10f / 60f;

        // states

        public const string STATE_GOING_TO_WORKPLACE = "GOING_TO_WORKPLACE";
        public const string STATE_AT_WORKPLACE = "AT_WORKPLACE";
        public const string STATE_IDLE = "IDLE";
    }
}
