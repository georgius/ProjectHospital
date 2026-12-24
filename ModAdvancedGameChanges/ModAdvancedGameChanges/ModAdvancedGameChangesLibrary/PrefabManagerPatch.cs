using HarmonyLib;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(PrefabManager))]
    public static class PrefabManagerPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PrefabManager), nameof(PrefabManager.FillInPrefabsForDirections))]
        public static void FillInPrefabsForDirectionsPostfix(PrefabManager __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            DepartmentLaboratoriesHelper.HideRoomTemplates(__instance.m_devPrefabs);
        }
    }
}
