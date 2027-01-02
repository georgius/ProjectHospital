using GLib;
using Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Places for patients on stretchers and in wheelchairs in waiting rooms. The nurse stands on one tile, the vehicle is on the next one
    /// (wheelchair) or the next two (stretcher) in the direction of the nurse.
    /// </summary>
    public static class WaitingRoomParkingHelper
    {
        // more than the best possible score of other places
        private const int TableScore = 1000;

        // longer way (in tiles) accepted for a place with one more side next to a wall or an object
        private const float TilesPerBlockedSide = 2f;

        private static readonly Direction[] m_directions = new Direction[] { Direction.NE, Direction.SE, Direction.SW, Direction.NW };

        /// <summary>
        /// Finds a place where the vehicle does not block doors, chairs, queue machines and the way through the room. Places next to walls and objects are preferred.
        /// </summary>
        /// <param name="length">Count of tiles of the vehicle.</param>
        public static bool FindPlace(Room room, Entity patient, int length, out Vector2i nurseTile, out Direction direction)
        {
            return WaitingRoomParkingHelper.FindPlace(room, patient, length, null, new List<Vector2i>(), null, out nurseTile, out direction);
        }

        /// <summary>
        /// Finds a place close to the employee, who takes the patient there.
        /// </summary>
        public static bool FindClosestPlace(Room room, Entity patient, int length, Entity employee, out Vector2i nurseTile, out Direction direction)
        {
            return WaitingRoomParkingHelper.FindPlace(room, patient, length, null, new List<Vector2i>(), employee.GetComponent<WalkComponent>(), out nurseTile, out direction);
        }

        /// <param name="table">Preferred place is next to this object, where vanilla moves the patient from the vehicle, can be <c>null</c>.</param>
        /// <param name="usedTiles">Other tiles which must stay free.</param>
        /// <param name="start">Places closer to this employee are preferred, <c>null</c> when the distance is not important.</param>
        public static bool FindPlace(Room room, Entity patient, int length, TileObject table, IEnumerable<Vector2i> usedTiles, WalkComponent start, out Vector2i nurseTile, out Direction direction)
        {
            nurseTile = Vector2i.ZERO_VECTOR;
            direction = Direction.None;

            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];
            HashSet<Vector2i> walkable = new HashSet<Vector2i>(WaitingRoomParkingHelper.GetTiles(room).Where(t => floor.m_tileObjects[t.m_x, t.m_y].m_centerObject == null));
            HashSet<Vector2i> entrances = new HashSet<Vector2i>(walkable.Where(t => WaitingRoomParkingHelper.IsEntrance(room, floor, t)));
            HashSet<Vector2i> used = new HashSet<Vector2i>(room.GetAllObjects(floor)
                .Where(o => o.HasTag(Constants.Tags.Vanilla.Sitting) || o.HasTag(Constants.Tags.Vanilla.Queue))
                .Select(o => o.GetDefaultUseTile())
                .Concat(usedTiles));

            float best = float.MinValue;

            foreach (Vector2i tile in walkable)
            {
                if (!WaitingRoomParkingHelper.IsFree(floor, tile, patient))
                {
                    continue;
                }

                float distance = 0f;

                if (start != null)
                {
                    distance = GridMap.GetInstance().GetDistance(start.GetFloorIndex(), start.GetCurrentTile(), room.GetFloorIndex(), tile, AccessRights.STAFF);

                    if (distance < 0f)
                    {
                        // not accessible
                        continue;
                    }
                }

                foreach (Direction candidate in m_directions)
                {
                    List<Vector2i> vehicle = WaitingRoomParkingHelper.GetVehicleTiles(tile, candidate, length);

                    if (!vehicle.All(t => walkable.Contains(t) && (!entrances.Contains(t)) && (!used.Contains(t)) && WaitingRoomParkingHelper.IsFree(floor, t, patient))
                        || (!WaitingRoomParkingHelper.IsWithoutWalls(floor, tile, vehicle)))
                    {
                        continue;
                    }

                    float score = vehicle.Sum(t => m_directions.Count(d => WaitingRoomParkingHelper.IsBlocked(floor, t, WaitingRoomParkingHelper.Move(t, d))))
                        - (distance / TilesPerBlockedSide);

                    if ((table != null) && (tile == table.GetDefaultStretcherTile()) && (candidate == table.GetDefaultStretcherOrientation()))
                    {
                        score += TableScore;
                    }

                    if ((score > best) && WaitingRoomParkingHelper.IsPassable(floor, walkable, entrances, tile, vehicle))
                    {
                        best = score;
                        nurseTile = tile;
                        direction = candidate;
                    }
                }
            }

            return direction != Direction.None;
        }

        /// <summary>
        /// Gets the place next to the object where vanilla moves the patient from the vehicle, also when the vehicle stands in the way.
        /// </summary>
        public static bool FindPlaceAtTable(Room room, Entity patient, int length, TileObject table, out Vector2i nurseTile, out Direction direction)
        {
            nurseTile = (table != null) ? table.GetDefaultStretcherTile() : Vector2i.ZERO_VECTOR;
            direction = (table != null) ? table.GetDefaultStretcherOrientation() : Direction.None;

            if (direction == Direction.None)
            {
                return false;
            }

            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];
            List<Vector2i> vehicle = WaitingRoomParkingHelper.GetVehicleTiles(nurseTile, direction, length);

            return vehicle.Concat(new Vector2i[] { nurseTile })
                    .All(t => room.IsPositionInRoom(t)
                        && (floor.m_tileObjects[t.m_x, t.m_y].m_centerObject == null)
                        && WaitingRoomParkingHelper.IsFree(floor, t, patient))
                && WaitingRoomParkingHelper.IsWithoutWalls(floor, nurseTile, vehicle);
        }

        /// <summary>
        /// Gets the direction from the tile of the nurse to the vehicle, <see cref="Direction.None"/> when they are not in one line.
        /// </summary>
        public static Direction GetDirection(Vector2i nurseTile, Vector2i vehicleTile)
        {
            return m_directions.FirstOrDefault(d => WaitingRoomParkingHelper.GetVehicleTiles(nurseTile, d, 2).Contains(vehicleTile));
        }

        public static List<Vector2i> GetVehicleTiles(Vector2i nurseTile, Direction direction, int length)
        {
            List<Vector2i> result = new List<Vector2i>();
            Vector2i tile = nurseTile;

            for (int i = 0; i < length; i++)
            {
                tile = WaitingRoomParkingHelper.Move(tile, direction);
                result.Add(tile);
            }

            return result;
        }

        /// <summary>
        /// Finds the direction of the place reserved for the patient, <see cref="Direction.None"/> when it is not reserved or cannot be used anymore.
        /// </summary>
        public static Direction FindReservedDirection(Entity patient, Vector2i nurseTile, int floorIndex, int length)
        {
            Floor floor = Hospital.Instance.m_floors[floorIndex];

            return m_directions.FirstOrDefault(d => WaitingRoomParkingHelper.GetVehicleTiles(nurseTile, d, length)
                .All(t => WaitingRoomParkingHelper.IsInside(floor, t)
                    && (MapScriptInterface.Instance.GetTileReservedBy(t, floorIndex) == patient)
                    && (floor.m_tileObjects[t.m_x, t.m_y].m_centerObject == null)));
        }

        public static void Reserve(Entity patient, Vector2i nurseTile, Direction direction, int floorIndex, int length)
        {
            foreach (Vector2i tile in WaitingRoomParkingHelper.GetVehicleTiles(nurseTile, direction, length))
            {
                MapScriptInterface.Instance.ReserveTile(tile, patient, floorIndex);
            }
        }

        /// <summary>
        /// Releases all tiles around the nurse reserved for the patient.
        /// </summary>
        public static void Release(Entity patient, Vector2i nurseTile, int floorIndex, int length)
        {
            Floor floor = Hospital.Instance.m_floors[floorIndex];

            foreach (Vector2i tile in m_directions.SelectMany(d => WaitingRoomParkingHelper.GetVehicleTiles(nurseTile, d, length)))
            {
                if (WaitingRoomParkingHelper.IsInside(floor, tile) && (MapScriptInterface.Instance.GetTileReservedBy(tile, floorIndex) == patient))
                {
                    MapScriptInterface.Instance.FreeTile(tile, floorIndex);
                }
            }
        }

        /// <summary>
        /// Removes wheelchairs and stretchers with waiting patients from their tiles. Must be followed by <see cref="ShowParkedVehicles"/>.
        /// </summary>
        /// <returns>Removed vehicles.</returns>
        public static List<TileObject> HideParkedVehicles(Floor floor, List<TileObject> objects)
        {
            List<TileObject> vehicles = objects
                .Where(o => (!o.m_state.m_moving)
                    && (o.HasTag(Constants.Tags.Vanilla.WheelchairPatient) || o.HasTag(Constants.Tags.Vanilla.StretcherPatient) || WaitingRoomParkingHelper.IsPartOfStretcher(o))
                    && (o.Owner?.GetComponent<BehaviorPatient>() != null)
                    && (floor.m_tileObjects[o.m_state.m_position.m_x, o.m_state.m_position.m_y].m_centerObject == o))
                .ToList();

            foreach (TileObject vehicle in vehicles)
            {
                floor.m_tileObjects[vehicle.m_state.m_position.m_x, vehicle.m_state.m_position.m_y].m_centerObject = null;
            }

            return vehicles;
        }

        public static void ShowParkedVehicles(Floor floor, List<TileObject> vehicles)
        {
            foreach (TileObject vehicle in vehicles)
            {
                floor.m_tileObjects[vehicle.m_state.m_position.m_x, vehicle.m_state.m_position.m_y].m_centerObject = vehicle;
            }
        }

        /// <summary>
        /// Checks whether the object is the other part of a stretcher, at which the employee stands.
        /// </summary>
        private static bool IsPartOfStretcher(TileObject tileObject)
        {
            CompositeObject parent = tileObject.m_state.m_compositeParent.GetEntity();

            return (parent != null)
                && parent.m_compositeObjectPersistentData.m_parts.Any(p => p.GetEntity()?.HasTag(Constants.Tags.Vanilla.StretcherPatient) ?? false);
        }

        private static IEnumerable<Vector2i> GetTiles(Room room)
        {
            Vector2i bottom = room.m_roomPersistentData.m_positionBottom;
            Vector2i top = room.m_roomPersistentData.m_positionTop;

            for (int x = bottom.m_x; x <= top.m_x; x++)
            {
                for (int y = bottom.m_y; y <= top.m_y; y++)
                {
                    Vector2i tile = new Vector2i(x, y);

                    if (room.IsPositionInRoom(tile))
                    {
                        yield return tile;
                    }
                }
            }
        }

        // same directions as vanilla TileObject.TransformOffsetForDirection, which moves attached objects with the nurse
        private static Vector2i Move(Vector2i tile, Direction direction)
        {
            switch (direction)
            {
                case Direction.NE:
                    return tile + new Vector2i(0, 1);
                case Direction.SE:
                    return tile + new Vector2i(-1, 0);
                case Direction.SW:
                    return tile + new Vector2i(0, -1);
                case Direction.NW:
                    return tile + new Vector2i(1, 0);
                default:
                    return tile;
            }
        }

        private static bool IsInside(Floor floor, Vector2i tile)
        {
            Vector2i size = floor.GetSize();

            return (tile.m_x >= 0) && (tile.m_y >= 0) && (tile.m_x < size.m_x) && (tile.m_y < size.m_y);
        }

        private static bool IsFree(Floor floor, Vector2i tile, Entity patient)
        {
            Entity user = floor.m_mapPersistentData.m_tiles[tile.m_x, tile.m_y].m_user.GetEntity();

            return ((user == null) || (user == patient))
                && (floor.m_mapPersistentData.m_mapLogisticsLayer.m_accessRights[tile.m_x, tile.m_y] <= AccessRights.STAFF);
        }

        private static bool IsEntrance(Room room, Floor floor, Vector2i tile)
        {
            return m_directions
                .Select(d => WaitingRoomParkingHelper.Move(tile, d))
                .Any(t => (!room.IsPositionInRoom(t)) && floor.IsAccessible(tile, t, tile, t, (int)AccessRights.STAFF, true, true));
        }

        private static bool IsBlocked(Floor floor, Vector2i tile, Vector2i next)
        {
            return (!floor.IsAccessibleIgnoreDoors(tile, next)) || (floor.m_tileObjects[next.m_x, next.m_y].m_centerObject != null);
        }

        private static bool IsWithoutWalls(Floor floor, Vector2i nurseTile, List<Vector2i> vehicle)
        {
            Vector2i previous = nurseTile;

            foreach (Vector2i tile in vehicle)
            {
                if (!floor.IsAccessibleIgnoreDoors(previous, tile))
                {
                    return false;
                }

                previous = tile;
            }

            return true;
        }

        /// <summary>
        /// Checks whether the nurse can come from an entrance and all tiles accessible without the vehicle stay accessible with it.
        /// </summary>
        private static bool IsPassable(Floor floor, HashSet<Vector2i> walkable, HashSet<Vector2i> entrances, Vector2i nurseTile, List<Vector2i> vehicle)
        {
            HashSet<Vector2i> before = WaitingRoomParkingHelper.GetAccessible(floor, walkable, nurseTile, null);
            HashSet<Vector2i> after = WaitingRoomParkingHelper.GetAccessible(floor, walkable, nurseTile, vehicle);

            return (after.Count == (before.Count - vehicle.Count)) && after.Any(t => entrances.Contains(t));
        }

        private static HashSet<Vector2i> GetAccessible(Floor floor, HashSet<Vector2i> walkable, Vector2i start, List<Vector2i> vehicle)
        {
            HashSet<Vector2i> result = new HashSet<Vector2i>() { start };
            List<Vector2i> queue = new List<Vector2i>(result);

            while (queue.Count > 0)
            {
                Vector2i tile = queue[queue.Count - 1];
                queue.RemoveAt(queue.Count - 1);

                foreach (Vector2i next in m_directions.Select(d => WaitingRoomParkingHelper.Move(tile, d)))
                {
                    if (walkable.Contains(next)
                        && ((vehicle == null) || (!vehicle.Contains(next)))
                        && floor.IsAccessibleIgnoreDoors(tile, next)
                        && result.Add(next))
                    {
                        queue.Add(next);
                    }
                }
            }

            return result;
        }
    }
}
