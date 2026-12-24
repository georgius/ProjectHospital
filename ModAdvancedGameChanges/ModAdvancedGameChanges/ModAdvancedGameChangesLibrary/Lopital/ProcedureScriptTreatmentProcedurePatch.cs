using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptTreatmentProcedure))]
    public static class ProcedureScriptTreatmentProcedurePatch
    {
        /// <summary>
        /// The cabinet can be used by lab specialist collecting samples, see <see cref="CabinetHelper"/>.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptTreatmentProcedure), "ReserveCabinet")]
        public static bool ReserveCabinetPrefix(ProcedureScriptTreatmentProcedure __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            return CabinetHelper.CanReserveCabinet(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptTreatmentProcedure), nameof(ProcedureScriptTreatmentProcedure.ScriptUpdate))]
        public static void ScriptUpdatePostfix(ProcedureScriptTreatmentProcedure __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            CabinetHelper.UpdateWaitingForCabinet(__instance);
        }
    }
}
