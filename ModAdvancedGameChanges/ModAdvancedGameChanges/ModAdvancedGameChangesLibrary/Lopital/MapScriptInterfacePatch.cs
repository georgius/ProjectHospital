using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(MapScriptInterface))]
    public static class MapScriptInterfacePatch
    {
        // Vanilla FindClosestWorkspace (placing an employee at a free desk, e.g. after hiring) drops the found desk
        // when the room at the position accepts outpatients or belongs to radiology and already has an employee in the shift:
        //   if (room != null && (room.AcceptsOutpatients || room.department == DPT_RADIOLOGY) && room.GetEmployeeCount(shift) > 0) => NOTIF_ROOM_FULL
        // The radiology on-call room has a workspace for each lab specialist.
        // Vanilla also skips desks with a computer used by anybody (entity.User == null), so an employee hired to a desk in the trainee room
        // where somebody was just studying got the closest other desk. Only the owner of the desk in the shift is important.
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MapScriptInterface), nameof(MapScriptInterface.FindClosestWorkspace))]
        public static IEnumerable<CodeInstruction> FindClosestWorkspaceTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            instructions = new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(TileObject), nameof(TileObject.User))),
                    new CodeMatch(instruction => (instruction.opcode == OpCodes.Brtrue) || (instruction.opcode == OpCodes.Brtrue_S)))
                .ThrowIfInvalid("MapScriptInterface.FindClosestWorkspace: check of desk user not found")
                .SetInstruction(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MapScriptInterfacePatch), nameof(GetUserBlockingWorkspace))))
                .InstructionEnumeration();

            return RadiologyOnCallRoomHelper.SkipRadiologyOnCallRoomInSingleEmployeeCheck(instructions, "MapScriptInterface.FindClosestWorkspace");
        }

        public static Entity GetUserBlockingWorkspace(TileObject desk)
        {
            return ViewSettingsPatch.m_enabled ? null : desk.User;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapScriptInterface), nameof(MapScriptInterface.FindClosestDirtyTileInARoom))]
        public static bool FindClosestDirtyTileInARoomPrefix(Room room, Vector2i characterPosition, MapScriptInterface __instance, ref Vector2i __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // unlike vanilla, the distance decides, the dirt level only between tiles in the same distance
            float dirtLevel = 0f;
            float minDistance = float.MaxValue;
            __result = Vector2i.ZERO_VECTOR;
            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (room.IsPositionInRoom(new Vector2i(i, j)) && floor.m_mapPersistentData.m_tiles[i, j].m_dirtType == DirtType.BLOOD && floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > 0f && floor.m_roomTiles[i, j] != null && floor.m_mapPersistentData.m_tiles[i, j].m_user == null && floor.m_tileObjects[i, j].GetAllObjects().Count == 0 && floor.m_accessibility[i, j] != 2)
                    {
                        float taxiDistanceCost = Pathfinder.getTaxiDistanceCost(characterPosition, new Vector2i(i, j));
                        if ((taxiDistanceCost < minDistance) || ((taxiDistanceCost == minDistance) && (floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > dirtLevel)))
                        {
                            dirtLevel = floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel;
                            minDistance = taxiDistanceCost;
                            __result = new Vector2i(i, j);
                        }
                    }
                }
            }

            if (dirtLevel > 0f)
            {
                return false;
            }

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (room.IsPositionInRoom(new Vector2i(i, j)) && floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > BehaviorJanitorPatch.CleanTileThreshold && floor.m_roomTiles[i, j] != null && floor.m_mapPersistentData.m_tiles[i, j].m_user == null && floor.m_tileObjects[i, j].GetAllObjects().Count == 0 && floor.m_accessibility[i, j] != 2)
                    {
                        float taxiDistanceCost2 = Pathfinder.getTaxiDistanceCost(characterPosition, new Vector2i(i, j));
                        if ((taxiDistanceCost2 < minDistance) || ((taxiDistanceCost2 == minDistance) && (floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > dirtLevel)))
                        {
                            dirtLevel = floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel;
                            minDistance = taxiDistanceCost2;
                            __result = new Vector2i(i, j);
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapScriptInterface), nameof(MapScriptInterface.FindClosestFreeObjectWithTags))]
        [HarmonyPatch(new Type[] { typeof(Entity), typeof(Entity), typeof(Vector2i), typeof(Room), typeof(string[]), typeof(AccessRights), typeof(bool), typeof(DatabaseEntryRef<GameDBRoomType>[]), typeof(bool) })]
        public static bool FindClosestFreeObjectWithTagsPrefix(Entity character, Entity owner, Vector2i position, Room room, string[] tags, AccessRights accessRights, bool allowObjectsWithAttachments, DatabaseEntryRef<GameDBRoomType>[] roomTypes, bool allowedOutsideOfRoom, MapScriptInterface __instance, ref TileObject __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            float distance = float.MaxValue;
            __result = null;

            if (room == null)
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"Looking for object in NULL room!");
                return false;
            }

            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (room.IsPositionInRoom(new Vector2i(i, j)) 
                        && ((floor.m_mapPersistentData.m_mapLogisticsLayer.m_accessRights[i, j] <= accessRights) 
                            || ((floor.m_mapPersistentData.m_mapLogisticsLayer.m_accessRights[i, j] == AccessRights.BIOHAZARD) && (accessRights == AccessRights.PATIENT_PROCEDURE))
                            || ((accessRights == AccessRights.PATIENT) && (floor.m_accessibilityPatients[i, j] != 2))))
                    {
                        TileObjects tileObjects = floor.m_tileObjects[i, j];
                        Room roomAt = floor.m_roomTiles[i, j];

                        bool validRoom = (roomAt == null);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.OK);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.MISSING_STAFF);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.DEPARTMENT_CLOSED);
                        validRoom |= ((accessRights >= AccessRights.STAFF) && (roomAt?.m_roomPersistentData.m_valid == RoomValidity.INACCESSIBLE_PATIENTS));

                        if ((character.GetComponent<HospitalizationComponent>() != null) 
                            && character.GetComponent<HospitalizationComponent>().IsHospitalized() 
                            && (roomAt != null)
                            && roomAt.m_roomPersistentData.m_roomType.Entry.AcceptsOutpatients)
                        {
                            validRoom = false;
                        }

                        bool evaluate = (roomTypes == null) || (allowedOutsideOfRoom && (roomAt == null));

                        if ((!evaluate) && validRoom && (roomTypes != null) && (roomAt != null))
                        {
                            foreach (DatabaseEntryRef<GameDBRoomType> databaseEntryRef in roomTypes)
                            {
                                if (databaseEntryRef.Entry == roomAt.m_roomPersistentData.m_roomType.Entry)
                                {
                                    evaluate = true;
                                }
                            }
                        }

                        if (evaluate && validRoom)
                        {
                            if ((tileObjects.m_centerObject != null) 
                                && tileObjects.m_centerObject.HasAllTags(tags) 
                                && ((tileObjects.m_centerObject.User == null) || (tileObjects.m_centerObject.User == character)) 
                                && ((tileObjects.m_centerObject.Owner == null) || (tileObjects.m_centerObject.Owner == owner)) 
                                && (!tileObjects.m_centerObject.IsBroken()) 
                                && tileObjects.m_centerObject.IsValid() 
                                && (allowObjectsWithAttachments || (tileObjects.m_attachmentObject == null)))
                            {
                                if ((tileObjects.m_centerObject.m_state.m_compositeParent.GetEntity() != null) 
                                    && tileObjects.m_centerObject.m_state.m_compositeParent.GetEntity().HasUnusablePart())
                                {
                                    continue;
                                }

                                float tempDistance = GridMap.GetInstance().GetDistance(
                                    character.GetComponent<WalkComponent>().GetFloorIndex(), 
                                    character.GetComponent<WalkComponent>().GetCurrentTile(), 
                                    room.GetFloorIndex(), 
                                    new Vector2i(i, j), 
                                    accessRights);

                                if ((tempDistance >= 0f) && (tempDistance < distance))
                                {
                                    __result = tileObjects.m_centerObject;
                                    distance = tempDistance;
                                }
                            }

                            foreach (TileObject tileObject in tileObjects.GetAllNonCenterObjects())
                            {
                                if ((tileObject != null) 
                                    && tileObject.HasAllTags(tags) 
                                    && ((tileObject.User == null) || (tileObject.User == character)) 
                                    && ((tileObject.Owner == null) || (tileObject.Owner == owner)) 
                                    && (!tileObject.IsBroken()) 
                                    && tileObject.IsValid())
                                {
                                    float tempDistance = GridMap.GetInstance().GetDistance(
                                        character.GetComponent<WalkComponent>().GetFloorIndex(), 
                                        character.GetComponent<WalkComponent>().GetCurrentTile(), 
                                        room.GetFloorIndex(), 
                                        new Vector2i(i, j), 
                                        accessRights);

                                    if ((tempDistance >= 0f) && (tempDistance < distance))
                                    {
                                        __result = tileObject;
                                        distance = tempDistance;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapScriptInterface), nameof(MapScriptInterface.FindClosestFreeObjectWithTagsAndRoomTags))]
        public static bool FindClosestFreeObjectWithTagsAndRoomTagsPrefix(Vector2i position, int floorIndex, Department department, string[] tags, AccessRights accessRights, string[] roomTags, MapScriptInterface __instance, ref TileObject __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            int distance = int.MaxValue;
            __result = null;

            foreach (EntityIDPointer<TileObject> entityIDPointer in department.m_departmentPersistentData.m_objects)
            {
                TileObject entity = entityIDPointer.GetEntity();
                Floor floor = Hospital.Instance.m_floors[entity.GetFloorIndex()];

                if (floor.m_mapPersistentData.m_mapLogisticsLayer.m_accessRights[entity.m_state.m_position.m_x, entity.m_state.m_position.m_y] <= accessRights)
                {
                    int tempFloorDistance = Math.Abs(floorIndex - entity.GetFloorIndex()) * 100;
                    int tempDistance = (entity.m_state.m_position.m_x - position.m_x) * (entity.m_state.m_position.m_x - position.m_x) + (entity.m_state.m_position.m_y - position.m_y) * (entity.m_state.m_position.m_y - position.m_y) + tempFloorDistance * tempFloorDistance;

                    if (entity.HasAllTags(tags) && (entity.User == null) && (entity.Owner == null) && (!entity.IsBroken()) && (tempDistance < distance) && entity.IsValid())
                    {
                        Room roomAt = __instance.GetRoomAt(entity.m_state.m_position, entity.GetFloorIndex());

                        bool validRoom = (roomAt == null);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.OK);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.MISSING_STAFF);
                        validRoom |= (roomAt?.m_roomPersistentData.m_valid == RoomValidity.DEPARTMENT_CLOSED);
                        validRoom |= ((accessRights >= AccessRights.STAFF) && (roomAt?.m_roomPersistentData.m_valid == RoomValidity.INACCESSIBLE_PATIENTS));

                        AccessRights roomAccessRights = roomAt?.m_roomPersistentData.m_roomType.Entry.AccessRights ?? accessRights;

                        if (validRoom
                            && (roomAccessRights <= accessRights)
                            && ((roomTags == null) || ((roomTags != null) && (roomAt != null) && roomAt.m_roomPersistentData.m_roomType.Entry.HasAnyTag(roomTags))))
                        {
                            __result = entity;
                            distance = tempDistance;
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapScriptInterface), nameof(MapScriptInterface.FindDirtiestTileInARoom))]
        public static bool FindDirtiestTileInARoomPrefix(Room room, bool bloodOnly, int threshold, MapScriptInterface __instance, ref Vector2i __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            float dirtLevel = 0f;
            __result = Vector2i.ZERO_VECTOR;
            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (room.IsPositionInRoom(new Vector2i(i, j)) && floor.m_mapPersistentData.m_tiles[i, j].m_dirtType == DirtType.BLOOD && floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > dirtLevel && floor.m_roomTiles[i, j] != null && floor.m_mapPersistentData.m_tiles[i, j].m_user == null && floor.m_tileObjects[i, j].GetAllObjects().Count == 0 && floor.m_accessibility[i, j] != 2)
                    {
                        dirtLevel = floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel;
                        __result = new Vector2i(i, j);
                    }
                }
            }

            if (dirtLevel > 0f)
            {
                return false;
            }
            if (bloodOnly)
            {
                __result = Vector2i.ZERO_VECTOR;
                return false;
            }

            for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
            {
                for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                {
                    if (room.IsPositionInRoom(new Vector2i(i, j)) && floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > (float)threshold && floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel > dirtLevel && floor.m_roomTiles[i, j] != null && floor.m_mapPersistentData.m_tiles[i, j].m_user == null && floor.m_tileObjects[i, j].GetAllObjects().Count == 0 && floor.m_accessibility[i, j] != 2)
                    {
                        dirtLevel = floor.m_mapPersistentData.m_tiles[i, j].m_dirtLevel;
                        __result = new Vector2i(i, j);
                    }
                }
            }

            return false;
        }

        public const int AnyFloor = -1;

        /// <summary>
        /// Finds the dirtiest tile in not reserved department rooms accepted by filter, tiles with blood first.
        /// </summary>
        /// <param name="floorIndex">The floor to search or <see cref="AnyFloor"/>.</param>
        public static Vector3i FindDirtiestTileInDepartmentRooms(Department department, int floorIndex, int threshold, Predicate<Room> filter)
        {
            Vector3i result = Vector3i.ZERO_VECTOR;
            bool resultBlood = false;
            float dirtLevel = 0f;

            foreach (EntityIDPointer<Room> roomPointer in department.m_departmentPersistentData.m_rooms)
            {
                Room room = roomPointer.GetEntity();

                if ((room == null)
                    || ((floorIndex != MapScriptInterfacePatch.AnyFloor) && (room.GetFloorIndex() != floorIndex))
                    || (room.m_roomPersistentData.m_reservedByCharacter != null)
                    || (!filter(room)))
                {
                    continue;
                }

                Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];

                for (int i = room.m_roomPersistentData.m_positionBottom.m_x; i <= room.m_roomPersistentData.m_positionTop.m_x; i++)
                {
                    for (int j = room.m_roomPersistentData.m_positionBottom.m_y; j <= room.m_roomPersistentData.m_positionTop.m_y; j++)
                    {
                        Tile tile = floor.m_mapPersistentData.m_tiles[i, j];
                        bool blood = (tile.m_dirtType == DirtType.BLOOD) && (tile.m_dirtLevel > 0f);

                        if (((!blood) && (tile.m_dirtLevel <= (float)threshold))
                            || (resultBlood && (!blood))
                            || ((blood == resultBlood) && (tile.m_dirtLevel <= dirtLevel)))
                        {
                            continue;
                        }

                        if (room.IsPositionInRoom(new Vector2i(i, j))
                            && (tile.m_user == null)
                            && (floor.m_tileObjects[i, j].GetAllObjects().Count == 0)
                            && (floor.m_accessibility[i, j] != 2))
                        {
                            result = new Vector3i(i, j, room.GetFloorIndex());
                            resultBlood = blood;
                            dirtLevel = tile.m_dirtLevel;
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Finds the closest dirty outdoor tile on the floor (e.g. pavement, bridge or balcony), tiles with blood first.
        /// Tiles in locked area (e.g. public pavement, only on the ground floor) are used only when there is no other dirty tile.
        /// Skips ambulance parking and floors which do not get dirty (grass, road, no floor on upper floors).
        /// </summary>
        public static Vector2i FindClosestDirtyOutdoorsTile(Vector2i position, int floorIndex, int threshold)
        {
            Vector2i result = MapScriptInterfacePatch.FindClosestDirtyOutdoorsTile(position, floorIndex, threshold, false);

            if ((result == Vector2i.ZERO_VECTOR) && (floorIndex == 0))
            {
                result = MapScriptInterfacePatch.FindClosestDirtyOutdoorsTile(position, floorIndex, threshold, true);
            }

            return result;
        }

        private static Vector2i FindClosestDirtyOutdoorsTile(Vector2i position, int floorIndex, int threshold, bool locked)
        {
            Floor floor = Hospital.Instance.m_floors[floorIndex];
            Vector2i result = Vector2i.ZERO_VECTOR;
            bool resultBlood = false;
            int minDistance = int.MaxValue;

            for (int i = 0; i < floor.Size.m_x; i++)
            {
                for (int j = 0; j < floor.Size.m_y; j++)
                {
                    Tile tile = floor.m_mapPersistentData.m_tiles[i, j];
                    bool blood = (tile.m_dirtType == DirtType.BLOOD) && (tile.m_dirtLevel > 0f);

                    if (((!blood) && (tile.m_dirtLevel <= (float)threshold)) || (resultBlood && (!blood)))
                    {
                        continue;
                    }

                    int distance = (i - position.m_x) * (i - position.m_x) + (j - position.m_y) * (j - position.m_y);
                    if ((blood == resultBlood) && (distance >= minDistance))
                    {
                        continue;
                    }

                    Vector2i tilePosition = new Vector2i(i, j);

                    // tile [0, 0] (in locked area) cannot be returned, it means that nothing was found
                    if ((tilePosition != Vector2i.ZERO_VECTOR)
                        && floor.IsOutdoors(tilePosition)
                        && (floor.IsLocked(tilePosition) == locked)
                        && (tile.FloorType != null)
                        && (tile.FloorType.MaxDirtLevel > 0)
                        && (tile.m_user == null)
                        && (!floor.m_tileObjects[i, j].IsAnyObjectBlocking())
                        && (floor.m_accessibility[i, j] != 2)
                        && (!AmbulanceManager.Instance.IsParkingAt(tilePosition, floor)))
                    {
                        result = tilePosition;
                        resultBlood = blood;
                        minDistance = distance;
                    }
                }
            }

            return result;
        }

        public static Vector3i GetRandomFreePlaceInRoomTypeInDepartment(WalkComponent walkComponent, string roomType, Department department, AccessRights accessRights)
        {
            GameDBRoomType gameRoomType = Database.Instance.GetEntry<GameDBRoomType>(roomType);
            if (gameRoomType == null)
            {
                return Vector3i.ZERO_VECTOR;
            }

            Vector3i instancePosition = new Vector3i(walkComponent.GetCurrentTile().m_x, walkComponent.GetCurrentTile().m_y, walkComponent.GetFloorIndex());

            List<Room> departmentRooms = MapScriptInterface.Instance.FindValidRoomsWithType(gameRoomType, department);
            int minDistance = int.MaxValue;
            Vector3i selectedPosition = Vector3i.ZERO_VECTOR;

            foreach (var departmentRoom in departmentRooms)
            {
                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(departmentRoom, accessRights);
                if (position != Vector2i.ZERO_VECTOR)
                {
                    Vector3i roomPosition = new Vector3i(position.m_x, position.m_y, departmentRoom.GetFloorIndex());
                    int distance = (roomPosition - instancePosition).LengthSquaredWithPenalty();

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        selectedPosition = roomPosition;
                    }
                }
            }

            return selectedPosition;
        }

        public static Vector3i GetRandomFreePlaceInRoomTypeAnywhere(WalkComponent walkComponent, string roomType, AccessRights accessRights)
        {
            GameDBRoomType gameRoomType = Database.Instance.GetEntry<GameDBRoomType>(roomType);
            if (gameRoomType == null)
            {
                return Vector3i.ZERO_VECTOR;
            }

            Vector3i instancePosition = new Vector3i(walkComponent.GetCurrentTile().m_x, walkComponent.GetCurrentTile().m_y, walkComponent.GetFloorIndex());

            int minDistance = int.MaxValue;
            Vector3i selectedPosition = Vector3i.ZERO_VECTOR;

            foreach (var department in Hospital.Instance.m_departments)
            {
                List<Room> departmentRooms = MapScriptInterface.Instance.FindValidRoomsWithType(gameRoomType, department);

                foreach (var departmentRoom in departmentRooms)
                {
                    Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(departmentRoom, accessRights);
                    if (position != Vector2i.ZERO_VECTOR)
                    {
                        Vector3i roomPosition = new Vector3i(position.m_x, position.m_y, departmentRoom.GetFloorIndex());
                        int distance = (roomPosition - instancePosition).LengthSquaredWithPenalty();

                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            selectedPosition = roomPosition;
                        }
                    }
                }
            }

            return selectedPosition;
        }

        public static Vector3i GetRandomFreePlaceInRoomTypePreferDepartment(WalkComponent walkComponent, string roomType, Department department, AccessRights accessRights)
        {
            Vector3i currentPosition = new Vector3i(walkComponent.GetCurrentTile().m_x, walkComponent.GetCurrentTile().m_y, walkComponent.GetFloorIndex());
            Vector3i position = Vector3i.ZERO_VECTOR;

            // the closest place in own departments
            foreach (Department ownDepartment in NeedsHelper.GetOwnDepartments(walkComponent.m_entity, department))
            {
                Vector3i temp = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypeInDepartment(walkComponent, roomType, ownDepartment, accessRights);

                if ((temp != Vector3i.ZERO_VECTOR)
                    && ((position == Vector3i.ZERO_VECTOR)
                        || ((temp - currentPosition).LengthSquaredWithPenalty() < (position - currentPosition).LengthSquaredWithPenalty())))
                {
                    position = temp;
                }
            }

            position = (position != Vector3i.ZERO_VECTOR) ? position : MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypeAnywhere(walkComponent, roomType, accessRights);

            return position;
        }

        public static Vector3i GetRandomFreePlaceInRoomTypePreferDepartment(Behavior instance, string roomType, Department department, AccessRights accessRights)
        {
            return MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(instance.GetComponent<WalkComponent>(), roomType, department, accessRights);
        }

        public static List<Entity> FindLabSpecialistsAssignedToRoom(Room room, bool hasToBeFree, Department department, GameDBEmployeeRole role, GameDBSkill skill)
        {
            List<Entity> result = new List<Entity>();

            List<Department> departments = new List<Department>();
            if (department != null)
            {
                departments.Add(department);
            }
            else
            {
                departments.AddRange(Hospital.Instance.m_departments);
            }

            foreach (Department queryDepartment in departments)
            {
                List<EntityIDPointer<Entity>> labSpecialists = queryDepartment.m_departmentPersistentData.m_labSpecialists;

                foreach (EntityIDPointer<Entity> labSpecialistPointer in labSpecialists)
                {
                    Entity labSpecialist = labSpecialistPointer.GetEntity();
                    BehaviorLabSpecialist behavior = labSpecialist.GetComponent<BehaviorLabSpecialist>();
                    EmployeeComponent employee = labSpecialist.GetComponent<EmployeeComponent>();

                    if ((employee != null)
                        && (DayTime.Instance.GetShift() == employee.m_state.m_shift)
                        && (employee.m_state.m_homeRoom != null)
                        && (!employee.IsFired())
                        && ((room == null) || (employee.m_state.m_homeRoom.GetEntity() == room))
                        && ((department == null) || (employee.m_state.m_department.GetEntity() == department))
                        && ((role == null) || employee.HasRole(role))
                        && ((skill == null) || employee.m_state.m_skillSet.HasSkill(skill))
                        && ((!hasToBeFree) || behavior.IsFree()))
                    {
                        result.Add(labSpecialist);
                    }
                }
            }

            return result;
        }

        public static List<Entity> FindNursesAssignedToRoom(Room room, bool hasToBeFree, Department department, GameDBEmployeeRole role, GameDBSkill skill)
        {
            List<Entity> result = new List<Entity>();

            List<Department> departments = new List<Department>();
            if (department != null)
            {
                departments.Add(department);
            }
            else
            {
                departments.AddRange(Hospital.Instance.m_departments);
            }

            foreach (Department queryDepartment in departments)
            {
                List<EntityIDPointer<Entity>> nurses = queryDepartment.m_departmentPersistentData.m_nurses;

                foreach (EntityIDPointer<Entity> nursePointer in nurses)
                {
                    Entity nurse = nursePointer.GetEntity();
                    BehaviorNurse behavior = nurse.GetComponent<BehaviorNurse>();
                    EmployeeComponent employee = nurse.GetComponent<EmployeeComponent>();

                    if ((employee != null)
                        && (DayTime.Instance.GetShift() == employee.m_state.m_shift)
                        && (employee.m_state.m_homeRoom != null)
                        && (!employee.IsFired())
                        && ((room == null) || (employee.m_state.m_homeRoom.GetEntity() == room))
                        && ((department == null) || (employee.m_state.m_department.GetEntity() == department))
                        && ((role == null) || employee.HasRole(role))
                        && ((skill == null) || employee.m_state.m_skillSet.HasSkill(skill))
                        && ((!hasToBeFree) || behavior.IsFree()))
                    {
                        result.Add(nurse);
                    }
                }
            }

            return result;
        }

        public static bool IsInDestinationRoom(Entity entity)
        {
            Room currentRoom = MapScriptInterface.Instance.GetRoomAt(entity.GetComponent<WalkComponent>());
            Room destinationRoom = MapScriptInterface.Instance.GetRoomAt(entity.GetComponent<WalkComponent>().GetDestinationTile(), entity.GetComponent<WalkComponent>().m_state.m_destinationFloor);

            return ((currentRoom != null) && (destinationRoom != null) && (currentRoom == destinationRoom));
        }
    }
}