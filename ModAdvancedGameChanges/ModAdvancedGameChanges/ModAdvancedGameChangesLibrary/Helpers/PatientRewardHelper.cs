using System.Globalization;
using System.Reflection;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Patient counts of insurance companies (from the start of contract and in rewards) are multiplied in the database in memory when the game starts, database files are not changed.
    /// </summary>
    public static class PatientRewardHelper
    {
        // settings can be loaded more times in one run of the game, but patient counts can be multiplied only once
        private static bool m_applied = false;

        /// <summary>
        /// Multiplies patient counts of all insurance companies (including DLCs and other mods).
        /// </summary>
        public static void ChangeRewards()
        {
            if (PatientRewardHelper.m_applied)
            {
                return;
            }

            PatientRewardHelper.m_applied = true;

            int mobilePercent = Tweakable.Mod.InsuranceMobilePatientsRewardPercent();
            int immobilePercent = Tweakable.Mod.InsuranceImmobilePatientsRewardPercent();

            MethodInfo rewardParamSetMethod = PatientRewardHelper.GetSetMethod(typeof(GameDBInsuranceCompanyReward), nameof(GameDBInsuranceCompanyReward.RewardParam));
            MethodInfo mobileSetMethod = PatientRewardHelper.GetSetMethod(typeof(GameDBInsuranceCompany), nameof(GameDBInsuranceCompany.PatientsPerDay));
            MethodInfo immobileSetMethod = PatientRewardHelper.GetSetMethod(typeof(GameDBInsuranceCompany), nameof(GameDBInsuranceCompany.ImmobilePerDay));
            MethodInfo extraMobileSetMethod = PatientRewardHelper.GetSetMethod(typeof(GameDBInsuranceCompany), nameof(GameDBInsuranceCompany.UnlockedExtraPatientsPerDay));
            MethodInfo extraImmobileSetMethod = PatientRewardHelper.GetSetMethod(typeof(GameDBInsuranceCompany), nameof(GameDBInsuranceCompany.UnlockedExtraImmobilePerDay));

            foreach (GameDBInsuranceCompany company in Database.Instance.GetEntries<GameDBInsuranceCompany>())
            {
                int mobileCount = company.PatientsPerDay;
                int immobileCount = company.ImmobilePerDay;

                // patients from the start of contract
                mobileSetMethod.Invoke(company, new object[] { PatientRewardHelper.Multiply(mobileCount, mobilePercent) });
                immobileSetMethod.Invoke(company, new object[] { PatientRewardHelper.Multiply(immobileCount, immobilePercent) });

                Debug.Log(MethodBase.GetCurrentMethod(), $"Insurance company {company.DatabaseID}, patients per day changed from {mobileCount.ToString(CultureInfo.InvariantCulture)} to {company.PatientsPerDay.ToString(CultureInfo.InvariantCulture)}, immobile patients per day changed from {immobileCount.ToString(CultureInfo.InvariantCulture)} to {company.ImmobilePerDay.ToString(CultureInfo.InvariantCulture)}");

                // rewards MORE_MOBILE_PATIENTS and MORE_IMMOBILE_PATIENTS, their count is in the insurance company
                extraMobileSetMethod.Invoke(company, new object[] { PatientRewardHelper.Multiply(company.UnlockedExtraPatientsPerDay, mobilePercent) });
                extraImmobileSetMethod.Invoke(company, new object[] { PatientRewardHelper.Multiply(company.UnlockedExtraImmobilePerDay, immobilePercent) });

                if (company.Objectives == null)
                {
                    continue;
                }

                foreach (GameDBInsuranceCompanyObjective objective in company.Objectives)
                {
                    GameDBInsuranceCompanyReward reward = objective.Reward;

                    if ((reward == null)
                        || ((reward.RewardType != InsuranceCompanyReward.SET_MOBILE_PATIENT_COUNT) && (reward.RewardType != InsuranceCompanyReward.SET_IMMOBILE_PATIENT_COUNT)))
                    {
                        continue;
                    }

                    int count;
                    if (!int.TryParse(reward.RewardParam, NumberStyles.Integer, CultureInfo.InvariantCulture, out count))
                    {
                        continue;
                    }

                    int newCount = PatientRewardHelper.Multiply(count, (reward.RewardType == InsuranceCompanyReward.SET_MOBILE_PATIENT_COUNT) ? mobilePercent : immobilePercent);
                    rewardParamSetMethod.Invoke(reward, new object[] { newCount.ToString(CultureInfo.InvariantCulture) });

                    Debug.Log(MethodBase.GetCurrentMethod(), $"Insurance company {company.DatabaseID}, reward {reward.RewardType}, changed from {count.ToString(CultureInfo.InvariantCulture)} to {newCount.ToString(CultureInfo.InvariantCulture)}");
                }
            }
        }

        private static int Multiply(int count, int percent)
        {
            // rounded to the nearest number, the reward cannot be lost (0 patients means that the reward is not used)
            return (count <= 0) ? count : System.Math.Max(1, (count * percent + 50) / 100);
        }

        private static MethodInfo GetSetMethod(System.Type type, string property)
        {
            return type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetSetMethod(true);
        }
    }
}
