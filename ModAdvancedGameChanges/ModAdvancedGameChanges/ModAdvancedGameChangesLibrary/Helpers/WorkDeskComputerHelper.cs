using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Computer at the work desk of doctors, nurses and lab specialists (also receptionists, pharmacists, radiology and laboratory staff)
    /// and janitors in the Consultant room:
    /// documents when working, card game or web page when idle, off when the employee leaves the room of the desk
    /// or leaves the desk for his/her own needs. It stays on while the employee works in the same room (e.g. doctor examines a patient).
    /// </summary>
    /// <remarks>
    /// Vanilla turns the computer on at every change of state (<c>CancelBrowsing</c>) and turns it off only when the employee goes home.
    /// The screen is checked in every update of the behavior and changed only when needed, so nothing has to be saved.
    /// </remarks>
    public static class WorkDeskComputerHelper
    {
        public enum Activity
        {
            /// <summary>At home or going home, the computer was already turned off.</summary>
            Away,
            /// <summary>Nothing to do.</summary>
            Idle,
            /// <summary>Needs, free time, training, reading a book or resting in own workroom.</summary>
            OwnTime,
            Working
        }

        // frames of computers and laptops: 0 off, 1 documents, 2 card game, 3 and 4 web pages
        public const int FrameOff = 0;
        public const int FrameDocuments = 1;
        private const int FrameFirstRelax = 2;
        private const int FrameLastRelax = 4;

        // seconds
        private const float DocumentsDelay = 0.5f;

        /// <summary>
        /// Checks whether the computer at the current work desk of the employee is controlled by this helper.
        /// The desk in examination room, which replaces the work desk while a radiology script is updated, is not.
        /// </summary>
        public static bool IsControlled(Entity employee)
        {
            if ((employee.GetComponent<BehaviorDoctor>() == null)
                && (employee.GetComponent<BehaviorNurse>() == null)
                && (employee.GetComponent<BehaviorLabSpecialist>() == null)
                && (!WorkDeskComputerHelper.IsConsultantJanitor(employee)))
            {
                return false;
            }

            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();

            return (desk != null)
                && desk.HasTag(Tags.Vanilla.Computer)
                && ((desk.GetWorkspaceOwner(Shift.DAY) == employee) || (desk.GetWorkspaceOwner(Shift.NIGHT) == employee))
                // in trainee room the computer is on only while the employee studies on it
                && (!WorkplaceHelper.IsInTrainingWorkspace(employeeComponent));
        }

        /// <summary>
        /// Checks whether the employee is a janitor in the Consultant room. Other janitors (janitor manager) use the computer as in vanilla.
        /// </summary>
        public static bool IsConsultantJanitor(Entity employee)
        {
            return (employee.GetComponent<BehaviorJanitor>() != null)
                && ConsultantTrainingHelper.IsConsultant(employee.GetComponent<EmployeeComponent>());
        }

        /// <summary>
        /// Shows a random card game or web page.
        /// </summary>
        public static void ShowRelaxScreen(TileObject desk)
        {
            desk?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(
                UnityEngine.Random.Range(WorkDeskComputerHelper.FrameFirstRelax, WorkDeskComputerHelper.FrameLastRelax + 1));
        }

        /// <summary>
        /// Sets the computer by the position and activity of the employee.
        /// </summary>
        /// <param name="employee">Doctor, nurse or lab specialist.</param>
        /// <param name="activity">Current activity of the employee.</param>
        /// <param name="timeInState">Time in the current behavior state in seconds.</param>
        public static void Update(Entity employee, Activity activity, float timeInState)
        {
            if ((activity == Activity.Away) || (!WorkDeskComputerHelper.IsControlled(employee)))
            {
                return;
            }

            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();
            AnimatedObjectComponent screen = desk.GetComponent<AnimatedObjectComponent>();

            if (screen == null)
            {
                return;
            }

            TileObject chair = EmployeeComponent.GetChairForItem(desk);
            int frame = (screen.m_state.m_mode == AnimatedObjectAnimationMode.FORCED_FRAME) ? screen.m_state.m_forcedFrame : WorkDeskComputerHelper.FrameOff;

            bool walking = employee.GetComponent<WalkComponent>().IsBusy();

            // idle employee can leave the desk right after the change of state, documents would blink on the screen
            bool showDocuments = (activity == Activity.Working)
                && (!walking)
                && ((frame < WorkDeskComputerHelper.FrameFirstRelax) || (timeInState > WorkDeskComputerHelper.DocumentsDelay));

            if (WorkDeskComputerHelper.IsAtDesk(employee, desk, chair))
            {
                if (walking || (activity == Activity.OwnTime))
                {
                    // sitting down, or just leaving the desk: the computer is turned off when the employee stands up
                    return;
                }

                if (!desk.m_state.m_lightEnabled)
                {
                    desk.SetLightEnabled(true);
                }

                if ((activity == Activity.Idle) && (frame < WorkDeskComputerHelper.FrameFirstRelax))
                {
                    WorkDeskComputerHelper.ShowRelaxScreen(desk);
                }
                else if (showDocuments && (frame != WorkDeskComputerHelper.FrameDocuments))
                {
                    screen.ForceFrame(WorkDeskComputerHelper.FrameDocuments);
                }

                return;
            }

            if (((frame == WorkDeskComputerHelper.FrameOff) && (!desk.m_state.m_lightEnabled))
                || WorkDeskComputerHelper.IsUsedByAnother(employee, desk, chair))
            {
                return;
            }

            if ((activity != Activity.OwnTime) && WorkDeskComputerHelper.IsInDeskRoom(employee, desk))
            {
                if (showDocuments && (frame >= WorkDeskComputerHelper.FrameFirstRelax))
                {
                    screen.ForceFrame(WorkDeskComputerHelper.FrameDocuments);
                }

                return;
            }

            desk.SetLightEnabled(false);
            screen.ForceFrame(WorkDeskComputerHelper.FrameOff);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, left work desk, computer turned off");
        }

        private static bool IsAtDesk(Entity employee, TileObject desk, TileObject chair)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();

            if (chair != null)
            {
                return walkComponent.IsSittingOn(chair);
            }

            return (!walkComponent.IsBusy())
                && (walkComponent.GetFloorIndex() == desk.GetFloorIndex())
                && (desk.GetDefaultUsePosition().subtract(walkComponent.m_state.m_currentPosition).length() <= 0.25f);
        }

        private static bool IsInDeskRoom(Entity employee, TileObject desk)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(desk);

            return (room != null) && (MapScriptInterface.Instance.GetRoomAt(employee.GetComponent<WalkComponent>()) == room);
        }

        /// <summary>
        /// Checks whether somebody else works at the desk: employee of the opposite shift, or lab specialist writing a report.
        /// </summary>
        private static bool IsUsedByAnother(Entity employee, TileObject desk, TileObject chair)
        {
            if (((desk.User != null) && (desk.User != employee))
                || ((chair?.User != null) && (chair.User != employee)))
            {
                return true;
            }

            if (chair != null)
            {
                return false;
            }

            // without chair nobody is marked as user of the desk
            Entity ownerDay = desk.GetWorkspaceOwner(Shift.DAY);
            Entity opposite = (ownerDay == employee) ? desk.GetWorkspaceOwner(Shift.NIGHT) : ownerDay;

            return !WorkplaceHelper.IsOppositeShiftEmployeeAway(opposite);
        }
    }
}
