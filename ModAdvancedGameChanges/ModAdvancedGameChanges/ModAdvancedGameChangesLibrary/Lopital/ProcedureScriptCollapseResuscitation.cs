using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// A medical employee (main character) takes the defibrillator in the room of the patient with heart failure and gives the shock, then the patient is ventilated.
    /// Both halves of the ventilation are done by the main character, or the first one by the second employee when he/she came in time (<see cref="AddSecondEmployee"/>).
    /// At the end it is decided whether the patient survives (<see cref="CollapseSurvivalHelper.EndCollapse"/>) and the defibrillator is returned.
    /// Animations and sounds are the same as in vanilla <see cref="ProcedureScriptCollapse"/>. Started by <see cref="CollapseResuscitationHelper.Update"/>.
    /// </summary>
    public class ProcedureScriptCollapseResuscitation : ProcedureScriptMod
    {
        public override void Activate()
        {
            // employees, patient and defibrillator are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_GOING_FOR_DEFIBRILLATOR);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptCollapseResuscitation.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            return this.GetStatusText(this.m_stateData.m_procedureScene.MainCharacter);
        }

        public string GetStatusText(Entity employee)
        {
            string locID = Localizations.Mod.Scripts.CollapseResuscitation.AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RESUSCITATING_PATIENT;

            if (this.IsReturningDefibrillator())
            {
                locID = Localizations.Mod.Scripts.CollapseResuscitation.AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RETURNING_DEFIBRILLATOR;
            }
            else if (employee.GetComponent<WalkComponent>().IsBusy())
            {
                locID = Localizations.Mod.Scripts.CollapseResuscitation.AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_GOING_PATIENT;
            }

            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { patientName ?? string.Empty });
        }

        /// <summary>
        /// Gets the patient, <c>null</c> when he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return this.GetCharacter(ProcedureScriptCollapseResuscitation.INDEX_PATIENT);
        }

        /// <summary>
        /// Gets the second employee, <c>null</c> when nobody is called yet or he/she was already released.
        /// </summary>
        public Entity GetSecondEmployee()
        {
            return this.GetCharacter(ProcedureScriptCollapseResuscitation.INDEX_SECOND_EMPLOYEE);
        }

        /// <summary>
        /// Checks whether nobody was called to help the main character yet and the help still makes sense.
        /// </summary>
        public bool IsSecondEmployeeNeeded()
        {
            return (this.GetSecondEmployee() == null)
                && (!this.IsReturningDefibrillator())
                && (this.m_stateData.m_state != ProcedureScriptCollapseResuscitation.STATE_VENTILATING);
        }

        /// <summary>
        /// Takes control of the employee and the defibrillator. The patient is not changed, he/she stays collapsed.
        /// </summary>
        public void Reserve(Entity patient, TileObject defibrillator)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity employee = scene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {employee.Name} called to resuscitation");

            // the scene has no other place for the patient, main character is the employee
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));
            scene.m_equipment[ProcedureScriptCollapseResuscitation.INDEX_DEFIBRILLATOR] = defibrillator;

            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            employee.GetComponent<WalkComponent>().SetDestination(defibrillator.GetDefaultUsePosition(), defibrillator.GetFloorIndex(), MovementType.RUNNING);
            employee.GetComponent<UseComponent>().ReserveObject(defibrillator);
        }

        /// <summary>
        /// Takes control of the second employee and sends him/her to the patient.
        /// </summary>
        public void AddSecondEmployee(Entity employee)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{this.GetPatient().Name}, {employee.Name} called to resuscitation as the second employee");

            this.RemoveSecondEmployee();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(employee));
            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_EMPLOYEE_READY] = 0f;

            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
            this.GoToPatient(employee, LyingInteractionPositions.LEFT);
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            if (!ProcedureScriptCollapseResuscitation.IsOverriden(this.m_stateData.m_procedureScene.MainCharacter))
            {
                // released by the game or does not exist anymore
                this.Finish("interrupted");
                return;
            }

            if (this.GetDefibrillator() == null)
            {
                this.Finish("defibrillator removed");
                return;
            }

            if ((!this.IsReturningDefibrillator()) && this.IsCancelled())
            {
                this.Finish("cancelled");
                return;
            }

            if ((this.GetSecondEmployee() != null) && (!ProcedureScriptCollapseResuscitation.IsOverriden(this.GetSecondEmployee())))
            {
                // the main character continues alone
                this.RemoveSecondEmployee();
            }

            this.CheckArrivalOfSecondEmployee();

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptCollapseResuscitation.STATE_GOING_FOR_DEFIBRILLATOR:
                    this.UpdateStateGoingForDefibrillator();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_TAKING_DEFIBRILLATOR:
                    this.UpdateStateTakingDefibrillator();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_CHARGING:
                    this.UpdateStateCharging();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_SHOCK:
                    this.UpdateStateShock();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_VENTILATING:
                    this.UpdateStateVentilating();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_RETURNING_DEFIBRILLATOR:
                    this.UpdateStateReturningDefibrillator();
                    break;
                case ProcedureScriptCollapseResuscitation.STATE_PUTTING_DEFIBRILLATOR:
                    this.UpdateStatePuttingDefibrillator();
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateGoingForDefibrillator()
        {
            if (this.IsWalking())
            {
                return;
            }

            this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>().Activate(UseComponentMode.SINGLE_USE);
            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_TAKING_DEFIBRILLATOR);
        }

        private void UpdateStateTakingDefibrillator()
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            if (employee.GetComponent<UseComponent>().IsBusy())
            {
                return;
            }

            // the end of use releases the object, but it is empty until the defibrillator is returned
            this.GetDefibrillator().User = employee;
            this.GetDefibrillator().GetComponent<AnimatedObjectComponent>().ForceFrame(1);

            this.GoToPatient(employee, LyingInteractionPositions.RIGHT);
            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_GOING_TO_PATIENT);
        }

        private void UpdateStateGoingToPatient()
        {
            if (this.IsWalking())
            {
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();

            this.UncoverPatient();

            animModelComponent.SetDirection(this.GetPatient().GetComponent<BehaviorPatient>().GetLyingInteractionOrientation(LyingInteractionPositions.RIGHT));
            animModelComponent.QueueAnimation(Animations.Vanilla.StandDefibrillationIn, false, true);
            animModelComponent.QueueAnimation(Animations.Vanilla.StandDefibrillationIdle, true, false);
            employee.GetComponent<SoundSourceComponent>().PlaySoundEvent(
                Database.Instance.GetEntry<GameDBSoundEvent>(Sounds.Vanilla.DefibrillatorCharge), SoundEventCategory.SFX, 1f, 0f, true, false);

            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_CHARGING);
        }

        private void UpdateStateCharging()
        {
            if (this.m_stateData.m_timeInState < ProcedureScriptCollapseResuscitation.CHARGING_TIME)
            {
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();
            float minutes = DayTime.Instance.RealTimeSecondsToIngameTimeHours(patient.GetComponent<HospitalizationComponent>().m_state.m_timeInState) * 60f;

            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SHOCK_MINUTES] = minutes;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, shock by {employee.Name}, {minutes.ToString("0.0", CultureInfo.InvariantCulture)} minutes after the collapse");

            if (this.IsSecondEmployeeReady())
            {
                this.SpeakCharacter(this.GetSecondEmployee(), Dialogues.Vanilla.StaffStatementUrgent, Speeches.Vanilla.Clear, 2f);
            }

            employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandDefibrillationOut, false, true);
            employee.GetComponent<SoundSourceComponent>().PlaySoundEvent(
                Database.Instance.GetEntry<GameDBSoundEvent>(Sounds.Vanilla.DefibrillatorZap), SoundEventCategory.SFX, 1f, 0f, true, false);
            patient.GetComponent<AnimModelComponent>().PlayLyingAnimation(Animations.Vanilla.LieBedDefibrillator, false);

            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_SHOCK);
        }

        private void UpdateStateShock()
        {
            if (this.m_stateData.m_timeInState < ProcedureScriptCollapseResuscitation.SHOCK_TIME)
            {
                return;
            }

            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            bool isSecondEmployeeReady = this.IsSecondEmployeeReady();
            Entity ventilating = isSecondEmployeeReady ? this.GetSecondEmployee() : employee;

            this.PlayPatientLying();

            if (isSecondEmployeeReady)
            {
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
            }
            else
            {
                ProcedureScriptCollapseResuscitation.PlayTreatmentAnimation(employee);
            }

            float time = ProcedureScriptPatch.CalculateActionTime(
                ventilating, ProcedureScriptCollapseResuscitation.VENTILATION_TIME, ventilating.GetComponent<EmployeeComponent>().GetFirstQualificationLevel());

            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_VENTILATION_TIME] = time;
            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_HALF] = 0f;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{this.GetPatient().Name}, ventilated by {ventilating.Name}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_VENTILATING);
        }

        private void UpdateStateVentilating()
        {
            float time = this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_VENTILATION_TIME];
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.m_stateData.m_timeInState < time)
            {
                if ((this.m_stateData.m_timeInState >= (time / 2f)) && (this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_HALF] < 1f))
                {
                    this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_HALF] = 1f;
                    this.SpeakCharacter(employee, Dialogues.Vanilla.StaffStatementUrgent, Speeches.Vanilla.BreatheMask, 2f);

                    if (this.IsSecondEmployeeReady())
                    {
                        this.GetSecondEmployee().GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandTreatmentOut, false, true);
                        ProcedureScriptCollapseResuscitation.PlayTreatmentAnimation(employee);
                    }
                }

                return;
            }

            this.EndResuscitation();
        }

        private void EndResuscitation()
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            // the one who is still running did not help
            Entity secondEmployee = this.IsSecondEmployeeReady() ? this.GetSecondEmployee() : null;
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();
            int points = Tweakable.Vanilla.StabilizationSkillPoints();

            employee.GetComponent<EmployeeComponent>().AddSkillPointsToMainQualification(points);

            if (secondEmployee != null)
            {
                secondEmployee.GetComponent<EmployeeComponent>().AddSkillPointsToMainQualification(points);
            }

            bool survives = CollapseSurvivalHelper.EndCollapse(
                patient, new Entity[] { employee, secondEmployee },
                this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SHOCK_MINUTES] * Tweakable.Mod.CollapseHeartFailureSurvivalDecreasePercent());

            if (survives)
            {
                CollapseResuscitationHelper.FinishTreatment(patient);
                patient.GetComponent<SpeechComponent>().HideBubble();
                this.CoverPatient();
                hospitalization.SwitchState(HospitalizationState.InBed);
            }

            // otherwise the patient stays in the state of collapse and dies in the next update, see CollapseSurvivalHelper.Update
            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_UNCOVERED] = 0f;

            this.ReleaseEmployee(this.GetSecondEmployee());
            this.RemoveSecondEmployee();

            TileObject defibrillator = this.GetDefibrillator();

            employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, false);
            employee.GetComponent<WalkComponent>().SetDestination(defibrillator.GetDefaultUsePosition(), defibrillator.GetFloorIndex(), MovementType.WALKING);

            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_RETURNING_DEFIBRILLATOR);
        }

        private void UpdateStateReturningDefibrillator()
        {
            if (this.IsWalking())
            {
                return;
            }

            UseComponent useComponent = this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>();

            useComponent.ReserveObject(this.GetDefibrillator());
            useComponent.Activate(UseComponentMode.SINGLE_USE);
            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_PUTTING_DEFIBRILLATOR);
        }

        private void UpdateStatePuttingDefibrillator()
        {
            if (!this.m_stateData.m_procedureScene.MainCharacter.GetComponent<UseComponent>().IsBusy())
            {
                this.Finish("defibrillator returned");
            }
        }

        /// <summary>
        /// Checks whether the main character is still walking. After the maximum time the resuscitation ends and other employees are searched.
        /// </summary>
        private bool IsWalking()
        {
            if (!this.m_stateData.m_procedureScene.MainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                return false;
            }

            if (this.m_stateData.m_timeInState > ProcedureScriptCollapseResuscitation.MAXIMUM_WALKING_TIME)
            {
                this.Finish("place not reached");
            }

            return true;
        }

        private bool IsReturningDefibrillator()
        {
            return (this.m_stateData.m_state == ProcedureScriptCollapseResuscitation.STATE_RETURNING_DEFIBRILLATOR)
                || (this.m_stateData.m_state == ProcedureScriptCollapseResuscitation.STATE_PUTTING_DEFIBRILLATOR);
        }

        private void CheckArrivalOfSecondEmployee()
        {
            Entity employee = this.GetSecondEmployee();

            if ((employee == null) || this.IsSecondEmployeeReady() || employee.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_EMPLOYEE_READY] = 1f;

            employee.GetComponent<AnimModelComponent>().SetDirection(
                this.GetPatient().GetComponent<BehaviorPatient>().GetLyingInteractionOrientation(LyingInteractionPositions.LEFT));
            ProcedureScriptCollapseResuscitation.PlayTreatmentAnimation(employee);
        }

        private bool IsSecondEmployeeReady()
        {
            return (this.GetSecondEmployee() != null) && (this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_SECOND_EMPLOYEE_READY] > 0f);
        }

        /// <summary>
        /// The patient died, is leaving or is not collapsed anymore.
        /// </summary>
        private bool IsCancelled()
        {
            HospitalizationComponent hospitalization = this.GetPatient()?.GetComponent<HospitalizationComponent>();

            return (hospitalization == null)
                || hospitalization.m_state.m_dead
                || NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>())
                || (!CollapseResuscitationHelper.IsNeeded(hospitalization));
        }

        private void UncoverPatient()
        {
            Entity patient = this.GetPatient();

            this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_UNCOVERED] = 1f;
            patient.GetComponent<AnimModelComponent>().SetClothingLevel(DressLevel.HALF);

            if (!this.IsOnOperatingTable())
            {
                patient.GetComponent<HospitalizationComponent>().GetCovered(LyingState.UNCOVERED);
            }

            // bandages are set by the previous method
            patient.GetComponent<AnimModelComponent>().SetClothingLevel(DressLevel.HALF);
            this.PlayPatientLying();
        }

        private void CoverPatient()
        {
            Entity patient = this.GetPatient();
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if ((!behaviorPatient.MainSymptomTreated()) || (!behaviorPatient.m_state.m_medicalCondition.m_gameDBMedicalCondition.Entry.FullyBandaged))
            {
                patient.GetComponent<AnimModelComponent>().SetClothingLevel(DressLevel.FULL);
            }

            if (this.IsOnOperatingTable())
            {
                patient.GetComponent<AnimModelComponent>().PlayLyingAnimation(Animations.Vanilla.LieOperatingTableOxygen, true);
            }
            else
            {
                patient.GetComponent<HospitalizationComponent>().GetCovered(LyingState.COVERED);
            }
        }

        private void PlayPatientLying()
        {
            Entity patient = this.GetPatient();

            patient.GetComponent<AnimModelComponent>().PlayLyingAnimation(
                this.IsOnOperatingTable() ? Animations.Vanilla.LieOperatingTableIdle : Animations.Vanilla.LieBedIdle,
                patient.GetComponent<BehaviorPatient>().GetLyingAnimationSuffix(), true);
        }

        private bool IsOnOperatingTable()
        {
            return this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity().HasTag(Tags.Vanilla.OperatingTable);
        }

        private void GoToPatient(Entity employee, LyingInteractionPositions position)
        {
            Entity patient = this.GetPatient();

            employee.GetComponent<WalkComponent>().SetDestination(
                patient.GetComponent<BehaviorPatient>().GetLyingInteractionPosition(position), patient.GetComponent<WalkComponent>().GetFloorIndex(), MovementType.RUNNING);
        }

        private void Finish(string result)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();
            TileObject defibrillator = this.GetDefibrillator();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient?.Name ?? "NULL"}, resuscitation by {employee?.Name ?? "NULL"} ended, {result}");

            if ((this.m_stateData.m_params[ProcedureScriptCollapseResuscitation.PARAM_UNCOVERED] > 0f)
                && (patient?.GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity() != null))
            {
                this.CoverPatient();
            }

            this.SwitchState(ProcedureScriptCollapseResuscitation.STATE_IDLE);

            if (defibrillator != null)
            {
                defibrillator.GetComponent<AnimatedObjectComponent>().ForceFrame(0);

                if (employee != null)
                {
                    ProcedureScriptHelper.ReleaseObject(employee, defibrillator);
                }
            }

            this.ReleaseEmployee(this.GetSecondEmployee());
            this.ReleaseEmployee(employee);
        }

        private void ReleaseEmployee(Entity employee)
        {
            if (!ProcedureScriptCollapseResuscitation.IsOverriden(employee))
            {
                return;
            }

            if (!employee.GetComponent<WalkComponent>().IsBusy())
            {
                // not looping, otherwise next queued animation would not start
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, false);
            }

            this.SendMessage(employee, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
            WorkplaceHelper.ReturnToWorkplace(employee);
        }

        private void RemoveSecondEmployee()
        {
            if (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > ProcedureScriptCollapseResuscitation.INDEX_SECOND_EMPLOYEE)
            {
                this.m_stateData.m_procedureScene.m_indistinctEmployees.RemoveAt(ProcedureScriptCollapseResuscitation.INDEX_SECOND_EMPLOYEE);
            }
        }

        private Entity GetCharacter(int index)
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > index)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[index].GetEntity()
                : null;
        }

        private TileObject GetDefibrillator()
        {
            return this.GetEquipment(ProcedureScriptCollapseResuscitation.INDEX_DEFIBRILLATOR);
        }

        private static bool IsOverriden(Entity employee)
        {
            return (employee?.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.OverridenByProcedureScript)
                || (employee?.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.OverridenByProcedureScript)
                || (employee?.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.OverridenByProcedureScript);
        }

        private static void PlayTreatmentAnimation(Entity employee)
        {
            employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandTreatmentIn, false, true);
            employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandTreatmentIdle, true, false);
        }

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float CHARGING_TIME = 2.5f;
        private const float SHOCK_TIME = 1.5f;
        private const float VENTILATION_TIME = 20f;

        private const int INDEX_PATIENT = 0;
        private const int INDEX_SECOND_EMPLOYEE = 1;

        private const int INDEX_DEFIBRILLATOR = 0;

        private const int PARAM_SHOCK_MINUTES = 0;
        private const int PARAM_VENTILATION_TIME = 1;
        private const int PARAM_SECOND_HALF = 2;
        private const int PARAM_SECOND_EMPLOYEE_READY = 3;
        private const int PARAM_UNCOVERED = 4;

        public const string STATE_GOING_FOR_DEFIBRILLATOR = "GOING_FOR_DEFIBRILLATOR";
        public const string STATE_TAKING_DEFIBRILLATOR = "TAKING_DEFIBRILLATOR";
        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_CHARGING = "CHARGING";
        public const string STATE_SHOCK = "SHOCK";
        public const string STATE_VENTILATING = "VENTILATING";
        public const string STATE_RETURNING_DEFIBRILLATOR = "RETURNING_DEFIBRILLATOR";
        public const string STATE_PUTTING_DEFIBRILLATOR = "PUTTING_DEFIBRILLATOR";
        public const string STATE_IDLE = "IDLE";
    }
}
