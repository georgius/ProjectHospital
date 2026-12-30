using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(MoodComponent))]
    public static class MoodComponentPatch
    {
        // free employees need rest slower, also those who are without work because of their room
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MoodComponent), nameof(MoodComponent.Update))]
        public static IEnumerable<CodeInstruction> UpdateTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return OnCallRoomHelper.ReplaceIsFree(instructions, 1, "MoodComponent.Update");
        }

        // satisfaction modifiers are cleared at the start of day and shift,
        // keep the markers of pending trainee exam and exam level

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MoodComponent), nameof(MoodComponent.ResetSatisfaction))]
        public static bool ResetSatisfactionPrefix(MoodComponent __instance, out List<string> __state)
        {
            __state = new List<string>();

            if (ViewSettingsPatch.m_enabled)
            {
                foreach (string marker in MoodComponentPatch.GetMarkers())
                {
                    if (__instance.HasSatisfactionModifier(marker))
                    {
                        __state.Add(marker);
                    }
                }
            }

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MoodComponent), nameof(MoodComponent.ResetSatisfaction))]
        public static void ResetSatisfactionPostfix(MoodComponent __instance, List<string> __state)
        {
            if ((!ViewSettingsPatch.m_enabled) || (__state == null))
            {
                return;
            }

            foreach (string marker in __state)
            {
                if (!__instance.HasSatisfactionModifier(marker))
                {
                    __instance.AddSatisfactionModifier(marker);
                }
            }
        }

        private static IEnumerable<string> GetMarkers()
        {
            yield return SatisfationModifiers.Mod.TraineeExamPending;
            yield return SatisfationModifiers.Mod.TraineeExamScheduled;
            yield return SatisfationModifiers.Mod.TraineeExamCommitteeScheduled;
            yield return SatisfationModifiers.Mod.PatientDoctorReleased;
            yield return SatisfationModifiers.Mod.PatientAdmitted;

            for (int days = 1; days <= TraineeExamHelper.ExamRetakeDays; days++)
            {
                yield return SatisfationModifiers.Mod.TraineeExamRetakeDays(days);
            }

            for (int level = ExamLevelHelper.MinimumExamLevel; level <= ExamLevelHelper.MaximumExamLevel; level++)
            {
                foreach (string marker in SatisfationModifiers.Mod.ExamLevelMarkers(level))
                {
                    yield return marker;
                }
            }
        }
    }
}
