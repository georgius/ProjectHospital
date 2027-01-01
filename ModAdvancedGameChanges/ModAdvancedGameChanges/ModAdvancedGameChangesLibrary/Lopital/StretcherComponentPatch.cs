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
        public static bool SetDestinationPrefix(StretcherComponent __instance, ref Entity movingCharacter, out bool __state)
        {
            __state = false;

            if (ViewSettingsPatch.m_enabled
                && (movingCharacter == null)
                && ((__instance.m_state.m_stretcherPatientSide == null) || (__instance.m_state.m_movingCharacter == null)))
            {
                // only for patients moved from ICU to HDU and from HDU to ward, and for dead patients (nurse of pathology)
                movingCharacter = HospitalizedPatientReleaseHelper.FindTransportNurse(__instance.m_entity);
                __state = (movingCharacter != null);
            }

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.SetDestination), new Type[] {
            typeof(TileObject), typeof(LyingState), typeof(StretcherUse), typeof(BedReservation), typeof(Entity), typeof(MovementType), typeof(Vehicle) })]
        public static void SetDestinationPostfix(StretcherComponent __instance, bool __result, bool __state)
        {
            if (!__state)
            {
                return;
            }

            if (__result)
            {
                PatientOrderHelper.Remove(__instance.m_entity, PatientWork.TransportToLowerCare);
            }
            else
            {
                // e.g. no free stretcher, the nurse can work with another patient
                PatientOrderHelper.SetFailed(__instance.m_entity, PatientWork.TransportToLowerCare);
            }
        }
    }
}
