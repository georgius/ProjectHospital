using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Linq;

namespace ModAdvancedGameChanges
{
    /// <summary>
    /// Moving of objects with lab samples in build mode, see <see cref="SampleStorageHelper"/>.
    /// </summary>
    [HarmonyPatch(typeof(ObjectMover))]
    public static class ObjectMoverPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ObjectMover), nameof(ObjectMover.PickUpObject))]
        public static void PickUpObjectPostfix(TileObject tileObject, ObjectMover __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnPickedUp(new[] { tileObject }.Concat(__instance.m_attachments.Select(a => a.m_attachmentObject)));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ObjectMover), nameof(ObjectMover.PickUpCompositeObject))]
        public static void PickUpCompositeObjectPostfix(CompositeObject compositeObject, ObjectMover __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnPickedUp(compositeObject.m_compositeObjectPersistentData.m_parts.Select(p => p.GetEntity())
                .Concat(__instance.m_attachments.Select(a => a.m_attachmentObject)));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ObjectMover), nameof(ObjectMover.CancelMoveObject))]
        public static void CancelMoveObjectPostfix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnMoveFinished();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ObjectMover), nameof(ObjectMover.OnObjectPlaced))]
        public static void OnObjectPlacedPostfix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnMoveFinished();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ObjectMover), nameof(ObjectMover.OnCompositeObjectPlaced))]
        public static void OnCompositeObjectPlacedPostfix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnMoveFinished();
        }
    }
}
