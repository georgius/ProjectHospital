using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(Behavior))]
    public static class BehaviorPatch
    {
        /// <summary>
        /// Skills of employee (qualifications and specializations), which are not on maximum level.
        /// </summary>
        public static List<Skill> GetSkillsToTrain(EmployeeComponent employeeComponent)
        {
            List<Skill> skills = new List<Skill>();

            if (employeeComponent.m_state.m_skillSet.m_qualifications != null)
            {
                foreach (var skill in employeeComponent.m_state.m_skillSet.m_qualifications)
                {
                    if (skill.m_level < Skills.SkillLevelMaximum)
                    {
                        skills.Add(skill);
                    }
                }
            }
            if (employeeComponent.m_state.m_skillSet.m_specialization1 != null)
            {
                if (employeeComponent.m_state.m_skillSet.m_specialization1.m_level < Skills.SkillLevelMaximum)
                {
                    skills.Add(employeeComponent.m_state.m_skillSet.m_specialization1);
                }
            }
            if (employeeComponent.m_state.m_skillSet.m_specialization2 != null)
            {
                if (employeeComponent.m_state.m_skillSet.m_specialization2.m_level < Skills.SkillLevelMaximum)
                {
                    skills.Add(employeeComponent.m_state.m_skillSet.m_specialization2);
                }
            }

            return skills;
        }


        // lab specialist or doctor with a stretcher or wheelchair walks same as a nurse, nurses and paramedics have own methods

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Behavior), nameof(Behavior.GetLookAheadDistance))]
        public static void GetLookAheadDistancePostfix(Behavior __instance, ref int __result)
        {
            if (ViewSettingsPatch.m_enabled && RadiologyTransferHelper.IsPushing(__instance))
            {
                __result = 3;
            }
        }

        // tired employee does not walk slowly with a patient
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Behavior), nameof(Behavior.GetSpeedModifier))]
        public static void GetSpeedModifierPostfix(Behavior __instance, ref float __result)
        {
            if (ViewSettingsPatch.m_enabled && RadiologyTransferHelper.IsPushing(__instance))
            {
                PerkSet perkSet = __instance.GetComponent<PerkComponent>().m_perkSet;

                __result = perkSet.HasPerk(Perks.Vanilla.SlowWalker) ? 0.8f : (perkSet.HasPerk(Perks.Vanilla.FastWalker) ? 1.2f : 1f);
            }
        }

        public static bool ReceiveMessage(Message message, Behavior instance, bool patient)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (message.m_messageID == Messages.BLADDER_REDUCED)
            {
                instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Bladder).ReduceRandomized(message.m_mainParameter, instance.GetComponent<MoodComponent>());

                return false;
            }

            if (message.m_messageID == Messages.HUNGER_REDUCED)
            {
                instance.GetComponent<MoodComponent>().GetNeed(patient ? Needs.Vanilla.HungerPatient : Needs.Vanilla.HungerStaff).ReduceRandomized(message.m_mainParameter, instance.GetComponent<MoodComponent>());

                return false;
            }

            if (message.m_messageID == Messages.BOREDOM_REDUCED)
            {
                instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Boredom).ReduceRandomized(message.m_mainParameter, instance.GetComponent<MoodComponent>());

                return false;
            }

            if (message.m_messageID == Messages.REST_REDUCED)
            {
                instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest).ReduceRandomized(message.m_mainParameter, instance.GetComponent<MoodComponent>());

                return false;
            }

            return true;
        }
    }
}
