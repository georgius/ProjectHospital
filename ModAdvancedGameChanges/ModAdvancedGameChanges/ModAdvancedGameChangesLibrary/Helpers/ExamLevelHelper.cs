using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Exam level of employee: the level (1 - 5) reached with trainee exam, saved as satisfaction modifier AGC_SAT_MOD_EXAM_LEVEL_X (no effect on satisfaction).
    /// Doctors: exam level is employee level (1 - 5).
    /// Nurses, lab specialists, janitors: exam level includes virtual levels (see non-linear employee leveling),
    /// real level 1 = 1, 2 (first specialization), real level 2 = 3, 4, real level 3 = 5.
    /// With vanilla leveling there are no virtual levels: real level 1 = 1, real level 2 = 3, real level 3 = 5.
    /// </summary>
    public static class ExamLevelHelper
    {
        public const int MinimumExamLevel = 1;
        public const int MaximumExamLevel = 5;

        /// <summary>
        /// Gets exam level of employee. Employee without exam level (new employee, older saved game) gets exam level by current state,
        /// exam level lower than the employee's real level (e.g. level changed without exam) is raised to the real level.
        /// </summary>
        public static int GetExamLevel(EmployeeComponent instance)
        {
            MoodComponent moodComponent = instance.m_entity.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return ExamLevelHelper.MinimumExamLevel;
            }

            int examLevel = 0;
            for (int level = ExamLevelHelper.MinimumExamLevel; level <= ExamLevelHelper.MaximumExamLevel; level++)
            {
                foreach (string marker in SatisfationModifiers.Mod.ExamLevelMarkers(level))
                {
                    if (moodComponent.HasSatisfactionModifier(marker))
                    {
                        examLevel = level;
                    }
                }
            }

            if (examLevel == 0)
            {
                // no exam level yet, all levels reached so far are taken as passed
                examLevel = ExamLevelHelper.GetCurrentLevel(instance);
                ExamLevelHelper.SetExamLevel(instance, examLevel);
            }
            else if (examLevel < ExamLevelHelper.GetMinimumExamLevelOfRealLevel(instance))
            {
                examLevel = ExamLevelHelper.GetMinimumExamLevelOfRealLevel(instance);
                ExamLevelHelper.SetExamLevel(instance, examLevel);
            }

            return examLevel;
        }

        /// <summary>
        /// Sets exam level of employee with result of the exam (only one AGC_SAT_MOD_EXAM_LEVEL_X[_RESULT] satisfaction modifier),
        /// the previous exam level and its result bonus are removed.
        /// </summary>
        public static void SetExamLevel(EmployeeComponent instance, int examLevel, TraineeExamResult result = TraineeExamResult.Passed)
        {
            MoodComponent moodComponent = instance.m_entity.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return;
            }

            examLevel = Math.Max(ExamLevelHelper.MinimumExamLevel, Math.Min(ExamLevelHelper.MaximumExamLevel, examLevel));

            string examMarker = SatisfationModifiers.Mod.ExamLevel(examLevel, result);

            for (int level = ExamLevelHelper.MinimumExamLevel; level <= ExamLevelHelper.MaximumExamLevel; level++)
            {
                foreach (string modifier in SatisfationModifiers.Mod.ExamLevelMarkers(level))
                {
                    bool has = moodComponent.HasSatisfactionModifier(modifier);

                    if ((modifier == examMarker) && (!has))
                    {
                        moodComponent.AddSatisfactionModifier(modifier);
                    }
                    else if ((modifier != examMarker) && has)
                    {
                        moodComponent.RemoveSatisfactionModifier(modifier);
                    }
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, exam level {examLevel.ToString(CultureInfo.InvariantCulture)}, marker {examMarker}");
        }

        /// <summary>
        /// Keeps exam level in step with employee's level, when level up is applied without trainee exam (no open Training department).
        /// </summary>
        public static void SyncExamLevel(EmployeeComponent instance)
        {
            int examLevel = ExamLevelHelper.GetExamLevel(instance);
            int currentLevel = ExamLevelHelper.GetCurrentLevel(instance);

            if (currentLevel > examLevel)
            {
                ExamLevelHelper.SetExamLevel(instance, currentLevel);
            }
        }

        /// <summary>
        /// Gets the skill tested in trainee exam for the exam level:
        /// 2 - first base skill, 3 - second base skill (first base skill),
        /// 4 - first specialization (first base skill), 5 - second specialization (first specialization, first base skill).
        /// Employee in consultant room with Consultant specialization is tested in it for all exam levels.
        /// </summary>
        /// <returns>The skill, or <c>null</c> when the employee has no skill.</returns>
        public static Skill GetExamSkill(EmployeeComponent instance, int examLevel)
        {
            SkillSet skillSet = instance.m_state.m_skillSet;
            Skill firstBaseSkill = ((skillSet.m_qualifications != null) && (skillSet.m_qualifications.Count > 0)) ? skillSet.m_qualifications[0] : null;
            Skill secondBaseSkill = ((skillSet.m_qualifications != null) && (skillSet.m_qualifications.Count > 1)) ? skillSet.m_qualifications[1] : null;

            if ((skillSet.m_specialization1 != null)
                && ConsultantTrainingHelper.IsConsultant(instance)
                && (skillSet.m_specialization1.m_gameDBSkill.Entry == ConsultantSkillHelper.GetConsultantSkill(instance.m_entity)))
            {
                return skillSet.m_specialization1;
            }

            switch (examLevel)
            {
                case 3:
                    return secondBaseSkill ?? firstBaseSkill;
                case 4:
                    return skillSet.m_specialization1 ?? firstBaseSkill;
                case 5:
                    return skillSet.m_specialization2 ?? skillSet.m_specialization1 ?? firstBaseSkill;
                default:
                    return firstBaseSkill;
            }
        }

        /// <summary>
        /// Ratio (0 - 1) of trainee's exam skill level to target skill level of the next exam level (target skill level = exam level):
        /// (skill level - 1) / (exam level - 1), skill level above the target gives 1.
        /// </summary>
        public static float GetExamSkillRatio(EmployeeComponent instance)
        {
            int examLevel = ExamLevelHelper.GetNextExamLevel(instance);
            if (examLevel < 2)
            {
                // no level up (maximum level), the exam is not taken
                return 1f;
            }

            Skill skill = ExamLevelHelper.GetExamSkill(instance, examLevel);
            float skillLevel = (skill != null) ? skill.m_level : Skills.SkillLevelMinimum;
            float targetLevel = examLevel;

            return UnityEngine.Mathf.Clamp01((skillLevel - Skills.SkillLevelMinimum) / (targetLevel - Skills.SkillLevelMinimum));
        }

        /// <summary>
        /// Random luck of trainee for the whole exam: from -AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT to +AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT as ratio (10 % = 0.1).
        /// </summary>
        public static float GetRandomExamLuck()
        {
            float maximumLuck = Tweakable.Mod.TraineeExamLuckPercent() / 100f;
            return UnityEngine.Random.Range(-maximumLuck, maximumLuck);
        }

        /// <summary>
        /// Adds trainee's luck to the exam skill ratio (see <see cref="GetExamSkillRatio"/>), the result is 0 - 1.
        /// The trainee with skill level at the target or above (ratio 1) has no bad luck.
        /// </summary>
        public static float ApplyExamLuck(float skillRatio, float luck)
        {
            return (skillRatio >= 1f) ? 1f : UnityEngine.Mathf.Clamp01(skillRatio + luck);
        }

        /// <summary>
        /// Probability (0 - 100 %) that the employee passes the next trainee exam, by the level of the tested skill and the range of luck
        /// (see <see cref="GetRandomExamLuck"/>), random rounding of points is not included.
        /// </summary>
        public static float GetExamPassProbabilityPercent(EmployeeComponent instance)
        {
            float skillRatio = ExamLevelHelper.GetExamSkillRatio(instance);
            float maximumLuck = Tweakable.Mod.TraineeExamLuckPercent() / 100f;
            // luck needed to pass
            float neededLuck = (Tweakable.Mod.TraineeExamPassPercent() / 100f) - skillRatio;

            if (skillRatio >= 1f)
            {
                // no bad luck
                return 100f;
            }

            if (maximumLuck <= 0f)
            {
                return (neededLuck <= 0f) ? 100f : 0f;
            }

            return UnityEngine.Mathf.Clamp01((maximumLuck - neededLuck) / (2f * maximumLuck)) * 100f;
        }

        /// <summary>
        /// Checks if the employee has at least AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT probability to pass the next trainee exam.
        /// </summary>
        public static bool IsExamPassProbable(EmployeeComponent instance)
        {
            // tolerance for rounding of float numbers
            return (ExamLevelHelper.GetExamPassProbabilityPercent(instance) + 0.01f) >= Tweakable.Mod.TraineeExamMinimumPassProbabilityPercent();
        }

        /// <summary>
        /// Minimum level of the tested skill, with which the next trainee exam is planned (inverse of <see cref="GetExamPassProbabilityPercent"/>
        /// for AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT), at most the target skill level.
        /// </summary>
        public static float GetExamMinimumSkillLevel(int examLevel)
        {
            float minimumProbability = Tweakable.Mod.TraineeExamMinimumPassProbabilityPercent() / 100f;
            if (minimumProbability <= 0f)
            {
                return Skills.SkillLevelMinimum;
            }

            float maximumLuck = Tweakable.Mod.TraineeExamLuckPercent() / 100f;
            float skillRatio = UnityEngine.Mathf.Clamp01((Tweakable.Mod.TraineeExamPassPercent() / 100f) + (maximumLuck * ((2f * minimumProbability) - 1f)));

            return Skills.SkillLevelMinimum + (skillRatio * (examLevel - Skills.SkillLevelMinimum));
        }

        /// <summary>
        /// Next exam level, which can be reached with trainee exam, or 0 when the employee is on maximum level.
        /// </summary>
        public static int GetNextExamLevel(EmployeeComponent instance)
        {
            int examLevel = ExamLevelHelper.GetExamLevel(instance);
            int nextLevel = examLevel + 1;

            if ((!ExamLevelHelper.IsDoctor(instance)) && (!ExamLevelHelper.IsNonLinearLeveling()) && ((nextLevel % 2) == 0))
            {
                // vanilla leveling, no virtual levels
                nextLevel++;
            }

            return (nextLevel <= ExamLevelHelper.GetMaximumExamLevel(instance)) ? nextLevel : 0;
        }

        /// <summary>
        /// Checks if the employee has enough points for the next exam level (trainee exam can be taken).
        /// </summary>
        public static bool IsLevelUpReady(EmployeeComponent instance)
        {
            int nextLevel = ExamLevelHelper.GetNextExamLevel(instance);
            if (nextLevel == 0)
            {
                return false;
            }

            int realLevel;
            int points;
            ExamLevelHelper.GetRequirement(instance, nextLevel, out realLevel, out points);

            return (realLevel > 0) && (instance.m_state.m_level == realLevel) && (instance.m_state.m_points >= points);
        }

        /// <summary>
        /// Maximum points of employee by passed exam level: points needed for the next exam level (real or virtual level),
        /// points above it are lost, so the employee never gets over the next level before passing the exam; on maximum level
        /// (also clinic employee on allowed level) points needed for the next level of current level.
        /// </summary>
        /// <returns>The maximum points, or <see cref="int.MaxValue"/> when there is no limit (e.g. real level does not match the next exam level).</returns>
        public static int GetMaximumPoints(EmployeeComponent instance)
        {
            int nextLevel = ExamLevelHelper.GetNextExamLevel(instance);
            if (nextLevel == 0)
            {
                // maximum level
                return instance.GetPointsNeededForNextLevel();
            }

            int realLevel;
            int points;
            ExamLevelHelper.GetRequirement(instance, nextLevel, out realLevel, out points);

            return ((realLevel > 0) && (instance.m_state.m_level == realLevel)) ? points : int.MaxValue;
        }

        /// <summary>
        /// Checks if the next exam level is a real level up (otherwise virtual level: first specialization or only exam level).
        /// </summary>
        public static bool IsRealLevelUp(EmployeeComponent instance, int nextLevel)
        {
            return ExamLevelHelper.IsDoctor(instance) || ((nextLevel % 2) == 1);
        }

        /// <summary>
        /// Adds random first specialization to nurse, lab specialist or janitor (virtual level 2), the same way as non-linear leveling.
        /// </summary>
        public static void AddFirstSpecialization(EmployeeComponent instance)
        {
            if (instance.m_state.m_skillSet.m_specialization1 != null)
            {
                return;
            }

            string[] skills;
            string[] levelLocalizations;

            if (instance.m_entity.GetComponent<BehaviorNurse>() != null)
            {
                skills = new string[] { Skills.Vanilla.SKILL_NURSE_SPEC_RECEPTIONIST, Skills.Vanilla.SKILL_NURSE_SPEC_MEDICAL_SURGERY, Skills.Vanilla.SKILL_NURSE_SPEC_CLINICAL_SPECIALIST };
                levelLocalizations = EmployeeComponent.sm_levelLocalizationIDsNurse;
            }
            else if (instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                skills = new string[] { Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_USG, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_CARDIOLOGY, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_NEUROLOGY };
                levelLocalizations = EmployeeComponent.sm_levelLocalizationIDsLabSpecialist;
            }
            else if (instance.m_entity.GetComponent<BehaviorJanitor>() != null)
            {
                skills = new string[] { Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_VENDOR, Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER };
                levelLocalizations = EmployeeComponent.sm_levelLocalizationIDsJanitor;
            }
            else
            {
                return;
            }

            instance.m_state.m_skillSet.m_specialization1 = new Skill(Database.Instance.GetEntry<GameDBSkill>(skills[UnityEngine.Random.Range(0, skills.Length)]), Skills.SkillLevelMinimum);

            NotificationManager.GetInstance().AddMessage(
                instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION,
                StringTable.GetInstance().GetLocalizedText(levelLocalizations[instance.m_state.m_level], new string[0]),
                string.Empty, string.Empty, 0, 0, 0, 0, null, null);
        }

        /// <summary>
        /// Real level and points needed for the exam level.
        /// </summary>
        private static void GetRequirement(EmployeeComponent instance, int examLevel, out int realLevel, out int points)
        {
            realLevel = 0;
            points = 0;

            if (ExamLevelHelper.IsDoctor(instance))
            {
                realLevel = examLevel - 1;
                points = instance.GetPointsNeededForNextLevel();
                return;
            }

            Func<int, int> levelPoints = ExamLevelHelper.GetLevelPoints(instance);

            switch (examLevel)
            {
                case 2:
                    realLevel = 1;
                    points = (levelPoints != null) ? levelPoints(1) : instance.GetPointsNeededForNextLevel();
                    break;
                case 3:
                    realLevel = 1;
                    points = instance.GetPointsNeededForNextLevel();
                    break;
                case 4:
                    realLevel = 2;
                    points = (levelPoints != null) ? levelPoints(3) : instance.GetPointsNeededForNextLevel();
                    break;
                case 5:
                    realLevel = 2;
                    points = instance.GetPointsNeededForNextLevel();
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Current level of employee by its state (real level, points and specialization), used for employees without exam level.
        /// </summary>
        private static int GetCurrentLevel(EmployeeComponent instance)
        {
            if (ExamLevelHelper.IsDoctor(instance))
            {
                return instance.m_state.m_level;
            }

            Func<int, int> levelPoints = ExamLevelHelper.GetLevelPoints(instance);

            switch (instance.m_state.m_level)
            {
                case 1:
                    return ((levelPoints != null) && ((instance.m_state.m_skillSet.m_specialization1 != null) || (instance.m_state.m_points >= levelPoints(1)))) ? 2 : 1;
                case 2:
                    return ((levelPoints != null) && (instance.m_state.m_points >= levelPoints(3))) ? 4 : 3;
                default:
                    return 5;
            }
        }

        /// <summary>
        /// The lowest exam level of employee's real level.
        /// </summary>
        private static int GetMinimumExamLevelOfRealLevel(EmployeeComponent instance)
        {
            if (ExamLevelHelper.IsDoctor(instance))
            {
                return instance.m_state.m_level;
            }

            switch (instance.m_state.m_level)
            {
                case 1:
                    return 1;
                case 2:
                    return 3;
                default:
                    return 5;
            }
        }

        /// <summary>
        /// Checks if the clinic employee reached (or has above) the allowed level of clinic employees and cannot get to the next level.
        /// </summary>
        public static bool IsStoppedByClinicLimit(EmployeeComponent instance)
        {
            return ExamLevelHelper.IsLimitedByClinic(instance) && (ExamLevelHelper.GetNextExamLevel(instance) == 0);
        }

        /// <summary>
        /// Checks if the level of employee is limited, because the employee works in clinic (option and <see cref="WorkplaceHelper.IsClinicLevelLimitWorkplace"/>).
        /// </summary>
        private static bool IsLimitedByClinic(EmployeeComponent instance)
        {
            return ViewSettingsPatch.m_limitClinicEmployeesLevel[SettingsManager.Instance.m_viewSettings].m_value
                && WorkplaceHelper.IsClinicLevelLimitWorkplace(instance);
        }

        /// <summary>
        /// Maximum exam level, employees in clinic can be limited (see AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL).
        /// </summary>
        private static int GetMaximumExamLevel(EmployeeComponent instance)
        {
            if (ExamLevelHelper.IsLimitedByClinic(instance))
            {
                return Tweakable.Mod.AllowedClinicEmployeesLevel();
            }

            return ExamLevelHelper.MaximumExamLevel;
        }

        /// <summary>
        /// Points of virtual levels of nurses, lab specialists and janitors with non-linear leveling, otherwise <c>null</c>.
        /// </summary>
        private static Func<int, int> GetLevelPoints(EmployeeComponent instance)
        {
            if (!ExamLevelHelper.IsNonLinearLeveling())
            {
                return null;
            }

            if (instance.m_entity.GetComponent<BehaviorNurse>() != null)
            {
                return Tweakable.Mod.NurseLevelPoints;
            }
            if (instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                return Tweakable.Mod.LabSpecialistLevelPoints;
            }
            if (instance.m_entity.GetComponent<BehaviorJanitor>() != null)
            {
                return Tweakable.Mod.JanitorLevelPoints;
            }

            return null;
        }

        private static bool IsDoctor(EmployeeComponent instance)
        {
            return instance.m_entity.GetComponent<BehaviorDoctor>() != null;
        }

        private static bool IsNonLinearLeveling()
        {
            return ViewSettingsPatch.m_enableNonLinearLeveling[SettingsManager.Instance.m_viewSettings].m_value;
        }
    }
}
