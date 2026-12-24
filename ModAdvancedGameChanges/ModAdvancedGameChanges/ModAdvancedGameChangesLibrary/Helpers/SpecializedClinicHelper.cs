using GLib;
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

        /// <summary>
        /// Checks whether patients of the department wait in emergency.
        /// </summary>
        public static bool IsWaitingInEmergency(Department department)
        {
            return ViewSettingsPatch.m_patientsThroughEmergency[SettingsManager.Instance.m_viewSettings].m_value
                && SpecializedClinicHelper.IsSpecializedClinic(department?.GetDepartmentType());
        }

        /// <summary>
        /// Gets the department in which the patient waits for doctor: emergency for patients of specialized departments, otherwise the patient's department.
        /// </summary>
        public static Department GetWaitingDepartment(BehaviorPatient patient)
        {
            Department department = patient.m_state.m_department.GetEntity();

            return SpecializedClinicHelper.IsWaitingInEmergency(department)
                ? MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency))
                : department;
        }

        /// <summary>
        /// Finds a reception for the patient. Receptions of specialized departments (built before) are not used.
        /// </summary>
        public static Room FindReception(BehaviorPatient patient)
        {
            Department department = patient.m_state.m_department.GetEntity();

            return SpecializedClinicHelper.IsWaitingInEmergency(department)
                ? null
                : MapScriptInterface.Instance.FindValidRoomWithType(Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.Reception), department);
        }

        /// <summary>
        /// Finds a valid waiting room for the patient. Patients of specialized departments get the least full waiting room of emergency,
        /// waiting rooms of their departments (built before) are not used.
        /// </summary>
        public static Room FindWaitingRoom(BehaviorPatient patient)
        {
            GameDBRoomType waitingRoomType = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);
            Department department = SpecializedClinicHelper.GetWaitingDepartment(patient);

            if (department == null)
            {
                return null;
            }

            if (department == patient.m_state.m_department.GetEntity())
            {
                return MapScriptInterface.Instance.FindValidRoomWithType(waitingRoomType, department);
            }

            return MapScriptInterface.Instance.FindValidRoomsWithType(waitingRoomType, department)
                .OrderBy(r => (float)r.m_roomPersistentData.m_characterQueue.Count / System.Math.Max(1, r.m_roomPersistentData.m_chairCount))
                .FirstOrDefault();
        }

        /// <summary>
        /// Checks whether the patient in waiting room is on turn. Patients of more departments wait in emergency, each department has its own turn:
        /// the patient is on turn when no patient of the same department is before him/her in the queue. In other waiting rooms the first patient is on turn.
        /// </summary>
        public static bool IsOnTurn(BehaviorPatient patient)
        {
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();

            if (ViewSettingsPatch.m_patientsThroughEmergency[SettingsManager.Instance.m_viewSettings].m_value
                && (waitingRoom.m_roomPersistentData.m_department.GetEntity()?.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency)))
            {
                Department department = patient.m_state.m_department.GetEntity();

                foreach (EntityIDPointer<Entity> character in waitingRoom.m_roomPersistentData.m_characterQueue)
                {
                    Entity entity = character.GetEntity();

                    if (entity == patient.m_entity)
                    {
                        return true;
                    }

                    if (entity?.GetComponent<BehaviorPatient>()?.m_state.m_department.GetEntity() == department)
                    {
                        return false;
                    }
                }
            }

            return waitingRoom.IsCharactersTurn(patient.m_entity);
        }

        /// <summary>
        /// Finds the closest free clinic doctor for the patient in waiting room. Patients of specialized departments wait in emergency,
        /// so any clinic doctor of the department can call them. Vanilla (used for the other patients) allows only doctors with office near the waiting room.
        /// </summary>
        public static Entity FindFreeDoctor(BehaviorPatient patient)
        {
            Department department = patient.m_state.m_department.GetEntity();
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            Vector2i position = walkComponent.GetCurrentTile();
            int floorIndex = walkComponent.GetFloorIndex();
            GameDBEmployeeRole role = Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Diagnostics);

            if ((!ViewSettingsPatch.m_patientsThroughEmergency[SettingsManager.Instance.m_viewSettings].m_value)
                || (!SpecializedClinicHelper.IsSpecializedClinic(department.GetDepartmentType())))
            {
                return MapScriptInterface.Instance.FindClosestFreeDoctorWithQualification(
                    null, department, patient.m_state.m_waitingRoom.GetEntity(), position, floorIndex, null, patient.m_entity, role);
            }

            return department.m_departmentPersistentData.m_doctors
                .Select(d => d.GetEntity())
                .Where(d => SpecializedClinicHelper.IsFreeClinicDoctor(d, patient.m_entity, role))
                .OrderBy(d => System.Math.Abs(d.GetComponent<WalkComponent>().GetFloorIndex() - floorIndex))
                .ThenBy(d => (d.GetComponent<WalkComponent>().GetCurrentTile() - position).LengthSquared())
                .FirstOrDefault();
        }

        public static bool IsFreeClinicDoctor(Entity doctor, Entity patient)
        {
            return SpecializedClinicHelper.IsFreeClinicDoctor(doctor, patient, Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Diagnostics));
        }

        /// <summary>
        /// Same conditions as in vanilla, but the doctor has to work in a clinic office (not in an inpatient office or on-call room).
        /// </summary>
        private static bool IsFreeClinicDoctor(Entity doctor, Entity patient, GameDBEmployeeRole role)
        {
            EmployeeComponent employeeComponent = doctor?.GetComponent<EmployeeComponent>();
            Room homeRoom = employeeComponent?.m_state.m_homeRoom.GetEntity();

            return (homeRoom != null)
                && homeRoom.m_roomPersistentData.m_roomType.Entry.AcceptsOutpatients
                && (homeRoom.m_roomPersistentData.m_valid == RoomValidity.OK)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (employeeComponent.m_state.m_skillSet != null)
                && employeeComponent.HasRole(role)
                && (!employeeComponent.IsFired())
                && (!employeeComponent.ShouldGoToTraining())
                && doctor.GetComponent<BehaviorDoctor>().IsFree(patient);
        }
    }
}
