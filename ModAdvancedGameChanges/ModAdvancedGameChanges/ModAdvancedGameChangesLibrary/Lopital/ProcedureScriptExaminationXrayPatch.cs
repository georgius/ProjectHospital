using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptExaminationXray))]
    public static class ProcedureScriptExaminationXrayPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationXray), nameof(ProcedureScriptExaminationXray.ScriptUpdate))]
        public static bool ScriptUpdatePrefix(ProcedureScriptExaminationXray __instance, out RadiologyExaminationHelper.Workplace __state)
        {
            // lab specialist uses the examination room instead of the on-call room
            __state = RadiologyExaminationHelper.BeforeScriptUpdate(__instance);

            return true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ProcedureScriptExaminationXray), nameof(ProcedureScriptExaminationXray.ScriptUpdate))]
        public static void ScriptUpdateFinalizer(ProcedureScriptExaminationXray __instance, RadiologyExaminationHelper.Workplace __state)
        {
            RadiologyExaminationHelper.AfterScriptUpdate(__instance, __state);
        }
    }
}
