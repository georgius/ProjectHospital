using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(CharacterPanelStatisticsPanelController))]
    public static class CharacterPanelStatisticsPanelControllerPatch
    {
        /// <summary>
        /// Doctors of Training department (trainees, consultants, chief) have no patients: the character panel shows
        /// the none sign in "Last 20 patients" (rating) and "Previous day" (statistic), the same as vanilla for nurses, lab specialists and janitors.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelStatisticsPanelController), nameof(CharacterPanelStatisticsPanelController.UpdateData))]
        public static bool UpdateDataPrefix(Entity employee, CharacterPanelStatisticsPanelController __instance, ref EntityIDPointer<Entity> ___m_employee)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = employee?.GetComponent<EmployeeComponent>();
            Department department = (employeeComponent != null) ? employeeComponent.m_state.m_department.GetEntity() : null;

            if ((employee?.GetComponent<BehaviorDoctor>() == null)
                || (department == null)
                || (department.GetDepartmentType() != Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment)))
            {
                // allow original method to run
                return true;
            }

            __instance.CallMethod("HideStatistics");
            ___m_employee = employee;

            return false;
        }
    }
}
