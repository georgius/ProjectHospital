using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(TileObject))]
    public static class TileObjectPatch
    {
        // moving of the whole area: samples are kept only when objects are moved one by one, so the area with a sample is "in use"
        [HarmonyPostfix]
        [HarmonyPatch(typeof(TileObject), nameof(TileObject.HasAnyUserOwner))]
        public static void HasAnyUserOwnerPostfix(TileObject __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || __result
                || (MapEditorController.sm_instance.m_mapEditorState != MapEditorState.CreatingPrefabToMove))
            {
                return;
            }

            __result = SampleStorageHelper.HasSample(__instance);
        }
    }
}
