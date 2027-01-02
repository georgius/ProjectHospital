using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(WalkComponent))]
    public static class WalkComponentPatch
    {
        // vanilla: character not standing at the last destination continues walking after load. Patient waiting in a wheelchair was moved by somebody else,
        // so he/she would stand up and walk to the last destination (bed). Lying patients and patients on the way are solved by vanilla.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(WalkComponent), nameof(WalkComponent.PostLoad))]
        public static void PostLoadPostfix(WalkComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            TileObject vehicle = __instance.m_state.m_objectSittingOn.GetEntity();

            if ((__instance.m_state.m_walkState == WalkState.DestinationSet)
                && (vehicle != null)
                && vehicle.HasTag(Tags.Vanilla.WheelchairPatient)
                && (vehicle.Owner == __instance.m_entity))
            {
                __instance.m_state.m_destination = __instance.m_state.m_currentPosition;
                __instance.m_state.m_destinationFloor = __instance.GetFloorIndex();
                __instance.SwitchState(WalkState.Idle);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, stays in wheelchair after load");
            }
        }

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

        // Vanilla clears User of the chair after standing up, also when the chair is already reserved by somebody else.
        // The chair would look free and another character would sit on it at the same time.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(WalkComponent), "UpdateStandingUp")]
        public static void UpdateStandingUpPrefix(WalkComponent __instance, out KeyValuePair<TileObject, Entity> __state)
        {
            TileObject chair = __instance.m_state.m_objectSittingOn.GetEntity();
            Entity user = chair?.User;

            __state = (ViewSettingsPatch.m_enabled && (user != null) && (user != __instance.m_entity))
                ? new KeyValuePair<TileObject, Entity>(chair, user)
                : new KeyValuePair<TileObject, Entity>(null, null);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(WalkComponent), "UpdateStandingUp")]
        public static void UpdateStandingUpPostfix(KeyValuePair<TileObject, Entity> __state)
        {
            if ((__state.Key != null) && (__state.Key.User == null))
            {
                __state.Key.User = __state.Value;
            }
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
