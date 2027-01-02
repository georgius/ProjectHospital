using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModAdvancedGameChanges
{
    /// <summary>
    /// Trainee room and consultant room (room type with <see cref="Tags.Mod.TraineeWorkspace"/> or <see cref="Tags.Mod.ConsultantWorkspace"/> tag) have workspaces of doctors, nurses, lab specialists and janitors.
    /// Vanilla logistics gives each desk one staff type by the first workspace tag of the room (doctor), so:
    /// - the type of an empty desk (hired staff type, role icon) is switched by right click on the desk, an occupied desk shows its owner's type,
    /// - the assign button of a desk lists department employees of the staff type shown on the desk in the shift,
    /// - a desk accepts any employee selected for a workspace (the desk type follows the selected employee).
    /// The switched desk type is not saved (after loading saved game an empty desk shows doctor or the type of the other shift's owner).
    /// </summary>
    [HarmonyPatch(typeof(LogisticsWorkspacePanelController))]
    public static class LogisticsWorkspacePanelControllerPatch
    {
        // Vanilla CheckWorkspaceRules (assigning and hiring) allows only one employee per shift in a room that accepts outpatients
        // or in a radiology room tagged lab_specialist_workspace:
        //   if ((entry.AcceptsOutpatients || (department == DPT_RADIOLOGY && roomType.HasTag("lab_specialist_workspace"))) && room.GetEmployeeCount(shift) > num)
        // The radiology on-call room has a workspace for each lab specialist.
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.CheckWorkspaceRules))]
        public static IEnumerable<CodeInstruction> CheckWorkspaceRulesTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return RadiologyOnCallRoomHelper.SkipRadiologyOnCallRoomInSingleEmployeeCheck(instructions, "LogisticsWorkspacePanelController.CheckWorkspaceRules");
        }

        /// <summary>
        /// Hospitalization of radiology is always locked, vanilla refuses employees in its nurses station.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.CheckWorkspaceRules))]
        public static void CheckWorkspaceRulesPrefix(Room room, out bool __state)
        {
            __state = RadiologyNursesStationHelper.IsRadiologyNursesStation(room)
                && room.m_roomPersistentData.m_department.GetEntity().m_departmentPersistentData.m_hospitalizationLocked;

            if (__state)
            {
                room.m_roomPersistentData.m_department.GetEntity().m_departmentPersistentData.m_hospitalizationLocked = false;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.CheckWorkspaceRules))]
        public static void CheckWorkspaceRulesPostfix(Room room, bool __state)
        {
            if (__state)
            {
                room.m_roomPersistentData.m_department.GetEntity().m_departmentPersistentData.m_hospitalizationLocked = true;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.Init))]
        public static bool InitPrefix(ref DisplayedCharacterType characterType, TileObject tileObject)
        {
            if (ViewSettingsPatch.m_enabled && TraineeRoomHelper.IsTraineeDesk(tileObject))
            {
                characterType = TraineeRoomHelper.GetDeskType(tileObject);
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.Init))]
        public static void InitPostfix(TileObject tileObject, LogisticsWorkspacePanelController __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!TraineeRoomHelper.IsTraineeDesk(tileObject)))
            {
                return;
            }

            TraineeRoomHelper.AddDeskTypeSwitch(__instance, __instance.m_button, tileObject, Shift.DAY);
            TraineeRoomHelper.AddDeskTypeSwitch(__instance, __instance.m_buttonNight, tileObject, Shift.NIGHT);
        }

        /// <summary>
        /// Vanilla sets the staff type of the assign button only once, when the panel is created, but the desk type can be changed later
        /// (right click, other owner), so the opened list of employees is updated to the current type.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogisticsWorkspacePanelController), nameof(LogisticsWorkspacePanelController.SetButton))]
        public static void SetButtonPostfix(GameObject button, TileObject tileObject, Shift shift, LogisticsWorkspacePanelController __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (button == null) || (!TraineeRoomHelper.IsTraineeDesk(tileObject)))
            {
                return;
            }

            // the field is set directly, SetOnClickedDelegate() logs a warning when the delegate is replaced
            var buttonDelegate = new PrivateFieldAccessHelper<IconButtonController, IconButtonController.IconButtonOnClickDelegate>("m_iconButtonOnClickDelegate", button.GetComponent<IconButtonController>());
            IconButtonController.IconButtonOnClickDelegate vanillaDelegate = buttonDelegate.Field;

            buttonDelegate.Field = delegate
            {
                vanillaDelegate();
                LogisticsWorkspacePanelControllerPatch.UpdateSelectCharactersPanel(__instance, tileObject, shift);
            };
        }

        private static void UpdateSelectCharactersPanel(LogisticsWorkspacePanelController panel, TileObject desk, Shift shift)
        {
            GameObject selectCharactersPanel = LogisticsWorkspacePanelControllerPatch.m_selectCharactersPanelField.GetValue(panel) as GameObject;

            if ((selectCharactersPanel == null) || (!selectCharactersPanel.activeSelf) || (selectCharactersPanel.transform.parent != panel.transform))
            {
                // vanilla did not open the list (workspace rules, employee is being hired)
                return;
            }

            // the list and the selection must use the same single staff type:
            // the selected index is index in department employees of the type (not in all employees)
            DisplayedCharacterType type = TraineeRoomHelper.GetDeskType(desk, shift);

            SelectCharacterFloatingController controller = selectCharactersPanel.GetComponent<SelectCharacterFloatingController>();
            controller.m_characterType = type;
            controller.SetOnClickedDelegate(index =>
            {
                var characterSelected = LogisticsWorkspacePanelControllerPatch.m_delegateCharacterSelectedField.GetValue(panel) as LogisticsWorkspacePanelController.WorkspaceCharacterSelectedDelegate;

                return (characterSelected != null) && characterSelected(index, type, shift);
            });
            controller.CreateButtons();
        }

        private static readonly FieldInfo m_selectCharactersPanelField = AccessTools.Field(typeof(LogisticsWorkspacePanelController), "m_selectCharactersPanel");
        private static readonly FieldInfo m_delegateCharacterSelectedField = AccessTools.Field(typeof(LogisticsWorkspacePanelController), "m_delegateCharacterSelected");
    }

    [HarmonyPatch(typeof(LogisticsUIController))]
    public static class LogisticsUIControllerPatch
    {
        // free employee goes to the new workplace at once, also when he/she is without work because of the room
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(LogisticsUIController), "ManageWorkplace")]
        public static IEnumerable<CodeInstruction> ManageWorkplaceTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return OnCallRoomHelper.ReplaceIsFree(instructions, 4, "LogisticsUIController.ManageWorkplace");
        }

        private static readonly FieldInfo m_workspacePanelsField = AccessTools.Field(typeof(LogisticsUIController), "m_workspacePanels");

        /// <summary>
        /// Updates staff type of trainee room desks: the type of the employee selecting a workspace (the desk accepts him/her),
        /// otherwise the desk type (switched by right click or the type of the owner). The role icon of an empty desk is updated
        /// in the next update (the panels are refreshed each update).
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogisticsUIController), nameof(LogisticsUIController.UpdateWorkspacePanels))]
        public static void UpdateWorkspacePanelsPostfix(LogisticsUIController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            Dictionary<Entity, GameObject> panels = LogisticsUIControllerPatch.m_workspacePanelsField?.GetValue(__instance) as Dictionary<Entity, GameObject>;
            if (panels == null)
            {
                return;
            }

            Entity selecting = (__instance.m_characterSelectingWorkspace != null) ? __instance.m_characterSelectingWorkspace.GetEntity() : null;
            DisplayedCharacterType? selectingType = TraineeRoomHelper.GetCharacterType(selecting);

            foreach (KeyValuePair<Entity, GameObject> pair in panels)
            {
                TileObject desk = pair.Key as TileObject;
                LogisticsWorkspacePanelController panel = (pair.Value != null) ? pair.Value.GetComponent<LogisticsWorkspacePanelController>() : null;

                if ((desk == null) || (panel == null) || (!TraineeRoomHelper.IsTraineeDesk(desk)))
                {
                    continue;
                }

                panel.m_characterType = selectingType ?? TraineeRoomHelper.GetDeskType(desk);
            }
        }
    }

    /// <summary>
    /// Switches staff type of an empty trainee room desk by right click.
    /// </summary>
    public class TraineeDeskTypeSwitch : MonoBehaviour, IPointerClickHandler
    {
        public LogisticsWorkspacePanelController m_panel;
        public TileObject m_desk;
        public Shift m_shift;

        public void OnPointerClick(PointerEventData eventData)
        {
            if ((!ViewSettingsPatch.m_enabled) || (eventData.button != PointerEventData.InputButton.Right) || (this.m_panel == null) || (this.m_desk == null))
            {
                return;
            }

            if (this.m_desk.GetWorkspaceOwner(this.m_shift) != null)
            {
                // occupied desk shows its owner's type
                UISoundManager.sm_instance.PlaySoundEvent("SFX_UI_FORBIDDEN", 1f);
                return;
            }

            DisplayedCharacterType type = TraineeRoomHelper.SwitchDeskType(this.m_desk);
            this.m_panel.m_characterType = type;

            UISoundManager.sm_instance.PlaySoundEvent("SFX_UI_BEEP", 1f);
        }
    }

    public static class TraineeRoomHelper
    {
        /// <summary>
        /// Staff types of trainee room desks switched by the player, not saved.
        /// </summary>
        private static readonly Dictionary<TileObject, DisplayedCharacterType> m_deskTypes = new Dictionary<TileObject, DisplayedCharacterType>();

        private static readonly DisplayedCharacterType[] DeskTypes = new DisplayedCharacterType[]
        {
            DisplayedCharacterType.DOCTOR,
            DisplayedCharacterType.NURSE,
            DisplayedCharacterType.LAB_SPECIALIST,
            DisplayedCharacterType.JANITOR
        };

        public static bool IsTraineeDesk(TileObject desk)
        {
            if ((desk == null) || (MapScriptInterface.Instance == null))
            {
                return false;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(desk.m_state.m_position, desk.GetFloorIndex());

            return (room != null)
                && (room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.TraineeWorkspace)
                    || room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.ConsultantWorkspace));
        }

        public static DisplayedCharacterType? GetCharacterType(Entity employee)
        {
            if (employee == null)
            {
                return null;
            }

            if (employee.GetComponent<BehaviorDoctor>() != null)
            {
                return DisplayedCharacterType.DOCTOR;
            }

            if (employee.GetComponent<BehaviorNurse>() != null)
            {
                return DisplayedCharacterType.NURSE;
            }

            if (employee.GetComponent<BehaviorLabSpecialist>() != null)
            {
                return DisplayedCharacterType.LAB_SPECIALIST;
            }

            if (employee.GetComponent<BehaviorJanitor>() != null)
            {
                return DisplayedCharacterType.JANITOR;
            }

            return null;
        }

        /// <summary>
        /// Gets staff type of the desk: switched by the player, otherwise the type of the day or night owner, otherwise doctor.
        /// </summary>
        public static DisplayedCharacterType GetDeskType(TileObject desk)
        {
            DisplayedCharacterType type;
            if (TraineeRoomHelper.m_deskTypes.TryGetValue(desk, out type))
            {
                return type;
            }

            return TraineeRoomHelper.GetCharacterType(desk.GetWorkspaceOwner(Shift.DAY))
                ?? TraineeRoomHelper.GetCharacterType(desk.GetWorkspaceOwner(Shift.NIGHT))
                ?? DisplayedCharacterType.DOCTOR;
        }

        /// <summary>
        /// Gets staff type shown on the desk in the shift: the type of the owner, or the type of the empty desk.
        /// </summary>
        public static DisplayedCharacterType GetDeskType(TileObject desk, Shift shift)
        {
            return TraineeRoomHelper.GetCharacterType(desk.GetWorkspaceOwner(shift)) ?? TraineeRoomHelper.GetDeskType(desk);
        }

        /// <summary>
        /// Switches the desk to the next staff type (doctor, nurse, lab specialist, janitor).
        /// </summary>
        public static DisplayedCharacterType SwitchDeskType(TileObject desk)
        {
            int index = System.Array.IndexOf(TraineeRoomHelper.DeskTypes, TraineeRoomHelper.GetDeskType(desk));
            DisplayedCharacterType type = TraineeRoomHelper.DeskTypes[(index + 1) % TraineeRoomHelper.DeskTypes.Length];

            TraineeRoomHelper.m_deskTypes[desk] = type;
            return type;
        }

        public static void AddDeskTypeSwitch(LogisticsWorkspacePanelController panel, GameObject button, TileObject desk, Shift shift)
        {
            if (button == null)
            {
                return;
            }

            // Unity objects must not be compared with ??
            TraineeDeskTypeSwitch deskTypeSwitch = button.GetComponent<TraineeDeskTypeSwitch>();
            if (deskTypeSwitch == null)
            {
                deskTypeSwitch = button.AddComponent<TraineeDeskTypeSwitch>();
            }
            deskTypeSwitch.m_panel = panel;
            deskTypeSwitch.m_desk = desk;
            deskTypeSwitch.m_shift = shift;
        }
    }
}
