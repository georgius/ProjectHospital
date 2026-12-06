using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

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

            this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
        }

        public override bool IsIdle()
        {
            //return this.m_stateData.m_state == ProcedureScriptTraineeExam.STATE_IDLE;
            return false;
        }

        public override void ScriptUpdate(float deltaTime)
        {

        }

        public override string GetStatusText()
        {
            switch (this.m_stateData.m_state)
            {
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM, new string[0]);
            }
        }

        // states

        public const string STATE_IDLE = "IDLE";
    }
}
