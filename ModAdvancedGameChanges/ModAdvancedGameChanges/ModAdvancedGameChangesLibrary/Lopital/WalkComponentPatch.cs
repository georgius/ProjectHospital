using GLib;
using HarmonyLib;
using Lopital;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(WalkComponent))]
    public static class WalkComponentPatch
    {
        // Vanilla SetDestination(Vector2i, ...) clears m_objectToSitOn, but releases the reserved object (User)
        // only when the character is already walking (Interrupt). A character who got GoSit and a new destination
        // in the same frame (e.g. patient finds a chair and is called by doctor) leaves the chair reserved forever.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(WalkComponent), nameof(WalkComponent.SetDestination), new[] { typeof(Vector2i), typeof(int), typeof(MovementType) })]
        public static bool SetDestinationPrefix(WalkComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            WalkComponentPatch.ReleaseObjectToSitOn(__instance, null);

            return true;
        }

        // GoSit overwrites m_objectToSitOn without releasing the previously reserved object
        [HarmonyPrefix]
        [HarmonyPatch(typeof(WalkComponent), nameof(WalkComponent.GoSit))]
        public static bool GoSitPrefix(TileObject objectToSitOn, WalkComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            WalkComponentPatch.ReleaseObjectToSitOn(__instance, objectToSitOn);

            return true;
        }

        private static void ReleaseObjectToSitOn(WalkComponent instance, TileObject keepObject)
        {
            EntityIDPointer<TileObject> objectToSitOn = instance.m_state.m_objectToSitOn;

            if ((objectToSitOn != null) && objectToSitOn.CheckEntity())
            {
                TileObject tileObject = objectToSitOn.GetEntity();

                if ((tileObject != keepObject) && (tileObject.User == instance.m_entity))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, releasing reserved {tileObject.m_state.m_gameDBObject.Entry.DatabaseID}");

                    tileObject.User = null;
                }
            }
        }
    }
}
