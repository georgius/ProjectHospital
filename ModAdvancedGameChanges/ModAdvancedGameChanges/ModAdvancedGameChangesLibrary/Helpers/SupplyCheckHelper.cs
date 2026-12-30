using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Planning of supply checks in nurse stations: one nurse of the station checks the equipment cabinet, scrubs shelf and warming cabinet
    /// at the start of each shift and then every few hours, and writes a record. The check itself is an activity of idle nurse
    /// (see <see cref="ConsultantActivityHelper"/>).
    /// </summary>
    /// <remarks>
    /// Finished checks are not saved, so the check is done again after loading a saved game.
    /// </remarks>
    public static class SupplyCheckHelper
    {
        /// <summary>
        /// Tags of checked furniture, in the order of checking. The first one is required equipment of nurse station, the others are optional.
        /// </summary>
        public static readonly string[] FurnitureTags = new string[] { Tags.Vanilla.EquipmentCabinet, Tags.Vanilla.ScrubsShelf, Tags.Vanilla.WarmingCabinet };

        // planned time (hours) of the last started check of the nurse station
        private static readonly Dictionary<Room, int> m_lastChecks = new Dictionary<Room, int>();

        // no check is planned so close to the end of the shift
        private const float LastCheckHours = 2f;

        /// <summary>
        /// Checks if the supplies in the nurse station of the nurse should be checked now.
        /// </summary>
        public static bool IsNeeded(EmployeeComponent employeeComponent)
        {
            Room room = employeeComponent.m_state.m_homeRoom.GetEntity();

            if ((Tweakable.Mod.NurseSupplyCheckIntervalHours() <= 0)
                || (room == null)
                || (!OnCallRoomHelper.IsNurseInNursesStation(employeeComponent)))
            {
                return false;
            }

            int lastCheck;
            return (!SupplyCheckHelper.m_lastChecks.TryGetValue(room, out lastCheck))
                || (lastCheck < SupplyCheckHelper.GetPlannedTime(employeeComponent));
        }

        /// <summary>
        /// Marks the current check of the nurse station as started, other nurses do not start it.
        /// </summary>
        public static void SetStarted(EmployeeComponent employeeComponent)
        {
            SupplyCheckHelper.m_lastChecks[employeeComponent.m_state.m_homeRoom.GetEntity()] = SupplyCheckHelper.GetPlannedTime(employeeComponent);
        }

        /// <summary>
        /// Allows to start the check again (by any nurse of the station), when it was not finished.
        /// </summary>
        public static void SetNotFinished(Room room)
        {
            SupplyCheckHelper.m_lastChecks.Remove(room);
        }

        /// <summary>
        /// Gets the time of writing the record in hours, it depends on documentation skill and efficiency as other reports.
        /// </summary>
        public static float GetWritingHours(Entity nurse)
        {
            EmployeeComponent employeeComponent = nurse.GetComponent<EmployeeComponent>();

            return DayTime.Instance.RealTimeSecondsToIngameTimeHours(ProcedureScriptPatch.CalculateActionTime(
                nurse, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NurseSupplyCheckRecordMinutes() / 60f),
                employeeComponent.GetSkillLevel(EmployeeComponentPatch.GetDocumentationSkill(employeeComponent))));
        }

        /// <summary>
        /// Adds documentation skill points for the finished check.
        /// </summary>
        /// <param name="optionalFurniture">Number of checked kinds of optional furniture.</param>
        public static void AddPoints(Entity nurse, int optionalFurniture)
        {
            int points = Tweakable.Mod.NurseSupplyCheckDocumentationSkillPoints()
                + (optionalFurniture * Tweakable.Mod.NurseSupplyCheckOptionalDocumentationSkillPoints());

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, optional furniture {optionalFurniture.ToString(CultureInfo.InvariantCulture)}, documentation points {points.ToString(CultureInfo.InvariantCulture)}");

            EmployeeComponentPatch.AddDocumentationSkillPoints(nurse.GetComponent<EmployeeComponent>(), points);
        }

        /// <summary>
        /// Gets the time (hours from the first day), for which the current check is planned: start of the nurse's shift + multiple of the interval.
        /// </summary>
        private static int GetPlannedTime(EmployeeComponent employeeComponent)
        {
            GameDBSchedule shift = Database.Instance.GetEntry<GameDBSchedule>(
                (employeeComponent.m_state.m_shift == Shift.DAY) ? Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF : Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            float time = DayTime.Instance.GetDayTimeHours();
            float length = SupplyCheckHelper.GetHoursBetween(shift.StartTime, shift.EndTime);
            float elapsed = SupplyCheckHelper.GetHoursBetween(shift.StartTime, time);

            if (elapsed > 20f)
            {
                // nurses come before the start of the shift
                elapsed -= 24f;
            }

            int interval = Tweakable.Mod.NurseSupplyCheckIntervalHours();
            float lastElapsed = UnityEngine.Mathf.Max(0f, UnityEngine.Mathf.Min(elapsed, length - SupplyCheckHelper.LastCheckHours));
            int check = UnityEngine.Mathf.FloorToInt(lastElapsed / interval);

            return UnityEngine.Mathf.RoundToInt((DayTime.Instance.GetDay() * 24f) + time - elapsed) + (check * interval);
        }

        private static float GetHoursBetween(float from, float to)
        {
            return (to >= from) ? (to - from) : (to - from + 24f);
        }
    }
}
