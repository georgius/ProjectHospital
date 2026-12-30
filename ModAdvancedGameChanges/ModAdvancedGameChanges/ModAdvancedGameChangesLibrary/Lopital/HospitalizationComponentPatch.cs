using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(HospitalizationComponent))]
    public static class HospitalizationComponentPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.Update))]
        public static bool UpdatePrefix(float deltaTime, HospitalizationComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            NurseAdmissionHelper.Update(__instance);
            DoctorsRoundsHelper.ReleaseAbandonedPatient(__instance);

            // also in pause, so a changed role is visible at once
            HospitalizedPatientDoctorHelper.Update(__instance);

            if (deltaTime > 0f)
            {
                NurseFoodDeliveryHelper.Update(__instance);
                ObservationHelper.UpdateStay(__instance, deltaTime);
            }

            // allow original method to run
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.SetHospitalized))]
        public static bool SetHospitalizedPrefix(GameDBTreatment treatment, HospitalizationComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && (__instance.m_state.m_hospitalizationTreatment.Entry != treatment))
            {
                // new place of hospitalization
                NurseAdmissionHelper.Reset(__instance);
            }

            // allow original method to run
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.ReserveDoctor))]
        public static bool ReserveDoctorPrefix(GameDBTreatment hospitalizationTreatment, HospitalizationComponent __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || __instance.m_state.m_dead)
            {
                // allow original method to run (also for doctor of dead patient in pathology)
                return true;
            }

            HospitalizedPatientDoctorHelper.AssignDoctor(__instance, hospitalizationTreatment);
            return false;
        }

        // vanilla: patient is transferred to another hospital after 0.5 hour in these states

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateBlockedByAmbiguousResults")]
        public static IEnumerable<CodeInstruction> UpdateStateBlockedByAmbiguousResultsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return HospitalizationComponentPatch.ReplaceBlockedPatientLimit(instructions, "UpdateStateBlockedByAmbiguousResults");
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateBlockedByNoTreatment")]
        public static IEnumerable<CodeInstruction> UpdateStateBlockedByNoTreatmentTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return HospitalizationComponentPatch.ReplaceBlockedPatientLimit(instructions, "UpdateStateBlockedByNoTreatment");
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateNoHospitalization))]
        public static IEnumerable<CodeInstruction> UpdateStateNoHospitalizationTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return HospitalizationComponentPatch.ReplaceBlockedPatientLimit(instructions, "UpdateStateNoHospitalization");
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateUnclearDiagnose))]
        public static IEnumerable<CodeInstruction> UpdateStateUnclearDiagnoseTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return HospitalizationComponentPatch.ReplaceBlockedPatientLimit(instructions, "UpdateStateUnclearDiagnose");
        }

        // vanilla: patient eats only 5 seconds, so the food is almost not visible on the bedside cabinet

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateEating")]
        public static IEnumerable<CodeInstruction> UpdateStateEatingTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(OpCodes.Ldc_R4, NurseFoodDeliveryHelper.VanillaEatingTime))
                .ThrowIfInvalid("HospitalizationComponent.UpdateStateEating: 5 seconds limit not found")
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HospitalizationComponentPatch), nameof(GetEatingTime))))
                .InstructionEnumeration();
        }

        // vanilla: eaten meal is forgotten right after the end of the meal time, the patient would get it again in the time of late delivery

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateInBed")]
        public static IEnumerable<CodeInstruction> UpdateStateInBedTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions)
                .MatchEndForward(new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(HospitalizationComponentPersistentData), nameof(HospitalizationComponentPersistentData.m_lunchEaten))))
                .ThrowIfInvalid("HospitalizationComponent.UpdateStateInBed: check of eaten meal not found")
                .Advance(1)
                .Insert(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HospitalizationComponentPatch), nameof(ShouldForgetMeal))))
                .InstructionEnumeration();
        }

        // The meal is forgotten in NurseFoodDeliveryHelper before the next one.
        public static bool ShouldForgetMeal(bool eaten)
        {
            return eaten && (!ViewSettingsPatch.m_enabled);
        }

        // Replaces constant 5 in the patched method.
        public static float GetEatingTime()
        {
            return ViewSettingsPatch.m_enabled ? NurseFoodDeliveryHelper.GetEatingTime() : NurseFoodDeliveryHelper.VanillaEatingTime;
        }

        private static IEnumerable<CodeInstruction> ReplaceBlockedPatientLimit(IEnumerable<CodeInstruction> instructions, string methodName)
        {
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Ldc_R4, 0.5f),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(DayTime), nameof(DayTime.IngameTimeHoursToRealTimeSeconds))))
                .ThrowIfInvalid($"HospitalizationComponent.{methodName}: 0.5 hour limit not found")
                .SetInstruction(new CodeInstruction(OpCodes.Ldarg_0))
                .Advance(1)
                .Insert(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HospitalizationComponentPatch), nameof(GetBlockedPatientLimitHours))))
                .InstructionEnumeration();
        }

        // Replaces constant 0.5 in the patched methods.
        public static float GetBlockedPatientLimitHours(HospitalizationComponent hospitalization)
        {
            return ViewSettingsPatch.m_enabled ? ObservationHelper.GetBlockedPatientLimitHours(hospitalization) : 0.5f;
        }
    }
}
