using ModAdvancedGameChanges.Constants;
using System;
using System.Globalization;

namespace ModAdvancedGameChanges
{
    public sealed class TweakableValidation
    {
        public Action Validate;

        public TweakableValidation(Action validate)
        {
            this.Validate = validate;
        }

        public static T EnsureExists<T>(string tweakable) where T : DatabaseEntry
        {
            var entry = Tweakable.GetTweakable<T>(tweakable);
            if (entry == null)
            {
                throw new Exception($"The tweakable '{tweakable}' does not exist or is not of '{typeof(T).Name}' type or has incorrent value for '{typeof(T).Name}' type.");
            }

            return entry;
        }

        /// <summary>
        /// Checks that the string tweakable contains ID of an existing lab specialist skill (qualification or specialization).
        /// </summary>
        public static void EnsureLabSpecialistSkill(string tweakable)
        {
            var value = TweakableValidation.EnsureExists<GameDBTweakableString>(tweakable);
            var skill = string.IsNullOrEmpty(value.Value) ? null : Database.Instance.GetEntry<GameDBSkill>(value.Value);

            if ((skill == null) || (!value.Value.Contains("_LAB_SPECIALIST_")))
            {
                throw new Exception($"The tweakable '{tweakable}' must be ID of lab specialist skill, e.g. '{Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION}' or '{Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY}'.");
            }
        }

        public static TweakableValidation[] Validations =
        {
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL}' must be greater than 0.");
                }
                if (value.Value > 5)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL}' must be lower than 6.");
                }
            }),

            new TweakableValidation(() =>
            {
                // doctors
                TweakableValidation.CheckEmployeeLevelPoints(5, Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_FORMAT);              
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_MINIMUM);
                if (value.Value < 1f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_MINIMUM}' must be greater than or equal to 1.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_MINIMUM}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MAXIMUM);
                if (value.Value < Tweakable.Mod.EfficiencyGoodBossMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.EfficiencyGoodBossMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MAXIMUM}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM}' must be greater than or equal to 0.");
                }
                if (value.Value > 200f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM}' must be less than or equal to 200.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MAXIMUM);
                if (value.Value < Tweakable.Mod.EfficiencySatisfactionMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.EfficiencySatisfactionMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 200f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MAXIMUM}' must be less than or equal to 200.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MAXIMUM);
                if (value.Value < Tweakable.Mod.EfficiencyShiftPreferenceMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.EfficiencyShiftPreferenceMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MAXIMUM}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_BLADDER_PENALTY);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_BLADDER_PENALTY}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_HUNGER_PENALTY);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_HUNGER_PENALTY}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_REST_PENALTY);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_EFFICIENCY_NEED_REST_PENALTY}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                // 0 = disabled, 1 = enabled
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT);
                if ((value.Value < 0) || (value.Value > 1))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT}' must be 0 or 1.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL);
                if (value.Value < Tweakable.Mod.FulfillNeedsThreshold())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL}' must be greater than or equal to {Tweakable.Mod.FulfillNeedsThreshold().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER}' must be greater than or equal to 0.");
                }
                if (value.Value > Tweakable.Mod.FulfillNeedsThreshold())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER}' must be less than or equal to {Tweakable.Mod.FulfillNeedsThreshold().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM);
                if (value.Value < Tweakable.Mod.FulfillNeedsReductionMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.FulfillNeedsReductionMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BLADDER);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_BLADDER}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_OBJECT);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_OBJECT}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_PHONE);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_USING_PHONE}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_YAWNING);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_BOREDOM_YAWNING}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_CAFETERIA);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_CAFETERIA}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM_STANDING);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM_STANDING}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_CAFETERIA);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_CAFETERIA}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_COMMON_ROOM);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_LUNCH_COMMON_ROOM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COFFEE_TIME_MINUTES);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COFFEE_TIME_MINUTES}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MAXIMUM);
                if (value.Value < Tweakable.Mod.NeedHungerLunchPaymentMealMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.NeedHungerLunchPaymentMealMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MAXIMUM);
                if (value.Value < Tweakable.Mod.NeedHungerLunchPaymentSnackMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.NeedHungerLunchPaymentSnackMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MAXIMUM);
                if (value.Value < Tweakable.Mod.NeedHungerLunchPaymentJuiceMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.NeedHungerLunchPaymentJuiceMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MAXIMUM);
                if (value.Value < Tweakable.Mod.NeedHungerLunchPaymentCoffeeMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.NeedHungerLunchPaymentCoffeeMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_MINUTES);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_MINUTES}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_PREFERRED);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_PREFERRED}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_OTHER);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_OTHER}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_WORKROOM_PERCENT);
                if ((value.Value < 0f) || (value.Value > 100f))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_WORKROOM_PERCENT}' must be between 0 and 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS);
                if ((value.Value < 0) || (value.Value > 5))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS}' must be between 0 and 5.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED);
                if ((value.Value < 0f) || (value.Value > 100f))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED}' must be between 0 and 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                // nurses
                TweakableValidation.CheckEmployeeLevelPoints(5, Tweakables.Mod.AGC_TWEAKABLE_NURSE_LEVEL_POINTS_FORMAT);
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_SKILL_POINTS);
                if ((value.Value < 0) || (value.Value > 50))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_TALK_SKILL_POINTS}' must be between 0 and 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_SKILL_POINTS);
                if ((value.Value < 0) || (value.Value > 50))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_SKILL_POINTS}' must be between 0 and 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_FOOD_DELIVERY_SKILL_POINTS);
                if ((value.Value < 0) || (value.Value > 50))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_FOOD_DELIVERY_SKILL_POINTS}' must be between 0 and 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_INTERVAL_HOURS);
                if ((value.Value < 0) || (value.Value > 12))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_INTERVAL_HOURS}' must be between 0 and 12.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_RECORD_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_RECORD_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_DOCUMENTATION_SKILL_POINTS);
                if ((value.Value < 0) || (value.Value > 50))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_DOCUMENTATION_SKILL_POINTS}' must be between 0 and 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_OPTIONAL_DOCUMENTATION_SKILL_POINTS);
                if ((value.Value < 0) || (value.Value > 50))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_OPTIONAL_DOCUMENTATION_SKILL_POINTS}' must be between 0 and 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                // lab specialists
                TweakableValidation.CheckEmployeeLevelPoints(5, Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_FORMAT);
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLOSE_TILE_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLOSE_TILE_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_CLOSE_TILE_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_JANITOR_DISTANT_TILE_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_DISTANT_TILE_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_JANITOR_DISTANT_TILE_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                // janitors
                TweakableValidation.CheckEmployeeLevelPoints(5, Tweakables.Mod.AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_FORMAT);
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_SKILL_LEVELS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_SKILL_LEVELS}' must be greater than 0.");
                }

                for (int i = 0; i < value.Value; i++)
                {
                    var name = String.Format(CultureInfo.InvariantCulture, Tweakables.Mod.AGC_TWEAKABLE_SKILL_POINTS_FORMAT, i);
                    var skillPoints = TweakableValidation.EnsureExists<GameDBTweakableInt>(name);

                    if (skillPoints.Value < 1)
                    {
                        throw new Exception($"The tweakable '{name}' must be greater than 0.");
                    }
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES}' must be less than or equal to 60.");
                }
            }),
            new TweakableValidation(() =>
            {
                for (int level = Helpers.ExamLevelHelper.MinimumExamLevel + 1; level <= Helpers.ExamLevelHelper.MaximumExamLevel; level++)
                {
                    string id = Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_QUESTIONS(level);
                    var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(id);
                    if (value.Value < 1)
                    {
                        throw new Exception($"The tweakable '{id}' must be greater than 0.");
                    }
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM}' must be greater than 0.");
                }
                if (value.Value > Tweakable.Mod.TraineeExamQuestionMinutes())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM}' must be less than or equal to {Tweakable.Mod.TraineeExamQuestionMinutes().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM);
                if (value.Value < Tweakable.Mod.TraineeExamViewerMinutesMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.TraineeExamViewerMinutesMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > Tweakable.Mod.TraineeExamQuestionMinutes())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM}' must be less than or equal to {Tweakable.Mod.TraineeExamQuestionMinutes().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT}' must be greater than 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT);
                if (value.Value < Tweakable.Mod.TraineeExamPassPercent())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT}' must be greater than or equal to {Tweakable.Mod.TraineeExamPassPercent().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT}' must be less than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT);
                if (value.Value < Tweakable.Mod.TraineeExamMagnaCumLaudePercent())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT}' must be greater than or equal to {Tweakable.Mod.TraineeExamMagnaCumLaudePercent().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING}' must be greater than 0.");
                }
                if (value.Value > 720)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING}' must be less than or equal to 720 (12 hours).");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > (100 - Tweakable.Mod.ConsultantReadingChancePercent()))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT}' must be less than or equal to {(100 - Tweakable.Mod.ConsultantReadingChancePercent()).ToString(CultureInfo.InvariantCulture)} (100 minus chance of reading).");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM}' must be greater than or equal to 1.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM);
                if (value.Value < Tweakable.Mod.ConsultantReadingMinutesMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.ConsultantReadingMinutesMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTANT_READING_SKILL_POINTS}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT);
                int maximum = 100 - Tweakable.Mod.ConsultantReadingChancePercent() - Tweakable.Mod.ConsultantPrintingChancePercent();
                if ((value.Value < 0) || (value.Value > maximum))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT}' must be between 0 and {maximum.ToString(CultureInfo.InvariantCulture)} (100 minus chances of reading and printing).");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA);
                if ((value.Value < 0f) || (value.Value > 100f))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA}' must be between 0 and 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV);
                if ((value.Value < Tweakable.Mod.OnCallRestingNeedRestSofa()) || (value.Value > 100f))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV}' must be between {Tweakable.Mod.OnCallRestingNeedRestSofa().ToString(CultureInfo.InvariantCulture)} ('{Tweakables.Mod.AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA}') and 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS}' must be greater than or equal to 0.");
                }

                for (int level = 1; level <= Tweakables.Mod.ConsultationConsultantReducedLevels; level++)
                {
                    string id = Tweakables.Mod.AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_RATIO(level);
                    var ratio = TweakableValidation.EnsureExists<GameDBTweakableFloat>(id);
                    if ((ratio.Value < 0f) || (ratio.Value > 1f))
                    {
                        throw new Exception($"The tweakable '{id}' must be between 0 and 1.");
                    }
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM}' must be less than or equal to 60.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM);
                if (value.Value < Tweakable.Mod.TrainingActivityMinutesMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.TrainingActivityMinutesMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT}' must be less than or equal to 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MAXIMUM);
                if (value.Value < Tweakable.Mod.VendingPaymentEmployeeMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.VendingPaymentEmployeeMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MAXIMUM);
                if (value.Value < Tweakable.Mod.VendingPaymentPatientMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.VendingPaymentPatientMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_MOBILE_PATIENTS_REWARD_PERCENT);
                if ((value.Value < 10) || (value.Value > 1000))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_MOBILE_PATIENTS_REWARD_PERCENT}' must be between 10 and 1000.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_IMMOBILE_PATIENTS_REWARD_PERCENT);
                if ((value.Value < 10) || (value.Value > 1000))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_INSURANCE_IMMOBILE_PATIENTS_REWARD_PERCENT}' must be between 10 and 1000.");
                }
            }),

            new TweakableValidation(() => TweakableValidation.CheckPercentSum(
                Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_START_PERCENT,
                Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_PERCENT,
                Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_START_PERCENT,
                Tweakables.Mod.AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_PERCENT)),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_HOSPITALIZATION_CHECK_MINUTES);
                if ((value.Value < 1) || (value.Value > 1440))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_HOSPITALIZATION_CHECK_MINUTES}' must be between 1 and 1440.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_OBSERVATION_MAXIMUM_STAY_MINUTES);
                if ((value.Value < 0) || (value.Value > 4320))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_OBSERVATION_MAXIMUM_STAY_MINUTES}' must be between 0 and 4320.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_TRAUMA_CENTER_MAXIMUM_STAY_MINUTES);
                if ((value.Value < 0) || (value.Value > 4320))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_TRAUMA_CENTER_MAXIMUM_STAY_MINUTES}' must be between 0 and 4320.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_IDENTIFICATION_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_IDENTIFICATION_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                for (int i = 1; i <= Tweakable.Mod.CollapseSurvivalPercentCount; i++)
                {
                    string id = string.Format(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_SURVIVAL_PERCENT_FORMAT, i);
                    var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(id);
                    if ((value.Value < 0) || (value.Value > 100))
                    {
                        throw new Exception($"The tweakable '{id}' must be between 0 and 100.");
                    }
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_HEART_FAILURE_SURVIVAL_DECREASE_PERCENT);
                if ((value.Value < 0f) || (value.Value > 100f))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_HEART_FAILURE_SURVIVAL_DECREASE_PERCENT}' must be between 0 and 100.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_DIAGNOSIS_MINUTES);
                if ((value.Value < 1) || (value.Value > 60))
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_DIAGNOSIS_MINUTES}' must be between 1 and 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_COUNT);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_COUNT}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT}' must be lower than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT);
                if (value.Value < 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT}' must be greater than or equal to 0.");
                }
                if (value.Value > 100f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT}' must be lower than or equal to 100.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM}' must be greater than or equal to 1.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM);
                if (value.Value < Tweakable.Mod.PedestrianPharmacyBuyRestrictedItemsMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.PedestrianPharmacyBuyRestrictedItemsMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM);
                if (value.Value < Tweakable.Mod.PedestrianPharmacyUnrestrictedItemsPaymentMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.PedestrianPharmacyUnrestrictedItemsPaymentMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM);
                if (value.Value < Tweakable.Mod.PedestrianPharmacyRestrictedItemsPaymentMinimum())
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM}' must be greater than or equal to {Tweakable.Mod.PedestrianPharmacyRestrictedItemsPaymentMinimum().ToString(CultureInfo.InvariantCulture)}.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT}' must be greater than 0.");
                }
                if (value.Value > 20)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT}' must be less than or equal to 20.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS}' must be greater than 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 720)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES}' must be less than or equal to 720.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 160)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES}' must be less than or equal to 160.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 160)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES}' must be less than or equal to 160.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 120)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES}' must be less than or equal to 120.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 180)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES}' must be less than or equal to 180.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 400)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES}' must be less than or equal to 400.");
                }
            }),

            new TweakableValidation(() => TweakableValidation.EnsureLabSpecialistSkill(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_SKILL)),

            new TweakableValidation(() => TweakableValidation.EnsureLabSpecialistSkill(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_SKILL)),

            new TweakableValidation(() => TweakableValidation.EnsureLabSpecialistSkill(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_SKILL)),

            new TweakableValidation(() => TweakableValidation.EnsureLabSpecialistSkill(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_SKILL)),

            new TweakableValidation(() => TweakableValidation.EnsureLabSpecialistSkill(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_SKILL)),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS}' must be greater than or equal to 0.");
                }
                if (value.Value > 50)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS}' must be less than or equal to 50.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                foreach (string name in Helpers.LabTestReportHelper.GetMinutesTweakables())
                {
                    var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(name);
                    if (value.Value < 1)
                    {
                        throw new Exception($"The tweakable '{name}' must be greater than 0.");
                    }
                    if (value.Value > 60)
                    {
                        throw new Exception($"The tweakable '{name}' must be less than or equal to 60.");
                    }
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES}' must be greater than 0.");
                }
                if (value.Value > 60)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES}' must be less than or equal to 60.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Mod.AGC_TWEAKABLE_SKILL_RATIO_MINIMUM);
                if (value.Value < 0.001f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_SKILL_RATIO_MINIMUM}' must be greater than or equal to 0.001.");
                }
                if (value.Value > 5f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Mod.AGC_TWEAKABLE_SKILL_RATIO_MINIMUM}' must be less than or equal to 5.");
                }
            }),

            // vanilla checks

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_MAIN_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_MAIN_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_PERK_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_PERK_SKILL_POINTS}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_CORRECT_DIAGNOSE_SKILL_POINTS}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_PERK_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_PERK_SKILL_POINTS}' must be greater than or equal to 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_SKILL_POINTS);
                if (value.Value < 0)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_INCORRECT_DIAGNOSE_SKILL_POINTS}' must be greater than or equal to 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                if (Tweakable.Vanilla.DlcHospitalServicesEnabled())
                {
                    var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT);
                    if (value.Value < 1)
                    {
                        throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT}' must be greater than 0.");
                    }
                    if (value.Value > 100)
                    {
                        throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT}' must be less than or equal to 100.");
                    }
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_JANITOR_DEXTERITY_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_JANITOR_DEXTERITY_SKILL_POINTS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_TIME_HOURS);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_TIME_HOURS}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_WARNING_HOURS);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_PATIENT_LEAVE_WARNING_HOURS}' must be greater than 0.");
                }
            }),
            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableFloat>(Tweakables.Vanilla.TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS);
                if (value.Value <= 0f)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS}' must be greater than 0.");
                }
            }),

            new TweakableValidation(() =>
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(Tweakables.Vanilla.TWEAKABLE_REPEAT_ACTION_FREE_TIME_SKILL_POINTS);
                if (value.Value < 1)
                {
                    throw new Exception($"The tweakable '{Tweakables.Vanilla.TWEAKABLE_REPEAT_ACTION_FREE_TIME_SKILL_POINTS}' must be greater than 0.");
                }
            })
        };

        /// <summary>
        /// Checks that every tweakable is between 0 and 100 and that their sum is 100.
        /// </summary>
        private static void CheckPercentSum(params string[] tweakables)
        {
            int sum = 0;

            foreach (var tweakable in tweakables)
            {
                var value = TweakableValidation.EnsureExists<GameDBTweakableInt>(tweakable);
                if ((value.Value < 0) || (value.Value > 100))
                {
                    throw new Exception($"The tweakable '{tweakable}' must be between 0 and 100.");
                }

                sum += value.Value;
            }

            if (sum != 100)
            {
                throw new Exception($"The sum of tweakables '{string.Join("', '", tweakables)}' must be 100, but it is {sum.ToString(CultureInfo.InvariantCulture)}.");
            }
        }

        private static void CheckEmployeeLevelPoints(int levels, string format)
        {
            for (int i = 1; i < levels; i++)
            {
                var name = String.Format(CultureInfo.InvariantCulture, format, i);
                var levelPoints = TweakableValidation.EnsureExists<GameDBTweakableInt>(name);
                if (levelPoints.Value < 1)
                {
                    throw new Exception($"The tweakable '{name}' must be greater than 0.");
                }
            }
        }
    }
}