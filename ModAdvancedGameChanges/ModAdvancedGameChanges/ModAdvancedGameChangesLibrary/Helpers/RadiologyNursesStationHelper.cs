using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Optional nurses station in radiology. Vanilla does not allow nurses in radiology (hiring, change of department).
    /// </summary>
    public static class RadiologyNursesStationHelper
    {
        public static bool IsRadiology(GameDBDepartment departmentType)
        {
            return ViewSettingsPatch.m_enabled
                && (departmentType != null)
                && (departmentType == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));
        }

        public static bool IsRadiologyNursesStation(Room room)
        {
            return (room != null)
                && (room.m_roomPersistentData.m_roomType.Entry == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.NursesStation))
                && RadiologyNursesStationHelper.IsRadiology(room.m_roomPersistentData.m_department.GetEntity()?.GetDepartmentType());
        }

        /// <summary>
        /// Adds missing candidates for nurses, same as vanilla in other departments.
        /// </summary>
        public static void GenerateNurses(AvailableCharacters availableCharacters, GameDBDepartment departmentType)
        {
            bool lowestLevel = ViewSettingsPatch.m_forceEmployeeLowestHireLevel[SettingsManager.Instance.m_viewSettings].m_value;
            int count = SettingsManager.Instance.m_gameSettings.m_numberOfCharactersForHire;

            for (int i = availableCharacters.m_availableNormalNurses.Count; i < count; i++)
            {
                Entity nurse = LopitalEntityFactory.CreateCharacterNurse(
                    null, Vector2i.ZERO_VECTOR, Levels.Nurses.NursingIntern, lowestLevel ? Levels.Nurses.NursingIntern : 4, null, null);
                EmployeeComponent employee = nurse.GetComponent<EmployeeComponent>();

                employee.m_state.m_hiredForDepartment = departmentType;
                employee.m_state.m_hiredLevel = employee.m_state.m_level;
                employee.m_state.m_hiredSalaryRandomization = UnityEngine.Random.Range(0f, 1f);
                employee.m_state.m_employeeType = LopitalTypes.CharacterNurse;

                availableCharacters.m_availableNormalNurses.Add(nurse);
                PortraitManager.Instance.CreatePortraitSlot(nurse);
            }
        }

        public static int GetNurseCount(Department department, Shift shift)
        {
            return department.m_departmentPersistentData.m_nurses
                .Select(n => n.GetEntity()?.GetComponent<EmployeeComponent>())
                .Count(e => (e != null) && (e.m_state.m_shift == shift) && (!e.IsFired()));
        }
    }
}
