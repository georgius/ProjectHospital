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
            //return this.m_stateData.m_state == ProcedureScriptTraineeExam.STATE_IDLE;
            return false;
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE:
                    this.UpdateStateGoingToWorkplace();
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
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM, new string[0]);
            }
        }

        private void UpdateStateGoingToWorkplace()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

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

        // states

        public const string STATE_GOING_TO_WORKPLACE = "GOING_TO_WORKPLACE";
        public const string STATE_AT_WORKPLACE = "AT_WORKPLACE";
        public const string STATE_IDLE = "IDLE";
    }
}
