using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(Floor))]
    public static class FloorPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Floor), nameof(Floor.OnDayStart))]
        public static bool OnDayStartPrefix(Floor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"floor {__instance.m_floorIndex}, on day start");

            int pedestrians = 0;
            foreach (Entity entity in Hospital.Instance.m_characters)
            {
                entity.GetComponent<EmployeeComponent>()?.OnDayStart();

                if (entity.GetComponent<BehaviorPedestrian>() != null)
                {
                    entity.GetComponent<BehaviorPedestrian>().m_state.m_respawnTimeSeconds = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(UnityEngine.Random.Range(0.5f, 2f));
                    pedestrians++;
                }
            }

            if (__instance.m_floorIndex == 0)
            {
                for (int i = pedestrians; i < Tweakable.Mod.PedestrianCount(); i++)
                {
                    var entity = LopitalEntityFactory.CreateCharacterPedestrian(__instance, new Vector2i(0, 2));
                    entity.GetComponent<BehaviorPedestrian>().m_state.m_respawnTimeSeconds = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(UnityEngine.Random.Range(0.5f, 2f));
                    __instance.AddCharacter(entity);
                }

                // remove pedestrians over allowed count (if possible)
                if (pedestrians > Tweakable.Mod.PedestrianCount())
                {
                    int j = 0;
                    while (j < Hospital.Instance.m_characters.Count)
                    {
                        Entity entity = Hospital.Instance.m_characters[j];

                        if (entity.GetComponent<BehaviorPedestrian>() != null)
                        {
                            switch (entity.GetComponent<BehaviorPedestrian>().m_state.m_state)
                            {
                                case BehaviorPedestrianState.Uninitialized:
                                case BehaviorPedestrianState.Idle:
                                    // safe to remove
                                    Hospital.Instance.m_characters.RemoveAt(j);
                                    break;
                                case BehaviorPedestrianState.Walking:
                                case BehaviorPedestrianState.IdleAtDestination:
                                case BehaviorPedestrianState.WalkingBack:
                                    // unsafe to remove, skip
                                    j++;
                                    break;
                                default:
                                    break;
                            }
                        }
                        else
                        {
                            j++;
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Floor), nameof(Floor.ValidateRooms))]
        public static IEnumerable<CodeInstruction> ValidateRoomsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            // vanilla: room type with tag lab_specialist_workspace and no lab specialist is MISSING_STAFF;
            // trainee room and consultant room of Training department have no required staff
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Ldstr, Tags.Vanilla.LabSpecialistWorkspace),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GameDBRoomType), nameof(GameDBRoomType.HasTag))))
                .ThrowIfInvalid("Floor.ValidateRooms: lab_specialist_workspace tag check not found")
                .Advance(1)
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FloorPatch), nameof(RoomTypeRequiresLabSpecialist))))
                .InstructionEnumeration();
        }

        // Replaces GameDBRoomType.HasTag(lab_specialist_workspace) in Floor.ValidateRooms; same stack signature (GameDBRoomType, string -> bool).
        public static bool RoomTypeRequiresLabSpecialist(GameDBRoomType roomType, string tag)
        {
            if (ViewSettingsPatch.m_enabled && (roomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace) || roomType.HasTag(Tags.Mod.ConsultantWorkspace)))
            {
                return false;
            }

            return roomType.HasTag(tag);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Floor), nameof(Floor.UpdateStaticNavigationData))]
        public static bool UpdateStaticNavigationData(Floor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            List<TileObject> elevators = __instance.m_elevators;
            __instance.m_elevators = MapScriptInterface.Instance.FindAllCenterObjectsWithTag(__instance.m_floorIndex, Tags.Vanilla.Elevator);

            for (int i = 0; i < __instance.m_size.m_x; i++)
            {
                for (int j = 0; j < __instance.m_size.m_y; j++)
                {
                    __instance.m_roomAccessRights[i, j] = AccessRights.PEDESTRIAN;

                    if (__instance.m_roomTiles[i, j] != null && __instance.m_roomTiles[i, j].m_roomPersistentData.m_roomType.Entry.AccessRights > AccessRights.PEDESTRIAN)
                    {
                        __instance.m_roomAccessRights[i, j] = __instance.m_roomTiles[i, j].m_roomPersistentData.m_roomType.Entry.AccessRights;
                    }
                }
            }

            GridMap.GetInstance().Recalculate(__instance.m_floorIndex, __instance.m_mapPersistentData.m_tileWalls, __instance.m_mapPersistentData.m_tiles,
                    __instance.m_mapPersistentData.m_mapLogisticsLayer.m_accessRights, __instance.m_roomAccessRights, __instance.m_elevators);

            if (__instance.ElevatorChanged(elevators, __instance.m_elevators))
            {
                UndoManager.sm_Instance.DiscardSnapshot(true);
            }

            for (int i = 0; i < __instance.m_size.m_x; i++)
            {
                for (int j = 0; j < __instance.m_size.m_y; j++)
                {
                    __instance.UpdateStaticMovementCost(new Vector2i(i, j));
                    __instance.UpdateStaticLookAheadMovementCost(new Vector2i(i, j));
                }
            }

            return false;
        }

        // also objects placed by moving and undo in build mode
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Floor), nameof(Floor.AddObject))]
        public static void AddObjectPostfix(TileObject __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            SampleStorageHelper.OnObjectCreated(__result);
        }

        // vanilla: wheelchair or stretcher with a waiting patient blocks objects next to it (e.g. X-ray table), they are not valid
        // and the room misses equipment, also after the patient leaves (the room is validated on load, at day start and in build mode)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Floor), "ValidateObjectsInARoom", new Type[] { typeof(Room), typeof(List<TileObject>) })]
        public static void ValidateObjectsInARoomPrefix(List<TileObject> allObjects, Floor __instance, out List<TileObject> __state)
        {
            __state = ViewSettingsPatch.m_enabled ? WaitingRoomParkingHelper.HideParkedVehicles(__instance, allObjects) : null;
        }

        // finalizer runs also after an exception, the vehicles must not be lost
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(Floor), "ValidateObjectsInARoom", new Type[] { typeof(Room), typeof(List<TileObject>) })]
        public static void ValidateObjectsInARoomFinalizer(Floor __instance, List<TileObject> __state)
        {
            if (__state != null)
            {
                WaitingRoomParkingHelper.ShowParkedVehicles(__instance, __state);
            }
        }

        // vanilla clears users at home only for employees; patient who left can keep a chair reserved
        // (see WalkComponentPatch), release it on validation (day start after recycling patients, after dismissing a character);
        // a returning patient is switched from Left back to Spawned before validation, so both states mean "not in hospital"
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Floor), "ValidateObject")]
        public static void ValidateObjectPostfix(TileObject tileObject)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            Entity user = tileObject.User;
            BehaviorPatient patient = user?.GetComponent<BehaviorPatient>();

            if ((patient != null)
                && ((patient.m_state.m_patientState == PatientState.Left)
                    || (patient.m_state.m_patientState == PatientState.Spawned)
                    || (patient.m_state.m_patientState == PatientState.SpawnedFromDisabledInsurance)))
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{tileObject.m_state.m_gameDBObject.Entry.DatabaseID} at {tileObject.m_state.m_position}, user {user.Name} not in hospital ({patient.m_state.m_patientState}), cleared");

                tileObject.User = null;
            }
        }
    }

    public static class FloorExtensions
    {
        public static void UpdateStaticMovementCost(this Floor instance, Vector2i position)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStaticMovementCost", position);
        }

        public static void UpdateStaticLookAheadMovementCost(this Floor instance, Vector2i position)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStaticLookAheadMovementCost", position);
        }

        public static bool ElevatorChanged(this Floor instance, List<TileObject> originalElevators, List<TileObject> newElevators)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "ElevatorChanged", originalElevators, newElevators);
        }
    }
}