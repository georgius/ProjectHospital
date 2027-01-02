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
    /// <summary>
    /// Planned breaks of employees without hard worker perk. AGC_TWEAKABLE_NEED_REST_BREAKS breaks are evenly spaced in the shift,
    /// employees of the same department and profession have them shifted, so they do not leave all at once.
    /// The employee finishes current work first, but is not free for the next one when a break is due.
    /// </summary>
    /// <remarks>
    /// Taken breaks are not saved. After loading a saved game the breaks which should have already started are considered as taken.
    /// </remarks>
    public static class BreakHelper
    {
        /// <summary>
        /// Maximum difference (hours) between breaks of the first and the last employee of the same department and profession.
        /// </summary>
        private const float MaximumSpreadHours = 2f;

        private class BreakState
        {
            public Entity Employee;
            public Shift Shift;
            public int ShiftDay;
            // position among employees of the same department, profession and shift, from -0.5 to 0.5
            public float Position;
            public int Taken;
        }

        private static readonly Dictionary<uint, BreakState> m_states = new Dictionary<uint, BreakState>();

        /// <summary>
        /// Checks if a planned break of the employee should have already started.
        /// The break is skipped when the rest need is below AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED at that time.
        /// It is not due while too many colleagues are fulfilling needs (see <see cref="NeedsHelper.IsNeedsLimitReached"/>).
        /// </summary>
        public static bool IsBreakDue(Entity employee)
        {
            BreakState state = BreakHelper.GetState(employee);

            if (state == null)
            {
                return false;
            }

            int count = BreakHelper.GetBreaksCount(state, BreakHelper.GetElapsedHours(state.Shift));

            if (count <= state.Taken)
            {
                return false;
            }

            if (NurseFoodDeliveryHelper.ShouldPostponeNeed(employee, null) || TraumaStabilizationHelper.ShouldPostponeNeeds(employee))
            {
                // the break is taken after the meal of patients, or when nobody is collapsed
                return false;
            }

            float restNeed = employee.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest)?.m_currentValue ?? 0f;

            if (restNeed < Tweakable.Mod.NeedRestBreaksMinimumNeed())
            {
                // not tired, only this break is skipped, the next one is checked at its time
                state.Taken = count;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, skipping break, rest need {restNeed.ToString(CultureInfo.InvariantCulture)}");
                return false;
            }

            // the employee works until colleagues return, the break is taken later
            return NeedsHelper.IsAwayForNeeds(employee) || (!NeedsHelper.IsNeedsLimitReached(employee));
        }

        /// <summary>
        /// Checks if the employee, who is already away because of other needs, takes the next break earlier (at most half of the time between breaks)
        /// instead of leaving work again soon. The rest need has to be at least AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER.
        /// </summary>
        private static bool IsBreakClose(Entity employee)
        {
            BreakState state = NeedsHelper.IsAwayForNeeds(employee) ? BreakHelper.GetState(employee) : null;
            Need rest = employee.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest);

            return (state != null)
                && (rest != null)
                && (rest.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdTogether())
                && (!NeedsHelper.WasNeedPlanned(employee, rest))
                && (BreakHelper.GetBreaksCount(state, BreakHelper.GetElapsedHours(state.Shift) + (BreakHelper.GetIntervalHours(state.Shift) / 2f)) > state.Taken)
                && (!NurseFoodDeliveryHelper.ShouldPostponeNeed(employee, null))
                && (!TraumaStabilizationHelper.ShouldPostponeNeeds(employee));
        }

        /// <summary>
        /// Plans the break, when it is due or when it is close and the employee is already away. The procedure starts in the same way as procedures of needs.
        /// </summary>
        /// <returns><c>true</c> when the break was planned.</returns>
        public static bool TryToPlanBreak(Entity employee)
        {
            if ((!BreakHelper.IsBreakDue(employee)) && (!BreakHelper.IsBreakClose(employee)))
            {
                return false;
            }

            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            Department department = employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();
            Need rest = employee.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest);
            GameDBProcedure procedure = rest?.m_gameDBNeed.Entry.Procedure;

            // the employee must not wait for the break forever, it is skipped when it is not possible
            BreakHelper.SetBreakTaken(employee);

            if ((procedure == null)
                || procedureComponent.IsBusy()
                || (procedureComponent.GetProcedureAvailabilty(procedure, employee, department, AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) != ProcedureSceneAvailability.AVAILABLE))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, break is not possible, skipped");
                return false;
            }

            procedureComponent.StartProcedure(procedure, employee, department, AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
            procedureComponent.m_state.m_currentProcedureScript.GetEntity().SwitchState(ProcedureScriptPatch.STATE_RESERVED);

            NeedsHelper.SetNeedPlanned(employee, rest);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, planning break, rest need {rest.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
            return true;
        }

        /// <summary>
        /// The employee rests (planned break or critical rest need). All breaks until now and the next one, when it is close, are taken.
        /// </summary>
        public static void SetBreakTaken(Entity employee)
        {
            BreakState state = BreakHelper.GetState(employee);

            if (state != null)
            {
                state.Taken = Math.Max(
                    state.Taken,
                    BreakHelper.GetBreaksCount(state, BreakHelper.GetElapsedHours(state.Shift) + (BreakHelper.GetIntervalHours(state.Shift) / 2f)));
            }
        }

        /// <summary>
        /// Gets breaks of the employee in the current shift, <c>null</c> when the employee does not have any.
        /// </summary>
        private static BreakState GetState(Entity employee)
        {
            EmployeeComponent employeeComponent = employee?.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null)
                || (Tweakable.Mod.NeedRestBreaks() <= 0)
                || (DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift)
                || (employee.GetComponent<PerkComponent>()?.m_perkSet.HasPerk(Perks.Vanilla.HardWorker) ?? false))
            {
                return null;
            }

            Shift shift = employeeComponent.m_state.m_shift;
            int shiftDay = DayTime.Instance.GetDay();

            if ((shift == Shift.NIGHT) && (DayTime.Instance.GetDayTimeHours() < 12f))
            {
                // the night shift started yesterday
                shiftDay--;
            }

            BreakState state;
            bool known = BreakHelper.m_states.TryGetValue(employee.GetEntityID(), out state) && object.ReferenceEquals(state.Employee, employee);

            if (known && (state.Shift == shift) && (state.ShiftDay == shiftDay))
            {
                return state;
            }

            BreakHelper.RemoveMissingEmployees();

            state = new BreakState()
            {
                Employee = employee,
                Shift = shift,
                ShiftDay = shiftDay,
                Position = BreakHelper.GetPosition(employee, employeeComponent)
            };

            if (!known)
            {
                // hired employee or loaded game
                state.Taken = BreakHelper.GetBreaksCount(state, BreakHelper.GetElapsedHours(shift));
            }

            BreakHelper.m_states[employee.GetEntityID()] = state;
            return state;
        }

        /// <summary>
        /// Gets the number of breaks, which start until the time from the start of the shift.
        /// </summary>
        private static int GetBreaksCount(BreakState state, float elapsedHours)
        {
            float interval = BreakHelper.GetIntervalHours(state.Shift);
            float offset = state.Position * Math.Min(interval / 2f, BreakHelper.MaximumSpreadHours);
            int count = 0;

            for (int i = 1; i <= Tweakable.Mod.NeedRestBreaks(); i++)
            {
                if (elapsedHours >= ((i * interval) + offset))
                {
                    count++;
                }
            }

            return count;
        }

        private static float GetIntervalHours(Shift shift)
        {
            GameDBSchedule schedule = BreakHelper.GetSchedule(shift);

            return BreakHelper.GetHoursBetween(schedule.StartTime, schedule.EndTime) / (Tweakable.Mod.NeedRestBreaks() + 1);
        }

        /// <summary>
        /// Gets hours from the start of the shift, 0 when it is before the start (shifts change before the start of working time).
        /// </summary>
        private static float GetElapsedHours(Shift shift)
        {
            float elapsed = BreakHelper.GetHoursBetween(BreakHelper.GetSchedule(shift).StartTime, DayTime.Instance.GetDayTimeHours());

            return (elapsed > 20f) ? 0f : elapsed;
        }

        private static float GetHoursBetween(float from, float to)
        {
            return (to >= from) ? (to - from) : (to - from + 24f);
        }

        private static GameDBSchedule GetSchedule(Shift shift)
        {
            return Database.Instance.GetEntry<GameDBSchedule>(
                (shift == Shift.DAY) ? Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF : Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);
        }

        private static float GetPosition(Entity employee, EmployeeComponent employeeComponent)
        {
            DepartmentPersistentData department = employeeComponent.m_state.m_department.GetEntity()?.m_departmentPersistentData;

            if (department == null)
            {
                return 0f;
            }

            foreach (List<EntityIDPointer<Entity>> list in new List<EntityIDPointer<Entity>>[] { department.m_doctors, department.m_nurses, department.m_labSpecialists, department.m_civilianEmployees })
            {
                List<Entity> colleagues = list
                    .Select(p => p.GetEntity())
                    .Where(e => (e != null) && (e.GetComponent<EmployeeComponent>()?.m_state.m_shift == employeeComponent.m_state.m_shift))
                    .ToList();
                int index = colleagues.IndexOf(employee);

                if (index >= 0)
                {
                    return ((index + 0.5f) / colleagues.Count) - 0.5f;
                }
            }

            return 0f;
        }

        private static void RemoveMissingEmployees()
        {
            List<uint> missing = BreakHelper.m_states
                .Where(s => !object.ReferenceEquals(EntityManager.GetInstance().GetEntity(s.Key), s.Value.Employee))
                .Select(s => s.Key)
                .ToList();

            foreach (uint id in missing)
            {
                BreakHelper.m_states.Remove(id);
            }
        }
    }
}
