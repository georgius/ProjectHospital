using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Delivery of food to hospitalized patients by a nurse (main character): the nurse takes food at the meal tray in own nurse station
    /// and goes from patient to patient, until everybody in the department has food or the nurse is needed elsewhere.
    /// The nurse pushes the tray (<see cref="MealTrayHelper"/>), leaves it near the bed while serving and returns it at the end of the round. Started by <see cref="NurseFoodDeliveryHelper.Update"/>.
    /// </summary>
    public class ProcedureScriptNurseFoodDelivery : ProcedureScriptMod
    {
        public override void Activate()
        {
            // nurse, tray and the first patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_TRAY);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptNurseFoodDelivery.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_PATIENT:
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_BED:
                case ProcedureScriptNurseFoodDelivery.STATE_SERVING:
                    if (!string.IsNullOrEmpty(patientName))
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.Scripts.NurseFoodDelivery.AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_PATIENT, new string[] { patientName });
                    }
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_TRAY:
                case ProcedureScriptNurseFoodDelivery.STATE_TAKING_FOOD:
                    return StringTable.GetInstance().GetLocalizedText(
                        Localizations.Mod.Scripts.NurseFoodDelivery.AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_TAKING, new string[0]);
                default:
                    break;
            }

            return StringTable.GetInstance().GetLocalizedText(
                Localizations.Mod.Scripts.NurseFoodDelivery.AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY, new string[0]);
        }

        /// <summary>
        /// Gets the patient, for whom the nurse brings food, <c>null</c> when there is none or he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        /// <summary>
        /// Takes control of the nurse and the tray, sends the nurse for food.
        /// </summary>
        public void Reserve(TileObject tray, Entity patient)
        {
            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, going for food, the first patient {patient.Name}");

            this.SetPatient(patient);

            // the owner is saved with the game, the tray is not free for other nurses until the end of the round
            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptNurseFoodDelivery.EQUIPMENT_TRAY] = new EntityIDPointer<TileObject>(tray);
            tray.Owner = this;

            this.SetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_X, tray.m_state.m_position.m_x);
            this.SetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_Y, tray.m_state.m_position.m_y);
            this.SetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_FLOOR, tray.GetFloorIndex());
            this.SetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_ORIENTATION, (int)tray.Orientation);

            this.SendMessage(nurse, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
            this.GoToTray(nurse, tray);
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;

            if (nurse.GetComponent<BehaviorNurse>().m_state.m_nurseState != NurseState.OverridenByProcedureScript)
            {
                // released by the game
                this.Finish(false, $"interrupted, state {WorkplaceHelper.GetEmployeeStateText(nurse)}");
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_TRAY:
                    this.UpdateStateGoingToTray(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_TAKING_FOOD:
                    this.UpdateStateTakingFood(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_BED:
                    this.UpdateStateGoingToBed(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_SERVING:
                    this.UpdateStateServing(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_GOING_BACK_TO_TRAY:
                    this.UpdateStateGoingBackToTray(nurse);
                    break;
                case ProcedureScriptNurseFoodDelivery.STATE_RETURNING_TRAY:
                    this.UpdateStateReturningTray(nurse);
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateGoingToTray(Entity nurse)
        {
            if (this.IsWalking(nurse))
            {
                return;
            }

            TileObject tray = this.GetTray();

            if (!NurseFoodDeliveryHelper.CanContinue(nurse, tray))
            {
                this.Finish(true, "stopped before taking food");
                return;
            }

            nurse.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
            nurse.GetComponent<AnimModelComponent>().SetDirection(tray.Orientation);
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_TAKING_FOOD);
        }

        private void UpdateStateTakingFood(Entity nurse)
        {
            if (this.m_stateData.m_timeInState >= ProcedureScriptNurseFoodDelivery.TAKING_FOOD_TIME)
            {
                this.TakeTrayAndContinue(nurse);
            }
        }

        private void TakeTrayAndContinue(Entity nurse)
        {
            TileObject tray = this.GetTray();

            if ((!MealTrayHelper.Exists(tray)) || (!MealTrayHelper.Take(nurse, tray)))
            {
                this.Finish(true, "stopped, the tray does not exist");
                return;
            }

            this.GoToNextPatient(nurse);
        }

        private void GoToNextPatient(Entity nurse)
        {
            nurse.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);

            if (!NurseFoodDeliveryHelper.CanContinue(nurse, this.GetTray()))
            {
                this.ReturnTray(nurse, "stopped, nurse is needed elsewhere or has no tray");
                return;
            }

            Entity patient = NurseFoodDeliveryHelper.FindNextPatient(this, nurse, nurse.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity());

            if (patient == null)
            {
                this.ReturnTray(nurse, "finished, no other patient without food");
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, going with food to patient {patient.Name}");

            this.SetPatient(patient);

            TileObject place = NurseFoodDeliveryHelper.GetPlace(patient);
            Vector2i tile;

            if (MealTrayHelper.TryFindTileNear(place, out tile))
            {
                this.MoveCharacter(nurse, tile, place.GetFloorIndex());
            }
            else
            {
                // no space for the tray in the room, the nurse serves with it
                this.MoveCharacter(nurse, place.GetDefaultUsePosition(), place.GetFloorIndex());
            }

            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_PATIENT);
        }

        /// <summary>
        /// Sends the nurse with the tray to its place, or ends the round when there is no tray.
        /// </summary>
        private void ReturnTray(Entity nurse, string reason)
        {
            if (!MealTrayHelper.IsPushing(nurse, this.GetTray()))
            {
                this.Finish(true, reason);
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, returning tray, {reason}");

            this.SetPatient(null);
            this.MoveCharacter(nurse, MealTrayHelper.GetHandlePosition(this.GetHomeTile(), this.GetHomeOrientation()), this.GetHomeFloorIndex());
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_RETURNING_TRAY);
        }

        private void UpdateStateReturningTray(Entity nurse)
        {
            if (!this.IsWalking(nurse))
            {
                nurse.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                this.Finish(true, "ended, tray returned");
            }
        }

        private void UpdateStateGoingToPatient(Entity nurse)
        {
            if (!this.IsPatientHungry())
            {
                // left, moved, or the time of the meal is over
                this.GoToNextPatient(nurse);
                return;
            }

            if (this.IsWalking(nurse))
            {
                return;
            }

            TileObject tray = this.GetTray();
            TileObject cabinet = NurseFoodDeliveryHelper.GetPlace(this.GetPatient());
            Vector2f usePosition = cabinet.GetDefaultUsePosition();

            if (MealTrayHelper.IsPushing(nurse, tray))
            {
                MealTrayHelper.PutDown(nurse, tray, usePosition.ToVector2i(false));
            }

            nurse.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
            this.MoveCharacter(nurse, usePosition, cabinet.GetFloorIndex());
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_GOING_TO_BED);
        }

        private void UpdateStateGoingToBed(Entity nurse)
        {
            if (!this.IsPatientHungry())
            {
                this.GoBackToTray(nurse);
                return;
            }

            // the food is given from anywhere when the patient can not be reached
            if (this.IsWalking(nurse))
            {
                return;
            }

            TileObject place = NurseFoodDeliveryHelper.GetPlace(this.GetPatient());
            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptNurseFoodDelivery.EQUIPMENT_CABINET] = null;

            if ((!nurse.GetComponent<WalkComponent>().IsBusy())
                && (place != this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity())
                && ((place.User == null) || (place.User == nurse)))
            {
                this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptNurseFoodDelivery.EQUIPMENT_CABINET] = new EntityIDPointer<TileObject>(place);
                ProcedureScriptNurseFoodDelivery.Use(nurse, place);
            }

            this.SpeakCharacter(nurse, null, Speeches.Vanilla.Food, -1f);
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_SERVING);
        }

        private void UpdateStateServing(Entity nurse)
        {
            if (nurse.GetComponent<UseComponent>().IsBusy() || (this.m_stateData.m_timeInState < ProcedureScriptNurseFoodDelivery.MINIMUM_SERVING_TIME))
            {
                return;
            }

            this.SilenceCharacter(nurse);

            if (this.IsPatientHungry())
            {
                NurseFoodDeliveryHelper.SetDelivered(nurse, this.GetPatient());
            }

            this.GoBackToTray(nurse);
        }

        private void GoBackToTray(Entity nurse)
        {
            TileObject tray = this.GetTray();

            this.SetPatient(null);

            if (MealTrayHelper.IsPushing(nurse, tray) || (!MealTrayHelper.Exists(tray)))
            {
                this.GoToNextPatient(nurse);
                return;
            }

            this.GoToTray(nurse, tray);
            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_GOING_BACK_TO_TRAY);
        }

        private void UpdateStateGoingBackToTray(Entity nurse)
        {
            if (!this.IsWalking(nurse))
            {
                this.TakeTrayAndContinue(nurse);
            }
        }

        private void GoToTray(Entity nurse, TileObject tray)
        {
            this.MoveCharacter(nurse, MealTrayHelper.GetHandlePosition(tray.m_state.m_position, tray.Orientation), tray.GetFloorIndex());
        }

        private void Finish(bool releaseNurse, string reason)
        {
            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;
            UseComponent useComponent = nurse.GetComponent<UseComponent>();
            TileObject tray = this.GetTray();
            TileObject cabinet = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptNurseFoodDelivery.EQUIPMENT_CABINET].GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, delivery of food {reason}");

            if ((cabinet != null) && useComponent.IsUsing(cabinet)
                && (useComponent.m_state.m_useComponentState != UseComponentState.FINISHING))
            {
                useComponent.Interrupt();
            }

            if ((tray != null) && (tray.Owner == this))
            {
                // at once also when the nurse was interrupted on the way
                MealTrayHelper.Return(tray, this.GetHomeTile(), this.GetHomeFloorIndex(), this.GetHomeOrientation());
                tray.Owner = null;
            }

            this.SetPatient(null);

            if (releaseNurse)
            {
                this.SilenceCharacter(nurse);
                this.SendMessage(nurse, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
            }

            this.SwitchState(ProcedureScriptNurseFoodDelivery.STATE_IDLE);
        }

        private static void Use(Entity nurse, TileObject tileObject)
        {
            UseComponent useComponent = nurse.GetComponent<UseComponent>();

            useComponent.ReserveObject(tileObject);
            useComponent.Activate(UseComponentMode.SINGLE_USE);
        }

        private bool IsWalking(Entity nurse)
        {
            return nurse.GetComponent<WalkComponent>().IsBusy() && (this.m_stateData.m_timeInState <= ProcedureScriptNurseFoodDelivery.MAXIMUM_WALKING_TIME);
        }

        private bool IsPatientHungry()
        {
            HospitalizationComponent hospitalization = this.GetPatient()?.GetComponent<HospitalizationComponent>();

            return (hospitalization != null) && NurseFoodDeliveryHelper.IsHungry(hospitalization);
        }

        public TileObject GetTray()
        {
            return this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptNurseFoodDelivery.EQUIPMENT_TRAY].GetEntity();
        }

        private Vector2i GetHomeTile()
        {
            return new Vector2i((int)this.GetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_X), (int)this.GetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_Y));
        }

        private int GetHomeFloorIndex()
        {
            return (int)this.GetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_FLOOR);
        }

        private Direction GetHomeOrientation()
        {
            return (Direction)(int)this.GetParam(ProcedureScriptNurseFoodDelivery.PARAM_HOME_ORIENTATION);
        }

        private void SetPatient(Entity patient)
        {
            // the scene has no other place for the patient, main character is the nurse
            this.m_stateData.m_procedureScene.m_indistinctEmployees.Clear();

            if (patient != null)
            {
                this.m_stateData.m_procedureScene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));
            }
        }

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float MINIMUM_SERVING_TIME = 1f;
        private const float TAKING_FOOD_TIME = 2f;

        // original place of the tray
        private const int PARAM_HOME_X = 0;
        private const int PARAM_HOME_Y = 1;
        private const int PARAM_HOME_FLOOR = 2;
        private const int PARAM_HOME_ORIENTATION = 3;

        private const int EQUIPMENT_TRAY = 0;
        private const int EQUIPMENT_CABINET = 1;

        public const string STATE_GOING_TO_TRAY = "GOING_TO_TRAY";
        public const string STATE_TAKING_FOOD = "TAKING_FOOD";
        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_GOING_TO_BED = "GOING_TO_BED";
        public const string STATE_SERVING = "SERVING";
        public const string STATE_GOING_BACK_TO_TRAY = "GOING_BACK_TO_TRAY";
        public const string STATE_RETURNING_TRAY = "RETURNING_TRAY";
        public const string STATE_IDLE = "IDLE";
    }
}
