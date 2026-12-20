using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Rewards of insurance company TraineeCare for the first employee who passed trainee exam for exam level 2 - 5.
    /// </summary>
    public static class TraineeExamRewardHelper
    {
        /// <summary>
        /// Checks if the requirement of insurance company is a passed trainee exam (ConditionValue is exam level).
        /// </summary>
        public static bool IsExamRequirement(GameDBInsuranceCompanyRequirement requirement)
        {
            return (requirement != null) && (requirement.ConditionDatabaseID == InsuranceCompanies.Mod.TraineeExamPassed);
        }

        /// <summary>
        /// Remembers the passed exam (saved with the game, so it counts also when the employee leaves or when the objective is not active yet)
        /// and pays the reward at once, when its objective is active.
        /// </summary>
        public static void OnExamPassed(int examLevel)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"trainee exam for exam level {examLevel.ToString(CultureInfo.InvariantCulture)} passed");

            InsuranceManager.Instance.m_state.m_successfulEventsOfType.Put(TraineeExamRewardHelper.GetKey(examLevel), 1);
            InsuranceManager.Instance.UpdateInsuranceCompanyRequirementsAndObjectives(InsuranceCheckMode.IMMEDIATE);
        }

        /// <summary>
        /// Checks if any employee passed the exam for the exam level. Exams passed before the passed exams were saved are known only by
        /// the result (magna or summa cum laude) of current employees, the marker without result has also an employee hired with the level.
        /// </summary>
        public static bool IsExamPassed(int examLevel)
        {
            // vanilla saves counts of successful events here, unknown keys are kept in saved game and ignored
            if (InsuranceManager.Instance.m_state.m_successfulEventsOfType[TraineeExamRewardHelper.GetKey(examLevel)] > 0)
            {
                return true;
            }

            string magnaCumLaude = SatisfationModifiers.Mod.ExamLevel(examLevel, TraineeExamResult.MagnaCumLaude);
            string summaCumLaude = SatisfationModifiers.Mod.ExamLevel(examLevel, TraineeExamResult.SummaCumLaude);

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                MoodComponent moodComponent = (character.GetComponent<EmployeeComponent>() != null) ? character.GetComponent<MoodComponent>() : null;

                if ((moodComponent != null)
                    && (moodComponent.HasSatisfactionModifier(magnaCumLaude) || moodComponent.HasSatisfactionModifier(summaCumLaude)))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetKey(int examLevel)
        {
            return InsuranceCompanies.Mod.TraineeExamPassed + "_" + examLevel.ToString(CultureInfo.InvariantCulture);
        }
    }
}
