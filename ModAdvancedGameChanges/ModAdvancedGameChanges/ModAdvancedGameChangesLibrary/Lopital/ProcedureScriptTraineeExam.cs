using GLib;
using Lopital;

namespace ModAdvancedGameChanges.Lopital
{
    public class ProcedureScriptTraineeExam : ProcedureScript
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

        // states

        public const string STATE_IDLE = "IDLE";
    }
}
