using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Lab specialist (main character) returns an empty stretcher or wheelchair to its original place, see <see cref="VehicleReturnHelper"/>.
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
        /// Gets the part of the vehicle held by the lab specialist, for a wheelchair the whole vehicle.
        /// </summary>
        public TileObject GetEmployeeSide()
        {
            return this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_EMPLOYEE_SIDE].GetEntity();
        }

        public void Reserve(TileObject employeeSide, TileObject patientSide, VehicleReturnHelper.Place place)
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

            if (employeeSide.HasTag(Tags.Vanilla.WheelchairPatient))
            {
                employeeSide.GetComponent<AnimatedObjectComponent>().ForceFrame(StretcherComponent.WHEELCHAIR_MOVING_EMPTY);
            }

            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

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

            if (employee.GetComponent<BehaviorLabSpecialist>().m_state.m_labSpecialistState != LabSpecialistState.OverridenByProcedureScript)
            {
                // released by the game
                this.Finish(employee, false, $"interrupted, state {WorkplaceHelper.GetEmployeeStateText(employee)}");
                return;
            }

            if (this.GetEmployeeSide() == null)
            {
                this.Finish(employee, true, "stopped, the vehicle does not exist");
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
            TileObject patientSide = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptVehicleReturn.EQUIPMENT_PATIENT_SIDE].GetEntity();

            VehicleReturnHelper.PutDown(employee, employeeSide, patientSide, new VehicleReturnHelper.Place()
            {
                Position = new Vector2f(this.GetParam(ProcedureScriptVehicleReturn.PARAM_X), this.GetParam(ProcedureScriptVehicleReturn.PARAM_Y)),
                Orientation = (Direction)(int)this.GetParam(ProcedureScriptVehicleReturn.PARAM_ORIENTATION),
                FloorIndex = (int)this.GetParam(ProcedureScriptVehicleReturn.PARAM_FLOOR)
            });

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

        public const string STATE_RETURNING = "RETURNING";
        public const string STATE_IDLE = "IDLE";
    }
}
