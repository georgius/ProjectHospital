using Lopital;
using ModAdvancedGameChanges.Constants;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Arrival times of walk-in patients by staff shifts (option <see cref="ViewSettingsPatch.m_patientsArrivalByShifts"/>).
    /// Patients are split into four groups: first hour of day shift, whole day shift, first hour of night shift, whole night shift.
    /// Without night clinic the patients of night groups come in the day groups.
    /// </summary>
    public static class PatientArrivalHelper
    {
        private const float HoursInDay = 24f;
        private const float ShiftStartHours = 1f;

        // patient comes only in 0.1 hour after the visit time, the rest of the window would be in the next day
        private const float MaximumVisitTime = 23.9f;

        /// <summary>
        /// Gets the hour of day when the patient comes.
        /// </summary>
        /// <param name="patientIndex">Index of the patient in patients of the insurance company for the day.</param>
        /// <param name="totalPatients">Count of patients of the insurance company for the day.</param>
        /// <param name="department">Department to which the patient comes.</param>
        public static float GetVisitTime(float patientIndex, float totalPatients, Department department)
        {
            GameDBSchedule dayShift = Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF);
            GameDBSchedule nightShift = Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            float dayStart = dayShift.StartTime;
            float dayEnd = dayShift.EndTime;

            // hospital is open for patients in night only when emergency has doctors in night (see DayTime.IsOpenForPatients)
            bool openInNight = PatientArrivalHelper.HasNightDoctors(
                MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency)));
            bool nightClinic = openInNight && PatientArrivalHelper.HasNightDoctors(department);

            if (!openInNight)
            {
                // patients who come out of opening hours are sent home
                GameDBSchedule openingHours = Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_PATIENTS);

                bool overlap = (dayStart < dayEnd) && (Mathf.Max(dayStart, openingHours.StartTime) < Mathf.Min(dayEnd, openingHours.EndTime));

                dayStart = overlap ? Mathf.Max(dayStart, openingHours.StartTime) : openingHours.StartTime;
                dayEnd = overlap ? Mathf.Min(dayEnd, openingHours.EndTime) : openingHours.EndTime;
            }

            float dayLength = PatientArrivalHelper.GetLength(dayStart, dayEnd);
            float nightLength = PatientArrivalHelper.GetLength(nightShift.StartTime, nightShift.EndTime);

            float dayStartPercent = Tweakable.Mod.PatientArrivalDayShiftStartPercent();
            float dayPercent = Tweakable.Mod.PatientArrivalDayShiftPercent();
            float nightStartPercent = Tweakable.Mod.PatientArrivalNightShiftStartPercent();
            float nightPercent = Tweakable.Mod.PatientArrivalNightShiftPercent();

            if (!nightClinic)
            {
                dayStartPercent += nightStartPercent;
                dayPercent += nightPercent;
                nightStartPercent = 0f;
                nightPercent = 0f;
            }

            float[] percents = { dayStartPercent, dayPercent, nightStartPercent, nightPercent };
            float[] starts = { dayStart, dayStart, nightShift.StartTime, nightShift.StartTime };
            float[] lengths = { Mathf.Min(ShiftStartHours, dayLength), dayLength, Mathf.Min(ShiftStartHours, nightLength), nightLength };

            // every patient has own part of 0 - 100 %, random position in it keeps the ratio also for companies with few patients
            float position = 100f * (patientIndex + UnityEngine.Random.Range(0f, 1f)) / totalPatients;
            float visitTime = dayStart;

            for (int i = 0; i < percents.Length; i++)
            {
                if (percents[i] <= 0f)
                {
                    continue;
                }

                visitTime = starts[i] + lengths[i] * Mathf.Clamp01(position / percents[i]);

                if (position < percents[i])
                {
                    break;
                }

                position -= percents[i];
            }

            return Mathf.Min(MaximumVisitTime, Mathf.Repeat(visitTime, HoursInDay));
        }

        private static float GetLength(float start, float end)
        {
            // shift can continue over midnight
            return (end > start) ? (end - start) : (end - start + HoursInDay);
        }

        private static bool HasNightDoctors(Department department)
        {
            return (department != null) && (department.m_departmentPersistentData.m_departmentValidity.m_outpatientDoctorsNight > 0);
        }
    }
}
