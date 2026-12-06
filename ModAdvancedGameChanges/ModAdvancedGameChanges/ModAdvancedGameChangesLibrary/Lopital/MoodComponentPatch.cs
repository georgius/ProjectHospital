using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(MoodComponent))]
    public static class MoodComponentPatch
    {
        // satisfaction modifiers are cleared at the start of day and shift,
        // keep the marker of pending trainee exam

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MoodComponent), nameof(MoodComponent.ResetSatisfaction))]
        public static bool ResetSatisfactionPrefix(MoodComponent __instance, out bool __state)
        {
            __state = ViewSettingsPatch.m_enabled && __instance.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MoodComponent), nameof(MoodComponent.ResetSatisfaction))]
        public static void ResetSatisfactionPostfix(MoodComponent __instance, bool __state)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            if (__state && (!__instance.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending)))
            {
                __instance.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);
            }
        }
    }
}
