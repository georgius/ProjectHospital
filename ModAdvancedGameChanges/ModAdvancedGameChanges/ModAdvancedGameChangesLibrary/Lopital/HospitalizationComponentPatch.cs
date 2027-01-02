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
                NurseFoodDeliveryHelper.UpdateBlockedPatient(__instance, deltaTime);
                CollapseSurvivalHelper.Update(__instance);
                CollapseHelper.UpdateCodeBlue(__instance);
                HospitalizedPatientReleaseHelper.Update(__instance);
                TraumaCenterHelper.Update(__instance);
                ObservationHelper.UpdateStay(__instance, deltaTime);
                RadiologyQueueHelper.Update(__instance, deltaTime);
                HospitalizedPatientRadiologyCallHelper.Update(__instance);
                CollapseIdentificationHelper.Update(__instance, deltaTime);
                CollapseResuscitationHelper.Update(__instance, deltaTime);
                CollapseTransportHelper.Update(__instance, deltaTime);
                CollapseRecoveryHelper.Update(__instance, deltaTime);
                TraumaStabilizationHelper.Update(__instance, deltaTime);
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

                if (!__instance.m_state.m_dead)
                {
                    // time of arrival, see ObservationHelper.UpdateStay
                    __instance.m_state.m_dayDead = 0;
                }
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

        // Treatments at the bed and prescriptions are started with the assigned doctor, other treatments are left to vanilla.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.TryToStartScheduledTreatment))]
        public static bool TryToStartScheduledTreatmentPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled && HospitalizedPatientTreatmentHelper.TryToStart(__instance))
            {
                __result = true;
                return false;
            }

            // allow original method to run
            return true;
        }

        // Examinations at the bed are started with the assigned doctor, for examinations in radiology a lab specialist or nurse takes the patient there, other examinations are left to vanilla.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.TryToStartScheduledExamination))]
        public static bool TryToStartScheduledExaminationPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled
                && (HospitalizedPatientExaminationHelper.TryToStart(__instance) || HospitalizedPatientRadiologyHelper.TryToStart(__instance)))
            {
                __result = true;
                return false;
            }

            // allow original method to run
            return true;
        }

        // vanilla: the examination starts right after the transport, here the patient waits in the waiting room until he/she is called, or returns when nothing is planned
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateBeingTransportedToExamination))]
        public static bool UpdateStateBeingTransportedToExaminationPrefix(HospitalizationComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && HospitalizedPatientRadiologyHelper.IsWaiting(__instance.m_entity))
            {
                __instance.m_state.m_procedureReservationStatus = ProcedureReservationStatus.NONE;

                if (CollapseOutsideBedHelper.TryToCollapse(__instance))
                {
                    return false;
                }

                if (!HospitalizedPatientRadiologyHelper.TryToReturn(__instance))
                {
                    HospitalizedPatientRadiologyCallHelper.TryToCall(__instance);
                }

                return false;
            }

            if (ViewSettingsPatch.m_enabled && HospitalizedPatientRadiologyCallHelper.IsInExaminationRoom(__instance.m_entity))
            {
                __instance.m_state.m_procedureReservationStatus = ProcedureReservationStatus.NONE;
                HospitalizedPatientRadiologyCallHelper.UpdateInRoom(__instance);
                return false;
            }

            // allow original method to run
            return true;
        }

        // vanilla: patient examined outside of the ward returns directly to bed, here he/she first returns to the vehicle waiting in the examination room
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateBeingExamined))]
        public static bool UpdateStateBeingExaminedPrefix(HospitalizationComponent __instance)
        {
            return (!ViewSettingsPatch.m_enabled) || (!HospitalizedPatientRadiologyExaminationHelper.TryToFinish(__instance));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateBeingExamined))]
        public static void UpdateStateBeingExaminedPostfix(HospitalizationComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && (__instance.m_state.m_hospitalizationState == HospitalizationState.AfterExaminationCheck))
            {
                HospitalizedPatientExaminationHelper.LogFinished(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.TryToStartScheduledExamination))]
        public static void TryToStartScheduledExaminationPostfix(HospitalizationComponent __instance, bool __result)
        {
            if (ViewSettingsPatch.m_enabled && (!__result))
            {
                HospitalizedPatientTreatmentHelper.CancelExaminationsOfTreatedPatient(__instance);
            }
        }

        // patients already written to the log, not saved
        private static readonly HashSet<uint> m_waitingForResults = new HashSet<uint>();

        // vanilla: the patient is released from observation when the main symptom is treated, other known symptoms are not treated

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HospitalizationComponent), "IsObservationOver")]
        public static void IsObservationOverPostfix(HospitalizationComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled && __result
                && (HospitalizedPatientReleaseHelper.IsReleasedByDoctor(__instance) || HospitalizedPatientDiagnosisHelper.IsWaitingForVisit(__instance)))
            {
                // the doctor states the diagnosis or plans treatments first, treated patient is released by the doctor
                __result = false;
            }

            if (ViewSettingsPatch.m_enabled && __result && LabResultsHelper.IsWaitingInBed(__instance.m_entity.GetComponent<BehaviorPatient>()))
            {
                if (HospitalizationComponentPatch.m_waitingForResults.Add(__instance.m_entity.GetEntityID()))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, observation is over, waiting for results");
                }

                __result = false;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.IsHospitalizationOver))]
        public static bool IsHospitalizationOverPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled && (HospitalizedPatientReleaseHelper.IsReleasedByDoctor(__instance) || TraumaCenterHelper.IsManaged(__instance)))
            {
                // the doctor decides, see HospitalizedPatientReleaseHelper; nobody is released from trauma center, see TraumaCenterHelper
                __result = false;
                return false;
            }

            if (ViewSettingsPatch.m_enabled
                // vanilla condition of the release, there is nothing to block before it
                && (DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_state.m_elapsedHospitalizationTime) > __instance.m_state.m_prescribedHospitalizationTime)
                && HospitalizedPatientDiagnosisHelper.IsWaitingForVisit(__instance))
            {
                __result = false;
                return false;
            }

            // allow original method to run
            return true;
        }

        // vanilla: the patient without diagnosis, who can have diagnoses of more departments, belongs to emergency, so he/she would be returned there from HDU

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.CheckPatientPlacement))]
        public static bool CheckPatientPlacementPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!TraumaCenterHelper.IsStayingInHighDependencyUnit(__instance)))
            {
                // allow original method to run
                return true;
            }

            __result = false;
            return false;
        }

        // vanilla: the collapse waits until all planned examinations and treatments are finished

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), "SelectNextStep")]
        public static bool SelectNextStepPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            bool isStarted;

            if (ViewSettingsPatch.m_enabled && CollapseHelper.TryToCollapseBeforeNextStep(__instance, out isStarted))
            {
                __result = isStarted;
                return false;
            }

            // allow original method to run
            return true;
        }

        // vanilla: the patient is diagnosed at once when any doctor is assigned, wherever the doctor is

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalizationComponent), "SelectNextStep")]
        public static IEnumerable<CodeInstruction> SelectNextStepTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            LocalBuilder step = generator.DeclareLocal(typeof(int));
            Label continueLabel = generator.DefineLabel();

            CodeMatcher matcher = new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(i => i.Calls(AccessTools.Method(typeof(HospitalizationComponent), nameof(HospitalizationComponent.TryToDiagnose)))))
                .ThrowIfInvalid("HospitalizationComponent.SelectNextStep: call of TryToDiagnose not found")
                // the component is already on the stack
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HospitalizationComponentPatch), nameof(SelectDiagnosisStep))))
                .Advance(1);

            matcher.Instruction.labels.Add(continueLabel);

            // if (step != StepContinue) return step == StepStarted;
            return matcher
                .InsertAndAdvance(
                    new CodeInstruction(OpCodes.Stloc, step),
                    new CodeInstruction(OpCodes.Ldloc, step),
                    new CodeInstruction(OpCodes.Brfalse, continueLabel),
                    new CodeInstruction(OpCodes.Ldloc, step),
                    new CodeInstruction(OpCodes.Ldc_I4, HospitalizedPatientDiagnosisHelper.StepStarted),
                    new CodeInstruction(OpCodes.Ceq),
                    new CodeInstruction(OpCodes.Ret))
                .InstructionEnumeration();
        }

        // Replaces the call of TryToDiagnose.
        public static int SelectDiagnosisStep(HospitalizationComponent hospitalization)
        {
            if (ViewSettingsPatch.m_enabled)
            {
                return HospitalizedPatientDiagnosisHelper.SelectStep(hospitalization);
            }

            hospitalization.TryToDiagnose();
            return HospitalizedPatientDiagnosisHelper.StepContinue;
        }

        // vanilla: the patient collapses only when staff for the rescue is free

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.TryToCollapseInBed))]
        public static bool TryToCollapseInBedPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            CollapseHelper.CollapseInBed(__instance);

            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateCollapsingInBed")]
        public static bool UpdateStateCollapsingInBedPrefix(HospitalizationComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled
                && CollapseOutsideBedHelper.IsOutsideBed(__instance)
                && (__instance.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure == null)
                && (!__instance.m_entity.GetComponent<BehaviorPatient>().m_state.m_deathTriggered))
            {
                CollapseOutsideBedHelper.Recover(__instance);
                return false;
            }

            // vanilla returns the patient to the state in bed when no procedure is running
            return (!ViewSettingsPatch.m_enabled) || (!CollapseHelper.IsCollapsedWithoutHelp(__instance));
        }

        // vanilla: patient brought to trauma center is stabilized

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.UpdateStateBeingTransportedBackToRoom))]
        public static bool UpdateStateBeingTransportedBackToRoomPrefix(HospitalizationComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && CollapseRecoveryHelper.IsTransported(__instance))
            {
                CollapseRecoveryHelper.UpdateTransport(__instance);
                return false;
            }

            if ((!ViewSettingsPatch.m_enabled) || (!CollapseTransportHelper.IsTransported(__instance)))
            {
                // allow original method to run
                return true;
            }

            CollapseTransportHelper.UpdateTransport(__instance);
            return false;
        }

        // vanilla: the patient in trauma center is stabilized by a doctor and nurse found by vanilla code, they are never free with the mod

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), nameof(HospitalizationComponent.StabilizationProcedureCheck))]
        public static bool StabilizationProcedureCheckPrefix(HospitalizationComponent __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (!__instance.m_state.m_traumaStabilization)
                || __instance.m_entity.GetComponent<ProcedureComponent>().IsBusy())
            {
                // allow original method to run (also for stabilization already running in a saved game)
                return true;
            }

            // not started, see TraumaStabilizationHelper.Update
            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), "UpdateStateBeingStabilized")]
        public static bool UpdateStateBeingStabilizedPrefix(HospitalizationComponent __instance)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (!TraumaStabilizationHelper.IsInTraumaCenter(__instance))
                || __instance.m_entity.GetComponent<ProcedureComponent>().IsBusy())
            {
                // allow original method to run
                return true;
            }

            if (!TraumaStabilizationHelper.IsRunning(__instance.m_entity))
            {
                // the script does not exist anymore
                TraumaStabilizationHelper.ReturnToWaiting(__instance);
            }

            // the script ends this state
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

        // vanilla: needs (also food) are checked at once when the treatment can not start in this moment, e.g. right after the doctor's visit

        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalizationComponent), "CheckNeeds")]
        public static bool CheckNeedsPrefix(HospitalizationComponent __instance)
        {
            // allow original method to run, when the patient does not wait for treatment
            return (!ViewSettingsPatch.m_enabled) || (!HospitalizedPatientTreatmentHelper.ShouldPostponeNeeds(__instance));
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
