using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Helpers
{
    public static class NeedsHelper
    {
        /// <summary>
        /// Checks if the employee has a critical need (any need at least AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL),
        /// such employee is not free for patients and fulfills the need as soon as he/she is idle.
        /// </summary>
        public static bool HasCriticalNeed(Entity employee)
        {
            MoodComponent moodComponent = employee?.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return false;
            }

            foreach (Need need in moodComponent.m_state.m_needs)
            {
                if (need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets description of the object for debug output: object, room, department of the room and floor.
        /// </summary>
        public static string GetPlaceDescription(TileObject tileObject)
        {
            if (tileObject == null)
            {
                return "NULL";
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(tileObject.m_state.m_position, tileObject.GetFloorIndex());
            Department department = (room != null) ? room.m_roomPersistentData.m_department.GetEntity() : tileObject.m_state.m_department.GetEntity();

            return $"object {tileObject.m_state.m_gameDBObject.Entry?.DatabaseID.ToString() ?? "NULL"}, room {room?.m_roomPersistentData.m_roomType.Entry.DatabaseID.ToString() ?? "NULL"}, department {department?.GetDepartmentType().DatabaseID.ToString() ?? "NULL"}, floor {tileObject.GetFloorIndex()}";
        }

        /// <summary>
        /// Gets departments whose rooms and objects are preferred as own by the character: the specified department and also emergency
        /// for employees working in clinic office of specialized department, when patients of the department wait in emergency
        /// (their offices are in the area of emergency, the rest of their department can be far away). The closer one is used.
        /// </summary>
        /// <param name="department">The department of the character. Another department (e.g. in trainee exam) is not extended.</param>
        public static List<Department> GetOwnDepartments(Entity character, Department department)
        {
            List<Department> result = new List<Department>() { department };
            EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null)
                || (department == null)
                || (employeeComponent.m_state.m_department.GetEntity() != department)
                || (!SpecializedClinicHelper.IsWaitingInEmergency(department)))
            {
                return result;
            }

            Room homeRoom = employeeComponent.m_state.m_homeRoom.GetEntity();

            if ((homeRoom == null)
                || (!homeRoom.m_roomPersistentData.m_roomType.Entry.AcceptsOutpatients)
                || (homeRoom.m_roomPersistentData.m_department.GetEntity() != department))
            {
                return result;
            }

            Department emergency = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));

            if ((emergency != null) && (!emergency.IsClosed()))
            {
                result.Add(emergency);
            }

            return result;
        }
    }
}
