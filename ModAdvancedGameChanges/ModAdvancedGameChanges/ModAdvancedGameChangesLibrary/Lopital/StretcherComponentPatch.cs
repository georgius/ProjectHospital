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
            if (ViewSettingsPatch.m_enabled
                && (HospitalizedPatientRadiologyHelper.IsOnTheWay(__instance.m_entity) || HospitalizedPatientRadiologyHelper.IsReturning(__instance.m_entity)))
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

            if ((__instance.m_state.m_timeInState > 1f)
                && (HospitalizedPatientRadiologyCallHelper.IsCalled(__instance.m_entity) || RadiologyQueueHelper.UpdateRegistration(__instance)))
            {
                HospitalizedPatientRadiologyHelper.FinishTransport(__instance);
            }

            return false;
        }

        // way back to bed or to the examination room: the employee takes the vehicle with the patient, vanilla would bring it to the patient as an empty one

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.UpdateStateMovingCharacterWalkingToStretcher))]
        public static bool UpdateStateMovingCharacterWalkingToStretcherPrefix(StretcherComponent __instance, out VehicleReturnHelper.Place __state)
        {
            __state = VehicleReturnHelper.GetOriginalPlace(__instance);

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.UpdateStateMovingCharacterWalkingToStretcher))]
        public static void UpdateStateMovingCharacterWalkingToStretcherPostfix(StretcherComponent __instance, VehicleReturnHelper.Place __state)
        {
            if (ViewSettingsPatch.m_enabled
                && (__instance.m_state.m_stretcherState == StretcherComponentState.MovingCharacterBringingStretcher)
                && (HospitalizedPatientRadiologyHelper.IsReturning(__instance.m_entity) || HospitalizedPatientRadiologyHelper.IsInVehicle(__instance)
                    || CollapseOutsideBedHelper.IsTransportedOnOwnStretcher(__instance)))
            {
                HospitalizedPatientRadiologyHelper.GoWithPatient(__instance, __state);
            }
        }

        // vanilla: the patient is moved from bed, the previous wheelchair or stretcher would stay drawn with the patient

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.MoveToStretcher))]
        public static bool MoveToStretcherPrefix(StretcherComponent __instance, out TileObject __state)
        {
            __state = __instance.m_entity.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity();

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.MoveToStretcher))]
        public static void MoveToStretcherPostfix(StretcherComponent __instance, TileObject stretcher, TileObject __state)
        {
            if (ViewSettingsPatch.m_enabled && __instance.m_entity.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                CollapseOutsideBedHelper.ReleasePreviousVehicle(__instance.m_entity, __state, stretcher);
            }
        }

        // vanilla: only nurses and paramedics return the vehicle, it would stay attached to the lab specialist or doctor

        [HarmonyPrefix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.ReleaseMovingCharacter))]
        public static bool ReleaseMovingCharacterPrefix(StretcherComponent __instance, out object[] __state)
        {
            Entity employee = __instance.m_state.m_movingCharacter.GetEntity();

            __state = (ViewSettingsPatch.m_enabled
                    && (__instance.m_state.m_stretcherUse == StretcherUse.RETURN_STRETCHER)
                    && ((employee?.GetComponent<BehaviorLabSpecialist>() != null) || (employee?.GetComponent<BehaviorDoctor>() != null))
                    && (__instance.m_state.m_stretcherPatientSide.GetEntity() != null))
                ? new object[] { employee, __instance.m_state.m_stretcherMovingCharacterSide.GetEntity(), __instance.m_state.m_stretcherPatientSide.GetEntity() }
                : null;

            // allow original method to run
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(StretcherComponent), nameof(StretcherComponent.ReleaseMovingCharacter))]
        public static void ReleaseMovingCharacterPostfix(StretcherComponent __instance, object[] __state)
        {
            if (__state != null)
            {
                VehicleReturnHelper.Start((Entity)__state[0], (TileObject)__state[1], (TileObject)__state[2], VehicleReturnHelper.GetOriginalPlace(__instance));
            }
        }
    }
}
