using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Lab specialist or doctor (main character) returns an empty stretcher or wheelchair to its original place, see <see cref="VehicleReturnHelper"/>.
    /// </summary>
    public class ProcedureScriptVehicleReturn : ProcedureScriptMod
    {
        public override void Activate()
        {
            // vehicle and its place are set by Reserve() right after the start
            this.SwitchState(ProcedureScriptVehicleReturn.STATE_RETURNING);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptVehicleReturn.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            return StringTable.GetInstance().GetLocalizedText(
                ((this.GetEmployeeSide() != null) && this.GetEmployeeSide().HasTag(Tags.Vanilla.WheelchairPatient))
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_RETURNING_WHEELCHAIR
                    : Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_RETURNING_STRETCHER,
                new string[0]);
        }

        /// <summary>
        /// Gets the part of the vehicle held by the employee, for a wheelchair the whole vehicle.
        /// </summary>
        public TileObject GetEmployeeSide()
        {
            return this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_EMPLOYEE_SIDE].GetEntity();
        }

        /// <summary>
        /// The employee already holds the vehicle.
        /// </summary>
        public void Reserve(TileObject employeeSide, TileObject patientSide, VehicleReturnHelper.Place place)
        {
            this.SetVehicle(employeeSide, patientSide, place);
            this.SendMessage(this.m_stateData.m_procedureScene.MainCharacter, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
            this.PushVehicle();
        }

        /// <summary>
        /// The vehicle stands on its tiles, the employee (also a nurse) goes to it first.
        /// </summary>
        public void ReserveStanding(TileObject employeeSide, TileObject patientSide, VehicleReturnHelper.Place place)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            this.SetVehicle(employeeSide, patientSide, place);
            this.SwitchState(ProcedureScriptVehicleReturn.STATE_GOING_TO_VEHICLE);
            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            // the same place as in StretcherComponent.SetDestination
            this.MoveCharacter(employee, employeeSide.GetDefaultAttachedCharacterPosition(), employeeSide.GetFloorIndex());
        }

        private void SetVehicle(TileObject employeeSide, TileObject patientSide, VehicleReturnHelper.Place place)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, returning {patientSide.m_state.m_gameDBObject.Entry.DatabaseID} to {place.Position.m_x}, {place.Position.m_y} {place.Orientation}, floor {place.FloorIndex}");

            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_EMPLOYEE_SIDE] = new EntityIDPointer<TileObject>(employeeSide);
            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_PATIENT_SIDE] = new EntityIDPointer<TileObject>(patientSide);
            employeeSide.Owner = this;
            patientSide.Owner = this;

            this.SetParam(ProcedureScriptVehicleReturn.PARAM_X, place.Position.m_x);
            this.SetParam(ProcedureScriptVehicleReturn.PARAM_Y, place.Position.m_y);
            this.SetParam(ProcedureScriptVehicleReturn.PARAM_FLOOR, place.FloorIndex);
            this.SetParam(ProcedureScriptVehicleReturn.PARAM_ORIENTATION, (int)place.Orientation);
        }

        private VehicleReturnHelper.Place GetPlace()
        {
            return new VehicleReturnHelper.Place()
            {
                Position = new Vector2f(this.GetParam(ProcedureScriptVehicleReturn.PARAM_X), this.GetParam(ProcedureScriptVehicleReturn.PARAM_Y)),
                Orientation = (Direction)(int)this.GetParam(ProcedureScriptVehicleReturn.PARAM_ORIENTATION),
                FloorIndex = (int)this.GetParam(ProcedureScriptVehicleReturn.PARAM_FLOOR)
            };
        }

        private TileObject GetPatientSide()
        {
            return this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_PATIENT_SIDE].GetEntity();
        }

        /// <summary>
        /// The employee came to the standing vehicle and takes it.
        /// </summary>
        private void TakeVehicle(Entity employee)
        {
            TileObject employeeSide = this.GetEmployeeSide();
            TileObject patientSide = this.GetPatientSide();
            VehicleReturnHelper.Place place = this.GetPlace();
            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, taking {patientSide.m_state.m_gameDBObject.Entry.DatabaseID} at {patientSide.m_state.m_position.m_x}, {patientSide.m_state.m_position.m_y}");

            if ((!this.IsOnTile(employeeSide)) || (!this.IsOnTile(patientSide)))
            {
                // deleted object still exists until save and load
                this.Finish(employee, true, "stopped, the vehicle was removed");
                return;
            }

            employee.GetComponent<AnimModelComponent>().SetDirection(employeeSide.GetDefaultStretcherOrientation());

            employeeSide.User = employee;
            patientSide.User = employee;
            employeeSide.SetAttachedToCharacter(true);
            patientSide.SetAttachedToCharacter(true);
            MapScriptInterface.Instance.PickUpObject(patientSide);
            MapScriptInterface.Instance.PickUpObject(employeeSide);

            if (nurse != null)
            {
                // vanilla return of the vehicle, it has own state and animations
                employeeSide.Owner = null;
                patientSide.Owner = null;
                this.SwitchState(ProcedureScriptVehicleReturn.STATE_IDLE);
                nurse.ReturnStretcher(place.Position, place.Orientation, place.FloorIndex, patientSide, employeeSide);
                employeeSide.PlayLoopingSound(StretcherComponent.MIN_SOUND_PITCH, StretcherComponent.MAX_SOUND_PITCH);
                return;
            }

            this.PushVehicle();
            employeeSide.Update(1, 0f);
            patientSide.Update(1, 0f);
            this.SwitchState(ProcedureScriptVehicleReturn.STATE_RETURNING);
        }

        private bool IsOnTile(TileObject tileObject)
        {
            Vector2i tile = tileObject.m_state.m_position;

            return Hospital.Instance.m_floors[tileObject.GetFloorIndex()].m_tileObjects[tile.m_x, tile.m_y].m_centerObject == tileObject;
        }

        private void PushVehicle()
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            TileObject employeeSide = this.GetEmployeeSide();
            TileObject patientSide = this.GetPatientSide();
            VehicleReturnHelper.Place place = this.GetPlace();

            if (employeeSide.HasTag(Tags.Vanilla.WheelchairPatient))
            {
                employeeSide.GetComponent<AnimatedObjectComponent>().ForceFrame(StretcherComponent.WHEELCHAIR_MOVING_EMPTY);
            }

            // walking animation depends on the attached vehicle
            employeeSide.User = employee;
            patientSide.User = employee;
            employeeSide.SetAttachedToCharacter(true);
            patientSide.SetAttachedToCharacter(true);
            employeeSide.PlayLoopingSound(StretcherComponent.MIN_SOUND_PITCH, StretcherComponent.MAX_SOUND_PITCH);

            this.MoveCharacter(employee, place.Position, place.FloorIndex);
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            if (!ProcedureScriptCollapseIdentification.IsOverriden(employee))
            {
                // released by the game
                this.Finish(employee, false, $"interrupted, state {WorkplaceHelper.GetEmployeeStateText(employee)}");
                return;
            }

            if ((this.GetEmployeeSide() == null) || (this.GetPatientSide() == null))
            {
                this.Finish(employee, true, "stopped, the vehicle does not exist");
                return;
            }

            if (this.m_stateData.m_state == ProcedureScriptVehicleReturn.STATE_GOING_TO_VEHICLE)
            {
                if (!employee.GetComponent<WalkComponent>().IsBusy())
                {
                    this.TakeVehicle(employee);
                }

                return;
            }

            if (!employee.GetComponent<WalkComponent>().IsBusy())
            {
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                this.Finish(employee, true, "finished");
            }
        }

        private void Finish(Entity employee, bool releaseEmployee, string reason)
        {
            TileObject employeeSide = this.GetEmployeeSide();
            TileObject patientSide = this.GetPatientSide();

            VehicleReturnHelper.PutDown(employee, employeeSide, patientSide, this.GetPlace());

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, return of vehicle {reason}, {patientSide?.m_state.m_gameDBObject.Entry.DatabaseID} at {patientSide?.m_state.m_position.m_x}, {patientSide?.m_state.m_position.m_y} {patientSide?.Orientation}, moving: {patientSide?.m_state.m_moving}");

            if ((employeeSide != null) && (employeeSide.Owner == this))
            {
                employeeSide.Owner = null;
            }

            if ((patientSide != null) && (patientSide.Owner == this))
            {
                patientSide.Owner = null;
            }

            if (releaseEmployee)
            {
                this.SendMessage(employee, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
            }

            this.SwitchState(ProcedureScriptVehicleReturn.STATE_IDLE);
        }

        // original place of the vehicle
        private const int PARAM_X = 0;
        private const int PARAM_Y = 1;
        private const int PARAM_FLOOR = 2;
        private const int PARAM_ORIENTATION = 3;

        private const int EQUIPMENT_EMPLOYEE_SIDE = 0;
        private const int EQUIPMENT_PATIENT_SIDE = 1;

        public const string STATE_GOING_TO_VEHICLE = "GOING_TO_VEHICLE";
        public const string STATE_RETURNING = "RETURNING";
        public const string STATE_IDLE = "IDLE";
    }
}
