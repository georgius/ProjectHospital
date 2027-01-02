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

        // transport of a hospitalized patient to the waiting room in radiology, where the patient stays on the vehicle

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.Update))]
        public static void UpdatePostfix(StretcherComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && HospitalizedPatientRadiologyHelper.IsOnTheWay(__instance.m_entity))
            {
                HospitalizedPatientRadiologyHelper.LogTransport(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.UpdateStateWaitingOnStretcher))]
        public static void UpdateStateWaitingOnStretcherPostfix(StretcherComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled
                && (__instance.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingWithPatient)
                && HospitalizedPatientRadiologyHelper.IsOnTheWay(__instance.m_entity))
            {
                HospitalizedPatientRadiologyHelper.GoToWaitingRoom(__instance);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.UpdateStateMovingCharacterWalkingWithPatient))]
        public static bool UpdateStateMovingCharacterWalkingWithPatientPrefix(StretcherComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled
                || (!HospitalizedPatientRadiologyHelper.IsOnTheWay(__instance.m_entity))
                || __instance.m_state.m_movingCharacter.GetEntity().GetComponent<WalkComponent>().IsBusy())
            {
                // allow original method to run
                return true;
            }

            return HospitalizedPatientRadiologyHelper.PreparePlace(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.UpdateStateWaitingOnStretcherToBeUncovered))]
        public static bool UpdateStateWaitingOnStretcherToBeUncoveredPrefix(StretcherComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled || (!HospitalizedPatientRadiologyHelper.IsOnTheWay(__instance.m_entity)))
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_timeInState > 1f)
            {
                HospitalizedPatientRadiologyHelper.FinishTransport(__instance);
            }

            return false;
        }
    }
}
