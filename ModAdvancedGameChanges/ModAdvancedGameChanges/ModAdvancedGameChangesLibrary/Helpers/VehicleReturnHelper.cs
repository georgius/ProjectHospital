using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Returns an empty stretcher or wheelchair to its original place by a lab specialist or doctor. Vanilla can do it only with nurses and paramedics.
    /// </summary>
    public static class VehicleReturnHelper
    {
        /// <summary>
        /// Original place of the vehicle as saved by <see cref="StretcherComponent"/>: position of the employee (stretcher) or of the vehicle (wheelchair).
        /// </summary>
        public struct Place
        {
            public Vector2f Position;
            public Direction Orientation;
            public int FloorIndex;
        }

        public static Place GetOriginalPlace(StretcherComponent stretcherComponent)
        {
            return new Place()
            {
                Position = stretcherComponent.m_state.m_originalStretcherPosition,
                Orientation = stretcherComponent.m_state.m_originalStretcherOrientation,
                FloorIndex = stretcherComponent.m_state.m_originalStretcherFloor
            };
        }

        public static void SetOriginalPlace(StretcherComponent stretcherComponent, Place place)
        {
            stretcherComponent.m_state.m_originalStretcherPosition = place.Position;
            stretcherComponent.m_state.m_originalStretcherOrientation = place.Orientation;
            stretcherComponent.m_state.m_originalStretcherFloor = place.FloorIndex;
        }

        /// <summary>
        /// The patient is in bed, the released employee still holds the vehicle and returns it.
        /// </summary>
        public static void Start(Entity employee, TileObject employeeSide, TileObject patientSide, Place place)
        {
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.VehicleReturn);

            if (procedure == null)
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, missing procedure {Procedures.Mod.VehicleReturn}, vehicle returned at once");
                VehicleReturnHelper.PutDown(employee, employeeSide, patientSide, place);
                return;
            }

            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(
                procedure, employee, employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptVehicleReturn).Reserve(employeeSide, patientSide, place);
        }

        /// <summary>
        /// The patient was moved from the vehicle, which stays on its tiles. The employee (doctor, nurse or lab specialist without other work) goes to it and returns it.
        /// </summary>
        public static void StartStanding(Entity employee, TileObject employeeSide, TileObject patientSide, Place place)
        {
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.VehicleReturn);

            if (procedure == null)
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, missing procedure {Procedures.Mod.VehicleReturn}, vehicle stays");
                return;
            }

            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(
                procedure, employee, employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptVehicleReturn).ReserveStanding(employeeSide, patientSide, place);
        }

        public static ProcedureScriptVehicleReturn GetScript(Entity employee)
        {
            ProcedureScriptVehicleReturn script = employee?.GetComponent<ProcedureComponent>()?.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptVehicleReturn;

            return ((script != null) && (!script.IsIdle())) ? script : null;
        }

        /// <summary>
        /// Puts the vehicle to its original place, also when the employee is elsewhere (same as vanilla). When the place is not free, other place in the room is used.
        /// </summary>
        public static void PutDown(Entity employee, TileObject employeeSide, TileObject patientSide, Place place)
        {
            if ((employeeSide == null) || (patientSide == null) || (!employeeSide.m_state.m_moving))
            {
                // removed by the player
                return;
            }

            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();
            Floor originalFloor = walkComponent.Floor;
            Vector2f originalPosition = walkComponent.m_state.m_currentPosition;
            Direction originalDirection = animModelComponent.m_state.m_direction;
            bool isWheelchair = patientSide.HasTag(Tags.Vanilla.WheelchairPatient);

            // the vehicle is placed according to the position of the employee
            VehicleReturnHelper.MoveToFloor(employeeSide, place.FloorIndex);
            VehicleReturnHelper.MoveToFloor(patientSide, place.FloorIndex);
            walkComponent.Floor = Hospital.Instance.m_floors[place.FloorIndex];

            bool isPlaced = VehicleReturnHelper.TryToPlace(employee, employeeSide, patientSide, place, isWheelchair);

            if (!isPlaced)
            {
                Vector2i tile;
                Direction direction;
                Room room = MapScriptInterface.Instance.GetRoomAt(place.Position.ToVector2i(false), place.FloorIndex);

                if ((room != null) && WaitingRoomParkingHelper.FindPlace(room, employee, isWheelchair ? 1 : 2, out tile, out direction))
                {
                    Place otherPlace = new Place()
                    {
                        Position = new Vector2f(isWheelchair ? WaitingRoomParkingHelper.GetVehicleTiles(tile, direction, 1)[0] : tile),
                        Orientation = VehicleReturnHelper.GetOrientation(direction),
                        FloorIndex = place.FloorIndex
                    };

                    isPlaced = VehicleReturnHelper.TryToPlace(employee, employeeSide, patientSide, otherPlace, isWheelchair);
                }
            }

            employeeSide.SetAttachedToCharacter(false);
            patientSide.SetAttachedToCharacter(false);
            employeeSide.User = null;
            patientSide.User = null;
            employeeSide.StopSounds();

            if (isPlaced)
            {
                employeeSide.GetComponent<AnimatedObjectComponent>().ForceFrame(0);
                patientSide.GetComponent<AnimatedObjectComponent>().ForceFrame(0);
            }
            else
            {
                // same as vanilla
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, no free place for the vehicle, removed");

                CompositeObject composite = patientSide.m_state.m_compositeParent.GetEntity();

                if (composite != null)
                {
                    MapScriptInterface.Instance.RemoveMovingCompositeObject(composite);
                }
                else
                {
                    MapScriptInterface.Instance.RemoveMovingObject(patientSide);
                }
            }

            walkComponent.Floor = originalFloor;
            walkComponent.ForceWorldPosition(originalPosition.m_x, originalPosition.m_y);
            animModelComponent.m_state.m_direction = originalDirection;
        }

        private static bool TryToPlace(Entity employee, TileObject employeeSide, TileObject patientSide, Place place, bool isWheelchair)
        {
            employee.GetComponent<WalkComponent>().ForceWorldPosition(place.Position.m_x, place.Position.m_y);

            if (isWheelchair)
            {
                Vector2i tile = place.Position.ToVector2i(false);

                if (!MapScriptInterface.Instance.CanMoveObject(patientSide, tile))
                {
                    return false;
                }

                patientSide.m_state.m_moveOrientation = place.Orientation;
                return MapScriptInterface.Instance.MoveObject(patientSide, tile);
            }

            employee.GetComponent<AnimModelComponent>().m_state.m_direction = MapEditorController.RotateDirection90CW(place.Orientation);

            // calculates the tiles of both parts from the position of the employee
            employeeSide.Update(1, 0f);
            patientSide.Update(1, 0f);

            Vector2i employeeSideTile = employeeSide.m_state.m_movePosition.ToVector2i(false);
            Vector2i patientSideTile = patientSide.m_state.m_movePosition.ToVector2i(false);

            return MapScriptInterface.Instance.CanMoveObject(employeeSide, employeeSideTile)
                && MapScriptInterface.Instance.CanMoveObject(patientSide, patientSideTile)
                && MapScriptInterface.Instance.MoveObject(patientSide, patientSideTile)
                && MapScriptInterface.Instance.MoveObject(employeeSide, employeeSideTile);
        }

        private static void MoveToFloor(TileObject tileObject, int floorIndex)
        {
            if (tileObject.GetFloorIndex() != floorIndex)
            {
                Hospital.Instance.m_floors[tileObject.GetFloorIndex()].m_movingObjects.Remove(tileObject);
                Hospital.Instance.m_floors[floorIndex].m_movingObjects.Add(tileObject);
                tileObject.m_state.m_floorIndex = floorIndex;
            }
        }

        private static Direction GetOrientation(Direction employeeDirection)
        {
            foreach (Direction orientation in new List<Direction>() { Direction.NE, Direction.SE, Direction.SW })
            {
                if (MapEditorController.RotateDirection90CW(orientation) == employeeDirection)
                {
                    return orientation;
                }
            }

            return Direction.NW;
        }
    }
}
