using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Sharing of a cabinet between the employee doing an examination or treatment and the lab specialist collecting samples.
    /// The cabinet is reserved (<see cref="Entity"/> in User) only by the employee who goes to it in the room and uses it.
    /// Owner of the cabinet is the script of the whole examination: it does not block collecting of samples,
    /// it only keeps the cabinet for the script (other examinations do not select it, it cannot be removed by player).
    /// </summary>
    public static class CabinetHelper
    {
        /// <summary>
        /// State of the script: the employee waits until somebody else finishes using the cabinet. It is saved in saves.
        /// </summary>
        public const string STATE_WAITING_FOR_CABINET = "AGC_WAITING_FOR_CABINET";

        /// <summary>
        /// Index of the cabinet in equipment of scripts with method ReserveCabinet.
        /// </summary>
        private const int CabinetIndex = 1;

        /// <summary>
        /// Maximum waiting of the script in seconds, then the cabinet is used as in vanilla (e.g. reservation which was never released).
        /// </summary>
        private const float MaximumWaitingTime = 30f;

        /// <summary>
        /// Checks if the employee of the script can go to the cabinet. If somebody else is using it, the script is switched to waiting.
        /// </summary>
        /// <returns><c>true</c> when the cabinet can be reserved by the employee.</returns>
        public static bool CanReserveCabinet(ProcedureScript script)
        {
            Entity employee = script.m_stateData.m_procedureScene.EmployeeCharacter;
            TileObject cabinet = script.GetEquipment(CabinetHelper.CabinetIndex);

            if ((employee == null) || (cabinet == null) || CabinetHelper.IsFreeFor(cabinet, employee))
            {
                return true;
            }

            if (script.m_stateData.m_state != CabinetHelper.STATE_WAITING_FOR_CABINET)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, cabinet is used by {cabinet.User.Name}, waiting");

                if (!employee.GetComponent<WalkComponent>().IsSitting())
                {
                    employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                }

                script.SwitchState(CabinetHelper.STATE_WAITING_FOR_CABINET);
                return false;
            }

            return script.m_stateData.m_timeInState > CabinetHelper.MaximumWaitingTime;
        }

        /// <summary>
        /// Continues the script waiting for the cabinet, when the cabinet is free.
        /// </summary>
        public static void UpdateWaitingForCabinet(ProcedureScript script)
        {
            if ((script.m_stateData.m_state == CabinetHelper.STATE_WAITING_FOR_CABINET)
                && (script.m_stateData.m_procedureScene.EmployeeCharacter != null)
                && CabinetHelper.CanReserveCabinet(script))
            {
                MethodAccessHelper.CallMethod(script, "ReserveCabinet");
            }
        }

        /// <summary>
        /// Moves the lab specialist to the cabinet. The cabinet is reserved after coming to its room, not for the whole way.
        /// If somebody else is using it, the lab specialist waits in the room, not at the cabinet.
        /// </summary>
        /// <returns><c>true</c> when the lab specialist stands at the reserved cabinet and can use it.</returns>
        public static bool UpdateGoingToCabinet(BehaviorLabSpecialist labSpecialist, TileObject cabinet)
        {
            Entity employee = labSpecialist.m_entity;
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();
            UseComponent useComponent = labSpecialist.GetComponent<UseComponent>();

            if ((cabinet.User == employee) && (useComponent.m_state.m_reservedObject == cabinet))
            {
                return !walkComponent.IsBusy();
            }

            if (walkComponent.IsBusy() && (MapScriptInterface.Instance.GetRoomAt(walkComponent) != MapScriptInterface.Instance.GetRoomAt(cabinet)))
            {
                // still on the way
                return false;
            }

            if (!CabinetHelper.IsFreeFor(cabinet, employee))
            {
                if (walkComponent.IsBusy())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, cabinet is used by {cabinet.User.Name}, waiting in room");

                    walkComponent.Stop();
                    labSpecialist.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                }

                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, cabinet is free, reserving");

            useComponent.ReserveObject(cabinet);

            if (!walkComponent.IsBusy())
            {
                // waited in the room, or already at the cabinet
                walkComponent.SetDestination(cabinet.GetDefaultUsePosition(), cabinet.GetFloorIndex(), MovementType.WALKING);
            }

            return false;
        }

        private static bool IsFreeFor(TileObject cabinet, Entity employee)
        {
            return (cabinet.User == null) || (cabinet.User == employee);
        }
    }
}
