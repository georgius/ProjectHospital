using GLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Checks satisfaction modifiers of employees from boss, room environment and mood.
    /// Vanilla checks them only when the employee arrives to hospital and to workplace.
    /// </summary>
    public static class EmployeeSatisfactionHelper
    {
        public static void CheckModifiers(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            employeeComponent.CheckRoomSatisfactionBonuses();
            employeeComponent.CheckMoodModifiers(employee.GetComponent<Behavior>().IsBookmarked());
            employeeComponent.CheckBossModifiers();
        }

        /// <summary>
        /// Periodically checks employees who are filling free time or are in the room with their workplace.
        /// Each game minute only a part of employees is checked, everyone once in <see cref="CheckIntervalMinutes"/>.
        /// </summary>
        public static void UpdateModifiers()
        {
            int minute = (int)(DayTime.Instance.GetDayTimeHours() * 60f);

            if ((Hospital.Instance == null) || (minute == EmployeeSatisfactionHelper.m_lastMinute))
            {
                return;
            }

            EmployeeSatisfactionHelper.m_lastMinute = minute;

            List<Entity> characters = Hospital.Instance.m_characters;

            for (int i = minute % EmployeeSatisfactionHelper.CheckIntervalMinutes; i < characters.Count; i += EmployeeSatisfactionHelper.CheckIntervalMinutes)
            {
                Entity character = characters[i];

                if (!EmployeeSatisfactionHelper.ShouldCheck(character))
                {
                    continue;
                }

                MoodComponent moodComponent = character.GetComponent<MoodComponent>();
                int satisfaction = moodComponent.GetTotalSatisfaction();

                EmployeeSatisfactionHelper.CheckModifiers(character);

                if (moodComponent.GetTotalSatisfaction() != satisfaction)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, satisfaction changed from {satisfaction.ToString(CultureInfo.InvariantCulture)} to {moodComponent.GetTotalSatisfaction().ToString(CultureInfo.InvariantCulture)}");
                }
            }
        }

        private static bool ShouldCheck(Entity character)
        {
            EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
            Behavior behavior = character.GetComponent<Behavior>();

            if ((employeeComponent == null) || (behavior == null) || behavior.IsHidden())
            {
                return false;
            }

            if (EmployeeSatisfactionHelper.IsFillingFreeTime(character))
            {
                return true;
            }

            Room homeRoom = employeeComponent.m_state.m_homeRoom.GetEntity();

            return (homeRoom != null) && (MapScriptInterface.Instance.GetRoomAt(character.GetComponent<WalkComponent>()) == homeRoom);
        }

        /// <summary>
        /// Checks if the employee has nothing to do and is filling free time (not fulfilling a need).
        /// </summary>
        public static bool IsFillingFreeTime(Entity character)
        {
            return (character.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.FillingFreeTime)
                || (character.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.FillingFreeTime)
                || (character.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.FillingFreeTime)
                || (character.GetComponent<BehaviorJanitor>()?.m_state.m_janitorState == BehaviorJanitorState.FillingFreeTime);
        }

        private const int CheckIntervalMinutes = 10;

        private static int m_lastMinute = -1;
    }
}
