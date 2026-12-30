using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;
using System.Reflection;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(Hospital))]
    public static class HospitalPatch
    {
        /// <summary>
        /// Hours before and after start of the shift, when the shift is changing.
        /// </summary>
        private const float ShiftChangeHours = 0.5f;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.CreateNew))]
        public static bool CreateNewPrefix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"Patching hospital");

            GameDBSchedule staffDayShift = Database.Instance.GetEntry<GameDBSchedule>(Constants.Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF);
            GameDBSchedule staffNightShift = Database.Instance.GetEntry<GameDBSchedule>(Constants.Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);
            GameDBSchedule staffMorningChange = Database.Instance.GetEntry<GameDBSchedule>(Constants.Schedules.Vanilla.SCHEDULE_SHIFT_CHANGE_MORNING);
            GameDBSchedule staffEveningChange = Database.Instance.GetEntry<GameDBSchedule>(Constants.Schedules.Vanilla.SCHEDULE_SHIFT_CHANGE_EVENING);

            if (ViewSettingsPatch.m_staffShiftsEqual[SettingsManager.Instance.m_viewSettings].m_value)
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"Making staff shifts equal");

                // we need that staff day shift starts at least at 3h and at most 20h
                // each shift will be 12h
                float staffDayShiftStart = UnityEngine.Mathf.Min(20f, UnityEngine.Mathf.Max(3f, staffDayShift.StartTime));
                float staffDayShiftEnd = staffDayShiftStart + 12f;
                if (staffDayShiftEnd > 24f)
                {
                    staffDayShiftEnd -= 24f;
                }

                HospitalPatch.SetScheduleTimes(staffDayShift, staffDayShiftStart, staffDayShiftEnd);
                HospitalPatch.SetScheduleTimes(staffNightShift, staffDayShiftEnd, staffDayShiftStart);
            }

            // patients cannot collapse from 0.5 hour before to 0.5 hour after shift change (see BehaviorPatient.CanCollapse),
            // vanilla times do not match start of shifts
            HospitalPatch.SetShiftChangeTimes(staffMorningChange, staffDayShift);
            HospitalPatch.SetShiftChangeTimes(staffEveningChange, staffNightShift);

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.CheckDepartmentJanitorBoss))]
        public static bool CheckDepartmentJanitorBossPrefix(Entity janitor, Hospital __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Department department = janitor.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();
            Department emergencyDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));
            EmployeeComponent employeeComponent = janitor.GetComponent<EmployeeComponent>();
            Entity janitorManager = Hospital.Instance.GetJanitorManager();

            if (employeeComponent.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment))
            {
                // employee is in training department

                if (WorkplaceHelper.IsSupervisedByTrainingChief(employeeComponent))
                {
                    // employee is in janitor training workspace or in consultant room
                    // supervisor is always chief doctor of training department, never janitor manager

                    employeeComponent.m_state.m_supervisor = department.m_departmentPersistentData.m_chiefDoctor;

                    return false;
                }

                // employee does not have a workplace or is not in janitor training workspace nor consultant room
                if (janitorManager != null)
                {
                    employeeComponent.m_state.m_supervisor = janitorManager;
                }
                else if (department.m_departmentPersistentData.m_chiefDoctor != null)
                {
                    employeeComponent.m_state.m_supervisor = department.m_departmentPersistentData.m_chiefDoctor;
                }

                return false;
            }

            // other departments, we will use original method logic
            if (janitorManager != null)
            {
                employeeComponent.m_state.m_supervisor = janitorManager;
            }
            else if (department.m_departmentPersistentData.m_chiefDoctor != null)
            {
                employeeComponent.m_state.m_supervisor = department.m_departmentPersistentData.m_chiefDoctor;
            }
            else if (emergencyDepartment.m_departmentPersistentData.m_chiefDoctor != null)
            {
                employeeComponent.m_state.m_supervisor = emergencyDepartment.m_departmentPersistentData.m_chiefDoctor;
            }

            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.HasJanitorManager))]
        public static void HasJanitorManagerPostfix(Entity character, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!__result))
            {
                return;
            }

            // janitor in trainee room or consultant room of training department is not managed by janitor manager
            // (character panel: no selection of rooms to clean)
            if (WorkplaceHelper.IsSupervisedByTrainingChief(character.GetComponent<EmployeeComponent>()))
            {
                __result = false;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.UpdateJanitorBosses))]
        public static bool UpdateJanitorBossesPrefix(Hospital __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            foreach (Entity entity in Hospital.Instance.m_characters)
            {
                if (entity.GetComponent<BehaviorJanitor>() != null)
                {
                    __instance.CheckDepartmentJanitorBoss(entity);
                    entity.GetComponent<EmployeeComponent>().CheckBossModifiers();
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Hospital), "ValidateCharacters")]
        public static bool ValidateCharactersPrefix(Hospital __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            foreach (Entity entity in __instance.m_characters)
            {
                BehaviorPedestrian pedestrian = entity.GetComponent<BehaviorPedestrian>();
                if (pedestrian != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{entity.Name ?? "NULL"}, setting voice and name");

                    entity.GetComponent<CharacterPersonalInfoComponent>().ChooseVoice(true);
                    entity.Name = "Pedestrian " + entity.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName();
                }
            }

            return true;
        }

        private static void SetShiftChangeTimes(GameDBSchedule shiftChange, GameDBSchedule shift)
        {
            // the time can be over midnight, then start time is higher than end time
            HospitalPatch.SetScheduleTimes(
                shiftChange,
                UnityEngine.Mathf.Repeat(shift.StartTime - HospitalPatch.ShiftChangeHours, 24f),
                UnityEngine.Mathf.Repeat(shift.StartTime + HospitalPatch.ShiftChangeHours, 24f));
        }

        private static void SetScheduleTimes(GameDBSchedule schedule, float startTime, float endTime)
        {
            Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"Setting schedule {schedule.DatabaseID}, start time {startTime.ToString(CultureInfo.InvariantCulture)}, end time {endTime.ToString(CultureInfo.InvariantCulture)}");

            var scheduleType = typeof(GameDBSchedule);

            var startTimeProperty = scheduleType.GetProperty(nameof(GameDBSchedule.StartTime), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var startTimeSetMethod = startTimeProperty.GetSetMethod(true);

            var endTimeProperty = scheduleType.GetProperty(nameof(GameDBSchedule.EndTime), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var endTimeSetMethod = endTimeProperty.GetSetMethod(true);

            startTimeSetMethod.Invoke(schedule, new object[] { startTime });
            endTimeSetMethod.Invoke(schedule, new object[] { endTime });
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.Validate))]
        public static void ValidatePostfix()
        {
            if (ViewSettingsPatch.m_enabled)
            {
                MealTrayHelper.ReturnAbandonedTrays();
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hospital), nameof(Hospital.OnDayStart))]
        public static void OnDayStartPostfix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            // once per day (EmployeeComponent.OnDayStart runs once per floor)
            ModAdvancedGameChanges.Helpers.TraineeExamHelper.UpdateExamRetakeDays();
        }
    }
}
