using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    public enum WorkplaceWalkResult
    {
        /// <summary>The character started walking to the workplace.</summary>
        StartedWalking,

        /// <summary>The character is already walking to (or sitting down on) the work chair, nothing was changed.</summary>
        AlreadyWalking,

        /// <summary>The character is at the work chair or at the work desk.</summary>
        AtWorkplace,

        /// <summary>The character has no work chair nor work desk and stands at the work place position.</summary>
        AtWorkPlacePosition,

        /// <summary>The character has no workplace.</summary>
        NoWorkplace
    }

    public static class WorkplaceHelper
    {
        /// <summary>
        /// Checks if the employee's workplace is a training workspace (trainee room of Training department).
        /// </summary>
        public static bool IsInTrainingWorkspace(EmployeeComponent employeeComponent)
        {
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            return (homeRoomType != null)
                && (homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace));
        }

        /// <summary>
        /// Gets room type of the employee's workplace: home room, or the room of the work desk when home room is not set yet
        /// (vanilla sets home room only in <see cref="EmployeeComponent.UpdateHomeRoom"/>, which runs after the boss checks when hired or arriving to workplace).
        /// </summary>
        public static GameDBRoomType GetWorkplaceRoomType(EmployeeComponent employeeComponent)
        {
            if (employeeComponent == null)
            {
                return null;
            }

            GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();
            if (homeRoomType != null)
            {
                return homeRoomType;
            }

            TileObject workDesk = (employeeComponent.m_state.m_workDesk != null) ? employeeComponent.m_state.m_workDesk.GetEntity() : null;
            if (workDesk == null)
            {
                return null;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(workDesk.m_state.m_position, workDesk.GetFloorIndex());
            return (room != null) ? room.m_roomPersistentData.m_roomType.Entry : null;
        }

        /// <summary>
        /// Checks if the level of employees in the employee's home room is limited by AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL:
        /// the room is a clinic room of its department (see RequiredRoomsClinic of department), except trainee room, consultant room and janitor admin room.
        /// Janitors are limited in all departments, also in departments without clinic (with the same excepted rooms).
        /// Employee without home room (e.g. while changing workplace) is not limited.
        /// </summary>
        public static bool IsClinicLevelLimitWorkplace(EmployeeComponent employeeComponent)
        {
            Room homeRoom = employeeComponent?.m_state.m_homeRoom.GetEntity();
            GameDBRoomType roomType = homeRoom?.m_roomPersistentData.m_roomType.Entry;
            Department department = homeRoom?.m_roomPersistentData.m_department.GetEntity();

            if ((roomType == null)
                || (department == null)
                || roomType.HasTag(Tags.Mod.TraineeWorkspace)
                || roomType.HasTag(Tags.Mod.ConsultantWorkspace)
                || roomType.HasTag(Tags.Vanilla.JanitorAdmin))
            {
                return false;
            }

            if (employeeComponent.m_entity.GetComponent<BehaviorJanitor>() != null)
            {
                return true;
            }

            GameDBDepartmentRoomRequirement[] clinicRooms = department.GetDepartmentType()?.RequiredRoomsClinic;
            if (clinicRooms == null)
            {
                return false;
            }

            foreach (GameDBDepartmentRoomRequirement clinicRoom in clinicRooms)
            {
                if (clinicRoom.RoomDatabaseEntryRef?.Entry == roomType)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Sets the chief doctor of the employee's department as supervisor, when the employee has no supervisor.
        /// Existing supervisor (e.g. janitor manager, Emergency chief doctor) is not changed.
        /// </summary>
        public static void AssignMissingSupervisor(EmployeeComponent employeeComponent)
        {
            if ((employeeComponent.m_state.m_supervisor != null) && (employeeComponent.m_state.m_supervisor.GetEntity() != null))
            {
                return;
            }

            Department department = employeeComponent.m_state.m_department.GetEntity();
            Entity chiefDoctor = ((department != null) && (department.m_departmentPersistentData.m_chiefDoctor != null))
                ? department.m_departmentPersistentData.m_chiefDoctor.GetEntity()
                : null;
            if (chiefDoctor == null)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employeeComponent.m_entity.Name}, missing supervisor, assigned chief {chiefDoctor.Name}");

            employeeComponent.m_state.m_supervisor = chiefDoctor;
            employeeComponent.CheckBossModifiers();
        }

        /// <summary>
        /// Checks if the employee works in a trainee room or in the consultant room of Training department.
        /// Such employee's supervisor is always the chief doctor of Training department (never janitor manager nor Emergency chief doctor).
        /// </summary>
        public static bool IsSupervisedByTrainingChief(EmployeeComponent employeeComponent)
        {
            if ((employeeComponent == null)
                || (employeeComponent.m_state.m_department == null)
                || (employeeComponent.m_state.m_department.GetEntity() == null)
                || (employeeComponent.m_state.m_department.GetEntity().GetDepartmentType() != Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment)))
            {
                return false;
            }

            GameDBRoomType roomType = WorkplaceHelper.GetWorkplaceRoomType(employeeComponent);

            return (roomType != null)
                && (roomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || roomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || roomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || roomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)
                    || roomType.HasTag(Tags.Mod.ConsultantWorkspace));
        }

        /// <summary>
        /// Checks if another employee is studying on the computer of employee's work desk. Computers which are not a work desk of anybody are used
        /// for studying, the desk can be assigned (e.g. to a hired employee) during the training session, the owner has to wait until it ends.
        /// </summary>
        public static bool IsSomebodyStudyingAtWorkDesk(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            TileObject workDesk = (employeeComponent.m_state.m_workDesk != null) ? employeeComponent.m_state.m_workDesk.GetEntity() : null;
            Entity user = workDesk?.User;

            if ((user == null) || (user == employee))
            {
                return false;
            }

            // user without training script would block the desk forever
            bool studying = user.GetComponent<ProcedureComponent>()?.m_state.m_currentProcedureScript.GetEntity() is DLCProcedureTraining;

            if (studying)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, {user.Name} is studying at work desk {workDesk.GetEntityID()}");
            }

            return studying;
        }

        /// <summary>
        /// Checks if the employee of the opposite shift using the same workplace is away (at home, going home, fired
        /// or in trainee exam after the end of his/her shift, he/she goes home right after the exam).
        /// The employee can be of any type (trainee room desks are shared by doctors, nurses, lab specialists and janitors).
        /// </summary>
        /// <returns><c>true</c> when there is no such employee or he/she is away.</returns>
        public static bool IsOppositeShiftEmployeeAway(Entity oppositeShiftEmployee)
        {
            if (oppositeShiftEmployee == null)
            {
                return true;
            }

            if (TraineeExamHelper.IsInExamAfterShift(oppositeShiftEmployee))
            {
                return true;
            }

            BehaviorDoctor doctor = oppositeShiftEmployee.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                DoctorState state = doctor.m_state.m_doctorState;
                return (state == DoctorState.AtHome) || (state == DoctorState.GoingHome) || (state == DoctorState.FiredAtHome);
            }

            BehaviorNurse nurse = oppositeShiftEmployee.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                NurseState state = nurse.m_state.m_nurseState;
                return (state == NurseState.AtHome) || (state == NurseState.GoingHome) || (state == NurseState.FiredAtHome);
            }

            BehaviorLabSpecialist labSpecialist = oppositeShiftEmployee.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                LabSpecialistState state = labSpecialist.m_state.m_labSpecialistState;
                return (state == LabSpecialistState.AtHome) || (state == LabSpecialistState.GoingHome) || (state == LabSpecialistState.FiredAtHome);
            }

            BehaviorJanitor janitor = oppositeShiftEmployee.GetComponent<BehaviorJanitor>();
            if (janitor != null)
            {
                BehaviorJanitorState state = janitor.m_state.m_janitorState;
                return (state == BehaviorJanitorState.AtHome) || (state == BehaviorJanitorState.GoingHome) || (state == BehaviorJanitorState.FiredAtHome);
            }

            return true;
        }

        /// <summary>
        /// Gets behavior state of the employee of any type (for logging).
        /// </summary>
        public static string GetEmployeeStateText(Entity employee)
        {
            if (employee == null)
            {
                return "NULL";
            }

            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                return doctor.m_state.m_doctorState.ToString();
            }

            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                return nurse.m_state.m_nurseState.ToString();
            }

            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                return labSpecialist.m_state.m_labSpecialistState.ToString();
            }

            BehaviorJanitor janitor = employee.GetComponent<BehaviorJanitor>();
            return (janitor != null) ? janitor.m_state.m_janitorState.ToString() : "NULL";
        }

        /// <summary>
        /// Sends the employee to his/her workplace: work chair, work desk or work place position (in this order).
        /// Only walking is handled, the behavior state of the employee is not changed.
        /// </summary>
        public static WorkplaceWalkResult GoToWorkplace(Entity character)
        {
            EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();

            TileObject workChair = employeeComponent.GetWorkChair();
            if (workChair != null)
            {
                if (walkComponent.IsWalkingTo(workChair))
                {
                    return WorkplaceWalkResult.AlreadyWalking;
                }
                if (walkComponent.IsSittingOn(workChair))
                {
                    return walkComponent.IsBusy() ? WorkplaceWalkResult.AlreadyWalking : WorkplaceWalkResult.AtWorkplace;
                }

                walkComponent.GoSit(workChair, MovementType.WALKING);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, going to chair");
                return WorkplaceWalkResult.StartedWalking;
            }

            TileObject workDesk = (employeeComponent.m_state.m_workDesk != null) ? employeeComponent.m_state.m_workDesk.GetEntity() : null;
            if (workDesk != null)
            {
                Vector2f defaultUsePosition = workDesk.GetDefaultUsePosition();
                if ((defaultUsePosition.subtract(walkComponent.m_state.m_currentPosition).length() <= 0.25f) && (walkComponent.GetFloorIndex() == workDesk.GetFloorIndex()))
                {
                    return WorkplaceWalkResult.AtWorkplace;
                }

                walkComponent.SetDestination(defaultUsePosition, workDesk.GetFloorIndex(), MovementType.WALKING);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, going to work desk");
                return WorkplaceWalkResult.StartedWalking;
            }

            if (employeeComponent.m_state.m_workPlacePosition != Vector2i.ZERO_VECTOR)
            {
                if ((employeeComponent.m_state.m_workPlacePosition == walkComponent.GetCurrentTile()) && (walkComponent.GetFloorIndex() == employeeComponent.m_state.m_workPlaceFloorIndex))
                {
                    return WorkplaceWalkResult.AtWorkPlacePosition;
                }

                walkComponent.SetDestination(employeeComponent.m_state.m_workPlacePosition, employeeComponent.m_state.m_workPlaceFloorIndex, MovementType.WALKING);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, going to work place position");
                return WorkplaceWalkResult.StartedWalking;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, no workplace");
            return WorkplaceWalkResult.NoWorkplace;
        }

        /// <summary>
        /// Turns off the desk of the employee going home, not when the employee of the opposite shift already sits there.
        /// </summary>
        public static void TurnOffWorkDesk(EmployeeComponent employeeComponent)
        {
            TileObject workDesk = employeeComponent.m_state.m_workDesk.GetEntity();
            TileObject workChair = employeeComponent.GetWorkChair();

            if ((workDesk == null)
                || ((workChair != null) && (workChair.User != null) && (workChair.User != employeeComponent.m_entity)))
            {
                return;
            }

            workDesk.SetLightEnabled(false);
            workDesk.GetComponent<AnimatedObjectComponent>().ForceFrame(0);
        }

        /// <summary>
        /// Sends the employee released from a procedure script (consultant, exam committee member) back to his/her workplace:
        /// after the override is cancelled, the behavior is idle wherever the employee is (e.g. sitting in exam room),
        /// so the walk is started and the behavior is switched to going to workplace (doctor, nurse, lab specialist, janitor).
        /// </summary>
        public static void ReturnToWorkplace(Entity employee)
        {
            if ((employee == null) || (employee.GetComponent<EmployeeComponent>() == null)
                || (WorkplaceHelper.GoToWorkplace(employee) != WorkplaceWalkResult.StartedWalking))
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, returning to workplace");

            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();
            BehaviorJanitor janitor = employee.GetComponent<BehaviorJanitor>();

            if (doctor != null)
            {
                doctor.SwitchState(DoctorState.GoingToWorkPlace);
            }
            else if (nurse != null)
            {
                nurse.SwitchState(NurseState.GoingToWorkplace);
            }
            else if (labSpecialist != null)
            {
                labSpecialist.SwitchState(LabSpecialistState.GoingToWorkplace);
            }
            else if (janitor != null)
            {
                janitor.m_state.m_usingComputer = false;
                janitor.SwitchState(BehaviorJanitorState.GoingToWorkplace);
            }
        }
    }
}
