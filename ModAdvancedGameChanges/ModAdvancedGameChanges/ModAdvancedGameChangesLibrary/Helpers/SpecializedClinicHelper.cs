using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Clinics of specialized departments when all patients go through emergency (option <see cref="ViewSettingsPatch.m_patientsThroughEmergency"/>):
    /// they have no reception and no waiting room, their patients wait in the waiting room of emergency.
    /// </summary>
    public static class SpecializedClinicHelper
    {
        /// <summary>
        /// Checks whether the department is a specialized department with clinic (not emergency, radiology, laboratories, ...).
        /// </summary>
        public static bool IsSpecializedClinic(GameDBDepartment department)
        {
            return (department != null)
                && (department != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency))
                && (!department.NoClinic)
                && (!department.NoDiagnoses)
                && (department.RequiredRoomsClinic != null)
                && department.RequiredRoomsClinic.Any(r => r.RoomDatabaseEntryRef?.Entry?.AcceptsOutpatients ?? false);
        }

        /// <summary>
        /// Removes reception and waiting room from all specialized departments (including DLCs and other mods).
        /// </summary>
        public static void RemoveReceptionsAndWaitingRooms()
        {
            List<GameDBRoomType> roomTypes = new List<GameDBRoomType>()
            {
                Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.Reception),
                Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom)
            };

            foreach (GameDBDepartment department in Database.Instance.GetEntries<GameDBDepartment>().Where(SpecializedClinicHelper.IsSpecializedClinic))
            {
                DepartmentLaboratoriesHelper.RemoveRoomTypes(department, roomTypes);

                Debug.Log(MethodBase.GetCurrentMethod(), $"Department {department.DatabaseID}, removed reception and waiting room, patients wait in emergency");
            }
        }

        /// <summary>
        /// Checks whether emergency has a waiting room which can be used by patients of specialized departments.
        /// </summary>
        public static bool HasEmergencyWaitingRoom()
        {
            Department emergency = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));

            return (emergency != null) && (emergency.GetRoomCountWithEquipment(RoomTypes.Vanilla.WaitingRoom) > 0);
        }
    }
}
