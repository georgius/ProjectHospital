using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;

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
        /// Vanilla searches food and lunch only in one department. Employees with more own departments (see <see cref="NeedsHelper.GetOwnDepartments"/>)
        /// use the better object of all of them. The scene of the other department is created by the same vanilla method,
        /// it is not extended again, because it is not the department of the employee.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureSceneFactory), nameof(ProcedureSceneFactory.CreateProcedureScene))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Department), typeof(Room), typeof(AccessRights), typeof(ProcedureSceneType), typeof(EquipmentListRules), typeof(StaffSelectionRules) })]
        public static void CreateProcedureSceneOwnDepartmentsPostfix(GameDBProcedure procedure, Entity patient, Department department, Room patientRoom, AccessRights accessRights, ProcedureSceneType procedureSceneType, EquipmentListRules equipmentListRules, StaffSelectionRules staffSelectionRulesOverride, ref ProcedureScene __result)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (equipmentListRules != EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT)
                || ((procedure.ProcedureScript != nameof(ProcedureScriptNeedHunger)) && (procedure.ProcedureScript != nameof(ProcedureScriptStaffLunch))))
            {
                return;
            }

            // query scene is shared by all queries, only availability is important there
            if ((procedureSceneType == ProcedureSceneType.QUERY) && (__result.m_availability == ProcedureSceneAvailability.AVAILABLE))
            {
                return;
            }

            List<Department> ownDepartments = NeedsHelper.GetOwnDepartments(patient, department);

            foreach (Department ownDepartment in ownDepartments)
            {
                if (ownDepartment == department)
                {
                    continue;
                }

                ProcedureScene scene = ProcedureSceneFactory.CreateProcedureScene(
                    procedure, patient, ownDepartment, patientRoom, accessRights, procedureSceneType, equipmentListRules, staffSelectionRulesOverride);

                if ((scene.m_availability == ProcedureSceneAvailability.AVAILABLE)
                    && ((__result.m_availability != ProcedureSceneAvailability.AVAILABLE)
                        || ProcedureSceneFactoryPatch.IsBetterObject(scene.m_equipment[0].GetEntity(), __result.m_equipment[0].GetEntity(), patient, ownDepartments, accessRights)))
                {
                    __result = scene;
                }
            }
        }

        /// <summary>
        /// Compares objects in the same order as vanilla: cafeteria or own departments on the same floor, own departments on other floors
        /// (closest floor first), other departments. The closer object is better in the same group.
        /// </summary>
        private static bool IsBetterObject(TileObject candidate, TileObject current, Entity character, List<Department> ownDepartments, AccessRights accessRights)
        {
            if (candidate == current)
            {
                return false;
            }

            int candidateGroup = ProcedureSceneFactoryPatch.GetObjectGroup(candidate, character, ownDepartments);
            int currentGroup = ProcedureSceneFactoryPatch.GetObjectGroup(current, character, ownDepartments);

            return (candidateGroup != currentGroup)
                ? (candidateGroup < currentGroup)
                : (ProcedureSceneFactoryPatch.GetDistance(candidate, character, accessRights) < ProcedureSceneFactoryPatch.GetDistance(current, character, accessRights));
        }

        private static int GetObjectGroup(TileObject tileObject, Entity character, List<Department> ownDepartments)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(tileObject.m_state.m_position, tileObject.GetFloorIndex());

            if ((room != null) && room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Vanilla.Cafeteria))
            {
                return 0;
            }

            return ownDepartments.Contains(tileObject.m_state.m_department.GetEntity())
                ? Math.Abs(tileObject.GetFloorIndex() - character.GetComponent<WalkComponent>().GetFloorIndex())
                : int.MaxValue;
        }

        private static float GetDistance(TileObject tileObject, Entity character, AccessRights accessRights)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();
            float distance = GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), tileObject.GetFloorIndex(), tileObject.m_state.m_position, accessRights);

            return (distance >= 0f) ? distance : float.MaxValue;
        }
    }
}
