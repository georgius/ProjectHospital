using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using UnityEngine;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController))]
    public static class DepartmentManagementLogisticsHybridControllerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), "UpdateClinicStaffSegments")]
        public static bool UpdateClinicStaffSegmentsPrefix(Department department, DepartmentManagementLogisticsHybridController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            GameDBDepartment trainingDepartment = Database.Instance.GetEntry<GameDBDepartment>(Constants.Departments.Mod.TrainingDepartment);
            if ((trainingDepartment != null) && (department.m_departmentPersistentData.m_departmentType.Entry == trainingDepartment))
            {
                var m_staffClinicSegmentDoctorsHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentDoctors", __instance);
                var m_staffClinicSegmentReceptionistHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentReceptionist", __instance);
                var m_staffClinicSegmentLabHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentLab", __instance);
                var m_staffClinicSegmentJanitorHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentJanitor", __instance);

                m_staffClinicSegmentDoctorsHelper.Field.SetActive(true);
                m_staffClinicSegmentReceptionistHelper.Field.SetActive(true);
                m_staffClinicSegmentLabHelper.Field.SetActive(true);
                m_staffClinicSegmentJanitorHelper.Field.SetActive(true);

                m_staffClinicSegmentDoctorsHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                m_staffClinicSegmentReceptionistHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);
                m_staffClinicSegmentLabHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -65f, 0f);
                m_staffClinicSegmentJanitorHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -90f, 0f);

                m_staffClinicSegmentDoctorsHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.DOCTORS, new string[0]),
                        department.m_departmentPersistentData.m_doctors.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                        IconManager.ICON_DOCTOR_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentDoctorsHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.DOCTOR, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_DOCTOR_DESCRIPTION, new string[0]),
                            IconManager.ICON_DOCTOR_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentReceptionistHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.NURSES, new string[0]),
                        department.m_departmentPersistentData.m_nurses.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                        IconManager.ICON_NURSE_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentReceptionistHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.NURSE, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_NURSE_DESCRIPTION, new string[0]),
                            IconManager.ICON_NURSE_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentLabHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_TECHNOLOGISTS, new string[0]),
                        department.m_departmentPersistentData.m_labSpecialists.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                        IconManager.ICON_TECHNOLOGIST_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentLabHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_TECHNOLOGIST, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_LAB_SPECIALIST_DESCRIPTION, new string[0]),
                            IconManager.Instance.GetIcon(IconManager.ICON_TECHNOLOGIST_MANAGEMENT - 5),
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentJanitorHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITORS, new string[0]),
                        department.m_departmentPersistentData.m_civilianEmployees.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                        IconManager.ICON_JANITOR_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentJanitorHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_JANITOR_DESCRIPTION, new string[0]),
                            IconManager.ICON_JANITOR_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                return false;
            }

            if (ViewSettingsPatch.m_labEmployeeBiochemistry[SettingsManager.Instance.m_viewSettings].m_value)
            {
                GameDBDepartment mediacalLaboratoriesDepartment = Database.Instance.GetEntry<GameDBDepartment>(Constants.Departments.Vanilla.MedicalLaboratories);
                if ((mediacalLaboratoriesDepartment != null) && (department.m_departmentPersistentData.m_departmentType.Entry == mediacalLaboratoriesDepartment))
                {
                    var m_staffClinicSegmentDoctorsHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentDoctors", __instance);
                    var m_staffClinicSegmentReceptionistHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentReceptionist", __instance);
                    var m_staffClinicSegmentLabHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentLab", __instance);
                    var m_staffClinicSegmentJanitorHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentJanitor", __instance);

                    m_staffClinicSegmentDoctorsHelper.Field.SetActive(false);
                    m_staffClinicSegmentReceptionistHelper.Field.SetActive(false);
                    m_staffClinicSegmentLabHelper.Field.SetActive(true);
                    m_staffClinicSegmentJanitorHelper.Field.SetActive(true);

                    //m_staffClinicSegmentDoctorsHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                    //m_staffClinicSegmentReceptionistHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);
                    m_staffClinicSegmentLabHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                    m_staffClinicSegmentJanitorHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);

                    m_staffClinicSegmentLabHelper.Field
                        .GetComponent<SegmentItemIconTextTextIconController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY, new string[0]),
                            department.m_departmentPersistentData.m_labSpecialists.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                            Icons.ICON_BIOCHEMISTRY_MANAGEMENT,
                            UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                    if (m_staffClinicSegmentLabHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                    {
                        TooltipManager.Instance
                            .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                            .UpdateData(
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY, new string[0]),
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY_DESCRIPTION, new string[0]),
                                IconManager.Instance.GetIcon(Icons.ICON_BIOCHEMISTRY_MANAGEMENT - 5),
                                TextAnchor.UpperLeft);
                    }

                    m_staffClinicSegmentJanitorHelper.Field
                        .GetComponent<SegmentItemIconTextTextIconController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITORS, new string[0]),
                            department.m_departmentPersistentData.m_civilianEmployees.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY).Count().ToString(),
                            IconManager.ICON_JANITOR_MANAGEMENT,
                            UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                    if (m_staffClinicSegmentJanitorHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                    {
                        TooltipManager.Instance
                            .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                            .UpdateData(
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR, new string[0]),
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR_DESCRIPTION, new string[0]),
                                IconManager.ICON_JANITOR_MANAGEMENT - 5,
                                TextAnchor.UpperLeft);
                    }

                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), "UpdateClinicStaffSegmentsNight")]
        public static bool UpdateClinicStaffSegmentsNightPrefix(Department department, DepartmentManagementLogisticsHybridController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

                GameDBDepartment trainingDepartment = Database.Instance.GetEntry<GameDBDepartment>(Constants.Departments.Mod.TrainingDepartment);
            if ((trainingDepartment != null) && (department.m_departmentPersistentData.m_departmentType.Entry == trainingDepartment))
            {
                var m_staffClinicSegmentDoctorsNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentDoctorsNight", __instance);
                var m_staffClinicSegmentReceptionistNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentReceptionistNight", __instance);
                var m_staffClinicSegmentLabNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentLabNight", __instance);
                var m_staffClinicSegmentJanitorNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentJanitorNight", __instance);

                m_staffClinicSegmentDoctorsNightHelper.Field.SetActive(true);
                m_staffClinicSegmentReceptionistNightHelper.Field.SetActive(true);
                m_staffClinicSegmentLabNightHelper.Field.SetActive(true);
                m_staffClinicSegmentJanitorNightHelper.Field.SetActive(true);

                m_staffClinicSegmentDoctorsNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                m_staffClinicSegmentReceptionistNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);
                m_staffClinicSegmentLabNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -65f, 0f);
                m_staffClinicSegmentJanitorNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -90f, 0f);

                m_staffClinicSegmentDoctorsNightHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.DOCTORS, new string[0]),
                        department.m_departmentPersistentData.m_doctors.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                        IconManager.ICON_DOCTOR_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentDoctorsNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.DOCTOR, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_DOCTOR_DESCRIPTION, new string[0]),
                            IconManager.ICON_DOCTOR_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentReceptionistNightHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.NURSES, new string[0]),
                        department.m_departmentPersistentData.m_nurses.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                        IconManager.ICON_NURSE_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentReceptionistNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.NURSE, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_NURSE_DESCRIPTION, new string[0]),
                            IconManager.ICON_NURSE_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentLabNightHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_TECHNOLOGISTS, new string[0]),
                        department.m_departmentPersistentData.m_labSpecialists.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                        IconManager.ICON_TECHNOLOGIST_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentLabNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_TECHNOLOGIST, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_LAB_SPECIALIST_DESCRIPTION, new string[0]),
                            IconManager.Instance.GetIcon(IconManager.ICON_TECHNOLOGIST_MANAGEMENT - 5),
                            TextAnchor.UpperLeft);
                }

                m_staffClinicSegmentJanitorNightHelper.Field
                    .GetComponent<SegmentItemIconTextTextIconController>()
                    .UpdateData(
                        StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITORS, new string[0]),
                        department.m_departmentPersistentData.m_civilianEmployees.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                        IconManager.ICON_JANITOR_MANAGEMENT,
                        UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                if (m_staffClinicSegmentJanitorNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance
                        .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR, new string[0]),
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Mod.AGC_JANITOR_DESCRIPTION, new string[0]),
                            IconManager.ICON_JANITOR_MANAGEMENT - 5,
                            TextAnchor.UpperLeft);
                }

                return false;
            }

            if (ViewSettingsPatch.m_labEmployeeBiochemistry[SettingsManager.Instance.m_viewSettings].m_value)
            {
                GameDBDepartment mediacalLaboratoriesDepartment = Database.Instance.GetEntry<GameDBDepartment>(Constants.Departments.Vanilla.MedicalLaboratories);
                if ((mediacalLaboratoriesDepartment != null) && (department.m_departmentPersistentData.m_departmentType.Entry == mediacalLaboratoriesDepartment))
                {
                    var m_staffClinicSegmentDoctorsNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentDoctorsNight", __instance);
                    var m_staffClinicSegmentReceptionistNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentReceptionistNight", __instance);
                    var m_staffClinicSegmentLabNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentLabNight", __instance);
                    var m_staffClinicSegmentJanitorNightHelper = new PrivateFieldAccessHelper<DepartmentManagementLogisticsHybridController, GameObject>("m_staffClinicSegmentJanitorNight", __instance);

                    m_staffClinicSegmentDoctorsNightHelper.Field.SetActive(false);
                    m_staffClinicSegmentReceptionistNightHelper.Field.SetActive(false);
                    m_staffClinicSegmentLabNightHelper.Field.SetActive(true);
                    m_staffClinicSegmentJanitorNightHelper.Field.SetActive(true);

                    //m_staffClinicSegmentDoctorsNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                    //m_staffClinicSegmentReceptionistNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);
                    m_staffClinicSegmentLabNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -15f, 0f);
                    m_staffClinicSegmentJanitorNightHelper.Field.GetComponent<RectTransform>().anchoredPosition = new Vector3(40f, -40f, 0f);

                    m_staffClinicSegmentLabNightHelper.Field
                        .GetComponent<SegmentItemIconTextTextIconController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY, new string[0]),
                            department.m_departmentPersistentData.m_labSpecialists.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                            Icons.ICON_BIOCHEMISTRY_MANAGEMENT,
                            UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                    if (m_staffClinicSegmentLabNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                    {
                        TooltipManager.Instance
                            .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                            .UpdateData(
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY, new string[0]),
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.LAB_BIOCHEMISTRY_DESCRIPTION, new string[0]),
                                IconManager.Instance.GetIcon(Icons.ICON_BIOCHEMISTRY_MANAGEMENT - 5),
                                TextAnchor.UpperLeft);
                    }

                    m_staffClinicSegmentJanitorNightHelper.Field
                        .GetComponent<SegmentItemIconTextTextIconController>()
                        .UpdateData(
                            StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITORS, new string[0]),
                            department.m_departmentPersistentData.m_civilianEmployees.Where(n => n.GetEntity().GetComponent<EmployeeComponent>().m_state.m_shift == Shift.NIGHT).Count().ToString(),
                            IconManager.ICON_JANITOR_MANAGEMENT,
                            UISettings.Instance.EXAMINATION_COLOR_SUCCESSFUL);
                    if (m_staffClinicSegmentJanitorNightHelper.Field.GetComponentInChildren<HoverTooltipDelay>().ShouldShowToolTip())
                    {
                        TooltipManager.Instance
                            .GetTooltipComponent<TooltipHeadingIconSmallTextController>()
                            .UpdateData(
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR, new string[0]),
                                StringTable.GetInstance().GetLocalizedText(Constants.Localizations.Vanilla.JANITOR_DESCRIPTION, new string[0]),
                                IconManager.ICON_JANITOR_MANAGEMENT - 5,
                                TextAnchor.UpperLeft);
                    }

                    return false;
                }
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), nameof(DepartmentManagementLogisticsHybridController.UpdateCertaintyUI))]
        public static bool UpdateCertaintyUIPrefix(DepartmentManagementLogisticsHybridController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Department activeDepartment = Hospital.Instance.GetActiveDepartment();
            if (activeDepartment.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                __instance.m_certaintyNotAvailable.SetActive(true);
                __instance.m_buttonCertaintyLow.SetActive(false);
                __instance.m_buttonCertaintyMedium.SetActive(false);
                __instance.m_buttonCertaintyHigh.SetActive(false);
                __instance.m_textCertainty.SetActive(false);

                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), "UpdateLayout")]
        public static bool UpdateLayoutPrefix(Department department, DepartmentManagementLogisticsHybridController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (department.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                __instance.m_panelClinic.SetActive(true);
                __instance.m_panelRight.SetActive(false);
                __instance.m_panelStatistics.SetActive(true);
                __instance.m_panelStatistics.GetComponent<RectTransform>().anchoredPosition = new Vector2(__instance.m_panelStatistics.GetComponent<RectTransform>().anchoredPosition.x, -508f);
                __instance.m_panelBottom.GetComponent<RectTransform>().anchoredPosition = new Vector2(__instance.m_panelBottom.GetComponent<RectTransform>().anchoredPosition.x, -638f);
                __instance.GetComponent<RectTransform>().sizeDelta = new Vector2(241f, 672f);

                return false;
            }

            return true;
        }

        // Vanilla CreateRoomButton places clinic room buttons in a grid of 4 rows (26 px) x 2 columns (115 px), and the panel
        // is only wide enough for 2 columns, so a department with more than 8 clinic rooms overflows to the right.
        // For such a department the grid gets more rows, and everything below it in the logistics panel moves down.
        private const int VanillaClinicRoomRows = 4;
        private const float RoomButtonRowHeight = 26f;
        private const float RoomButtonColumnWidth = 115f;

        // Prefab layout of the ClinicPanel children (by name) and of the ClinicPanel itself, captured before the first change.
        private static Dictionary<string, Vector2> s_clinicPanelOriginalPositions;
        private static Dictionary<string, Vector2> s_clinicPanelOriginalSizes;
        private static Vector2 s_clinicPanelOriginalSize;

        public static int GetClinicRoomRows(GameDBDepartment departmentType)
        {
            // NoClinic is not checked: radiology is NoClinic and NoDiagnoses, and vanilla UpdateLayout still shows its clinic panel
            if (!ViewSettingsPatch.m_enabled || (departmentType == null) || (departmentType.RequiredRoomsClinic == null))
            {
                return VanillaClinicRoomRows;
            }

            // same rooms as in CreateRoomButtons
            int count = departmentType.RequiredRoomsClinic.Count(r => !r.RoomDatabaseEntryRef.Entry.Hidden);

            return Mathf.Max(VanillaClinicRoomRows, (count + 1) / 2);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), "UpdateLayout")]
        public static void UpdateLayoutPostfix(Department department, DepartmentManagementLogisticsHybridController __instance)
        {
            // Runs also with the mod disabled (rows are vanilla then), so that a layout changed before is restored.
            GameDBDepartment departmentType = department.GetDepartmentType();
            // vanilla UpdateLayout (or UpdateLayoutPrefix) has just decided whether the clinic panel is shown
            float delta = __instance.m_panelClinic.activeSelf
                ? (GetClinicRoomRows(departmentType) - VanillaClinicRoomRows) * RoomButtonRowHeight
                : 0f;

            if ((delta == 0f) && (s_clinicPanelOriginalPositions == null))
            {
                // nothing changed so far, prefab layout is intact
                return;
            }

            RectTransform clinicPanel = __instance.m_panelClinic.GetComponent<RectTransform>();
            RectTransform roomPanel = __instance.m_roomPanelClinic.GetComponent<RectTransform>();
            RectTransform roomsLockedText = __instance.m_roomsLockedClinicText.GetComponent<RectTransform>();

            if (s_clinicPanelOriginalPositions == null)
            {
                s_clinicPanelOriginalPositions = new Dictionary<string, Vector2>();
                s_clinicPanelOriginalSizes = new Dictionary<string, Vector2>();
                s_clinicPanelOriginalSize = clinicPanel.sizeDelta;

                foreach (Transform child in clinicPanel)
                {
                    RectTransform rect = child as RectTransform;
                    if ((rect != null) && !s_clinicPanelOriginalPositions.ContainsKey(rect.name))
                    {
                        s_clinicPanelOriginalPositions.Add(rect.name, rect.anchoredPosition);
                        s_clinicPanelOriginalSizes.Add(rect.name, rect.sizeDelta);
                    }
                }
            }

            if (!s_clinicPanelOriginalPositions.ContainsKey(roomPanel.name))
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"clinic room panel {roomPanel.name} not found in clinic panel, layout not changed");
                return;
            }

            // room panel has its pivot at the top
            float roomPanelBottom = s_clinicPanelOriginalPositions[roomPanel.name].y - s_clinicPanelOriginalSizes[roomPanel.name].y;

            // ClinicPanel has its pivot at the top, so it grows down
            clinicPanel.sizeDelta = new Vector2(s_clinicPanelOriginalSize.x, s_clinicPanelOriginalSize.y + delta);

            foreach (Transform child in clinicPanel)
            {
                RectTransform rect = child as RectTransform;
                Vector2 position;

                if ((rect == null) || !s_clinicPanelOriginalPositions.TryGetValue(rect.name, out position))
                {
                    continue;
                }

                Vector2 size = s_clinicPanelOriginalSizes[rect.name];
                float anchorY = rect.anchorMin.y;

                // children anchored below the top of ClinicPanel move with its growing height; compensate to keep them in place
                float y = position.y + (1f - anchorY) * delta;

                if ((rect == roomPanel) || (rect == roomsLockedText))
                {
                    // pivot at the top: grows down
                    rect.sizeDelta = new Vector2(size.x, size.y + delta);
                }
                else if (position.y + (anchorY - 1f) * s_clinicPanelOriginalSize.y < roomPanelBottom)
                {
                    // shared rooms, staff, separator, ... below the room grid
                    y -= delta;
                }

                rect.anchoredPosition = new Vector2(position.x, y);
            }

            if (delta == 0f)
            {
                return;
            }

            // Vanilla UpdateLayout (or UpdateLayoutPrefix) set these absolutely just before.
            // Its NoDiagnoses branch leaves the hidden statistics panel where it was, so don't move it there.
            if (!departmentType.NoDiagnoses || (departmentType == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment)))
            {
                RectTransform statistics = __instance.m_panelStatistics.GetComponent<RectTransform>();
                statistics.anchoredPosition = new Vector2(statistics.anchoredPosition.x, statistics.anchoredPosition.y - delta);
            }

            RectTransform bottom = __instance.m_panelBottom.GetComponent<RectTransform>();
            bottom.anchoredPosition = new Vector2(bottom.anchoredPosition.x, bottom.anchoredPosition.y - delta);

            RectTransform panel = __instance.GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, panel.sizeDelta.y + delta);
        }

        // Places the clinic room buttons into the grid with more rows (see UpdateLayoutPostfix).
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), nameof(DepartmentManagementLogisticsHybridController.CreateRoomButtons))]
        public static void CreateRoomButtonsPostfix(bool clinic, bool shared, List<GameObject> ___m_roomButtons)
        {
            if (!ViewSettingsPatch.m_enabled || !clinic || shared)
            {
                return;
            }

            int rows = GetClinicRoomRows(Hospital.Instance.m_activeDepartment.GetEntity().GetDepartmentType());
            if (rows == VanillaClinicRoomRows)
            {
                return;
            }

            for (int i = 0; i < ___m_roomButtons.Count; i++)
            {
                // same formula as vanilla CreateRoomButton, with more rows
                ___m_roomButtons[i].GetComponent<RectTransform>().anchoredPosition = new Vector3(
                    50f + (i / rows) * RoomButtonColumnWidth,
                    -18f - (i % rows) * RoomButtonRowHeight,
                    1000f);
            }
        }

        // Original Update() starts with:
        //   this.m_panelStatistics.SetActive(!activeDepartment...m_departmentType.Entry.NoDiagnoses);
        // Re-enabling the panel afterwards (postfix) toggles it every frame, which fires OnDisable/OnEnable on its children.
        // SelectCharacterFloatingController.OnEnable() recreates its buttons, so the chief doctor popup was rebuilt every frame
        // and clicks never registered. Instead, replace that single NoDiagnoses read, so the panel is never deactivated.
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), nameof(DepartmentManagementLogisticsHybridController.Update))]
        public static IEnumerable<CodeInstruction> UpdateTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(DepartmentManagementLogisticsHybridController), "m_panelStatistics")))
                .ThrowIfInvalid("DepartmentManagementLogisticsHybridController.Update: m_panelStatistics load not found")
                .MatchStartForward(new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(GameDBDepartment), nameof(GameDBDepartment.NoDiagnoses))))
                .ThrowIfInvalid("DepartmentManagementLogisticsHybridController.Update: NoDiagnoses getter not found")
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DepartmentManagementLogisticsHybridControllerPatch), nameof(ShouldHideStatisticsPanel))))
                .InstructionEnumeration();
        }

        // Replaces GameDBDepartment.NoDiagnoses in the m_panelStatistics.SetActive(...) call; same stack signature (GameDBDepartment -> bool).
        public static bool ShouldHideStatisticsPanel(GameDBDepartment departmentType)
        {
            if (ViewSettingsPatch.m_enabled
                && (departmentType == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment)))
            {
                return false;
            }

            return departmentType.NoDiagnoses;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DepartmentManagementLogisticsHybridController), "UpdateValidity")]
        public static bool UpdateValidityPrefix(Department department, DepartmentManagementLogisticsHybridController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (department.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                __instance.m_validityIconClinicStaff.GetComponent<IconController>().SetIcon(IconManager.ICON_CHECKED);
                __instance.m_validityIconClinicRooms.GetComponent<IconController>().SetIcon((!department.m_departmentPersistentData.m_departmentValidity.m_outpatientRooms) ? IconManager.ICON_WARNING_RED : IconManager.ICON_CHECKED);
                __instance.m_validityIconDepartment.GetComponent<IconController>().SetIcon((!department.m_departmentPersistentData.m_departmentValidity.m_outpatientRooms) ? IconManager.ICON_WARNING_RED : IconManager.ICON_CHECKED);

                if (__instance.m_validityIconClinicStaff.GetComponent<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    TooltipManager.Instance.GetTooltipComponent<TooltipText>().SetText(Tooltips.Vanilla.TOOLTIP_MANAGEMENT_OK, null);
                }

                if (__instance.m_validityIconClinicRooms.GetComponent<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    if (department.m_departmentPersistentData.m_departmentValidity.m_outpatientRooms)
                    {
                        TooltipManager.Instance.GetTooltipComponent<TooltipText>().SetText(Tooltips.Vanilla.TOOLTIP_MANAGEMENT_OK, null);
                    }
                    else
                    {
                        TooltipManager.Instance.GetTooltipComponent<TooltipText>().SetText(Tooltips.Vanilla.TOOLTIP_MANAGEMENT_MISSING_ROOMS, null);
                    }
                }

                if (__instance.m_validityIconDepartment.GetComponent<HoverTooltipDelay>().ShouldShowToolTip())
                {
                    if (department.m_departmentPersistentData.m_departmentValidity.m_outpatientRooms)
                    {
                        TooltipManager.Instance.GetTooltipComponent<TooltipText>().SetText(Tooltips.Vanilla.TOOLTIP_MANAGEMENT_OK, null);
                    }
                    else
                    {
                        TooltipManager.Instance.GetTooltipComponent<TooltipText>().SetText(Tooltips.Vanilla.TOOLTIP_MANAGEMENT_MISSING_ROOMS, null);
                    }
                }

                return false;
            }

            return true;
        }
    }
}
