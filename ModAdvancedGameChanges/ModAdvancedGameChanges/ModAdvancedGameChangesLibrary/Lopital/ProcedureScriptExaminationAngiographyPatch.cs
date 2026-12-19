using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptExaminationAngiography))]
    public static class ProcedureScriptExaminationAngiographyPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationAngiography), nameof(ProcedureScriptExaminationAngiography.ScriptUpdate))]
        public static bool ScriptUpdatePrefix(ProcedureScriptExaminationAngiography __instance, out RadiologyExaminationHelper.Workplace __state)
        {
            // lab specialist uses the examination room instead of the on-call room
            __state = RadiologyExaminationHelper.BeforeScriptUpdate(__instance);

            return true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ProcedureScriptExaminationAngiography), nameof(ProcedureScriptExaminationAngiography.ScriptUpdate))]
        public static void ScriptUpdateFinalizer(ProcedureScriptExaminationAngiography __instance, RadiologyExaminationHelper.Workplace __state)
        {
            RadiologyExaminationHelper.AfterScriptUpdate(__instance, __state);
        }
    }
}
