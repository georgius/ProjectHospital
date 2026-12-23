using GLib;
using HarmonyLib;
using Lopital;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(LabProcedure))]
    public static class LabProcedurePatch
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(LabProcedure), nameof(LabProcedure.Update))]
        public static IEnumerable<CodeInstruction> UpdateTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            // vanilla: test of player-controlled patient going to doctor is finished when any its state (also waiting) lasts over 1 hour
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Ldc_R4, 1f),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(DayTime), nameof(DayTime.IngameTimeHoursToRealTimeSeconds))))
                .ThrowIfInvalid("LabProcedure.Update: 1 hour limit not found")
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LabProcedurePatch), nameof(GetPlayerControlledPatientLimitHours))))
                .InstructionEnumeration();
        }

        // Replaces constant 1 in LabProcedure.Update.
        public static float GetPlayerControlledPatientLimitHours()
        {
            // no limit, lab tests need their time
            return ViewSettingsPatch.m_enabled ? float.MaxValue : 1f;
        }

        // vanilla: called when drawing bubbles, finishes the test (results without any work) when the object with the sample does not exist
        [HarmonyPrefix]
        [HarmonyPatch(typeof(LabProcedure), nameof(LabProcedure.ShouldShowBubble))]
        public static bool ShouldShowBubblePrefix(LabProcedure __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (__instance.m_state.m_usedEquipment.GetEntity() != null))
            {
                // allow original method to run
                return true;
            }

            // the sample is lost, see SampleStorageHelper.Update
            __result = false;
            return false;
        }
    }
}
