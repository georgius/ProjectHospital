using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(StretcherComponent))]
    public static class StretcherComponentPatch
    {
        // vanilla: looks for a free nurse in nurse station, but these nurses are never free for vanilla code (see OnCallRoomHelper)

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.SetDestination), new Type[] {
            typeof(TileObject), typeof(LyingState), typeof(StretcherUse), typeof(BedReservation), typeof(Entity), typeof(MovementType), typeof(Vehicle) })]
        public static bool SetDestinationPrefix(StretcherComponent __instance, ref Entity movingCharacter)
        {
            if (ViewSettingsPatch.m_enabled
                && (movingCharacter == null)
                && ((__instance.m_state.m_stretcherPatientSide == null) || (__instance.m_state.m_movingCharacter == null)))
            {
                // only for patients moved from ICU to HDU and from HDU to ward
                movingCharacter = HospitalizedPatientReleaseHelper.FindTransportNurse(__instance.m_entity);
            }

            // allow original method to run
            return true;
        }
    }
}
