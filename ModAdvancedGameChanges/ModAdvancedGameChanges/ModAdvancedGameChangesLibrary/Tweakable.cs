using ModAdvancedGameChanges.Constants;
using System;
using System.Globalization;

namespace ModAdvancedGameChanges 
{
    public static class Tweakable
    {
        public static class Mod
        {
            public static int AmbiguousLeaveMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES).Value;
            }

            public static int AllowedClinicEmployeesLevel()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL).Value;
            }

            public static int ComplicatedDecisionMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES).Value;
            }

            public static int DoctorLevelPoints(int index)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_FORMAT, index)).Value;
            }

            public static int CollapseIdentificationMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_IDENTIFICATION_MINUTES).Value;
            }

            /// <summary>
            /// Count of tweakables with the chance of survival, the last one is used for all next collapses.
            /// </summary>
            public const int CollapseSurvivalPercentCount = 8;

            /// <summary>
            /// Gets the base chance of survival (0 - 100).
            /// </summary>
            /// <param name="order">Order of medium or high collapse of the patient, from 1.</param>
            public static int CollapseSurvivalPercent(int order)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(
                    string.Format(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_SURVIVAL_PERCENT_FORMAT, Math.Max(1, Math.Min(order, CollapseSurvivalPercentCount)))).Value;
            }

            /// <summary>
            /// Gets percents of survival lost in each in-game minute from heart failure to the shock.
            /// </summary>
            public static float CollapseHeartFailureSurvivalDecreasePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_HEART_FAILURE_SURVIVAL_DECREASE_PERCENT).Value;
            }

            public static int CollapseTransportMaximumWaitMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES).Value;
            }

            public static int DoctorDiagnosisMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_DIAGNOSIS_MINUTES).Value;
            }

            public static int DoctorFillingReportMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES).Value;
            }
            public static int DoctorFillingReportSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS).Value;
            }

            public static float EfficiencyMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_MINIMUM).Value;
            }

            public static float EfficiencyGoodBossMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM).Value;
            }

            public static float EfficiencyGoodBossMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MAXIMUM).Value;
            }

            public static float EfficiencySatisfactionMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM).Value;
            }

            public static float EfficiencySatisfactionMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MAXIMUM).Value;
            }

            public static float EfficiencyShiftPreferenceMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM).Value;
            }

            public static float EfficiencyShiftPreferenceMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MAXIMUM).Value;
            }

            public static float EfficiencyNeedBladderPenalty()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_BLADDER_PENALTY).Value;
            }

            public static float EfficiencyNeedHungerPenalty()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_HUNGER_PENALTY).Value;
            }

            public static float EfficiencyNeedRestPenalty()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_REST_PENALTY).Value;
            }

            public static bool EnableExtraLevelingPercent()
            {
                return (Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT).Value == 1);
            }

            public static float FulfillNeedsThreshold()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD).Value;
            }

            public static float FulfillNeedsThresholdCritical()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL).Value;
            }

            public static float FulfillNeedsThresholdTogether()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER).Value;
            }

            public static float FulfillNeedsReductionMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM).Value;
            }

            public static float FulfillNeedsReductionMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM).Value;
            }

            public static float FulfillNeedsMaximumEmployeesPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT).Value;
            }

            public static int JanitorCleaningTimeBloodMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES).Value;
            }

            public static int JanitorCleaningTimeDirtMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES).Value;
            }

            public static int LabSpecialistExaminationDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int LabSpecialistCollectSampleSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on lab equipment (tags <c>stat_lab_exam</c> and <c>lab_eq</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestStatLabExamMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on biohazard trash (tag <c>biohazard_trash</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestBiohazardTrashMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps of washing hands (tag <c>clean_hands</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestCleanHandsMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps in fume hood (tag <c>fume_hood</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestFumeHoodMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on microscope (tag <c>microscope</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestMicroscopeMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps in incubator (tag <c>mic_incubator</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestIncubatorMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on hematology analyzer (tag <c>hematoanalyzer</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestHematologyAnalyzerMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on lab analyzer (tag <c>lab_analyzer</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestLabAnalyzerMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on stool analyzer (tag <c>stool_analyzer</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestStoolAnalyzerMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps in ultracentrifuge (tag <c>ultracentrifuge</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestUltracentrifugeMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps on RIA analyzer (tags <c>RIA</c> and <c>ria</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestRiaMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES).Value;
            }

            /// <summary>
            /// Duration (in-game minutes) of lab test steps in thermal cycler (tag <c>pcr</c>), used with realistic laboratory tests.
            /// </summary>
            public static int LabTestThermalCyclerMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES).Value;
            }

            /// <summary>
            /// Skill of lab specialist used in lab test steps on lab equipment (tags <c>stat_lab_exam</c> and <c>lab_eq</c>), used with realistic laboratory tests.
            /// </summary>
            public static string LabTestStatLabExamSkill()
            {
                return Tweakable.GetTweakable<GameDBTweakableString>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_SKILL).Value;
            }

            /// <summary>
            /// Skill of lab specialist used in lab test steps on biohazard trash (tag <c>biohazard_trash</c>), used with realistic laboratory tests.
            /// </summary>
            public static string LabTestBiohazardTrashSkill()
            {
                return Tweakable.GetTweakable<GameDBTweakableString>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_SKILL).Value;
            }

            /// <summary>
            /// Skill of lab specialist used in lab test steps of washing hands (tag <c>clean_hands</c>), used with realistic laboratory tests.
            /// </summary>
            public static string LabTestCleanHandsSkill()
            {
                return Tweakable.GetTweakable<GameDBTweakableString>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_SKILL).Value;
            }

            /// <summary>
            /// Skill of lab specialist used in lab test steps in fume hood (tag <c>fume_hood</c>), used with realistic laboratory tests.
            /// </summary>
            public static string LabTestFumeHoodSkill()
            {
                return Tweakable.GetTweakable<GameDBTweakableString>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_SKILL).Value;
            }

            /// <summary>
            /// Skill of lab specialist used in lab test steps on microscope (tag <c>microscope</c>), used with realistic laboratory tests.
            /// </summary>
            public static string LabTestMicroscopeSkill()
            {
                return Tweakable.GetTweakable<GameDBTweakableString>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_SKILL).Value;
            }

            /// <summary>
            /// Skill points added to the skill of each finished blocking lab test step, used with realistic laboratory tests.
            /// </summary>
            public static int LabTestStepSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS).Value;
            }

            /// <summary>
            /// Base time (in-game minutes) of writing report of the lab test, see <see cref="Helpers.LabTestReportHelper"/>.
            /// </summary>
            public static int LabTestReportMinutes(string tweakable)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(tweakable).Value;
            }

            public static int JanitorCloseTileSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLOSE_TILE_SKILL_POINTS).Value;
            }

            public static int JanitorDistantTileSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_DISTANT_TILE_SKILL_POINTS).Value;
            }

            public static int JanitorLevelPoints(int index)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_FORMAT, index)).Value;
            }

            public static int LabSpecialistLevelPoints(int index)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_FORMAT, index)).Value;
            }

            public static float NeedBladder()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BLADDER).Value;
            }

            public static float NeedBoredomUsingObject()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_OBJECT).Value;
            }

            public static float NeedBoredomUsingPhone()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_PHONE).Value;
            }

            public static float NeedBoredomYawning()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_YAWNING).Value;
            }

            public static float NeedHunger()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER).Value;
            }

            public static float NeedHungerLunchCafeteria()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_CAFETERIA).Value;
            }

            public static float NeedHungerLunchCommonRoom()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM).Value;
            }

            public static float NeedHungerLunchCommonRoomStanding()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM_STANDING).Value;
            }

            public static float NeedRestLunchCafeteria()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_CAFETERIA).Value;
            }

            public static float NeedRestLunchCommonRoom()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_COMMON_ROOM).Value;
            }

            public static float NeedHungerLunchEatingTimeMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES).Value;
            }

            public static float NeedHungerLunchCoffeeTimeMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COFFEE_TIME_MINUTES).Value;
            }

            public static int NeedHungerLunchPaymentMealMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM).Value;
            }
            public static int NeedHungerLunchPaymentMealMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MAXIMUM).Value;
            }
            public static int NeedHungerLunchPaymentSnackMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM).Value;
            }
            public static int NeedHungerLunchPaymentSnackMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MAXIMUM).Value;
            }
            public static int NeedHungerLunchPaymentJuiceMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM).Value;
            }
            public static int NeedHungerLunchPaymentJuiceMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MAXIMUM).Value;
            }
            public static int NeedHungerLunchPaymentCoffeeMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM).Value;
            }
            public static int NeedHungerLunchPaymentCoffeeMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MAXIMUM).Value;
            }

            public static float NeedRestMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_MINUTES).Value;
            }

            public static float NeedRestPreferred()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_PREFERRED).Value;
            }

            public static float NeedRestOther()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_OTHER).Value;
            }

            public static int NeedRestBreaks()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS).Value;
            }

            public static float NeedRestBreaksMinimumNeed()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED).Value;
            }

            public static float NeedRestWorkroomPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_WORKROOM_PERCENT).Value;
            }

            public static int NurseLevelPoints(int index)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_NURSE_LEVEL_POINTS_FORMAT, index)).Value;
            }

            public static int NurseReceptionQuestionMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES).Value;
            }

            public static int NurseReceptionDecisionMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES).Value;
            }

            public static int NurseReceptionQuestionSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS).Value;
            }

            public static int NurseReceptionNextQuestionSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS).Value;
            }

            public static int NurseAdmissionTalkMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_MINUTES).Value;
            }

            public static int NurseAdmissionTalkSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_SKILL_POINTS).Value;
            }

            public static int NurseAdmissionDocumentationMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_MINUTES).Value;
            }

            public static int NurseAdmissionDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int NurseFoodDeliverySkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_FOOD_DELIVERY_SKILL_POINTS).Value;
            }

            public static int NurseReceptionRegistrationMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES).Value;
            }

            public static int NurseReceptionRegistrationDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int NurseSupplyCheckIntervalHours()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_INTERVAL_HOURS).Value;
            }

            public static int NurseSupplyCheckRecordMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_RECORD_MINUTES).Value;
            }

            public static int NurseSupplyCheckDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int NurseSupplyCheckOptionalDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_OPTIONAL_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int InsuranceMobilePatientsRewardPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_MOBILE_PATIENTS_REWARD_PERCENT).Value;
            }

            public static int InsuranceImmobilePatientsRewardPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_IMMOBILE_PATIENTS_REWARD_PERCENT).Value;
            }

            public static int PatientArrivalDayShiftStartPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_START_PERCENT).Value;
            }

            public static int PatientArrivalDayShiftPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_PERCENT).Value;
            }

            public static int PatientArrivalNightShiftStartPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_START_PERCENT).Value;
            }

            public static int PatientArrivalNightShiftPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_PERCENT).Value;
            }

            public static float PatientMaxWaitTimeHoursHighPriorityMultiplier()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER).Value;
            }

            public static float PatientMaxWaitTimeHoursMediumPriorityMultiplier()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER).Value;
            }

            public static float PatientMaxWaitTimeHoursLowPriorityMultiplier()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER).Value;
            }

            public static int PedestrianCount()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_COUNT).Value;
            }

            public static float PedestrianPharmacyProbabilityDayPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT).Value;
            }

            public static float PedestrianPharmacyProbabilityDayNightPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT).Value;
            }

            public static int PedestrianPharmacyBuyUnrestrictedItemsMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM).Value;
            }

            public static int HospitalizationCheckMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_HOSPITALIZATION_CHECK_MINUTES).Value;
            }

            public static int ObservationMaximumStayMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_OBSERVATION_MAXIMUM_STAY_MINUTES).Value;
            }

            public static int TraumaCenterMaximumStayMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAUMA_CENTER_MAXIMUM_STAY_MINUTES).Value;
            }

            public static int PedestrianPharmacyBuyRestrictedItemsMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM).Value;
            }

            public static int PedestrianPharmacyBuyRestrictedItemsMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM).Value;
            }

            public static int PedestrianPharmacyUnrestrictedItemsPaymentMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM).Value;
            }

            public static int PedestrianPharmacyUnrestrictedItemsPaymentMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM).Value;
            }

            public static int PedestrianPharmacyRestrictedItemsPaymentMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM).Value;
            }

            public static int PedestrianPharmacyRestrictedItemsPaymentMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM).Value;
            }

            public static int PharmacyCustomerMaximumWaitingTimeMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES).Value;
            }

            public static int PharmacyPharmacistQuestionMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES).Value;
            }

            /// <summary>
            /// Gets the count of the closest free drug shelves, from which the pharmacist randomly chooses one (1 - 20).
            /// </summary>
            public static int PharmacyPharmacistClosestDrugShelvesCount()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT).Value;
            }

            public static int PharmacyPharmacistSearchDrugMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES).Value;
            }

            public static int PharmacyReportMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES).Value;
            }

            public static int PharmacyPharmacistDocumentationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS).Value;
            }

            public static int PharmacyPharmacistSearchDrugSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS).Value;
            }

            /// <summary>
            /// Base action time (seconds) of examinations and treatments in Radiology department, vanilla uses 20.
            /// </summary>
            public static int RadiologyProcedureBaseTime()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME).Value;
            }

            public static int RadiologyReportMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES).Value;
            }

            public static int SkillLevels()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_SKILL_LEVELS).Value;
            }

            public static int SkillPoints(int index)
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_SKILL_POINTS_FORMAT, index)).Value;
            }

            public static float SkillRatioMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_SKILL_RATIO_MINIMUM).Value;
            }

            public static int TraineeExamCommitteeChiefSpeechMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES).Value;
            }

            public static int TraineeExamConsultantSpeechMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES).Value;
            }

            public static int TraineeExamQuestionMinutes()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES).Value;
            }

            /// <summary>
            /// Count of questions of trainee exam to exam level (2 - 5, clamped), AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_X_QUESTIONS.
            /// </summary>
            public static int TraineeExamQuestions(int examLevel)
            {
                int level = System.Math.Max(Helpers.ExamLevelHelper.MinimumExamLevel + 1, System.Math.Min(Helpers.ExamLevelHelper.MaximumExamLevel, examLevel));
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_QUESTIONS(level)).Value;
            }

            public static int TraineeExamQuestionsBetweenBreaks()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS).Value;
            }

            public static int TraineeExamViewerChancePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT).Value;
            }

            public static int TraineeExamViewerMinutesMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM).Value;
            }

            public static int TraineeExamViewerMinutesMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM).Value;
            }

            public static int TraineeExamQuestionPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS).Value;
            }

            public static int TraineeExamLuckPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT).Value;
            }

            public static int TraineeExamMinimumPassProbabilityPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT).Value;
            }

            public static int TraineeExamPassPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT).Value;
            }

            public static int TraineeExamMagnaCumLaudePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT).Value;
            }

            public static int TraineeExamSummaCumLaudePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT).Value;
            }

            public static int ConsultantIdleMinutesBeforeTraining()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING).Value;
            }

            public static int ConsultantReadingChancePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT).Value;
            }

            public static int ConsultantPrintingChancePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT).Value;
            }

            public static int ConsultantReadingMinutesMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM).Value;
            }

            public static int ConsultantReadingMinutesMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM).Value;
            }

            public static int ConsultantReadingSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_SKILL_POINTS).Value;
            }

            public static int OnCallRestingChancePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT).Value;
            }

            public static float OnCallRestingNeedRestSofa()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA).Value;
            }

            public static float OnCallRestingNeedRestTelevision()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV).Value;
            }

            public static int ConsultationConsultantSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS).Value;
            }

            /// <summary>
            /// Ratio of consultant's consultation points by consultant's exam level: AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_X_RATIO for levels 1 - 3, 1 for levels 4 and 5.
            /// </summary>
            public static float ConsultationConsultantLevelRatio(int examLevel)
            {
                if ((examLevel < 1) || (examLevel > Tweakables.Mod.ConsultationConsultantReducedLevels))
                {
                    return 1f;
                }

                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_RATIO(examLevel)).Value;
            }

            public static int TrainingActivityMinutesMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM).Value;
            }

            public static int TrainingActivityMinutesMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM).Value;
            }

            public static int TrainingExamSkillPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT).Value;
            }

            public static int TrainingHourSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS).Value;
            }

            public static int VendingPaymentEmployeeMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM).Value;
            }

            public static int VendingPaymentEmployeeMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MAXIMUM).Value;
            }

            public static int VendingPaymentPatientMinimum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM).Value;
            }

            public static int VendingPaymentPatientMaximum()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MAXIMUM).Value;
            }
        }

        public static class Vanilla
        {
            public static float LevelingRatePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Vanilla.LEVELING_RATE_PERCENT).Value;
            }

            public static bool DlcHospitalServicesEnabled()
            {
                GameDBTweakableInt dlcHospitalServices = Database.Instance.GetEntry<GameDBTweakableInt>(Tweakables.Vanilla.DLC_ADMIN_PATHOLOGY_ENABLED);

                return ((dlcHospitalServices != null) && (dlcHospitalServices.Value == 1));
            }

            public static int StabilizationSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_STABILIZATION_SKILL_POINTS).Value;
            }

            public static int CorrectDiagnosePerkSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_PERK_SKILL_POINTS).Value;
            }

            public static int CorrectDiagnoseSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_SKILL_POINTS).Value;
            }

            public static int ExaminationLabSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_EXAMINATION_LAB_SKILL_POINTS).Value;
            }

            public static int IncorrectDiagnosePerkSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_PERK_SKILL_POINTS).Value;
            }

            public static int IncorrectDiagnoseSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_SKILL_POINTS).Value;
            }

            public static int JanitorDexteritySkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_JANITOR_DEXTERITY_SKILL_POINTS).Value;
            }

            public static int JanitorManagerCleaningBonusPercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT).Value;
            }

            public static int MainSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_MAIN_SKILL_POINTS).Value;
            }

            public static float PatientLeaveTimeHours()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_TIME_HOURS).Value;
            }

            public static float PatientLeaveWarningHours()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_WARNING_HOURS).Value;
            }

            public static int CollapseAnesthesiologistPercentBoost()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_COLLAPSE_ANESTHEZIOLOGIST_PERCENT_BOOST).Value;
            }

            public static int CollapseTimePercent()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_COLLAPSE_TIME_PERCENT).Value;
            }

            public static float PatientMaxWaitTimeHours()
            {
                return Tweakable.GetTweakable<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS).Value;
            }

            public static int RepeatActionFreeTimeSkillPoints()
            {
                return Tweakable.GetTweakable<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_REPEAT_ACTION_FREE_TIME_SKILL_POINTS).Value;
            }
        }

        public static T GetTweakable<T>(string tweakable) where T : DatabaseEntry
        {
            return Database.Instance.GetEntry<T>(tweakable);
        }

        public static void CheckConfiguration()
        {
            foreach (var tweakableValidation in TweakableValidation.Validations)
            {
                tweakableValidation.Validate();
            }
        }
    }
}
