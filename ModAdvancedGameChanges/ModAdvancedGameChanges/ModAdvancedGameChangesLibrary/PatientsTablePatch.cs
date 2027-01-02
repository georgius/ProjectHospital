using HarmonyLib;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(PatientsTable))]
    public static class PatientsTablePatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PatientsTable), nameof(PatientsTable.Update))]
        public static bool UpdatePrefix(PatientsTable __instance, PatientsTableCategory ___m_category, out RadiologyVisitorsHelper.OriginalPatients __state)
        {
            // list of bookmarked patients of all departments would contain the visitors twice
            __state = (___m_category == PatientsTableCategory.BOOKMARKED_ALL_DEPARTMENTS)
                ? null
                : (RadiologyVisitorsHelper.AddVisitors(true) ?? LaboratoryVisitorsHelper.AddVisitors());

            return true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(PatientsTable), nameof(PatientsTable.Update))]
        public static void UpdateFinalizer(RadiologyVisitorsHelper.OriginalPatients __state)
        {
            LaboratoryVisitorsHelper.Restore(__state);
        }
    }
}
