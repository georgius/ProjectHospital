using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Text;
using UnityEngine;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(PersonalInfoPanelController))]
    public static class PersonalInfoPanelControllerPatch
    {
        /// <summary>
        /// Adds the reason why the trainee exam is not planned (not enough skill) as the last line of employee's satisfaction tooltip.
        /// The line is calculated, it is not a satisfaction modifier (texts of modifiers have no parameters).
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PersonalInfoPanelController), nameof(PersonalInfoPanelController.ShowSatisfactionTooltip))]
        public static bool ShowSatisfactionTooltipPrefix(Entity character)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            string examText = TraineeExamHelper.GetNotEnoughSkillText(character);
            if (examText == null)
            {
                // nothing to add, allow original method to run
                return true;
            }

            MoodComponent moodComponent = character.GetComponent<MoodComponent>();
            StringBuilder stringBuilder = new StringBuilder();

            foreach (GameDBPointer<GameDBSatisfactionModifier> modifier in moodComponent.m_state.m_satisfactionModifiers)
            {
                stringBuilder.Append(StringTable.GetInstance().GetLocalizedText(modifier.Entry));
                stringBuilder.Append(moodComponent.GetSingleModifierSatisfaction(modifier));
                stringBuilder.Append("\n");
            }

            stringBuilder.Append(examText);

            // the same as original method
            TooltipManager.Instance.GetTooltip<TooltipTextList>().GetComponent<TooltipTextList>().UpdateData(
                StringTable.GetInstance().GetLocalizedText("NEED_SATISFACTION", new string[0]),
                StringTable.GetInstance().GetLocalizedText("NEED_SATISFACTION_DESC", new string[0]),
                stringBuilder.ToString(),
                200,
                TextAnchor.UpperCenter);

            return false;
        }
    }
}
