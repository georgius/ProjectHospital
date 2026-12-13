using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using UnityEngine;

namespace ModAdvancedGameChanges
{
    /// <summary>
    /// Consultant specialization (SKILL_*_SPEC_CONSULTANT) can be selected as first specialization by doctors, nurses, lab specialists and janitors.
    /// Vanilla lists first specializations of doctors from departments and fixed lists for other staff types, the consultant one is appended.
    /// </summary>
    [HarmonyPatch(typeof(SelectSpecializationFloatingController))]
    public static class SelectSpecializationFloatingControllerPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SelectSpecializationFloatingController), nameof(SelectSpecializationFloatingController.CreateButtons))]
        public static void CreateButtonsPostfix(SelectSpecializationFloatingController __instance, List<GameObject> ___m_selectSpecializationButtons)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            DisplayedSpecializationLevel level = __instance.m_specializationLevel;
            if ((level != DisplayedSpecializationLevel.DOCTOR_FIRST)
                && (level != DisplayedSpecializationLevel.NURSE)
                && (level != DisplayedSpecializationLevel.LAB_SPECIALIST)
                && (level != DisplayedSpecializationLevel.JANITOR))
            {
                // doctor's second specialization: consultant is first specialization only
                return;
            }

            Entity character = (__instance.m_character != null) ? __instance.m_character.GetEntity() : null;
            if ((character == null) || (___m_selectSpecializationButtons.Count == 0))
            {
                // vanilla shows nothing (e.g. no department), consultant is not offered either
                return;
            }

            GameDBSkill consultantSkill = ConsultantSkillHelper.GetConsultantSkill(character);
            if (consultantSkill == null)
            {
                return;
            }

            int index = ___m_selectSpecializationButtons.Count;

            __instance.CallMethod("CreateSpecializationSelectionButton", index, consultantSkill);
            ___m_selectSpecializationButtons[index].SetActive(true);

            // same width as vanilla: 22 + buttons * 88
            __instance.gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2((float)(22 + ___m_selectSpecializationButtons.Count * SelectSpecializationFloatingController.SPACING), (float)SelectSpecializationFloatingController.HEIGHT);
        }
    }
}
