using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(SkillSet))]
    public static class SkillSetPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.CreateDoctorSkillSet))]
        public static bool CreateDoctorSkillSetPrefix(GameDBDepartment department, int level, GameDBSkill requiredSkill, ref SkillSet __result)
        {
            __result = new SkillSet();
            __result.m_qualifications.Add(
                new Skill(
                    Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE),
                    UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));
            __result.m_qualifications.Add(
                new Skill(
                    Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS),
                    UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.DEBUG_CreateNurseSkillSet))]
        public static bool DEBUG_CreateNurseSkillSetPrefix(int level, GameDBSkill requiredSkill, ref SkillSet __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_forceEmployeeLowestHireLevel[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

			__result = new SkillSet();
			__result.m_qualifications.Add(
				new Skill(
					Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE),
					UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));

			return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.DEBUG_CreateLabSpecialistSkillSet))]
        public static bool DEBUG_CreateLabSpecialistSkillSetPrefix(GameDBDepartment department, int level, GameDBSkill requiredSkill, ref SkillSet __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_forceEmployeeLowestHireLevel[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            __result = new SkillSet();
            __result.m_qualifications.Add(
                new Skill(
                    Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION),
                    UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.DEBUG_CreateJanitorSkillSet))]
        public static bool DEBUG_CreateJanitorSkillSetPrefix(int level, GameDBSkill requiredSkill, ref SkillSet __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_forceEmployeeLowestHireLevel[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            __result = new SkillSet();
            __result.m_qualifications.Add(
                new Skill(
                    Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_JANITOR_QUALIF_EFFICIENCY),
                    UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));
            __result.m_qualifications.Add(
                new Skill(
                    Database.Instance.GetEntry<GameDBSkill>(Constants.Skills.Vanilla.SKILL_JANITOR_QUALIF_DEXTERITY),
                    UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level)));

            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.AddSecondSpecialization))]
        public static bool AddSecondSpecializationPrefix(ref GameDBDepartment department, SkillSet __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // the original method picks a random second specialization of the department and fails on a department without them
            // (e.g. Training department), use the department of doctor's first specialization or Emergency department instead
            if (SkillSetPatch.HasSecondSpecializations(department))
            {
                return true;
            }

            GameDBDepartment replacement = null;
            GameDBSkill firstSpecialization = __instance.m_specialization1?.m_gameDBSkill.Entry;

            if (firstSpecialization != null)
            {
                foreach (GameDBDepartment departmentType in Database.Instance.GetEntries<GameDBDepartment>())
                {
                    if ((departmentType.FirstDoctorSpecialization != null)
                        && (departmentType.FirstDoctorSpecialization.Entry == firstSpecialization)
                        && SkillSetPatch.HasSecondSpecializations(departmentType))
                    {
                        replacement = departmentType;
                        break;
                    }
                }
            }

            if (replacement == null)
            {
                replacement = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"department {department?.DatabaseID.ToString() ?? "NULL"} has no second specializations, using {replacement?.DatabaseID.ToString() ?? "NULL"}");

            department = replacement;
            return SkillSetPatch.HasSecondSpecializations(department);
        }

        private static bool HasSecondSpecializations(GameDBDepartment department)
        {
            return (department != null) && (department.SecondDoctorSpecializations != null) && (department.SecondDoctorSpecializations.Length > 0);
        }
    }
}
