using GLib;
using Lopital;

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
