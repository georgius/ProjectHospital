using HarmonyLib;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(HospitalManagementDepartmentStatisticsController))]
    public static class HospitalManagementDepartmentStatisticsControllerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(HospitalManagementDepartmentStatisticsController), "UpdatePatients")]
        public static bool UpdatePatientsPrefix(out RadiologyVisitorsHelper.OriginalPatients __state)
        {
            // gauge of waiting patients
            __state = RadiologyVisitorsHelper.AddVisitors(false);

            return true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(HospitalManagementDepartmentStatisticsController), "UpdatePatients")]
        public static void UpdatePatientsFinalizer(RadiologyVisitorsHelper.OriginalPatients __state)
        {
            RadiologyVisitorsHelper.Restore(__state);
        }
    }
}
