using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptExaminationGeneralEquipment))]
    public static class ProcedureScriptExaminationGeneralEquipmentPatch
    {
        /// <summary>
        /// The cabinet can be used by lab specialist collecting samples, see <see cref="CabinetHelper"/>.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationGeneralEquipment), "ReserveCabinet")]
        public static bool ReserveCabinetPrefix(ProcedureScriptExaminationGeneralEquipment __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            return CabinetHelper.CanReserveCabinet(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationGeneralEquipment), nameof(ProcedureScriptExaminationGeneralEquipment.ScriptUpdate))]
        public static void ScriptUpdatePostfix(ProcedureScriptExaminationGeneralEquipment __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            CabinetHelper.UpdateWaitingForCabinet(__instance);
        }
    }
}
