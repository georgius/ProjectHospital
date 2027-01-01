using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptCollapse))]
    public static class ProcedureScriptCollapsePatch
    {
        // vanilla: chance of survival is in a table, which is not saved with the patient

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptCollapse), "CheckAnestheziologist")]
        public static bool CheckAnestheziologistPrefix(ProcedureScriptCollapse __instance)
        {
            BehaviorPatient patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity()?.GetComponent<BehaviorPatient>();

            if (ViewSettingsPatch.m_enabled && (patient != null))
            {
                CollapseSurvivalHelper.ApplyTweakables(patient);
            }

            // allow original method to run
            return true;
        }
    }
}
