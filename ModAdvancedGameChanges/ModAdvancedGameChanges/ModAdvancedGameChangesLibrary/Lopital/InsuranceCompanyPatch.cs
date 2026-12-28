using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(InsuranceCompany))]
    public static class InsuranceCompanyPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(InsuranceCompany), "IsRequirementPassed")]
        public static bool IsRequirementPassedPrefix(GameDBInsuranceCompanyRequirement requirement, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!TraineeExamRewardHelper.IsExamRequirement(requirement)))
            {
                // allow original method to run
                return true;
            }

            __result = TraineeExamRewardHelper.IsExamPassed(requirement.ConditionValue);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(InsuranceCompany), nameof(InsuranceCompany.GetRequirementLocalizedText))]
        public static bool GetRequirementLocalizedTextPrefix(GameDBInsuranceCompanyRequirement requirement, ref string __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!TraineeExamRewardHelper.IsExamRequirement(requirement)))
            {
                // allow original method to run
                return true;
            }

            __result = StringTable.GetInstance().GetLocalizedText(
                InsuranceCompanies.Mod.TraineeExamPassed,
                new string[] { requirement.ConditionValue.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(InsuranceCompany), "AddGeneratedPatient")]
        public static bool AddGeneratedPatientPrefix(int index, int patientCounter, PatientMobility mobility, bool smoothDistribution, InsuranceCompany __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_patientsThroughEmergency[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            if (mobility == PatientMobility.MOBILE)
            {
                Floor groundFloor = Hospital.Instance.GetGroundFloor();
                Vector2i randomSpawnPosition = MapScriptInterface.Instance.GetRandomSpawnPosition();
                PatientSpawnSlot patientSpawnSlot = __instance.m_patientsSpawnedOutpatients[index];
                Entity entity = LopitalEntityFactory.CreateCharacterPatient(groundFloor, randomSpawnPosition, mobility);
                BehaviorPatient component = entity.GetComponent<BehaviorPatient>();

                if (component.m_state.m_medicalCondition.HasImmobileSymptom())
                {
                    UnityEngine.Debug.LogWarning("Newly spawned patient should be mobile! " + component.m_state.m_medicalCondition.m_gameDBMedicalCondition.Entry.DatabaseID);
                }

                Department emergencyDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));
                entity.GetComponent<BehaviorPatient>().m_state.m_fVisitTime = __instance.GetVisitTime((float)index, (float)patientCounter, smoothDistribution, emergencyDepartment);
                entity.GetComponent<BehaviorPatient>().m_state.m_fromReferral = false;
                entity.GetComponent<BehaviorPatient>().m_state.m_patientState = PatientState.Spawned;
                entity.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.m_insuranceCompany = __instance.m_gameDBInsuranceCompany.Entry;
                patientSpawnSlot.m_patient = entity;
                groundFloor.AddCharacter(entity);

                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(InsuranceCompany), "GetVisitTime")]
        public static bool GetVisitTimePrefix(float patientIndex, float totalPatients, bool smoothDistribution, Department department, ref float __result)
        {
            // smooth distribution is used for immobile patients
            if ((!ViewSettingsPatch.m_enabled) || smoothDistribution || (!ViewSettingsPatch.m_patientsArrivalByShifts[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            __result = PatientArrivalHelper.GetVisitTime(patientIndex, totalPatients, department);
            return false;
        }
    }

    public static class InsuranceCompanyExtensions
    {
        public static float GetVisitTime(this InsuranceCompany instance, float patientIndex, float totalPatients, bool smoothDistribution, Department department)
        {
            return MethodAccessHelper.CallMethod<float>(instance, "GetVisitTime", patientIndex, totalPatients, smoothDistribution, department);
        }
    }
}
