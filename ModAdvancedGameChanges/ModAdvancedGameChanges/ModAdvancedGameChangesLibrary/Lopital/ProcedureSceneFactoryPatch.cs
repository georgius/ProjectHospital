using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureSceneFactory))]
    public static class ProcedureSceneFactoryPatch
    {
        /// <summary>
        /// Vanilla availability of a lab test needs a lab specialist working in the laboratory, but they work in the laboratory on-call room.
        /// Only queries are changed (planning of examinations), lab tests never start as a procedure with scene.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureSceneFactory), nameof(ProcedureSceneFactory.CreateProcedureScene))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Department), typeof(Room), typeof(AccessRights), typeof(ProcedureSceneType), typeof(EquipmentListRules), typeof(StaffSelectionRules) })]
        public static void CreateProcedureScenePostfix(GameDBProcedure procedure, ProcedureSceneType procedureSceneType, ProcedureScene __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            if ((procedureSceneType == ProcedureSceneType.QUERY) && LaboratoryHelper.IsLabTest(procedure))
            {
                __result.m_availability = LaboratoryHelper.CanPerformLabTest(procedure) ? ProcedureSceneAvailability.AVAILABLE : ProcedureSceneAvailability.NO_ROOM;
            }
        }
    }
}
