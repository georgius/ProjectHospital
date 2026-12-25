using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(Department))]
    public static class DepartmentPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Department), nameof(Department.GetAverageSatisfactionPatients))]
        public static bool GetAverageSatisfactionPatientsPrefix(Department __instance, ref float __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            int totalSatisfaction = 0;
            int count = 0;

            foreach (EntityIDPointer<Entity> entityIDPointer in __instance.m_departmentPersistentData.m_patients)
            {
                if (__instance.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Pathology)
                    && !entityIDPointer.GetEntity().GetComponent<BehaviorPatient>().IsHidden())
                {
                    totalSatisfaction += entityIDPointer.GetEntity().GetComponent<MoodComponent>().GetTotalSatisfaction();
                    count++;
                }
            }

            if (count > 0)
            {
                __result = (float)totalSatisfaction / (100f * (float)count);
                return false;
            }

            // no patient is present: keep the last value of this day
            // the value is 0 from the start of day until the first patient, in that case return NaN as vanilla does (neutral for prestige)
            float lastSatisfaction = __instance.m_departmentPersistentData.m_todaysStatistics.m_averageSatisfactionPatients;
            __result = (lastSatisfaction == 0f) ? float.NaN : lastSatisfaction;

            return false;
        }

        /// <summary>
        /// Patients of specialized departments wait in emergency, their clinics can work only when emergency has a usable waiting room.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Department), nameof(Department.ValidateOutpatients))]
        public static void ValidateOutpatientsPostfix(Department __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ViewSettingsPatch.m_patientsThroughEmergency[SettingsManager.Instance.m_viewSettings].m_value))
            {
                return;
            }

            if (SpecializedClinicHelper.IsSpecializedClinic(__instance.GetDepartmentType()) && (!SpecializedClinicHelper.HasEmergencyWaitingRoom()))
            {
                __instance.m_departmentPersistentData.m_departmentValidity.m_outpatientRooms = false;
            }
        }

        // Vanilla clears all satisfaction modifiers of employee at the start of his/her shift. Boss and room environment are checked
        // only when the employee arrives to hospital and to workplace, so employees who arrived before the shift would lose them.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Department), "OnShiftStart", new Type[] { typeof(EntityIDPointer<Entity>), typeof(Shift) })]
        public static void OnShiftStartPostfix(EntityIDPointer<Entity> character, Shift shift)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            Entity entity = character.GetEntity();
            EmployeeComponent employeeComponent = entity?.GetComponent<EmployeeComponent>();
            Behavior behavior = entity?.GetComponent<Behavior>();

            if ((employeeComponent == null) || (behavior == null) || (employeeComponent.m_state.m_shift != shift) || behavior.IsHidden())
            {
                // not reset or still at home, employee at home is checked when he/she arrives
                return;
            }

            EmployeeSatisfactionHelper.CheckModifiers(entity);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{entity.Name}, shift started, satisfaction: {entity.GetComponent<MoodComponent>().GetTotalSatisfaction().ToString(CultureInfo.InvariantCulture)}");
        }
    }
}
