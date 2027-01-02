using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using UnityEngine;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(HiringPanelController))]
    public static class HiringPanelControllerPatch
    {
        /// <summary>
        /// Vanilla hides all types of nurses in departments without diagnoses. Radiology can have a nurses station.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(HiringPanelController), nameof(HiringPanelController.SortNurseButtons))]
        public static void SortNurseButtonsPostfix(List<GameObject> ___m_nurseCharacters)
        {
            Department department = Hospital.Instance.m_activeDepartment.GetEntity();
            TileObject workspace = HiringManager.Instance.m_workspace.GetEntity();

            if ((workspace == null)
                || (!RadiologyNursesStationHelper.IsRadiology(department.GetDepartmentType()))
                || (!RadiologyNursesStationHelper.IsRadiologyNursesStation(MapScriptInterface.Instance.GetRoomAt(workspace.GetDefaultUseTile(), workspace.GetFloorIndex()))))
            {
                return;
            }

            ___m_nurseCharacters[0].SetActive(true);
            ___m_nurseCharacters[0].GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            // games saved before have no candidates
            HiringManager.Instance.GenerateAvailableCharacters(
                HiringManager.Instance.m_availableCharacters[department.GetDepartmentType()], department.GetDepartmentType(), LopitalTypes.CharacterNurse, false);
        }

        /// <summary>
        /// Vanilla does not count nurses of departments without hospitalization.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HiringPanelController), nameof(HiringPanelController.SetupNurseNumbers))]
        public static void SetupNurseNumbersPrefix(bool dayShift, ref int nurseHired)
        {
            Department department = Hospital.Instance.m_activeDepartment.GetEntity();

            if (RadiologyNursesStationHelper.IsRadiology(department.GetDepartmentType()))
            {
                nurseHired = RadiologyNursesStationHelper.GetNurseCount(department, dayShift ? Shift.DAY : Shift.NIGHT);
            }
        }
    }
}
