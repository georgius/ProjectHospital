using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Linq;
using System.Reflection;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Meal tray pushed by a nurse during the delivery of food (<see cref="ProcedureScriptNurseFoodDelivery"/>), in the same way as janitor's cart:
    /// the pushed tray is not on any tile, it is in m_movingObjects of the floor and follows its User.
    /// </summary>
    public static class MealTrayHelper
    {
        // the same as OBJECT_BUCKET_CART, both have the handle on the same side
        private const float HandleDistance = 0.7f;

        // tiles around the place of a tray, which is not in any room
        private const int SearchDistance = 10;

        /// <summary>
        /// Allows pushing of meal trays, in vanilla only stretchers, wheelchairs and janitor's cart can be attached to a character.
        /// </summary>
        public static void AllowPushing()
        {
            foreach (var tray in Database.Instance.GetEntries<GameDBObject>()
                .Where(o => o.HasTag(Tags.Vanilla.MealTray) && (o.AttachedToCharacterDirection == Direction.None)))
            {
                MealTrayHelper.SetProperty(tray, nameof(GameDBObject.AttachedToCharacterDirection), Direction.NW);
                MealTrayHelper.SetProperty(tray, nameof(GameDBObject.AttachedToCharacterOffsetX), MealTrayHelper.HandleDistance);

                Debug.Log(MethodBase.GetCurrentMethod(), $"Object {tray.DatabaseID} can be pushed by nurses");
            }
        }

        /// <summary>
        /// Gets the position of the nurse behind the tray at specified place.
        /// </summary>
        public static Vector2f GetHandlePosition(Vector2i tile, Direction orientation)
        {
            return new Vector2f(tile).add(TileObject.TransformOffsetForDirection(new Vector2f(-MealTrayHelper.HandleDistance, 0f), orientation));
        }

        /// <summary>
        /// Checks whether the tray exists, on the floor or pushed. Deleted tray still exists as an entity.
        /// </summary>
        public static bool Exists(TileObject tray)
        {
            return (tray != null) && (tray.m_state.m_moving || SampleStorageHelper.IsOnMap(tray));
        }

        public static bool IsPushing(Entity nurse, TileObject tray)
        {
            return (tray != null) && tray.IsAttachedToCharacter() && (tray.User == nurse);
        }

        /// <summary>
        /// Checks whether the nurse is pushing any meal tray.
        /// </summary>
        public static bool IsPushingTray(BehaviorNurse nurse)
        {
            // called for each step of all nurses, only a script can push the tray
            return (nurse.m_state.m_nurseState == NurseState.OverridenByProcedureScript)
                && Hospital.Instance.m_floors[nurse.GetComponent<WalkComponent>().GetFloorIndex()].m_movingObjects
                    .Any(o => MealTrayHelper.IsPushing(nurse.m_entity, o) && o.HasTag(Tags.Vanilla.MealTray));
        }

        /// <summary>
        /// The nurse takes the tray and pushes it from now on.
        /// </summary>
        public static bool Take(Entity nurse, TileObject tray)
        {
            if (!tray.m_state.m_moving && !MapScriptInterface.Instance.PickUpObject(tray))
            {
                return false;
            }

            tray.User = nurse;
            tray.SetAttachedToCharacter(true);
            return true;
        }

        /// <summary>
        /// Leaves the tray in front of the nurse, or on the tile of the nurse. When there is no space, the nurse keeps the tray.
        /// </summary>
        /// <param name="reservedTile">The tile where the nurse goes next.</param>
        public static bool PutDown(Entity nurse, TileObject tray, Vector2i reservedTile)
        {
            Floor floor = Hospital.Instance.m_floors[tray.GetFloorIndex()];
            Vector2i nurseTile = nurse.GetComponent<WalkComponent>().GetCurrentTile();
            Vector2i frontTile = tray.m_state.m_movePosition.ToVector2i(false);

            foreach (Vector2i tile in new Vector2i[] { frontTile, nurseTile })
            {
                if ((tile != reservedTile)
                    && MealTrayHelper.IsFree(floor, tile)
                    && ((tile == nurseTile) || floor.IsAccessibleIgnoreDoors(nurseTile, tile))
                    && MapScriptInterface.Instance.MoveObject(tray, tile))
                {
                    // the nurse stays User, the tray waits for him/her
                    return true;
                }
            }

            Debug.LogDebug(MethodBase.GetCurrentMethod(), $"{nurse.Name}, no space for the meal tray at {nurseTile}");
            return false;
        }

        /// <summary>
        /// Finds the closest tile for the tray in the room of the bedside cabinet (bed), but not where the nurse has to stand.
        /// </summary>
        public static bool TryFindTileNear(TileObject place, out Vector2i tile)
        {
            Vector2i usePosition = place.GetDefaultUsePosition().ToVector2i(false);

            return MealTrayHelper.TryFindTile(place.GetFloorIndex(), usePosition, usePosition, out tile);
        }

        /// <summary>
        /// Puts the tray to its original place at once, wherever it is. When the place is not free, the closest free tile is used.
        /// </summary>
        public static void Return(TileObject tray, Vector2i homeTile, int homeFloorIndex, Direction homeOrientation)
        {
            if (!MealTrayHelper.Exists(tray))
            {
                return;
            }

            tray.User = null;

            if (!tray.m_state.m_moving)
            {
                if ((tray.GetFloorIndex() == homeFloorIndex) && (tray.m_state.m_position == homeTile))
                {
                    return;
                }

                if (!MapScriptInterface.Instance.PickUpObject(tray))
                {
                    return;
                }
            }

            tray.SetAttachedToCharacter(false);

            Floor floor = Hospital.Instance.m_floors[homeFloorIndex];

            if (tray.GetFloorIndex() != homeFloorIndex)
            {
                Hospital.Instance.m_floors[tray.GetFloorIndex()].m_movingObjects.Remove(tray);
                floor.m_movingObjects.Add(tray);
                tray.m_state.m_floorIndex = homeFloorIndex;

                // the old position is on another floor
                tray.m_state.m_position = homeTile;
            }

            Vector2i tile = homeTile;

            if ((floor.m_tileObjects[homeTile.m_x, homeTile.m_y].m_centerObject != null)
                && (!MealTrayHelper.TryFindTile(homeFloorIndex, homeTile, homeTile, out tile)))
            {
                // returned with the next validation of hospital
                Debug.Log(MethodBase.GetCurrentMethod(), $"no space for the meal tray at {homeTile}");
                return;
            }

            if (MapScriptInterface.Instance.MoveObject(tray, tile))
            {
                tray.Orientation = homeOrientation;
                Debug.LogDebug(MethodBase.GetCurrentMethod(), $"meal tray returned to {tile}, original place {homeTile}");
            }
        }

        /// <summary>
        /// Puts down pushed trays without a running delivery (e.g. the nurse does not exist anymore), otherwise they would be lost.
        /// </summary>
        public static void ReturnAbandonedTrays()
        {
            foreach (TileObject tray in Hospital.Instance.m_floors
                .SelectMany(f => f.m_movingObjects)
                .Where(o => o.HasTag(Tags.Vanilla.MealTray))
                .ToList())
            {
                if (!ProcedureManager.GetInstance().m_scriptEntities
                    .OfType<ProcedureScriptNurseFoodDelivery>()
                    .Any(d => (!d.IsIdle()) && (d.GetTray() == tray)))
                {
                    Debug.Log(MethodBase.GetCurrentMethod(), $"abandoned meal tray at {tray.m_state.m_position}");

                    tray.Owner = null;
                    MealTrayHelper.Return(tray, tray.m_state.m_position, tray.GetFloorIndex(), tray.Orientation);
                }
            }
        }

        private static bool TryFindTile(int floorIndex, Vector2i position, Vector2i excludedTile, out Vector2i result)
        {
            Floor floor = Hospital.Instance.m_floors[floorIndex];
            Room room = MapScriptInterface.Instance.GetRoomAt(position, floorIndex);

            Vector2i start = (room != null)
                ? room.m_roomPersistentData.m_positionBottom
                : new Vector2i(position.m_x - MealTrayHelper.SearchDistance, position.m_y - MealTrayHelper.SearchDistance);
            Vector2i end = (room != null)
                ? room.m_roomPersistentData.m_positionTop
                : new Vector2i(position.m_x + MealTrayHelper.SearchDistance, position.m_y + MealTrayHelper.SearchDistance);

            int closest = int.MaxValue;
            result = Vector2i.ZERO_VECTOR;

            for (int x = start.m_x; x <= end.m_x; x++)
            {
                for (int y = start.m_y; y <= end.m_y; y++)
                {
                    Vector2i tile = new Vector2i(x, y);
                    int distance = ((x - position.m_x) * (x - position.m_x)) + ((y - position.m_y) * (y - position.m_y));

                    if ((distance < closest)
                        && (tile != excludedTile)
                        && ((room == null) || room.IsPositionInRoom(tile))
                        && MealTrayHelper.IsFree(floor, tile))
                    {
                        closest = distance;
                        result = tile;
                    }
                }
            }

            return closest != int.MaxValue;
        }

        /// <summary>
        /// Checks whether the tray can stand on the tile: no object, nobody has it reserved, accessible and not in a door.
        /// </summary>
        private static bool IsFree(Floor floor, Vector2i tile)
        {
            // walls and doors of the next tiles are checked too
            if ((tile.m_x < 1) || (tile.m_y < 1) || (tile.m_x >= floor.Size.m_x - 1) || (tile.m_y >= floor.Size.m_y - 1))
            {
                return false;
            }

            TileObjects objects = floor.m_tileObjects[tile.m_x, tile.m_y];
            var walls = floor.m_mapPersistentData.m_tileWalls;

            return (objects.m_centerObject == null)
                && (objects.m_attachmentObject == null)
                && (!objects.IsAnyObjectBlocking())
                && (floor.m_mapPersistentData.m_tiles[tile.m_x, tile.m_y].m_user == null)
                && (floor.m_mapPersistentData.m_foundationsLayer.m_foundations[tile.m_x, tile.m_y] == 2)
                && (floor.m_accessibility[tile.m_x, tile.m_y] != 2)
                && (walls[tile.m_x, tile.m_y].m_doorSE == null)
                && (walls[tile.m_x, tile.m_y].m_doorSW == null)
                && (walls[tile.m_x + 1, tile.m_y].m_doorSE == null)
                && (walls[tile.m_x, tile.m_y + 1].m_doorSW == null);
        }

        private static void SetProperty(GameDBObject gameDBObject, string propertyName, object value)
        {
            typeof(GameDBObject)
                .GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .GetSetMethod(true)
                .Invoke(gameDBObject, new object[] { value });
        }
    }
}
