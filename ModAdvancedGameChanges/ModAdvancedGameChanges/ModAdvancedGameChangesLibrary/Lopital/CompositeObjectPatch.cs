using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(CompositeObject))]
    public static class CompositeObjectPatch
    {
        // used by the game for deleting, moving and undo; only deleting of an object with lab sample is blocked
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CompositeObject), nameof(CompositeObject.CanBeDeleted))]
        public static void CanBeDeletedPostfix(CompositeObject __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!__result) || SampleStorageHelper.IsMovingOrUndo())
            {
                return;
            }

            __result = !SampleStorageHelper.HasSample(__instance);
        }
    }
}
