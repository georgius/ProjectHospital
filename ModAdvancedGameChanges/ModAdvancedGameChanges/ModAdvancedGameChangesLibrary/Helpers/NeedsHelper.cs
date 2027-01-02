using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    public static class NeedsHelper
    {
        /// <summary>
        /// The state of finished vanilla procedure scripts.
        /// </summary>
        private const string StateIdle = "IDLE";

        private class NeedsTrip
        {
            public Entity Employee;
            public readonly List<Need> Planned = new List<Need>();
        }

        /// <summary>
        /// Needs already planned by employees since they left work. Not saved, after loading a saved game a need can be fulfilled again.
        /// </summary>
        private static readonly Dictionary<uint, NeedsTrip> m_trips = new Dictionary<uint, NeedsTrip>();

        /// <summary>
        /// Checks if the employee already left work because of needs (also between two needs). Such employee fulfills more needs at once,
        /// because most of the time is spent by walking from work and back.
        /// </summary>
        public static bool IsAwayForNeeds(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.FulfilingNeeds)
                || (employee.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.FulfillingNeeds)
                || (employee.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.FulfillingNeeds)
                || (employee.GetComponent<BehaviorJanitor>()?.m_state.m_janitorState == BehaviorJanitorState.FulfillingNeeds);
        }

        /// <summary>
        /// Checks if the employee should fulfill the need now. At work it is random above AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD.
        /// When the employee is already away, each need above AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER is fulfilled, but only once.
        /// Critical need is always fulfilled.
        /// </summary>
        public static bool ShouldFulfillNeed(Entity employee, Need need)
        {
            if (need.m_currentValue > Tweakable.Mod.FulfillNeedsThresholdCritical())
            {
                return true;
            }

            if ((need.m_currentValue < Tweakable.Mod.FulfillNeedsThresholdCritical()) && TraumaStabilizationHelper.ShouldPostponeNeeds(employee))
            {
                // a collapsed patient needs the employee, also when he/she just finished another need
                return false;
            }

            if (NeedsHelper.IsAwayForNeeds(employee))
            {
                return (need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdTogether()) && (!NeedsHelper.WasNeedPlanned(employee, need));
            }

            return need.m_currentValue > UnityEngine.Random.Range(Tweakable.Mod.FulfillNeedsThreshold(), Needs.NeedMaximum);
        }

        /// <summary>
        /// Remembers the planned need until the employee returns to work.
        /// </summary>
        public static void SetNeedPlanned(Entity employee, Need need)
        {
            NeedsTrip trip;

            // first need, the employee is still at work
            if ((!NeedsHelper.m_trips.TryGetValue(employee.GetEntityID(), out trip))
                || (!object.ReferenceEquals(trip.Employee, employee))
                || (!NeedsHelper.IsAwayForNeeds(employee)))
            {
                trip = new NeedsTrip() { Employee = employee };
                NeedsHelper.m_trips[employee.GetEntityID()] = trip;
            }

            trip.Planned.Add(need);
        }

        /// <summary>
        /// The need was not fulfilled, because the object was taken by somebody else on the way. The employee looks for another one before returning to work.
        /// Nothing happens for patients.
        /// </summary>
        public static void SetNeedNotFulfilled(Entity character, string needID)
        {
            NeedsTrip trip;

            if (NeedsHelper.m_trips.TryGetValue(character.GetEntityID(), out trip) && object.ReferenceEquals(trip.Employee, character))
            {
                trip.Planned.RemoveAll(n => n.m_gameDBNeed.Entry.DatabaseID.ToString() == needID);
            }
        }

        /// <summary>
        /// Checks if the need was already planned since the employee left work.
        /// </summary>
        public static bool WasNeedPlanned(Entity employee, Need need)
        {
            NeedsTrip trip;

            return NeedsHelper.m_trips.TryGetValue(employee.GetEntityID(), out trip)
                && object.ReferenceEquals(trip.Employee, employee)
                && trip.Planned.Contains(need);
        }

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
        /// Checks if the employee has a critical need or a planned break is due, such employee is not free for new work.
        /// </summary>
        public static bool HasCriticalNeedOrBreak(Entity employee)
        {
            return NeedsHelper.HasCriticalNeed(employee) || BreakHelper.IsBreakDue(employee);
        }

        /// <summary>
        /// Gets needs of the employee in the order in which they are fulfilled: critical bladder, critical hunger, critical rest,
        /// then other needs from the highest one.
        /// </summary>
        public static List<Need> GetNeedsInOrder(Entity employee)
        {
            MoodComponent moodComponent = employee.GetComponent<MoodComponent>();
            List<Need> criticalOrder = new List<Need>()
            {
                moodComponent.GetNeed(Needs.Vanilla.Bladder),
                moodComponent.GetNeed(Needs.Vanilla.HungerStaff),
                moodComponent.GetNeed(Needs.Vanilla.Rest)
            };

            // stable sort, needs which are not critical stay sorted by value
            return moodComponent.GetNeedsSortedFromMostCritical()
                .OrderBy(n => ((n.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical()) && criticalOrder.Contains(n))
                    ? criticalOrder.IndexOf(n)
                    : criticalOrder.Count)
                .ToList();
        }

        /// <summary>
        /// Checks if the employee has critical hunger, which decreases the efficiency. Such employee goes to staff lunch at any time.
        /// </summary>
        public static bool HasCriticalHunger(Entity employee)
        {
            Need hunger = employee.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.HungerStaff);

            return (hunger != null) && (hunger.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical());
        }

        /// <summary>
        /// Checks if the hungry employee goes to staff lunch, otherwise he/she takes a snack.
        /// Lunch hours and previous lunch are ignored when the hunger is critical.
        /// The maximum of employees fulfilling needs is checked before by <see cref="IsWaitingForColleagues"/>.
        /// </summary>
        public static bool ShouldGoToLunch(Entity employee)
        {
            if (NeedsHelper.HasCriticalHunger(employee))
            {
                return NeedsHelper.IsLunchEnabled(employee);
            }

            return NeedsHelper.IsLunchTime(employee);
        }

        /// <summary>
        /// Checks if the employee with critical rest need goes to staff lunch instead of resting: he/she is also hungry at the lunch time
        /// and would go to lunch soon after the rest. The lunch reduces both needs.
        /// The maximum of employees fulfilling needs is ignored, the employee leaves the work anyway.
        /// </summary>
        public static bool ShouldGoToLunchInsteadOfRest(Entity employee)
        {
            MoodComponent moodComponent = employee.GetComponent<MoodComponent>();
            Need rest = moodComponent.GetNeed(Needs.Vanilla.Rest);
            Need hunger = moodComponent.GetNeed(Needs.Vanilla.HungerStaff);

            return (rest != null)
                && (hunger != null)
                && (rest.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())
                && (hunger.m_currentValue >= Tweakable.Mod.FulfillNeedsThreshold())
                && NeedsHelper.IsLunchTime(employee);
        }

        /// <summary>
        /// Checks the option which disables lunch of the night shift.
        /// </summary>
        private static bool IsLunchEnabled(Entity employee)
        {
            return (employee.GetComponent<EmployeeComponent>().m_state.m_shift == Shift.DAY)
                || ViewSettingsPatch.m_staffLunchNight[SettingsManager.Instance.m_viewSettings].m_value;
        }

        /// <summary>
        /// Checks if the employee continues in work and fulfills the need later, because too many colleagues are fulfilling their needs
        /// (see <see cref="IsNeedsLimitReached"/>). Employee does not wait with critical need or when already away from work.
        /// </summary>
        public static bool IsWaitingForColleagues(Entity employee, Need need)
        {
            return (need.m_currentValue < Tweakable.Mod.FulfillNeedsThresholdCritical())
                && (!NeedsHelper.IsAwayForNeeds(employee))
                && NeedsHelper.IsNeedsLimitReached(employee);
        }

        /// <summary>
        /// Checks if it is lunch time of the running shift of the employee and the employee did not have lunch yet.
        /// </summary>
        private static bool IsLunchTime(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null)
                || (DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift)
                || NeedsHelper.HadLunch(employee)
                || (!NeedsHelper.IsLunchEnabled(employee)))
            {
                return false;
            }

            bool dayShift = employeeComponent.m_state.m_shift == Shift.DAY;

            GameDBSchedule lunch = Database.Instance.GetEntry<GameDBSchedule>(dayShift ? Schedules.Vanilla.SCHEDULE_STAFF_LUNCH : Schedules.Mod.SCHEDULE_STAFF_LUNCH_NIGHT);
            float hoursToLunch = lunch.StartTime - DayTime.Instance.GetDayTimeHours();

            if ((!dayShift) && (hoursToLunch < -12f))
            {
                // before midnight, the night lunch is after midnight
                hoursToLunch += 24f;
            }

            return hoursToLunch <= 0f;
        }

        /// <summary>
        /// Checks if the maximum of colleagues is fulfilling needs: toilet, food, staff lunch, planned break or critical rest (also when it is only planned).
        /// Colleagues are employees of the same department, shift and category (doctors, nurses, lab specialists, janitors),
        /// who also work in the same part of the department (clinic or hospitalization).
        /// The maximum is AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT of them (including the employee), at least one employee.
        /// There is no limit for an employee without colleagues.
        /// </summary>
        public static bool IsNeedsLimitReached(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            DepartmentPersistentData department = employeeComponent?.m_state.m_department.GetEntity()?.m_departmentPersistentData;

            if (department == null)
            {
                return false;
            }

            bool isInHospitalization = NeedsHelper.IsWorkingInHospitalization(employeeComponent);
            int employees = 1;
            int fulfillingNeeds = 0;

            foreach (List<EntityIDPointer<Entity>> list in new List<EntityIDPointer<Entity>>[] { department.m_doctors, department.m_nurses, department.m_labSpecialists, department.m_civilianEmployees })
            {
                if (!list.Any(p => p.GetEntity() == employee))
                {
                    // another category
                    continue;
                }

                foreach (EntityIDPointer<Entity> pointer in list)
                {
                    Entity other = pointer.GetEntity();
                    EmployeeComponent otherEmployee = other?.GetComponent<EmployeeComponent>();

                    if ((otherEmployee == null)
                        || (other == employee)
                        || (otherEmployee.m_state.m_shift != employeeComponent.m_state.m_shift)
                        || otherEmployee.IsFired()
                        || (NeedsHelper.IsWorkingInHospitalization(otherEmployee) != isInHospitalization))
                    {
                        continue;
                    }

                    employees++;

                    if (NeedsHelper.IsFulfillingNeeds(other))
                    {
                        fulfillingNeeds++;
                    }
                }
            }

            return (employees > 1)
                && (fulfillingNeeds >= Math.Max(1, (int)(employees * Tweakable.Mod.FulfillNeedsMaximumEmployeesPercent() / 100f)));
        }

        /// <summary>
        /// Checks if the employee is fulfilling any need or taking a planned break, also when it is only planned (e.g. janitor returns the cart first).
        /// Free time of an employee without work does not count.
        /// </summary>
        private static bool IsFulfillingNeeds(Entity employee)
        {
            if (NeedsHelper.IsAwayForNeeds(employee))
            {
                // also between two needs, colleagues still wait
                return true;
            }

            ProcedureScript script = employee.GetComponent<ProcedureComponent>()?.m_state.m_currentProcedureScript.GetEntity();

            if (script is ProcedureScriptControlNurseFreeTime)
            {
                return (script.m_stateData.m_state == ProcedureScriptPatch.STATE_RESERVED)
                    || ProcedureScriptControlNurseFreeTimePatch.IsFulfillingNeeds(employee);
            }

            return (script is ProcedureScriptStaffLunch)
                || (script is ProcedureScriptNeedBladder)
                || (script is ProcedureScriptNeedHunger);
        }

        /// <summary>
        /// Checks if the employee works in the hospitalization part of the department (room with the tag hospitalization_workspace: on-call room, nurse station, diagnostic units), not in the clinic.
        /// </summary>
        private static bool IsWorkingInHospitalization(EmployeeComponent employeeComponent)
        {
            return employeeComponent.GetHomeRoomType()?.HasTag(Tags.Vanilla.HospitalizationWorkspace) ?? false;
        }

        private static bool HadLunch(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>()?.m_state.m_hadLunch ?? false)
                || (employee.GetComponent<BehaviorNurse>()?.m_state.m_hadLunch ?? false)
                || (employee.GetComponent<BehaviorLabSpecialist>()?.m_state.m_hadLunch ?? false)
                || (employee.GetComponent<BehaviorJanitor>()?.m_state.m_hadLunch ?? false);
        }

        /// <summary>
        /// Cancels the planned procedure of a need which did not start yet, when the employee goes home. Otherwise the reserved object
        /// (e.g. toilet) is blocked until the next shift, when the employee fulfills the need which is no longer needed.
        /// The game releases the objects and removes the script in the next update of <see cref="ProcedureComponent"/>.
        /// </summary>
        public static void CancelPlannedNeed(Entity employee)
        {
            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();

            if (!procedureComponent.IsBusy())
            {
                return;
            }

            ProcedureScript script = procedureComponent.m_state.m_currentProcedureScript.GetEntity();

            if (script.m_stateData.m_state == ProcedureScriptPatch.STATE_RESERVED)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, planned procedure {script.m_stateData.m_scriptName} cancelled");

                script.SwitchState(NeedsHelper.StateIdle);
            }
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
        /// Checks if the character pays for the food outside of staff lunch: vending machines, snacks (sandwich, fruit, donut)
        /// and juice in cafeteria. Water is free. Snacks do not have the vending tag, it is removed by ViewSettingsPatch.FixVendingMachines().
        /// </summary>
        public static bool IsPaidFood(TileObject tileObject)
        {
            return tileObject.HasTag(Tags.Vanilla.Vending) || tileObject.HasTag(Tags.Vanilla.Snacks)
                || (tileObject.HasTag(Tags.Vanilla.Juice) && NeedsHelper.IsCafeteria(MapScriptInterface.Instance.GetRoomAt(tileObject.m_state.m_position, tileObject.GetFloorIndex())));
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
