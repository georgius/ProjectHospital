using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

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
        /// Gets description of the way of the character to the object for debug output: floor of the character and walking distance.
        /// </summary>
        public static string GetDistanceDescription(Entity character, TileObject tileObject)
        {
            if (tileObject == null)
            {
                return "NULL";
            }

            WalkComponent walkComponent = character.GetComponent<WalkComponent>();
            float distance = GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), tileObject.GetFloorIndex(), tileObject.m_state.m_position, AccessRights.STAFF_ONLY);

            return $"from floor {walkComponent.GetFloorIndex()}, distance {distance.ToString(CultureInfo.InvariantCulture)}";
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

        /// <summary>
        /// Finds a free place where the employee fulfills the hunger need.
        /// Staff lunch: cafeteria, then common room of own departments (see <see cref="GetOwnDepartments"/>), then any common room.
        /// Otherwise the closest food (vending machine, water dispenser, snack in cafeteria) of any department.
        /// Places on the same floor are always preferred, then places on the closest floor.
        /// Meal counter or fridge can be in use, it is blocked only for a short time and the employee waits for it in the room.
        /// </summary>
        /// <returns>The object, or <c>null</c> when there is no free reachable place.</returns>
        public static TileObject FindFood(Entity employee, GameDBProcedure procedure, Department department, AccessRights accessRights)
        {
            string tag = procedure.RequiredEquipment.First().Tag;
            List<Department> departments = Hospital.Instance.m_departments.Where(d => !d.IsClosed()).ToList();

            if (procedure.ProcedureScript != nameof(ProcedureScriptStaffLunch))
            {
                return NeedsHelper.FindClosestObject(employee, tag, departments, accessRights, null, true);
            }

            TileObject mealCounter = NeedsHelper.FindClosestObject(employee, tag, departments, accessRights, new string[] { Tags.Vanilla.Cafeteria }, false);

            if ((mealCounter != null)
                && (!NeedsHelper.IsAnyObject(MapScriptInterface.Instance.GetRoomAt(mealCounter.m_state.m_position, mealCounter.GetFloorIndex()), Tags.Vanilla.Sitting, false)))
            {
                // no chair in cafeteria, the lunch would be cancelled there again and again
                mealCounter = null;
            }

            return mealCounter
                ?? NeedsHelper.FindClosestObject(employee, tag, NeedsHelper.GetOwnDepartments(employee, department), accessRights, procedure.RequiredRoomTags, false)
                ?? NeedsHelper.FindClosestObject(employee, tag, departments, accessRights, procedure.RequiredRoomTags, false);
        }

        /// <summary>
        /// Finds the closest reachable object of the departments, on the closest floor.
        /// </summary>
        /// <param name="roomTags">The object has to be in a room with any of these tags, <c>null</c> for objects anywhere (also outside of rooms).</param>
        /// <param name="onlyFree">The object must not be used or reserved by anybody.</param>
        private static TileObject FindClosestObject(Entity character, string tag, List<Department> departments, AccessRights accessRights, string[] roomTags, bool onlyFree)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();
            Vector2i position = walkComponent.GetCurrentTile();
            int floorIndex = walkComponent.GetFloorIndex();

            // the closest object of each department is on the closest floor
            return departments
                .Where(d => d != null)
                .Select(d => MapScriptInterface.Instance.FindClosestObjectWithTag(position, floorIndex, d, tag, accessRights, roomTags, false, onlyFree))
                .Where(o => o != null)
                .GroupBy(o => Math.Abs(o.GetFloorIndex() - floorIndex))
                .OrderBy(g => g.Key)
                .Select(g => g
                    .Select(o => new
                    {
                        Object = o,
                        Distance = GridMap.GetInstance().GetDistance(floorIndex, position, o.GetFloorIndex(), o.m_state.m_position, accessRights)
                    })
                    .Where(o => o.Distance >= 0f)
                    .OrderBy(o => o.Distance)
                    .Select(o => o.Object)
                    .FirstOrDefault())
                .FirstOrDefault(o => o != null);
        }

        /// <summary>
        /// Checks if the character pays for the food outside of staff lunch: vending machines and everything in cafeteria. Water is free.
        /// </summary>
        public static bool IsPaidFood(TileObject tileObject)
        {
            return tileObject.HasTag(Tags.Vanilla.Vending) || (tileObject.HasTag(Tags.Vanilla.Juice) && NeedsHelper.IsCafeteria(MapScriptInterface.Instance.GetRoomAt(tileObject.m_state.m_position, tileObject.GetFloorIndex())));
        }

        /// <summary>
        /// Gets the department which receives the payment for the food: administrative department for cafeteria,
        /// otherwise the department where the object is placed.
        /// </summary>
        public static Department GetFoodPaymentDepartment(TileObject tileObject)
        {
            return NeedsHelper.GetFoodPaymentDepartment(MapScriptInterface.Instance.GetRoomAt(tileObject.m_state.m_position, tileObject.GetFloorIndex()))
                ?? tileObject.m_state.m_department.GetEntity();
        }

        /// <summary>
        /// Gets the department which receives the payment for the food in the room: administrative department for cafeteria,
        /// otherwise department of the room.
        /// </summary>
        /// <returns>The department, or <c>null</c> when there is no room.</returns>
        public static Department GetFoodPaymentDepartment(Room room)
        {
            Department administrative = NeedsHelper.IsCafeteria(room)
                ? MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.AdministrativeDepartment))
                : null;

            return administrative ?? room?.m_roomPersistentData.m_department.GetEntity();
        }

        /// <summary>
        /// Checks if any working object with the tag in the room is used by somebody, so it makes sense to wait for it.
        /// </summary>
        public static bool IsAnyObjectInUse(Room room, string tag)
        {
            return NeedsHelper.IsAnyObject(room, tag, true);
        }

        private static bool IsAnyObject(Room room, string tag, bool onlyInUse)
        {
            if (room == null)
            {
                return false;
            }

            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (!room.IsPositionInRoom(new Vector2i(i, j)))
                    {
                        continue;
                    }

                    foreach (TileObject tileObject in floor.m_tileObjects[i, j].GetAllObjects())
                    {
                        if ((tileObject != null) && tileObject.HasTag(tag) && (!tileObject.IsBroken()) && tileObject.IsValid()
                            && ((!onlyInUse) || (tileObject.User != null) || (tileObject.Owner != null)))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsCafeteria(Room room)
        {
            return (room != null) && room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Vanilla.Cafeteria);
        }
    }
}
