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
        private static readonly Direction[] m_directions = new Direction[] { Direction.NE, Direction.SE, Direction.SW, Direction.NW };

        /// <summary>
        /// Finds a place where the vehicle does not block doors, chairs, queue machines and the way through the room. Places next to walls and objects are preferred.
        /// </summary>
        /// <param name="length">Count of tiles of the vehicle.</param>
        public static bool FindPlace(Room room, Entity patient, int length, out Vector2i nurseTile, out Direction direction)
        {
            nurseTile = Vector2i.ZERO_VECTOR;
            direction = Direction.None;

            Floor floor = Hospital.Instance.m_floors[room.GetFloorIndex()];
            HashSet<Vector2i> walkable = new HashSet<Vector2i>(WaitingRoomParkingHelper.GetTiles(room).Where(t => floor.m_tileObjects[t.m_x, t.m_y].m_centerObject == null));
            HashSet<Vector2i> entrances = new HashSet<Vector2i>(walkable.Where(t => WaitingRoomParkingHelper.IsEntrance(room, floor, t)));
            HashSet<Vector2i> used = new HashSet<Vector2i>(room.GetAllObjects(floor)
                .Where(o => o.HasTag(Constants.Tags.Vanilla.Sitting) || o.HasTag(Constants.Tags.Vanilla.Queue))
                .Select(o => o.GetDefaultUseTile()));

            int best = -1;

            foreach (Vector2i tile in walkable)
            {
                if (!WaitingRoomParkingHelper.IsFree(floor, tile, patient))
                {
                    continue;
                }

                foreach (Direction candidate in m_directions)
                {
                    List<Vector2i> vehicle = WaitingRoomParkingHelper.GetVehicleTiles(tile, candidate, length);

                    if (!vehicle.All(t => walkable.Contains(t) && (!entrances.Contains(t)) && (!used.Contains(t)) && WaitingRoomParkingHelper.IsFree(floor, t, patient))
                        || (!WaitingRoomParkingHelper.IsWithoutWalls(floor, tile, vehicle)))
                    {
                        continue;
                    }

                    int score = vehicle.Sum(t => m_directions.Count(d => WaitingRoomParkingHelper.IsBlocked(floor, t, WaitingRoomParkingHelper.Move(t, d))));

                    if ((score > best) && WaitingRoomParkingHelper.IsPassable(floor, walkable, entrances, tile, vehicle))
                    {
                        best = score;
                        nurseTile = tile;
                        direction = candidate;
                    }
                }
            }

            return (best >= 0);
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
