using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ModAdvancedGameChanges .Lopital
{
    [HarmonyPatch(typeof(EmployeeComponent))]
    public static class EmployeeComponentPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.AddExperiencePoints))]
        public static bool AddExperiencePointsPrefix(int points, EmployeeComponent __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (__instance.m_entity.GetComponent<PerkComponent>() == null))
            {
                // allow original method to run
                return true;
            }

            if ((!EmployeeComponentPatch.m_applyingExamLevelUp) && ExamLevelHelper.IsStoppedByClinicLimit(__instance))
            {
                // clinic employee on (or above) allowed level gains no experience points, level and points stay as they are
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, allowed clinic employees level reached: {Tweakable.Mod.AllowedClinicEmployeesLevel().ToString(CultureInfo.InvariantCulture)}, no points added");

                return false;
            }

            if ((!EmployeeComponentPatch.m_applyingExamLevelUp) && EmployeeComponentPatch.IsLevelUpAfterExam())
            {
                // level up (and new specialization) is applied after successful trainee exam (see ApplyExamLevelUp),
                // only points are added, exam is pending when level up is ready

                // exam level must exist before points are added, otherwise the employee without exam level
                // would get it by the new points (without exam)
                ExamLevelHelper.GetExamLevel(__instance);

                float deferredPoints = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                {
                    deferredPoints *= 1.1f;
                }
                else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                {
                    deferredPoints *= 0.9f;
                }

                __instance.m_state.m_points += (int)deferredPoints;

                // points never exceed the next exam level (no level is skipped while waiting for exam)
                int maximumPoints = ExamLevelHelper.GetMaximumPoints(__instance);
                if (__instance.m_state.m_points > maximumPoints)
                {
                    __instance.m_state.m_points = maximumPoints;
                }

                bool levelUpReady = EmployeeComponentPatch.IsLevelUpReady(__instance);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)deferredPoints).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, level up ready (after trainee exam): {levelUpReady}");

                if (levelUpReady)
                {
                    TraineeExamHelper.SetExamPending(__instance.m_entity);
                }

                return false;
            }

            if (!ViewSettingsPatch.m_enableNonLinearLeveling[SettingsManager.Instance.m_viewSettings].m_value)
            {
                // allow original method to run
                return true;
            }

            // it seems that original code is "optimized" or something similar
            // the GetPointsNeededForNextLevel() patched method is not called for unknown reason
            bool runOriginalCode = true;

            if (ViewSettingsPatch.m_enabled)
            {
                if (ViewSettingsPatch.m_enableNonLinearLeveling[SettingsManager.Instance.m_viewSettings].m_value)
                {
                    if (__instance.m_entity.GetComponent<BehaviorDoctor>() != null)
                    {
                        bool levelUp = false;

                        float num = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                        if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                        {
                            num *= 1.1f;
                        }
                        else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                        {
                            num *= 0.9f;
                        }

                        __instance.m_state.m_points += (int)num;

                        int doctorMaxLevel = Levels.Doctors.Specialist;

                        if (__instance.m_state.m_level >= doctorMaxLevel)
                        {
                            __instance.m_state.m_level = doctorMaxLevel;
                            __instance.m_state.m_points = 0;
                        }

                        int nextLevelPoints = __instance.GetPointsNeededForNextLevel();

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, allowed level: {doctorMaxLevel.ToString(CultureInfo.InvariantCulture)}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)num).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, required points: {nextLevelPoints.ToString(CultureInfo.InvariantCulture)}");

                        if (__instance.m_state.m_points >= nextLevelPoints)
                        {
                            __instance.m_state.m_points = 0;
                            if (__instance.m_state.m_level < doctorMaxLevel)
                            {
                                __instance.m_state.m_level++;
                                levelUp = true;
                                string titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP;
                                if (__instance.m_state.m_level == Levels.Doctors.Resident)
                                {
                                    titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION;
                                }
                                else if ((__instance.m_state.m_level == Levels.Doctors.Fellow) && (__instance.m_entity.GetComponent<BehaviorDoctor>() != null))
                                {
                                    titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_SECOND_SPECIALIZATION;
                                }

                                if ((__instance.m_state.m_level > Levels.Doctors.Intern) && (__instance.m_state.m_skillSet.m_specialization1 == null))
                                {
                                    __instance.m_state.m_skillSet.AddFirstSpecialization();
                                }
                                if ((__instance.m_state.m_level > Levels.Doctors.Attending) && (__instance.m_state.m_skillSet.m_specialization1 != null) && (__instance.m_state.m_skillSet.m_specialization2 == null))
                                {
                                    __instance.m_state.m_skillSet.AddSecondSpecialization(__instance.m_state.m_department.GetEntity().GetDepartmentType(), 1f);
                                }
                                NotificationManager.GetInstance().AddMessage(__instance.m_entity, titleLocID, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsDoctor[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                            }
                        }

                        if (levelUp)
                        {
                            __instance.m_state.m_leveledUpAfterHire = true;
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.FastLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.FastLearner);
                            }
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.SlowLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.SlowLearner);
                            }
                        }

                        runOriginalCode = false;
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorNurse>() != null)
                    {
                        bool levelUp = false;

                        float num = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                        if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                        {
                            num *= 1.1f;
                        }
                        else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                        {
                            num *= 0.9f;
                        }

                        __instance.m_state.m_points += (int)num;

                        int maxLevel = Levels.Nurses.NurseSpecialist;

                        if (__instance.m_state.m_level >= maxLevel)
                        {
                            __instance.m_state.m_level = maxLevel;
                            __instance.m_state.m_points = 0;
                        }

                        int nextLevelPoints = __instance.GetPointsNeededForNextLevel();

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, allowed level: {maxLevel.ToString(CultureInfo.InvariantCulture)}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)num).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, required points: {nextLevelPoints.ToString(CultureInfo.InvariantCulture)}");

                        if (__instance.m_state.m_points >= Tweakable.Mod.NurseLevelPoints(1))
                        {
                            if (__instance.m_state.m_skillSet.m_specialization1 == null)
                            {
                                GameDBSkill[] skills = new GameDBSkill[]
                                {
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_RECEPTIONIST),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_MEDICAL_SURGERY),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_CLINICAL_SPECIALIST)
                                };

                                __instance.m_state.m_skillSet.m_specialization1 = new Skill(skills[UnityEngine.Random.Range(0, skills.Length)], Skills.SkillLevelMinimum);

                                NotificationManager.GetInstance().AddMessage(
                                    __instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION,
                                    StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsNurse[__instance.m_state.m_level], new string[0]),
                                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                                levelUp = true;
                            }
                        }

                        if (__instance.m_state.m_points >= nextLevelPoints)
                        {
                            __instance.m_state.m_points = 0;
                            if (__instance.m_state.m_level < maxLevel)
                            {
                                __instance.m_state.m_level++;
                                levelUp = true;

                                NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsNurse[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                            }
                        }

                        if (levelUp)
                        {
                            __instance.m_state.m_leveledUpAfterHire = true;
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.FastLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.FastLearner);
                            }
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.SlowLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.SlowLearner);
                            }
                        }

                        runOriginalCode = false;
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
                    {
                        bool levelUp = false;

                        float num = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                        if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                        {
                            num *= 1.1f;
                        }
                        else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                        {
                            num *= 0.9f;
                        }

                        __instance.m_state.m_points += (int)num;

                        int maxLevel = Levels.LabSpecialists.MasterScientist;

                        if (__instance.m_state.m_level >= maxLevel)
                        {
                            __instance.m_state.m_level = maxLevel;
                            __instance.m_state.m_points = 0;
                        }

                        int nextLevelPoints = __instance.GetPointsNeededForNextLevel();

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, allowed level: {maxLevel.ToString(CultureInfo.InvariantCulture)}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)num).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, required points: {nextLevelPoints.ToString(CultureInfo.InvariantCulture)}");

                        if (__instance.m_state.m_points >= Tweakable.Mod.LabSpecialistLevelPoints(1))
                        {
                            if (__instance.m_state.m_skillSet.m_specialization1 == null)
                            {
                                GameDBSkill[] skills = new GameDBSkill[]
                                {
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_USG),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_CARDIOLOGY),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_NEUROLOGY)
                                };

                                __instance.m_state.m_skillSet.m_specialization1 = new Skill(skills[UnityEngine.Random.Range(0, skills.Length)], Skills.SkillLevelMinimum);

                                NotificationManager.GetInstance().AddMessage(
                                    __instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION, 
                                    StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsLabSpecialist[__instance.m_state.m_level], new string[0]), 
                                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                                levelUp = true;
                            }
                        }

                        //if (__instance.m_state.m_points >= Tweakable.Mod.LabSpecialistLevelPoints(3))
                        //{
                        //    if (__instance.m_state.m_skillSet.m_specialization2 == null)
                        //    {
                        //        GameDBSkill[] skills = new GameDBSkill[]
                        //        {
                        //            Database.Instance.GetEntry<GameDBSkill>("SKILL_LAB_SPECIALIST_SPEC_HEMATOLOGY"),
                        //            Database.Instance.GetEntry<GameDBSkill>("SKILL_LAB_SPECIALIST_SPEC_MICROBIOLOGY"),
                        //            Database.Instance.GetEntry<GameDBSkill>("SKILL_LAB_SPECIALIST_SPEC_HISTOLOGY")
                        //        };

                        //        __instance.m_state.m_skillSet.m_specialization1 = new Skill(skills[UnityEngine.Random.Range(0, skills.Length)], Skills.SkillLevelMinimum);

                        //        NotificationManager.GetInstance().AddMessage(
                        //            __instance.m_entity, "NOTIF_CHARACTER_LEVELED_UP_SECOND_SPECIALIZATION",
                        //            StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsLabSpecialist[__instance.m_state.m_level], new string[0]),
                        //            string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                        //        levelUp = true;
                        //    }
                        //}

                        if (__instance.m_state.m_points >= nextLevelPoints)
                        {
                            __instance.m_state.m_points = 0;
                            if (__instance.m_state.m_level < maxLevel)
                            {
                                __instance.m_state.m_level++;
                                levelUp = true;

                                NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsLabSpecialist[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                            }
                        }

                        if (levelUp)
                        {
                            __instance.m_state.m_leveledUpAfterHire = true;
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.FastLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.FastLearner);
                            }
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.SlowLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.SlowLearner);
                            }
                        }

                        runOriginalCode = false;
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorJanitor>() != null)
                    {
                        bool levelUp = false;

                        float num = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                        if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                        {
                            num *= 1.1f;
                        }
                        else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                        {
                            num *= 0.9f;
                        }

                        __instance.m_state.m_points += (int)num;

                        int maxLevel = Levels.Janitors.MasterJanitor;

                        if (__instance.m_state.m_level >= maxLevel)
                        {
                            __instance.m_state.m_level = maxLevel;
                            __instance.m_state.m_points = 0;
                        }

                        int nextLevelPoints = __instance.GetPointsNeededForNextLevel();

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, level: {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, allowed level: {maxLevel.ToString(CultureInfo.InvariantCulture)}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)num).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, required points: {nextLevelPoints.ToString(CultureInfo.InvariantCulture)}");

                        if (__instance.m_state.m_points >= Tweakable.Mod.JanitorLevelPoints(1))
                        {
                            if (__instance.m_state.m_skillSet.m_specialization1 == null)
                            {
                                GameDBSkill[] skills = new GameDBSkill[]
                                {
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_VENDOR),
                                    Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER)
                                };

                                __instance.m_state.m_skillSet.m_specialization1 = new Skill(skills[UnityEngine.Random.Range(0, skills.Length)], Skills.SkillLevelMinimum);

                                NotificationManager.GetInstance().AddMessage(
                                    __instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION,
                                    StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsJanitor[__instance.m_state.m_level], new string[0]),
                                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                                levelUp = true;
                            }
                        }

                        if (__instance.m_state.m_points >= nextLevelPoints)
                        {
                            __instance.m_state.m_points = 0;
                            if (__instance.m_state.m_level < maxLevel)
                            {
                                __instance.m_state.m_level++;
                                levelUp = true;

                                NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsJanitor[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                            }
                        }

                        if (levelUp)
                        {
                            __instance.m_state.m_leveledUpAfterHire = true;
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.FastLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.FastLearner);
                            }
                            if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.SlowLearner))
                            {
                                __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.SlowLearner);
                            }
                        }

                        runOriginalCode = false;
                    }
                }
            }

            if (runOriginalCode)
            {
                float num = (float)points * Tweakable.Vanilla.LevelingRatePercent();
                if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.FastLearner))
                {
                    num *= 1.1f;
                }
                else if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.SlowLearner))
                {
                    num *= 0.9f;
                }

                __instance.m_state.m_points += (int)num;
                int maxLevel = (__instance.m_entity.GetComponent<BehaviorDoctor>() == null) ? Levels.Nurses.NurseSpecialist : Levels.Doctors.Specialist;
                int nextLevelPoints = __instance.GetPointsNeededForNextLevel();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, points: {points.ToString(CultureInfo.InvariantCulture)}, added: {((int)num).ToString(CultureInfo.InvariantCulture)}, actual: {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, required points: {nextLevelPoints.ToString(CultureInfo.InvariantCulture)}");

                if ((__instance.m_state.m_points >= nextLevelPoints) && (__instance.m_state.m_level < maxLevel))
                {
                    __instance.m_state.m_points -= nextLevelPoints;
                    __instance.m_state.m_level++;
                    __instance.m_state.m_leveledUpAfterHire = true;
                    if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.FastLearner))
                    {
                        __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.FastLearner);
                    }
                    if (__instance.m_entity.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.SlowLearner))
                    {
                        __instance.m_entity.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.SlowLearner);
                    }

                    if (__instance.m_entity.GetComponent<BehaviorDoctor>() != null)
                    {
                        if ((__instance.m_state.m_level > Levels.Doctors.Intern) && (__instance.m_state.m_skillSet.m_specialization1 == null))
                        {
                            __instance.m_state.m_skillSet.AddFirstSpecialization();
                        }
                        if ((__instance.m_state.m_level > Levels.Doctors.Attending) && (__instance.m_state.m_skillSet.m_specialization1 != null) && (__instance.m_state.m_skillSet.m_specialization2 == null))
                        {
                            __instance.m_state.m_skillSet.AddSecondSpecialization(__instance.m_state.m_department.GetEntity().GetDepartmentType(), 1f);
                        }

                        string titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP;
                        switch (__instance.m_state.m_level)
                        {
                            case Levels.Doctors.Resident:
                                titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION;
                                break;
                            case Levels.Doctors.Fellow:
                                titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_SECOND_SPECIALIZATION;
                                break;
                            default:
                                break;
                        }

                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, titleLocID, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsDoctor[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorNurse>() != null)
                    {
                        if ((__instance.m_state.m_level > Levels.Nurses.NursingIntern) && (__instance.m_state.m_skillSet.m_specialization1 == null))
                        {
                            GameDBSkill[] array = new GameDBSkill[]
                            {
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_RECEPTIONIST),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_MEDICAL_SURGERY),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_CLINICAL_SPECIALIST)
                            };
                            __instance.m_state.m_skillSet.m_specialization1 = new Skill(array[UnityEngine.Random.Range(0, array.Length)], Skills.SkillLevelMinimum);
                        }

                        string titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP;
                        switch (__instance.m_state.m_level)
                        {
                            case Levels.Nurses.RegisteredNurse:
                                titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION;
                                break;
                            default:
                                break;
                        }

                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, titleLocID, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsNurse[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
                    {
                        if ((__instance.m_state.m_level > Levels.LabSpecialists.JuniorScientist) && (__instance.m_state.m_skillSet.m_specialization1 == null))
                        {
                            GameDBSkill[] array2 = new GameDBSkill[]
                            {
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_USG),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_CARDIOLOGY),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_LAB_SPECIALIST_SPEC_NEUROLOGY)
                            };
                            __instance.m_state.m_skillSet.m_specialization1 = new Skill(array2[UnityEngine.Random.Range(0, array2.Length)], Skills.SkillLevelMinimum);
                        }

                        string titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP;
                        switch (__instance.m_state.m_level)
                        {
                            case Levels.LabSpecialists.SeniorScientist:
                                titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION;
                                break;
                            default:
                                break;
                        }

                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, titleLocID, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsLabSpecialist[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }
                    else if (__instance.m_entity.GetComponent<BehaviorJanitor>() != null)
                    {
                        string titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP;

                        if ((__instance.m_state.m_level > Levels.Janitors.Janitor) && (__instance.m_state.m_skillSet.m_specialization1 == null))
                        {
                            GameDBSkill[] array = new GameDBSkill[]
                            {
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_VENDOR),
                                Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER)
                            };

                            switch (__instance.m_state.m_level)
                            {
                                case Levels.Janitors.SeniorJanitor:
                                    titleLocID = Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP_FIRST_SPECIALIZATION;
                                    break;
                                default:
                                    break;
                            }

                            __instance.m_state.m_skillSet.m_specialization1 = new Skill(array[UnityEngine.Random.Range(0, array.Length)], Skills.SkillLevelMinimum);
                        }
                            
                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, titleLocID, StringTable.GetInstance().GetLocalizedText(EmployeeComponent.sm_levelLocalizationIDsJanitor[__instance.m_state.m_level], new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }
                    else
                    {
                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_CHARACTER_LEVELED_UP, "TODO", string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Called for each employee after loading saved game: lab specialists and nurses from older saved games get documentation qualification,
        /// on the same level as new employee of their employee level.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.FixCompatibility))]
        public static void FixCompatibilityPostfix(EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            string documentationSkill = EmployeeComponentPatch.GetDocumentationSkill(__instance);

            if ((documentationSkill != null)
                && SkillSetPatch.AddDocumentationQualification(__instance.m_state.m_skillSet, documentationSkill, __instance.m_state.m_level))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, employee level {__instance.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, added documentation qualification, level {__instance.GetSkillLevel(documentationSkill).ToString(CultureInfo.InvariantCulture)}");
            }
        }

        /// <summary>
        /// Called when an examination or a treatment of a patient is finished (not for lab tests): lab specialist gets documentation skill points,
        /// experience points are added only for the examination itself.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.AddPointsToAnyApplicableSkillLevel))]
        public static void AddPointsToAnyApplicableSkillLevelPostfix(EmployeeComponent __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() == null))
            {
                return;
            }

            if (RadiologyReportHelper.IsReportNeeded(__instance.m_entity))
            {
                // points are added when the report is finished
                return;
            }

            EmployeeComponentPatch.AddDocumentationSkillPoints(__instance, Tweakable.Mod.LabSpecialistExaminationDocumentationSkillPoints());
        }

        /// <summary>
        /// Gets the documentation skill of lab specialist or nurse, <c>null</c> for other employees.
        /// </summary>
        public static string GetDocumentationSkill(EmployeeComponent instance)
        {
            if (instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                return Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION;
            }

            return (instance.m_entity.GetComponent<BehaviorNurse>() != null) ? Skills.Mod.SKILL_NURSE_QUALIF_DOCUMENTATION : null;
        }

        /// <summary>
        /// Adds documentation skill points to lab specialist or nurse, without experience points.
        /// </summary>
        public static void AddDocumentationSkillPoints(EmployeeComponent instance, int points)
        {
            if (points > 0)
            {
                instance.AddSkillPoints(EmployeeComponentPatch.GetDocumentationSkill(instance), points, false);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.AddExperiencePoints))]
        public static void AddExperiencePointsPostfix(EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            if ((!EmployeeComponentPatch.m_applyingExamLevelUp) && (!EmployeeComponentPatch.IsLevelUpAfterExam()))
            {
                // level up without trainee exam (no open Training department), exam level follows employee's level
                ExamLevelHelper.SyncExamLevel(__instance);
            }

            // points never exceed the next level (by passed exam level), in every case: waiting for exam,
            // employee on maximum level (also clinic employee on allowed level, who never takes exam), vanilla leveling
            int maximumPoints = ExamLevelHelper.GetMaximumPoints(__instance);
            if (__instance.m_state.m_points > maximumPoints)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, points {__instance.m_state.m_points.ToString(CultureInfo.InvariantCulture)} limited to {maximumPoints.ToString(CultureInfo.InvariantCulture)}");

                __instance.m_state.m_points = maximumPoints;
            }
        }

        // lab specialists in radiology can have the role for patient transfers, vanilla allows it only for nurses

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.HasOccupationForRole))]
        public static void HasOccupationForRolePostfix(GameDBEmployeeRole employeeRole, EmployeeComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled && (!__result) && RadiologyTransferRoleHelper.IsAvailable(__instance, employeeRole))
            {
                __result = true;
            }
        }

        // the role is only for hospitalization, which radiology rooms are not
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.HasWorkspaceForRole))]
        public static void HasWorkspaceForRolePostfix(GameDBEmployeeRole employeeRole, EmployeeComponent __instance, ref bool __result)
        {
            if (ViewSettingsPatch.m_enabled && (!__result) && RadiologyTransferRoleHelper.IsAvailable(__instance, employeeRole))
            {
                __result = true;
            }
        }

        // the count of roles depends on the department, vanilla updates it only with a new workplace
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.SwitchDepartment))]
        public static void SwitchDepartmentPostfix(EmployeeComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled && (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null))
            {
                __instance.CacheRoleCount();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.GetRoleCount))]
        public static bool GetRoleCountPrefix(EmployeeComponent __instance, ref int __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                // employee is in training department

                GameDBRoomType homeRoomType = __instance.GetHomeRoomType();

                if ((homeRoomType != null)
                    && (
                        homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace)
                        ))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, in training workplace");

                    __result = 0;
                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.CheckAnyRoleAssigned))]
        public static bool CheckAnyRoleAssignedPrefix(EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                // employee is in training department

                GameDBRoomType homeRoomType = __instance.GetHomeRoomType();

                if ((homeRoomType != null)
                    && (
                        homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                        || homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace)
                        ))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, in training workplace");

                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.CheckChiefNodiagnoseDepartment))]
        public static bool CheckChiefNodiagnoseDepartmentPrefix(bool janitorCheck, EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            WorkplaceHelper.AssignMissingSupervisor(__instance);

            if (__instance.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                // employee is in training department

                if (WorkplaceHelper.IsSupervisedByTrainingChief(__instance))
                {
                    // trainee room or consultant room: always chief doctor of training department (also janitors, no janitor manager)
                    __instance.m_state.m_supervisor = __instance.m_state.m_department.GetEntity().m_departmentPersistentData.m_chiefDoctor;
                    __instance.CheckBossModifiers();

                    return false;
                }

                if (janitorCheck)
                {
                    Hospital.Instance.UpdateJanitorBosses();
                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), "GetEfficiencyPercent")]
        public static bool GetEfficiencyPercentPrefix(EmployeeComponent __instance, ref float __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            MoodComponent moodComponent = __instance.m_entity.GetComponent<MoodComponent>();

            // map satisfaction <-100, 100> to mood <0, 100> as vanilla does (satisfaction 0 => 50)
            int satisfaction = moodComponent.GetTotalSatisfaction();
            float mood = Mathf.Max(-100f, Mathf.Min(100f, (float)satisfaction)) * 0.5f + 50f;
            mood *=UnityEngine.Random.Range(Tweakable.Mod.EfficiencySatisfactionMinimum(), Tweakable.Mod.EfficiencySatisfactionMaximum()) / 100f;

            PerkComponent perkComponent = __instance.m_entity.GetComponent<PerkComponent>();
            Entity chief = (__instance.m_state.m_supervisor == null) ? null : __instance.m_state.m_supervisor.GetEntity();

            float chiefBonus = 0f;
            if ((chief != null) && chief.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.GoodBoss))
            {
                chiefBonus = UnityEngine.Random.Range(Tweakable.Mod.EfficiencyGoodBossMinimum(), Tweakable.Mod.EfficiencyGoodBossMaximum());
            }

            float shift = 0f;
            if (perkComponent.m_perkSet.HasPerk(Perks.Vanilla.EarlyBird) || perkComponent.m_perkSet.HasPerk(Perks.Vanilla.NightOwl))
            {
                // if multiplier is +1 => add to efficiency (early bird in day shift, night owl in night shift)
                // if multiplier is -1 => subtract from efficiency (early bird in night shift, night owl in day shift)
                bool dayShift = (__instance.m_state.m_shift == Shift.DAY);
                float multiplier = perkComponent.m_perkSet.HasPerk(Perks.Vanilla.EarlyBird)
                    ? (dayShift ? 1f : -1f)
                    : (dayShift ? -1f : 1f);

                shift = multiplier * UnityEngine.Random.Range(Tweakable.Mod.EfficiencyShiftPreferenceMinimum(), Tweakable.Mod.EfficiencyShiftPreferenceMaximum());
            }

            // penalties from needs
            float bladder = Mathf.Max(Needs.NeedMinimum, Mathf.Min(Needs.NeedMaximum, moodComponent.GetNeed(Needs.Vanilla.Bladder).m_currentValue));
            float bladderPenalty = bladder / Needs.NeedMaximum * Tweakable.Mod.EfficiencyNeedBladderPenalty();

            float hunger = Mathf.Max(Needs.NeedMinimum, Mathf.Min(Needs.NeedMaximum, moodComponent.GetNeed(Needs.Vanilla.HungerStaff).m_currentValue));
            float hungerPenalty = hunger / Needs.NeedMaximum * Tweakable.Mod.EfficiencyNeedHungerPenalty();

            float rest = Mathf.Max(Needs.NeedMinimum, Mathf.Min(Needs.NeedMaximum, moodComponent.GetNeed(Needs.Vanilla.Rest).m_currentValue));
            float restPenalty = rest / Needs.NeedMaximum * Tweakable.Mod.EfficiencyNeedRestPenalty();

            float efficiency = mood + chiefBonus + shift - bladderPenalty - hungerPenalty - restPenalty;

            // sanitize output, do not go under minimum efficiency
            __result = Mathf.Max(Tweakable.Mod.EfficiencyMinimum(), efficiency);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(),
                $"{__instance.m_entity.Name}, efficiency {__result.ToString(CultureInfo.InvariantCulture)}"
                + $" (raw {efficiency.ToString(CultureInfo.InvariantCulture)}):"
                + $" satisfaction {satisfaction.ToString(CultureInfo.InvariantCulture)}, mood {mood.ToString(CultureInfo.InvariantCulture)},"
                + $" chief {chiefBonus.ToString(CultureInfo.InvariantCulture)}, shift {shift.ToString(CultureInfo.InvariantCulture)},"
                + $" bladder {bladder.ToString(CultureInfo.InvariantCulture)} (-{bladderPenalty.ToString(CultureInfo.InvariantCulture)}),"
                + $" hunger {hunger.ToString(CultureInfo.InvariantCulture)} (-{hungerPenalty.ToString(CultureInfo.InvariantCulture)}),"
                + $" rest {rest.ToString(CultureInfo.InvariantCulture)} (-{restPenalty.ToString(CultureInfo.InvariantCulture)})");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.GetPointsNeededForNextLevel))]
        public static bool GetPointsNeededForNextLevelPrefix(EmployeeComponent __instance, ref int __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_enableNonLinearLeveling[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_entity.GetComponent<BehaviorDoctor>() != null)
            {
                __result = Tweakable.Mod.DoctorLevelPoints(Math.Max(Levels.Doctors.Intern, Math.Min(Levels.Doctors.Fellow, __instance.m_state.m_level)));
            }
            else if (__instance.m_entity.GetComponent<BehaviorNurse>() != null)
            {
                // between Levels.Nurses.NursingIntern and Levels.Nurses.RegisteredNurse are two "levels":
                // AGC_TWEAKABLE_NURSE_LEVEL_POINTS_1 and AGC_TWEAKABLE_NURSE_LEVEL_POINTS_2

                // between Levels.Nurses.RegisteredNurse and Levels.Nurses.NurseSpecialist are two "levels":
                // AGC_TWEAKABLE_NURSE_LEVEL_POINTS_3 and AGC_TWEAKABLE_NURSE_LEVEL_POINTS_4

                // we have return correct sum by __instance.m_state.m_level

                switch (__instance.m_state.m_level)
                {
                    case Levels.Nurses.NursingIntern:
                        {
                            __result = Tweakable.Mod.NurseLevelPoints(1) + Tweakable.Mod.NurseLevelPoints(2);
                        }
                        break;
                    case Levels.Nurses.RegisteredNurse:
                        {
                            __result = Tweakable.Mod.NurseLevelPoints(3) + Tweakable.Mod.NurseLevelPoints(4);
                        }
                        break;
                    default:
                        {
                            __result = Tweakable.Mod.NurseLevelPoints(4);
                        }
                        break;
                }
            }
            else if (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                // between Levels.LabSpecialists.JuniorScientist and Levels.LabSpecialists.SeniorScientist are two "levels":
                // AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 and AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_2

                // between Levels.LabSpecialists.SeniorScientist and Levels.LabSpecialists.MasterScientist are two "levels":
                // AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_3 and AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4

                // we have return correct sum by __instance.m_state.m_level

                switch (__instance.m_state.m_level)
                {
                    case Levels.LabSpecialists.JuniorScientist:
                        {
                            __result = Tweakable.Mod.LabSpecialistLevelPoints(1) + Tweakable.Mod.LabSpecialistLevelPoints(2);
                        }
                        break;
                    case Levels.LabSpecialists.SeniorScientist:
                        {
                            __result = Tweakable.Mod.LabSpecialistLevelPoints(3) + Tweakable.Mod.LabSpecialistLevelPoints(4);
                        }
                        break;
                    default:
                        {
                            __result = Tweakable.Mod.LabSpecialistLevelPoints(4);
                        }
                        break;
                }
            }
            else
            {
                // between Levels.Janitors.Janitor and Levels.Janitors.SeniorJanitor are two "levels":
                // AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_1 and AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_2

                // between Levels.Janitors.SeniorJanitor and Levels.Janitors.MasterJanitor are two "levels":
                // AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_3 and AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_4

                // we have return correct sum by __instance.m_state.m_level

                switch (__instance.m_state.m_level)
                {
                    case Levels.Janitors.Janitor:
                        {
                            __result = Tweakable.Mod.JanitorLevelPoints(1) + Tweakable.Mod.JanitorLevelPoints(2);
                        }
                        break;
                    case Levels.Janitors.SeniorJanitor:
                        {
                            __result = Tweakable.Mod.JanitorLevelPoints(3) + Tweakable.Mod.JanitorLevelPoints(4);
                        }
                        break;
                    default:
                        {
                            __result = Tweakable.Mod.JanitorLevelPoints(4);
                        }
                        break;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.GoToTraining))]
        public static bool GoToTrainingPrefix(ProcedureComponent procedureComponent, EmployeeComponent __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));
            Department administrativeDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.AdministrativeDepartment));
            GameDBProcedure staffTraining = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffTraining);
            GameDBRoomType homeRoomType = __instance.GetHomeRoomType();

            if ((homeRoomType != null)
                && (
                    homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                    ))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, in training workplace");

                if (TraineeExamHelper.IsExamScheduled(__instance.m_entity) && EmployeeComponentPatch.StartTraineeExam(procedureComponent, __instance))
                {
                    // interrupted trainee exam (go home, needs) is taken again before next training
                    // trainee waits in training state until exam is finished

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, pending trainee exam");

                    __result = true;
                }
                else if (TraineeExamHelper.IsChiefNeededForExam(__instance.m_entity))
                {
                    // chief in training is needed in exam committee, chief waits for exam instead of next training session
                    // (see UpdateTrainingPrefix)

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, chief waits for trainee exam");

                    TraineeExamHelper.StartChiefWaitingForExam(__instance.m_entity);
                    __result = true;
                }
                else if (TraineeConsultationHelper.TryStartConsultation(__instance, procedureComponent))
                {
                    // once per shift consultation with consultant instead of one training session
                    // trainee waits in training state until consultation is finished (see UpdateTrainingPrefix)
                    EmployeeComponentPatch.m_traineesInConsultation.Add(__instance.m_entity);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, consultation started");

                    __result = true;
                }
                else if (procedureComponent.GetProcedureAvailabilty(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE)
                {
                    procedureComponent.StartProcedure(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, starting training in training department");

                    __result = true;
                }
                else
                {
                    // employees in training workplace study only in trainee room of Training department
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, not found free space for training in training department");

                    __result = false;
                }

                return false;
            }
            else if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace))
            {
                // consultant has no patients, studies only in trainee room of Training department (see ConsultantTrainingHelper)
                if (procedureComponent.GetProcedureAvailabilty(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE)
                {
                    procedureComponent.StartProcedure(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, consultant, starting training in training department");

                    __result = true;
                }
                else
                {
                    // no notification, consultant tries again after next idle time
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, consultant, not found free space for training in training department");

                    ConsultantTrainingHelper.ClearTraining(__instance);
                    __result = false;
                }

                return false;
            }
            else
            {
                // trainee in regular place
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, not in training workplace");

                if (procedureComponent.GetProcedureAvailabilty(staffTraining, __instance.m_entity, administrativeDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE)
                {
                    BehaviorDoctor doctor = __instance.m_entity.GetComponent<BehaviorDoctor>();
                    if (doctor != null)
                    {
                        doctor.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_doctor == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().SetDoctor(null);
                            }
                        }
                    }

                    BehaviorNurse nurse = __instance.m_entity.GetComponent<BehaviorNurse>();
                    if (nurse != null)
                    {
                        nurse.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_nurse == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().m_state.m_nurse = null;
                            }
                        }
                    }

                    BehaviorLabSpecialist labSpecialist = __instance.m_entity.GetComponent<BehaviorLabSpecialist>();
                    if (labSpecialist != null)
                    {
                        labSpecialist.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_labSpecialist == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().m_state.m_labSpecialist = null;
                            }
                        }
                    }

                    procedureComponent.StartProcedure(staffTraining, __instance.m_entity, administrativeDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, starting training in administrative department");

                    __result = true;
                }
                else if (procedureComponent.GetProcedureAvailabilty(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE)
                {
                    BehaviorDoctor doctor = __instance.m_entity.GetComponent<BehaviorDoctor>();
                    if (doctor != null)
                    {
                        doctor.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_doctor == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().SetDoctor(null);
                            }
                        }
                    }

                    BehaviorNurse nurse = __instance.m_entity.GetComponent<BehaviorNurse>();
                    if (nurse != null)
                    {
                        nurse.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_nurse == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().m_state.m_nurse = null;
                            }
                        }
                    }

                    BehaviorLabSpecialist labSpecialist = __instance.m_entity.GetComponent<BehaviorLabSpecialist>();
                    if (labSpecialist != null)
                    {
                        labSpecialist.CurrentPatient = null;
                        foreach (Entity entity in Hospital.Instance.m_characters)
                        {
                            if (entity.GetComponent<BehaviorPatient>() != null && entity.GetComponent<BehaviorPatient>().m_state.m_labSpecialist == __instance.m_entity)
                            {
                                entity.GetComponent<BehaviorPatient>().m_state.m_labSpecialist = null;
                            }
                        }
                    }

                    procedureComponent.StartProcedure(staffTraining, __instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, starting training in training department");

                    __result = true;
                }
                else
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, not found free space for training");

                    NotificationManager.GetInstance().AddMessage(
                        __instance.m_entity,
                        Notifications.Vanilla.NOTIF_TRAINING_FULL, 
                        StringTable.GetInstance().GetLocalizedText(__instance.m_state.m_trainingData.m_trainingSkillsToTrain[0].m_id.ToString(), new string[0]), 
                        string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                    __instance.m_state.m_trainingData.m_trainingSkillsToTrain.Clear();
                    __instance.m_state.m_trainingData.m_trainingRemainingHours = 0;

                    __result = false;
                }

                return false;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.OnDayStart))]
        public static bool OnDayStartPrefix(EmployeeComponent __instance)
        {
            if (ViewSettingsPatch.m_enabled)
            {
                // employee without exam level (new employee, older saved game) gets it by current level
                ExamLevelHelper.GetExamLevel(__instance);
            }

            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_staffShiftsEqual[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            __instance.m_state.m_efficiency = 1f;

            PerkComponent perkComponent = __instance.m_entity.GetComponent<PerkComponent>();

            // start commuting between one hour and half hour before shift
            __instance.m_state.m_commuteTime = UnityEngine.Random.Range(-1f, -0.5f);

            // if long commute, add between 0.25 and 2 hours
            __instance.m_state.m_commuteTime += perkComponent.m_perkSet.HasPerk(Perks.Vanilla.LongCommute) ? UnityEngine.Random.Range(0.25f, 2f) : 0;

            if (perkComponent.m_perkSet.HasPerk(Perks.Vanilla.Alcoholism) && (__instance.m_state.m_shift == Shift.DAY)
                && (UnityEngine.Random.Range(0, 100) < 4))
            {
                __instance.m_state.m_commuteTime = 2f + UnityEngine.Random.Range(0f, 1.5f);
                __instance.m_state.m_efficiency = 0.5f;

                if (perkComponent.m_perkSet.HasHiddenPerk(Perks.Vanilla.Alcoholism))
                {
                    NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_EMPLOYEE_GOT_DRUNK, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    perkComponent.m_perkSet.RevealPerk(Perks.Vanilla.Alcoholism);
                }

                __instance.m_entity.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.Hangover);
            }

            // doctors, nurses, lab specialists have "Commute" state
            // janitors have "Walking" state

            float commuteTime = __instance.m_state.m_commuteTime;

            __instance.SetSimpleCommuteDuration();

            __instance.m_state.m_commuteTime += commuteTime;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, commute time: {__instance.m_state.m_commuteTime.ToString(CultureInfo.InvariantCulture)}");

            __instance.ResetNoWorkSpaceFlags();

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.ResetWorkChair))]
        public static bool ResetWorkChairPrefix(EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            TileObject chair = __instance.GetWorkChair();

            if (chair != null)
            {
                if (chair.User == __instance.m_entity)
                {
                    chair.User = null;
                }

                if (chair.m_state.m_workspaceOwnerDay == __instance.m_entity)
                {
                    chair.m_state.m_workspaceOwnerDay = null;
                }

                if (chair.m_state.m_workspaceOwnerNight == __instance.m_entity)
                {
                    chair.m_state.m_workspaceOwnerNight = null;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.ResetWorkspace))]
        public static bool ResetWorkspacePrefix(bool resetRoom, EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            BehaviorJanitor behaviorJanitor = __instance.m_entity.GetComponent<BehaviorJanitor>();
            if (behaviorJanitor != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, returned cart");

                if (behaviorJanitor.m_state.m_cart != null)
                {
                    behaviorJanitor.m_state.m_cart.GetEntity().User = null;
                    behaviorJanitor.m_state.m_cart.GetEntity().SetAttachedToCharacter(false);
                    behaviorJanitor.m_state.m_cart.GetEntity().StopSounds();
                    behaviorJanitor.m_state.m_cartAvailable = false;

                    if (MapScriptInterface.Instance.MoveObject(behaviorJanitor.m_state.m_cart.GetEntity(), behaviorJanitor.m_state.m_cartHomeTile))
                    {
                        behaviorJanitor.m_state.m_cart.GetEntity().Orientation = behaviorJanitor.m_state.m_cartHomeOrientation;
                    }
                    else
                    {
                        Hospital.Instance.m_floors[behaviorJanitor.m_state.m_cart.GetEntity().GetFloorIndex()].m_movingObjects.Remove(behaviorJanitor.m_state.m_cart.GetEntity());
                        behaviorJanitor.m_state.m_cart.GetEntity().m_state.m_department.GetEntity().RemoveObject(behaviorJanitor.m_state.m_cart.GetEntity());
                        behaviorJanitor.m_state.m_cart.GetEntity().Destroy();
                    }
                    behaviorJanitor.m_state.m_cart.GetEntity().StopSounds();
                }

                behaviorJanitor.m_state.m_cart = null;
                behaviorJanitor.m_state.m_cartAvailable = false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, reset workplace");
            if (MapScriptInterface.Instance.GetTileReservedBy(__instance.m_state.m_workPlacePosition, __instance.m_state.m_workPlaceFloorIndex) == __instance.m_entity)
            {
                MapScriptInterface.Instance.FreeTile(__instance.m_state.m_workPlacePosition, __instance.m_state.m_workPlaceFloorIndex);
            }
            if ((__instance.m_state.m_workDesk.GetEntity() != null) && (__instance.m_state.m_workDesk.GetEntity().m_state.m_workspaceOwnerDay == __instance.m_entity))
            {
                __instance.m_state.m_workDesk.GetEntity().m_state.m_workspaceOwnerDay = null;
            }
            if ((__instance.m_state.m_workDesk.GetEntity() != null) && (__instance.m_state.m_workDesk.GetEntity().m_state.m_workspaceOwnerNight == __instance.m_entity))
            {
                __instance.m_state.m_workDesk.GetEntity().m_state.m_workspaceOwnerNight = null;
            }
            
            __instance.ResetWorkChair();
            __instance.m_state.m_workDesk = null;
            __instance.m_state.m_workPlacePosition = Vector2i.ZERO_VECTOR;
            __instance.m_state.m_workPlaceFloorIndex = 0;

            if (resetRoom)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, reset home room");
                __instance.m_state.m_homeRoom = null;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.SetReserved))]
        public static bool SetReservedPrefix(string procedureLocID, Entity patient, EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, procedure {procedureLocID ?? "NULL"}, patient {patient?.Name ?? "NULL"}");

            __instance.m_state.m_reservedByPatient = patient;
            __instance.m_state.m_reservedForProcedureLocID = procedureLocID;

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.ShouldStartCommuting))]
        public static bool ShouldStartCommutingPrefix(EmployeeComponent __instance, ref bool __result)
        {
            // it will be very difficult if employee should start commuting when staff shifts are not "reasonable"
            // in such case, the original algorithm is used

            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_staffShiftsEqual[SettingsManager.Instance.m_viewSettings].m_value))
            {
                // allow original method to run
                return true;
            }

            // the staff day shift starts at least at 3h and at most 20h
            // each shift will be 12h

            GameDBSchedule shift = (__instance.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            // because ViewSettingsPatch.FixScheduleTimes is fixing all schedules in game,
            // then values in game are surely between 0 and 24

            // commute window is hour before shift starts and ends
            float startCommuteTime = shift.StartTime - 1f;      // 2 .. 19
            float endCommuteTime = shift.EndTime - 1f;          // 2 .. 19

            // if end commute time is before start commute time (like interval from 20 till 8),
            // it means that end commute time is over midnight
            bool overMidnight = (endCommuteTime < startCommuteTime);
            float dayTimeHours = DayTime.Instance.GetDayTimeHours();    // 0 .. <24 (always below 24)

            if ((!overMidnight) && (dayTimeHours >= startCommuteTime) && (dayTimeHours <= endCommuteTime)
                && (dayTimeHours > (shift.StartTime + __instance.m_state.m_commuteTime)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, commute time: {__instance.m_state.m_commuteTime.ToString(CultureInfo.InvariantCulture)} Shift start time: {shift.StartTime.ToString(CultureInfo.InvariantCulture)}");

                __result = true;
            }
            else if (overMidnight && ((dayTimeHours >= startCommuteTime) || (dayTimeHours <= endCommuteTime))
                && (dayTimeHours > (shift.StartTime + __instance.m_state.m_commuteTime)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, commute time: {__instance.m_state.m_commuteTime.ToString(CultureInfo.InvariantCulture)} Shift start time: {shift.StartTime.ToString(CultureInfo.InvariantCulture)}, over midnight");

                __result = true;
            }
            else
            {
                __result = false;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.SwitchDepartment))]
        public static bool SwitchDepartmentPrefix(Department department, EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching department from {__instance.m_state.m_department.GetEntity().GetDepartmentType().DatabaseID} to {department.GetDepartmentType().DatabaseID}");

            GameDBRoomType homeRoomType = __instance.GetHomeRoomType();

            if ((homeRoomType != null)
                && (
                    homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                    ))
            {
                // employee in training department, employee is in training workspace

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, reset training");

                __instance.m_state.m_trainingData.m_trainingRemainingHours = 0;
                __instance.m_state.m_trainingData.m_trainingSkillsToTrain.Clear();
            }


            __instance.ResetWorkspace(true);
            __instance.m_state.m_department.GetEntity().RemoveCharacter(__instance.m_entity);
            __instance.m_state.m_department = department;
            __instance.m_state.m_department.GetEntity().AddCharacter(__instance.m_entity);
            Hospital.Instance.ValidateDepartments();
            __instance.m_state.m_department.GetEntity().SetChiefDoctor(0, false);
            __instance.SwitchDressCodeColors(department, true);

            // go to common room
            if (__instance.m_entity.GetComponent<BehaviorDoctor>() != null)
            {
                BehaviorDoctor doctor = __instance.m_entity.GetComponent<BehaviorDoctor>();
                Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(doctor, RoomTypes.Vanilla.CommonRoom, doctor.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF);

                if (position != Vector3i.ZERO_VECTOR)
                {
                    __instance.m_entity.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                }
            }

            if (__instance.m_entity.GetComponent<BehaviorNurse>() != null)
            {
                BehaviorNurse nurse = __instance.m_entity.GetComponent<BehaviorNurse>();
                Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(nurse, RoomTypes.Vanilla.CommonRoom, nurse.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF);

                if (position != Vector3i.ZERO_VECTOR)
                {
                    __instance.m_entity.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                }
            }

            if (__instance.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                BehaviorLabSpecialist labSpecialist = __instance.m_entity.GetComponent<BehaviorLabSpecialist>();
                Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(labSpecialist, RoomTypes.Vanilla.CommonRoom, labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF);

                if (position != Vector3i.ZERO_VECTOR)
                {
                    __instance.m_entity.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                }
            }

            if (__instance.m_entity.GetComponent<BehaviorJanitor>() != null)
            {
                BehaviorJanitor janitor = __instance.m_entity.GetComponent<BehaviorJanitor>();
                Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(janitor, RoomTypes.Vanilla.CommonRoom, janitor.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF);

                if (position != Vector3i.ZERO_VECTOR)
                {
                    __instance.m_entity.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.ToggleTraining))]
        public static bool ToggleTrainingPrefix(Skill skill, EmployeeComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // home room is not set until the employee arrives to workplace, the original method would charge the training cost
            GameDBRoomType homeRoomType = WorkplaceHelper.GetWorkplaceRoomType(__instance);

            if ((homeRoomType != null)
                && (
                    homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace)
                    ))
            {
                // employee is in training department, employee is in training workspace or consultant room (free training in trainee room)

                if (__instance.m_state.m_trainingData.m_trainingSkillsToTrain.Contains(skill.m_gameDBSkill.Entry))
                {
                    if (__instance.m_state.m_trainingData.m_trainingSkillsToTrain.IndexOf(skill.m_gameDBSkill.Entry) == 0)
                    {
                        if (__instance.m_state.m_trainingData.m_trainingSkillsToTrain.Count != 1)
                        {
                            __instance.m_state.m_trainingData.m_trainingRemainingHours = 1;
                        }
                    }
                    __instance.m_state.m_trainingData.m_trainingSkillsToTrain.Remove(skill.m_gameDBSkill.Entry);
                }
                else
                {
                    if (__instance.m_state.m_trainingData.m_trainingSkillsToTrain.Count == 0)
                    {
                        __instance.m_state.m_trainingData.m_trainingRemainingHours = 1;
                    }

                    __instance.m_state.m_trainingData.m_trainingSkillsToTrain.Add(skill.m_gameDBSkill.Entry);
                    __instance.m_state.m_trainingData.m_trainingInitialSkillLevels.Put(skill.m_gameDBSkill.Entry, skill.m_level);
                }

                __instance.m_state.m_department.GetEntity().Validate();

                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EmployeeComponent), nameof(EmployeeComponent.UpdateTraining))]
        public static bool UpdateTrainingPrefix(ProcedureComponent procedureComponent, EmployeeComponent __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (procedureComponent.IsBusy())
            {
                if (procedureComponent.m_state.m_currentProcedureScript.GetEntity() is ProcedureScriptTraineeExam)
                {
                    // trainee is in exam, remember it (also after loading saved game)
                    EmployeeComponentPatch.m_traineesInExam.Add(__instance.m_entity);
                }
                else if (procedureComponent.m_state.m_currentProcedureScript.GetEntity() is ProcedureScriptTraineeConsultation)
                {
                    // trainee is in consultation, remember it (also after loading saved game)
                    EmployeeComponentPatch.m_traineesInConsultation.Add(__instance.m_entity);
                }

                __result = false;
                return false;
            }

            if (EmployeeComponentPatch.m_traineesInConsultation.Remove(__instance.m_entity))
            {
                // consultation finished (or interrupted), it replaces one training session without skill points,
                // the trainee continues with the next training session
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, consultation finished");

                __result = true;
                return false;
            }

            if (TraineeExamHelper.IsInActiveExam(__instance.m_entity))
            {
                // trainee's need procedure in exam break finished, the exam script takes the procedure slot back
                EmployeeComponentPatch.m_traineesInExam.Add(__instance.m_entity);

                __result = false;
                return false;
            }

            if (EmployeeComponentPatch.m_traineesInExam.Remove(__instance.m_entity))
            {
                // trainee exam finished, training session was already evaluated
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, trainee exam finished");

                __result = true;
                return false;
            }

            if (TraineeExamHelper.IsChiefWaitingForExam(__instance.m_entity))
            {
                // chief waits for trainee exam at workplace (no training session is running)
                if (TraineeExamHelper.IsChiefNeededForExam(__instance.m_entity) && (!TraineeExamHelper.IsNeededGoHome(__instance.m_entity)))
                {
                    if (!TraineeExamHelper.UpdateChiefWaitingForExam(__instance.m_entity))
                    {
                        __result = false;
                        return false;
                    }

                    // chief fulfills needs (handled by behavior after training is finished),
                    // then he/she waits again (see GoToTrainingPrefix)
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, chief stops waiting for trainee exam, fulfilling needs");

                    TraineeExamHelper.StopChiefWaitingForExam(__instance.m_entity);
                    __result = true;
                    return false;
                }

                // not needed anymore or going home, behavior continues (go home, needs, next training session)
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, chief stops waiting for trainee exam");

                TraineeExamHelper.StopChiefWaitingForExam(__instance.m_entity);
                __result = true;
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, training finished");

            GameDBRoomType homeRoomType = __instance.GetHomeRoomType();

            if ((homeRoomType != null)
                && (
                    homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace)
                    ))
            {
                // employee in training department, employee is in training workspace or consultant room
                bool consultant = homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace);
                __instance.m_state.m_trainingData.m_trainingRemainingHours = 0;

                EmployeeComponentPatch.EvaluateTrainingSession(__instance, 1f);

                if (consultant)
                {
                    // consultant trains only one session, then returns to workplace
                    // (pending trainee exam of consultant is taken at workplace, see StartTraineeExamAtWork)
                    ConsultantTrainingHelper.ClearTraining(__instance);

                    __result = true;
                    return false;
                }

                if (TraineeExamHelper.IsExamScheduled(__instance.m_entity))
                {
                    if (EmployeeComponentPatch.StartTraineeExam(procedureComponent, __instance))
                    {
                        // wait until exam is finished
                        __result = false;
                        return false;
                    }
                }

                __result = true;
                return false;
            }

            // employee not in training department
            // training was requested by player
            // return to original code
            return true;
        }

        /// <summary>
        /// Evaluates a training session of employee in training workspace or Consultant room of Training department:
        /// AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS x random 0 - 3 (x random 0 - supervisor's skill level) points
        /// are added to skills and as experience (see <see cref="AddTrainingPoints"/>).
        /// </summary>
        /// <param name="instance">Trained employee.</param>
        /// <param name="sessionFraction">Part of the session the employee studied (1 = whole session), the points are multiplied by it.</param>
        public static void EvaluateTrainingSession(EmployeeComponent instance, float sessionFraction)
        {
            float points = Tweakable.Mod.TrainingHourSkillPoints();
            points *= UnityEngine.Random.Range(0f, 3f);

            // interrupted session (e.g. consultant called to consultation) gives points for the elapsed part
            points *= UnityEngine.Mathf.Clamp01(sessionFraction);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, points {points.ToString(CultureInfo.InvariantCulture)}");

            if ((instance.m_state.m_supervisor != null)
                && (instance.m_state.m_supervisor.GetEntity() != null)
                && (instance.m_state.m_supervisor.GetEntity() != instance.m_entity))
            {
                // employee has chief (trainee can't be own chief)

                GLib.Entity chief = instance.m_state.m_supervisor.GetEntity();
                EmployeeComponent chiefEmployeeComponent = chief.GetComponent<EmployeeComponent>();
                BehaviorDoctor doctor = chief.GetComponent<BehaviorDoctor>();
                BehaviorJanitor janitor = chief.GetComponent<BehaviorJanitor>();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, chief {chief.Name}, doctor {doctor != null}, janitor {janitor != null}");

                if (janitor != null)
                {
                    // chief is janitor => janitor manager

                    Skill managementSkill = chiefEmployeeComponent.m_state.m_skillSet.GetSkill(Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER));

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, management skill level {(managementSkill?.m_level ?? 0f).ToString(CultureInfo.InvariantCulture)}");

                    if (managementSkill != null)
                    {
                        points *= UnityEngine.Random.Range(0f, managementSkill.m_level);
                    }

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, points {points.ToString(CultureInfo.InvariantCulture)}");
                }
                if (doctor != null)
                {
                    // chief is doctor

                    Skill medicineSkill = chiefEmployeeComponent.m_state.m_skillSet.GetSkill(Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE));

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, general medicine skill level {(medicineSkill?.m_level ?? 0f).ToString(CultureInfo.InvariantCulture)}");

                    if (medicineSkill != null)
                    {
                        points *= UnityEngine.Random.Range(0f, medicineSkill.m_level);
                    }

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, points {points.ToString(CultureInfo.InvariantCulture)}");
                }
            }

            EmployeeComponentPatch.AddTrainingPoints(instance, (int)points);
        }

        /// <summary>
        /// Adds training points of employee in training workspace or Consultant room (training session, trainee's consultation) to skills
        /// and the same points as experience:
        /// - skill selected by the player gets all points (with more selected skills one of them chosen randomly),
        /// - otherwise the skill tested in the next trainee exam gets AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT of points,
        ///   the rest is divided equally among other skills; skills on maximum level get nothing, their part goes to the remaining skills.
        /// </summary>
        public static void AddTrainingPoints(EmployeeComponent instance, int points)
        {
            // the tested skill is taken before experience points are added
            Skill selectedSkill = EmployeeComponentPatch.GetSelectedTrainedSkill(instance);

            if (selectedSkill != null)
            {
                EmployeeComponentPatch.AddTrainingSkillPoints(instance, selectedSkill, points);
            }
            else
            {
                List<Skill> skills = BehaviorPatch.GetSkillsToTrain(instance);
                int examLevel = ExamLevelHelper.GetNextExamLevel(instance);
                Skill examSkill = (examLevel > 0) ? ExamLevelHelper.GetExamSkill(instance, examLevel) : null;
                int remainingPoints = points;

                if ((examSkill != null) && skills.Remove(examSkill))
                {
                    int examSkillPoints = (skills.Count > 0)
                        ? UnityEngine.Mathf.RoundToInt(points * Tweakable.Mod.TrainingExamSkillPercent() / 100f)
                        : points;

                    remainingPoints -= examSkillPoints;
                    EmployeeComponentPatch.AddTrainingSkillPoints(instance, examSkill, examSkillPoints);
                }

                // points which cannot be divided equally go to random skills (one point each)
                while (skills.Count > 0)
                {
                    int index = UnityEngine.Random.Range(0, skills.Count);
                    int skillPoints = UnityEngine.Mathf.CeilToInt(remainingPoints / (float)skills.Count);

                    remainingPoints -= skillPoints;
                    EmployeeComponentPatch.AddTrainingSkillPoints(instance, skills[index], skillPoints);
                    skills.RemoveAt(index);
                }
            }

            // when level up is ready, trainee exam is pending (see AddExperiencePointsPrefix)
            instance.AddExperiencePoints(points);
        }

        /// <summary>
        /// Gets trained skill selected by the player, with more selected skills one of them is chosen randomly.
        /// </summary>
        /// <returns>The skill, or <c>null</c> when no skill is selected.</returns>
        private static Skill GetSelectedTrainedSkill(EmployeeComponent instance)
        {
            if (instance.m_state.m_trainingData.m_trainingSkillsToTrain.Count == 0)
            {
                return null;
            }

            return instance.m_state.m_skillSet.GetSkill(instance.m_state.m_trainingData.m_trainingSkillsToTrain[UnityEngine.Random.Range(0, instance.m_state.m_trainingData.m_trainingSkillsToTrain.Count)].Entry);
        }

        /// <summary>
        /// Adds points to trained skill; a skill which reached maximum level is removed from training.
        /// </summary>
        private static void AddTrainingSkillPoints(EmployeeComponent instance, Skill skill, int points)
        {
            if (points <= 0)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, skill {skill.m_gameDBSkill.Entry.DatabaseID}, points {points.ToString(CultureInfo.InvariantCulture)}");

            skill.AddPoints(points, instance.m_entity);

            if (skill.m_level >= Skills.SkillLevelMaximum)
            {
                // skill was trained to maximum level
                // remove skill from training

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training finished, skill {skill.m_gameDBSkill.Entry.DatabaseID} on maximum level, removing from training");

                NotificationManager.GetInstance().AddMessage(
                    instance.m_entity,
                    Notifications.Vanilla.NOTIF_TRAINING_FINISHED, 
                    StringTable.GetInstance().GetLocalizedText(skill.m_gameDBSkill.m_id.ToString(), new string[0]), 
                    string.Empty, 
                    string.Empty, 
                    0, 0, 0, 0, null, null);

                if (instance.m_state.m_trainingData.m_trainingSkillsToTrain.Contains(skill.m_gameDBSkill.Entry))
                {
                    instance.m_state.m_trainingData.m_trainingSkillsToTrain.Remove(skill.m_gameDBSkill.Entry);
                }
            }
        }

        // trainees, which are in trainee exam
        // not saved, it is restored by UpdateTrainingPrefix() while exam is running
        private static readonly HashSet<Entity> m_traineesInExam = new HashSet<Entity>();

        // trainees, which are in consultation with consultant
        // not saved, it is restored by UpdateTrainingPrefix() while consultation is running
        private static readonly HashSet<Entity> m_traineesInConsultation = new HashSet<Entity>();

        // level up applied after successful trainee exam (AddExperiencePoints runs the level up)
        private static bool m_applyingExamLevelUp = false;

        /// <summary>
        /// Level up (and new specialization) of all employees is applied after successful trainee exam,
        /// when the hospital has open Training department (otherwise nobody could take the exam).
        /// </summary>
        public static bool IsLevelUpAfterExam()
        {
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            return (trainingDepartment != null) && (!trainingDepartment.IsClosed());
        }

        /// <summary>
        /// Checks if the employee has enough points for the next exam level (level up, new specialization or virtual level), see <see cref="ExamLevelHelper"/>.
        /// </summary>
        public static bool IsLevelUpReady(EmployeeComponent instance)
        {
            return ExamLevelHelper.IsLevelUpReady(instance);
        }

        /// <summary>
        /// Applies the next exam level after successful trainee exam: real level up (the same way as without trainee exam, one level, with notification),
        /// first specialization of nurse, lab specialist or janitor (virtual level 2), or only exam level (virtual level 4).
        /// </summary>
        public static void ApplyExamLevelUp(EmployeeComponent instance, TraineeExamResult result)
        {
            if (!ExamLevelHelper.IsLevelUpReady(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, level up after trainee exam not ready");
                return;
            }

            int nextLevel = ExamLevelHelper.GetNextExamLevel(instance);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, exam level {nextLevel.ToString(CultureInfo.InvariantCulture)} after trainee exam, real level up {ExamLevelHelper.IsRealLevelUp(instance, nextLevel)}");

            ExamLevelHelper.SetExamLevel(instance, nextLevel, result);

            if (ExamLevelHelper.IsRealLevelUp(instance, nextLevel))
            {
                EmployeeComponentPatch.m_applyingExamLevelUp = true;
                try
                {
                    instance.AddExperiencePoints(0);
                }
                finally
                {
                    EmployeeComponentPatch.m_applyingExamLevelUp = false;
                }
            }
            else if (nextLevel == 2)
            {
                ExamLevelHelper.AddFirstSpecialization(instance);
            }

            TraineeExamRewardHelper.OnExamPassed(nextLevel);
        }

        /// <summary>
        /// Starts scheduled trainee exam of employee outside training department (not in training workplace), when the employee is free
        /// and Training department has an exam room. The employee leaves his/her patients (like going to training) and waits for exam committee at workplace.
        /// Employees in training workplace take the exam before the next training session (see <see cref="GoToTrainingPrefix"/>).
        /// </summary>
        /// <returns><c>true</c> when the exam was started, the caller switches the employee to training state.</returns>
        public static bool StartTraineeExamAtWork(EmployeeComponent instance, ProcedureComponent procedureComponent)
        {
            if ((instance == null) || (procedureComponent == null) || (!TraineeExamHelper.IsExamScheduled(instance.m_entity)))
            {
                return false;
            }

            if (ExamLevelHelper.IsStoppedByClinicLimit(instance))
            {
                // the exam was scheduled before the employee came to clinic (or before the limit), level up is not possible there
                TraineeExamHelper.ClearExamPending(instance.m_entity);
                return false;
            }

            GameDBRoomType homeRoomType = instance.GetHomeRoomType();
            if ((homeRoomType != null)
                && (homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)))
            {
                return false;
            }

            if (procedureComponent.IsBusy()
                || instance.IsFired()
                || TraineeExamHelper.IsChiefHeld(instance.m_entity)
                || (TraineeExamHelper.GetCommitteeExam(instance.m_entity) != null)
                || (!EmployeeComponentPatch.IsLevelUpAfterExam()))
            {
                return false;
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));
            if (!TraineeExamHelper.HasExamRoom(trainingDepartment))
            {
                // no exam room, employee keeps working
                return false;
            }

            // exam scheduled for this shift, the employee is reserved for the exam from the start of the shift (the first time he/she is free)
            // and waits at workplace for a free exam room and the committee (committee chiefs are held from the start of the shift too)
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, scheduled trainee exam, exam room found");

            EmployeeComponentPatch.ReleasePatients(instance.m_entity);

            return EmployeeComponentPatch.StartTraineeExam(procedureComponent, instance);
        }

        /// <summary>
        /// Releases patients of employee (doctor, nurse, lab specialist), when the employee goes to training or trainee exam.
        /// </summary>
        private static void ReleasePatients(Entity employee)
        {
            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();

            if (doctor != null)
            {
                doctor.CurrentPatient = null;
            }
            if (nurse != null)
            {
                nurse.CurrentPatient = null;
            }
            if (labSpecialist != null)
            {
                labSpecialist.CurrentPatient = null;
            }

            foreach (Entity entity in Hospital.Instance.m_characters)
            {
                BehaviorPatient patient = entity.GetComponent<BehaviorPatient>();
                if (patient == null)
                {
                    continue;
                }

                if ((doctor != null) && (patient.m_state.m_doctor == employee))
                {
                    patient.SetDoctor(null);
                }
                if ((nurse != null) && (patient.m_state.m_nurse == employee))
                {
                    patient.m_state.m_nurse = null;
                }
                if ((labSpecialist != null) && (patient.m_state.m_labSpecialist == employee))
                {
                    patient.m_state.m_labSpecialist = null;
                }
            }
        }

        private static bool StartTraineeExam(ProcedureComponent procedureComponent, EmployeeComponent instance)
        {
            GameDBProcedure traineeExam = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.TraineeExam);
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            if ((traineeExam == null) || (trainingDepartment == null))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam procedure or training department not found");
                return false;
            }

            // the exam is always started, if no exam room is available, the trainee waits in exam script
            procedureComponent.StartProcedure(traineeExam, instance.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);
            EmployeeComponentPatch.m_traineesInExam.Add(instance.m_entity);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam started");
            return true;
        }
    }
}
