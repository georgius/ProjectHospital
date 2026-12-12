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
        /// Checks if the employee of the opposite shift using the same workplace is away (at home, going home or fired).
        /// The employee can be of any type (trainee room desks are shared by doctors, nurses, lab specialists and janitors).
        /// </summary>
        /// <returns><c>true</c> when there is no such employee or he/she is away.</returns>
        public static bool IsOppositeShiftEmployeeAway(Entity oppositeShiftEmployee)
        {
            if (oppositeShiftEmployee == null)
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
    }
}
