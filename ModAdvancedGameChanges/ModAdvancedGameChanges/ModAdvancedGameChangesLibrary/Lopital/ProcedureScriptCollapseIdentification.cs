using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// A medical employee (main character: doctor, nurse or lab specialist) runs to the patient collapsed in bed and identifies the reason of the collapse.
    /// The patient stays collapsed. Started by <see cref="CollapseIdentificationHelper.Update"/>.
    /// After low or medium collapse the employee stays with the patient, until he/she can transport the patient to trauma center
    /// (<see cref="CollapseTransportHelper"/>) or until an ambulance comes.
    /// </summary>
    public class ProcedureScriptCollapseIdentification : ProcedureScriptMod
    {
        public override void Activate()
        {
            // employee and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            string locID = Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_EXAMINING_PATIENT;

            if (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT)
            {
                locID = Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_GOING_PATIENT;
            }
            else if (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_STAYING)
            {
                locID = Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_STAYING_WITH_PATIENT;
            }

            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { patientName ?? string.Empty });
        }

        /// <summary>
        /// Gets the collapsed patient, <c>null</c> when he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        public Entity GetEmployee()
        {
            return this.m_stateData.m_procedureScene.MainCharacter;
        }

        /// <summary>
        /// The employee just started the transport of the patient, which is controlled by <see cref="StretcherComponent"/>.
        /// </summary>
        public void StartedTransport()
        {
            this.Finish(false, "transports the patient");
        }

        /// <summary>
        /// The patient was moved to the stretcher of the ambulance, the employee returns the previous one to its original place.
        /// </summary>
        public void ReturnStretcher(TileObject employeeSide, TileObject patientSide)
        {
            if ((this.m_stateData.m_state != ProcedureScriptCollapseIdentification.STATE_STAYING)
                || (this.GetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_PLACE_KNOWN) != 1f)
                || (employeeSide == null)
                || (!ProcedureScriptCollapseIdentification.IsOverriden(this.GetEmployee())))
            {
                return;
            }

            Entity employee = this.GetEmployee();
            VehicleReturnHelper.Place place = new VehicleReturnHelper.Place()
            {
                Position = new Vector2f(
                    this.GetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_X), this.GetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_Y)),
                Orientation = (Direction)(int)this.GetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_ORIENTATION),
                FloorIndex = (int)this.GetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_FLOOR)
            };

            this.Finish(false, "returns the stretcher");

            // removes this finished script, so the next one can start at once
            employee.GetComponent<ProcedureComponent>().Update(0f);

            VehicleReturnHelper.StartStanding(employee, employeeSide, patientSide, place);
        }

        /// <summary>
        /// Takes control of the employee and sends him/her to the patient. The patient is not changed, he/she stays collapsed.
        /// </summary>
        public void Reserve(Entity patient)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity employee = scene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, running to collapsed patient {patient.Name}");

            // the scene has no other place for the patient, main character is the employee
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.SendMessage(employee, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            if (CollapseOutsideBedHelper.IsOutsideBed(hospitalization))
            {
                employee.GetComponent<WalkComponent>().SetDestination(
                    CollapseOutsideBedHelper.GetExaminingPosition(hospitalization), patient.GetComponent<WalkComponent>().GetFloorIndex(), MovementType.RUNNING);
                return;
            }

            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            TileObject place = bed.GetConnectedSlotObject(0) ?? bed;

            employee.GetComponent<WalkComponent>().SetDestination(place.GetDefaultUsePosition(), place.GetFloorIndex(), MovementType.RUNNING);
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
                this.Finish(false, "interrupted");
                return;
            }

            if (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_STAYING)
            {
                if (!this.IsPatientWaiting())
                {
                    this.Finish(true, "patient does not wait anymore");
                }

                return;
            }

            if (this.IsCancelled())
            {
                this.Finish(true, "cancelled");
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptCollapseIdentification.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient(employee);
                    break;
                case ProcedureScriptCollapseIdentification.STATE_EXAMINING:
                    this.UpdateStateExamining();
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateGoingToPatient(Entity employee)
        {
            if (employee.GetComponent<WalkComponent>().IsBusy())
            {
                if (this.m_stateData.m_timeInState > ProcedureScriptCollapseIdentification.MAXIMUM_WALKING_TIME)
                {
                    // the closest free employee is searched again
                    this.Finish(true, "patient not reached");
                }

                return;
            }

            HospitalizationComponent hospitalization = this.GetPatient().GetComponent<HospitalizationComponent>();
            bool isOutsideBed = CollapseOutsideBedHelper.IsOutsideBed(hospitalization);
            bool isOnFloor = CollapseOutsideBedHelper.IsOnFloor(hospitalization);
            AnimModelComponent animModelComponent = employee.GetComponent<AnimModelComponent>();

            animModelComponent.SetDirection(isOutsideBed
                ? CollapseOutsideBedHelper.GetExaminingDirection(hospitalization)
                : hospitalization.m_state.m_bed.GetEntity().GetOppositeUseOrientation());
            animModelComponent.QueueAnimation(isOnFloor ? Animations.Vanilla.CollapseSupportIn : Animations.Vanilla.StandTreatmentIn, false, true);
            animModelComponent.QueueAnimation(isOnFloor ? Animations.Vanilla.CollapseSupportIdle : Animations.Vanilla.StandTreatmentIdle, true, false);

            float time = ProcedureScriptPatch.CalculateActionTime(
                employee, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.CollapseIdentificationMinutes() / 60f),
                employee.GetComponent<EmployeeComponent>().GetSkillLevel(ProcedureScriptCollapseIdentification.GetSkill(employee)));

            this.m_stateData.m_params[ProcedureScriptCollapseIdentification.PARAM_EXAMINING_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, examining collapsed patient {this.GetPatient().Name}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_EXAMINING);
        }

        private void UpdateStateExamining()
        {
            if (this.m_stateData.m_timeInState < this.m_stateData.m_params[ProcedureScriptCollapseIdentification.PARAM_EXAMINING_TIME])
            {
                return;
            }

            Entity patient = this.GetPatient();
            string reason = CollapseIdentificationHelper.GetHiddenReason(patient).m_symptom.Entry.DatabaseID.ToString();

            CollapseIdentificationHelper.Identify(patient);

            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            if (CollapseTransportHelper.NeedsTransport(hospitalization))
            {
                Entity employee = this.GetEmployee();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, reason of collapse of patient {patient.Name} is {reason}, staying with the patient");

                // next to the patient on the floor the employee keeps kneeling
                if (!CollapseOutsideBedHelper.IsOnFloor(hospitalization))
                {
                    employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                }

                if (CollapseOutsideBedHelper.GetOwnStretcher(hospitalization) != null)
                {
                    // the ambulance changes it in the component of the patient
                    VehicleReturnHelper.Place place = VehicleReturnHelper.GetOriginalPlace(patient.GetComponent<StretcherComponent>());

                    this.SetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_PLACE_KNOWN, 1f);
                    this.SetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_X, place.Position.m_x);
                    this.SetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_Y, place.Position.m_y);
                    this.SetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_FLOOR, place.FloorIndex);
                    this.SetParam(ProcedureScriptCollapseIdentification.PARAM_STRETCHER_ORIENTATION, (int)place.Orientation);
                }

                this.SwitchState(ProcedureScriptCollapseIdentification.STATE_STAYING);
                return;
            }

            this.Finish(true, $"reason {reason}");
        }

        /// <summary>
        /// The patient waits for the transport to trauma center or for an ambulance. In other cases (e.g. the next collapse, also high) the employee is not needed.
        /// </summary>
        private bool IsPatientWaiting()
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            if (hospitalization == null)
            {
                return false;
            }

            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.CollapsingInBed:
                    return CollapseTransportHelper.NeedsTransport(hospitalization) && (CollapseIdentificationHelper.GetHiddenReason(patient) == null);
                case HospitalizationState.WaitingForTransport:
                    return true;
                case HospitalizationState.TransportedAway:
                    {
                        // the ambulance is coming, or the paramedic is on the way to the patient
                        StretcherComponentState state = patient.GetComponent<StretcherComponent>().m_state.m_stretcherState;

                        return (patient.GetComponent<BehaviorPatient>().m_state.m_patientState != PatientState.Left)
                            && ((state == StretcherComponentState.Idle)
                                || (state == StretcherComponentState.MovingCharacterWalkingToStretcher)
                                || (state == StretcherComponentState.MovingCharacterBringingStretcher)
                                || (state == StretcherComponentState.MovingToStretcher));
                    }
                default:
                    return false;
            }
        }

        /// <summary>
        /// The patient died, is leaving or is not collapsed anymore, or the reason is already known.
        /// </summary>
        private bool IsCancelled()
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (hospitalization == null)
                || (!CollapseHelper.IsCollapsedWithoutHelp(hospitalization))
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || NurseAdmissionHelper.IsLeaving(patient.GetComponent<BehaviorPatient>())
                || (CollapseIdentificationHelper.GetHiddenReason(patient) == null);
        }

        private void Finish(bool releaseEmployee, string result)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            bool isAtPatient = (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_EXAMINING)
                || (this.m_stateData.m_state == ProcedureScriptCollapseIdentification.STATE_STAYING);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, identification of collapse of patient {this.GetPatient()?.Name ?? "NULL"} ended, {result}");

            this.SwitchState(ProcedureScriptCollapseIdentification.STATE_IDLE);

            if (!releaseEmployee)
            {
                return;
            }

            if (isAtPatient)
            {
                // not looping, otherwise next queued animation would not start
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, false);
            }

            this.SendMessage(employee, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));

            // idle receptionist does not return alone
            WorkplaceHelper.ReturnToWorkplace(employee);
        }

        /// <summary>
        /// Checks whether the doctor, nurse or lab specialist is controlled by a script.
        /// </summary>
        public static bool IsOverriden(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.OverridenByProcedureScript)
                || (employee.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.OverridenByProcedureScript);
        }

        /// <summary>
        /// Gets the basic skill of the profession.
        /// </summary>
        private static string GetSkill(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>() != null)
                ? Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS
                : ((employee.GetComponent<BehaviorNurse>() != null)
                    ? Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE
                    : Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION);
        }

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;

        private const int PARAM_EXAMINING_TIME = 0;
        // original place of the stretcher on which the patient lies
        private const int PARAM_STRETCHER_PLACE_KNOWN = 1;
        private const int PARAM_STRETCHER_X = 2;
        private const int PARAM_STRETCHER_Y = 3;
        private const int PARAM_STRETCHER_FLOOR = 4;
        private const int PARAM_STRETCHER_ORIENTATION = 5;

        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_EXAMINING = "EXAMINING";
        public const string STATE_STAYING = "STAYING";
        public const string STATE_IDLE = "IDLE";
    }
}
