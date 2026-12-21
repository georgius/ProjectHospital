using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Skill sets of new employees (applicants): qualifications are one level lower than vanilla,
    /// specializations are added by level the same way as vanilla (applicants above the lowest level have them).
    /// </summary>
    [HarmonyPatch(typeof(SkillSet))]
    public static class SkillSetPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.CreateDoctorSkillSet))]
        public static bool CreateDoctorSkillSetPrefix(GameDBDepartment department, int level, GameDBSkill requiredSkill, ref SkillSet __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = new SkillSet();
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE, level));
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS, level));

            if (level >= Levels.Doctors.Resident)
            {
                // first specialization of the department (department without it, e.g. Training department: Emergency department)
                GameDBDepartment specializationDepartment = ((department != null) && (department.FirstDoctorSpecialization != null) && (department.FirstDoctorSpecialization.Entry != null))
                    ? department
                    : Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency);

                __result.m_specialization1 = new Skill(specializationDepartment.FirstDoctorSpecialization.Entry, SkillSetPatch.GetSpecializationLevel(level));
            }

            if (level >= Levels.Doctors.Fellow)
            {
                if (requiredSkill != null)
                {
                    __result.m_specialization2 = new Skill(requiredSkill, UnityEngine.Random.Range(Skills.SkillLevelMinimum, 3f));
                }
                else
                {
                    // department without second specializations is handled by AddSecondSpecializationPrefix
                    __result.AddSecondSpecialization(department, 3f);
                }
            }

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
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE, level));

            SkillSetPatch.AddFirstSpecialization(__result, level, requiredSkill,
                Skills.Vanilla.SKILL_NURSE_SPEC_RECEPTIONIST, Skills.Vanilla.SKILL_NURSE_SPEC_MEDICAL_SURGERY, Skills.Vanilla.SKILL_NURSE_SPEC_CLINICAL_SPECIALIST);

            return false;
        }

        /// <summary>
        /// Second qualification of nurses (documentation), added to the skill set created by vanilla or by the prefix.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.DEBUG_CreateNurseSkillSet))]
        public static void DEBUG_CreateNurseSkillSetPostfix(int level, SkillSet __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SkillSetPatch.AddDocumentationQualification(__result, Skills.Mod.SKILL_NURSE_QUALIF_DOCUMENTATION, level);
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
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION, level));

            SkillSetPatch.AddFirstSpecialization(__result, level, requiredSkill,
                Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_USG,
                Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_CARDIOLOGY, Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_NEUROLOGY);

            return false;
        }

        /// <summary>
        /// Second qualification of lab specialists (documentation), added to the skill set created by vanilla or by the prefix.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillSet), nameof(SkillSet.DEBUG_CreateLabSpecialistSkillSet))]
        public static void DEBUG_CreateLabSpecialistSkillSetPostfix(int level, SkillSet __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SkillSetPatch.AddDocumentationQualification(__result, Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION, level);
        }

        /// <summary>
        /// Adds documentation qualification to lab specialist or nurse without it, the level is the same as of new employee.
        /// </summary>
        /// <param name="skillID">Documentation skill of the employee type.</param>
        /// <returns><c>true</c> when the qualification was added.</returns>
        public static bool AddDocumentationQualification(SkillSet skillSet, string skillID, int level)
        {
            if (skillSet.HasSkill(skillID))
            {
                return false;
            }

            skillSet.m_qualifications.Add(SkillSetPatch.CreateQualification(skillID, level));
            return true;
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
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_JANITOR_QUALIF_EFFICIENCY, level));
            __result.m_qualifications.Add(SkillSetPatch.CreateQualification(Skills.Vanilla.SKILL_JANITOR_QUALIF_DEXTERITY, level));

            SkillSetPatch.AddFirstSpecialization(__result, level, requiredSkill,
                Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_VENDOR, Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER);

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

        /// <summary>
        /// Qualification of new employee: level between (level - 1) and level, at least the minimum skill level.
        /// </summary>
        private static Skill CreateQualification(string skillID, int level)
        {
            return new Skill(
                Database.Instance.GetEntry<GameDBSkill>(skillID),
                UnityEngine.Random.Range(Math.Max(Skills.SkillLevelMinimum, (float)level - Skills.SkillLevelMinimum), (float)level));
        }

        /// <summary>
        /// Specialization level of new employee, the same as vanilla: between (level - 0.75) and (level - 0.25).
        /// </summary>
        private static float GetSpecializationLevel(int level)
        {
            return UnityEngine.Random.Range((float)level - 0.75f, (float)level - 0.25f);
        }

        /// <summary>
        /// Adds first specialization of nurse, lab specialist or janitor on level 2 and higher (as vanilla): the required skill, or random one of the skills.
        /// </summary>
        private static void AddFirstSpecialization(SkillSet skillSet, int level, GameDBSkill requiredSkill, params string[] skillIDs)
        {
            if (level < 2)
            {
                return;
            }

            GameDBSkill skill = requiredSkill ?? Database.Instance.GetEntry<GameDBSkill>(skillIDs[UnityEngine.Random.Range(0, skillIDs.Length)]);
            if (skill != null)
            {
                skillSet.m_specialization1 = new Skill(skill, SkillSetPatch.GetSpecializationLevel(level));
            }
        }
    }
}
