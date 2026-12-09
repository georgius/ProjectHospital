using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(CharacterPanelSkillPanelController))]
    public static class CharacterPanelSkillPanelControllerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingEnabled")]
        public static bool IsTrainingEnabledPrefix(CharacterPanelSkillPanelController __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingRoomAvailable")]
        public static bool IsTrainingRoomAvailablePrefix(CharacterPanelSkillPanelController __instance, EntityIDPointer<Entity> ___m_character, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // employees in training workplace study only in trainee room of Training department,
            // other employees only in classroom of Administrative department (see EmployeeComponentPatch.GoToTrainingPrefix)
            string department = CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(___m_character.GetEntity())
                ? Departments.Mod.TrainingDepartment
                : Departments.Vanilla.AdministrativeDepartment;

            __result = MapScriptInterface.Instance.FindValidRoomWithTags(
                new string[] { Tags.Vanilla.Classroom },
                MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(department))) != null;

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingRoomFree")]
        public static bool IsTrainingRoomFreePrefix(Entity employee, CharacterPanelSkillPanelController __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            GameDBProcedure staffTraining = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffTraining);
            // same rooms as in IsTrainingRoomAvailablePrefix
            Department department = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(
                CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(employee)
                    ? Departments.Mod.TrainingDepartment
                    : Departments.Vanilla.AdministrativeDepartment));

            __result = employee.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(staffTraining, employee, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE;

            return false;
        }

        private static bool IsInTrainingWorkplace(Entity employee)
        {
            EmployeeComponent employeeComponent = employee?.GetComponent<EmployeeComponent>();
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            return (homeRoomType != null)
                && (homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace));
        }
    }
}
