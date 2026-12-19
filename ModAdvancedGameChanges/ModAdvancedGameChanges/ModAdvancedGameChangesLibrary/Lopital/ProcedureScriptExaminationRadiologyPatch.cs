using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptExaminationRadiology))]
    public static class ProcedureScriptExaminationRadiologyPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationRadiology), nameof(ProcedureScriptExaminationRadiology.ScriptUpdate))]
        public static bool ScriptUpdatePrefix(ProcedureScriptExaminationRadiology __instance, out RadiologyExaminationHelper.Workplace __state)
        {
            // lab specialist uses the examination room instead of the on-call room
            __state = RadiologyExaminationHelper.BeforeScriptUpdate(__instance);

            return true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ProcedureScriptExaminationRadiology), nameof(ProcedureScriptExaminationRadiology.ScriptUpdate))]
        public static void ScriptUpdateFinalizer(ProcedureScriptExaminationRadiology __instance, RadiologyExaminationHelper.Workplace __state)
        {
            RadiologyExaminationHelper.AfterScriptUpdate(__instance, __state);
        }
    }
}
