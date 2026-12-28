using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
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

        /// <summary>
        /// Vanilla sends employees for food and lunch to cafeteria on any floor first. Employees use the place found by <see cref="NeedsHelper.FindFood"/> instead.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureSceneFactory), nameof(ProcedureSceneFactory.CreateProcedureScene))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Department), typeof(Room), typeof(AccessRights), typeof(ProcedureSceneType), typeof(EquipmentListRules), typeof(StaffSelectionRules) })]
        public static void CreateProcedureSceneFoodPostfix(GameDBProcedure procedure, Entity patient, Department department, AccessRights accessRights, EquipmentListRules equipmentListRules, ProcedureScene __result)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (equipmentListRules != EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT)
                || ((procedure.ProcedureScript != nameof(ProcedureScriptNeedHunger)) && (procedure.ProcedureScript != nameof(ProcedureScriptStaffLunch)))
                || (patient.GetComponent<EmployeeComponent>() == null))
            {
                return;
            }

            TileObject food = NeedsHelper.FindFood(patient, procedure, department, accessRights);

            __result.m_equipment[0] = food;
            __result.m_availability = (food != null) ? ProcedureSceneAvailability.AVAILABLE : ProcedureSceneAvailability.EQUIPMENT_UNAVAILABLE;
        }
    }
}
