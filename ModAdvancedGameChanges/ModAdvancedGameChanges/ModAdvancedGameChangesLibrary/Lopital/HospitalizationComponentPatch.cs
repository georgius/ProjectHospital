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

            // also in pause, so a changed role is visible at once
            HospitalizedPatientDoctorHelper.Update(__instance);

            if (deltaTime > 0f)
            {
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
