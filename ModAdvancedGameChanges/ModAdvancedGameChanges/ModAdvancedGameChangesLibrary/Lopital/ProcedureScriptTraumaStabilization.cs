using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// A doctor (main character) and a nurse run to the place reserved for the patient in trauma center, wait for the patient there and stabilize him/her together.
    /// Same as vanilla <see cref="ProcedureScriptTreatmentStabilization"/>, but the nurse is always needed. The doctor can come first and wait for the nurse too (<see cref="AddNurse"/>).
    /// Started by <see cref="TraumaStabilizationHelper.TryToCall"/>.
    /// </summary>
    public class ProcedureScriptTraumaStabilization : ProcedureScriptMod
    {
        public override void Activate()
        {
            // doctor, nurse and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptTraumaStabilization.STATE_WAITING_FOR_PATIENT);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptTraumaStabilization.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            return this.GetStatusText(this.m_stateData.m_procedureScene.MainCharacter);
        }

        public string GetStatusText(Entity employee)
        {
            string locID = Localizations.Mod.Scripts.TraumaStabilization.AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_STABILIZING_PATIENT;

            if (this.m_stateData.m_state == ProcedureScriptTraumaStabilization.STATE_WAITING_FOR_PATIENT)
            {
                locID = employee.GetComponent<WalkComponent>().IsBusy()
                    ? Localizations.Mod.Scripts.TraumaStabilization.AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_GOING_PATIENT
                    : Localizations.Mod.Scripts.TraumaStabilization.AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_WAITING_PATIENT;
            }

            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { patientName ?? string.Empty });
        }

        /// <summary>
        /// Gets the patient, <c>null</c> when he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return this.GetCharacter(ProcedureScriptTraumaStabilization.INDEX_PATIENT);
        }

        /// <summary>
        /// Gets the nurse, <c>null</c> when he/she is not called yet or does not exist anymore.
        /// </summary>
        public Entity GetNurse()
        {
            return this.GetCharacter(ProcedureScriptTraumaStabilization.INDEX_NURSE);
        }

        /// <summary>
        /// Checks whether no nurse was called yet.
        /// </summary>
        public bool IsWithoutNurse()
        {
            return this.m_stateData.m_procedureScene.m_indistinctEmployees.Count <= ProcedureScriptTraumaStabilization.INDEX_NURSE;
        }

        /// <summary>
        /// Takes control of the nurse and sends him/her to the place of the patient.
        /// </summary>
        public void AddNurse(Entity nurse)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{this.GetPatient().Name}, called to trauma center: {TraumaStabilizationHelper.DescribeNurse(nurse)}");

            this.m_stateData.m_procedureScene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(nurse));

            // maximum time of walking starts again
            this.m_stateData.m_timeInState = 0f;

            this.SendMessage(nurse, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
            ProcedureScriptTraumaStabilization.GoToBed(
                nurse, this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity(), ProcedureScriptTraumaStabilization.ACCESS_NURSE);
        }

        /// <summary>
        /// Takes control of the doctor and nurse (can be <c>null</c>, added later) and sends them to the place of the patient. The patient is not changed until the stabilization starts.
        /// </summary>
        public void Reserve(Entity patient, Entity nurse)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity doctor = scene.MainCharacter;
            TileObject bed = patient.GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            TileObject machine = ProcedureScriptTraumaStabilization.FindMachine(bed);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, called to trauma center: {TraumaStabilizationHelper.DescribeDoctor(doctor)}");

            // the scene has no other place for the patient, main character is the doctor
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.SendMessage(doctor, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            // the doctor prepares the anesthetic machine, same places as in vanilla
            if (machine != null)
            {
                doctor.GetComponent<WalkComponent>().SetDestination(machine.GetAccessTile(ProcedureScriptTraumaStabilization.ACCESS_DOCTOR), machine.GetFloorIndex(), MovementType.RUNNING);
            }
            else
            {
                ProcedureScriptTraumaStabilization.GoToBed(doctor, bed, ProcedureScriptTraumaStabilization.ACCESS_DOCTOR);
            }

            if (nurse != null)
            {
                this.AddNurse(nurse);
            }
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            if ((!ProcedureScriptTraumaStabilization.IsOverriden(this.m_stateData.m_procedureScene.MainCharacter))
                || ((!this.IsWithoutNurse()) && (!ProcedureScriptTraumaStabilization.IsOverriden(this.GetNurse()))))
            {
                // one of them was released by the game or does not exist anymore
                this.Finish("interrupted");
                return;
            }

            if (this.IsCancelled())
            {
                this.Finish("cancelled");
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraumaStabilization.STATE_WAITING_FOR_PATIENT:
                    this.UpdateStateWaitingForPatient();
                    break;
                case ProcedureScriptTraumaStabilization.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient();
                    break;
                case ProcedureScriptTraumaStabilization.STATE_STABILIZING:
                    this.UpdateStateStabilizing();
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateWaitingForPatient()
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            Entity nurse = this.GetNurse();
            HospitalizationComponent hospitalization = this.GetPatient().GetComponent<HospitalizationComponent>();
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            TileObject machine = ProcedureScriptTraumaStabilization.FindMachine(bed);

            bool isDoctorReady = this.CheckArrival(
                doctor, machine ?? bed, ProcedureScriptTraumaStabilization.ACCESS_DOCTOR, ProcedureScriptTraumaStabilization.PARAM_DOCTOR_READY,
                (machine != null) ? Animations.Vanilla.StandTypeIdle : Animations.Vanilla.StandLookIdle);
            bool isNurseReady = (nurse != null) && this.CheckArrival(
                nurse, bed, ProcedureScriptTraumaStabilization.ACCESS_NURSE, ProcedureScriptTraumaStabilization.PARAM_NURSE_READY, Animations.Vanilla.StandLookIdle);

            if (!ProcedureScriptTraumaStabilization.IsPatientReady(hospitalization))
            {
                return;
            }

            if (isDoctorReady && this.IsWithoutNurse())
            {
                // the nurse is still searched, the time is limited by CollapseTransportHelper
                return;
            }

            if (!(isDoctorReady && isNurseReady))
            {
                // both times have to be over: the patient can already lie there when they are called
                if ((hospitalization.m_state.m_timeInState > ProcedureScriptTraumaStabilization.MAXIMUM_WALKING_TIME)
                    && (this.m_stateData.m_timeInState > ProcedureScriptTraumaStabilization.MAXIMUM_WALKING_TIME))
                {
                    // both are searched again
                    this.Finish("patient not reached");
                }

                return;
            }

            hospitalization.SwitchState(HospitalizationState.BeingStabilized);
            hospitalization.m_entity.GetComponent<SpeechComponent>().HideBubble();

            Department department = hospitalization.m_entity.GetComponent<BehaviorPatient>().GetDepartment();

            if (department != null)
            {
                department.m_departmentPersistentData.m_todaysStatistics.m_stabilizations++;
            }

            ProcedureScriptTraumaStabilization.PlayTreatmentAnimation(nurse);
            ProcedureScriptTraumaStabilization.GoToBed(doctor, bed, ProcedureScriptTraumaStabilization.ACCESS_DOCTOR);

            this.SwitchState(ProcedureScriptTraumaStabilization.STATE_GOING_TO_PATIENT);
        }

        private void UpdateStateGoingToPatient()
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;

            if (doctor.GetComponent<WalkComponent>().IsBusy())
            {
                if (this.m_stateData.m_timeInState > ProcedureScriptTraumaStabilization.MAXIMUM_WALKING_TIME)
                {
                    this.Finish("patient not reached");
                }

                return;
            }

            HospitalizationComponent hospitalization = this.GetPatient().GetComponent<HospitalizationComponent>();
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();

            ProcedureScriptTraumaStabilization.FindMachine(bed)?.GetComponent<AnimatedObjectComponent>().ForceFrame(1);
            hospitalization.GetMonitored();

            doctor.GetComponent<AnimModelComponent>().SetDirection(bed.GetAccessOrientation(bed.GetAccessTile(ProcedureScriptTraumaStabilization.ACCESS_DOCTOR)));
            ProcedureScriptTraumaStabilization.PlayTreatmentAnimation(doctor);

            // same time and skill as in vanilla
            float time = ProcedureScriptPatch.CalculateActionTime(
                doctor, ProcedureScriptTraumaStabilization.STABILIZATION_TIME,
                doctor.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE));

            this.m_stateData.m_params[ProcedureScriptTraumaStabilization.PARAM_STABILIZATION_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, stabilization by {doctor.Name} and {this.GetNurse().Name} started, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptTraumaStabilization.STATE_STABILIZING);
        }

        private void UpdateStateStabilizing()
        {
            if (this.m_stateData.m_timeInState < this.m_stateData.m_params[ProcedureScriptTraumaStabilization.PARAM_STABILIZATION_TIME])
            {
                return;
            }

            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();
            int points = Tweakable.Vanilla.StabilizationSkillPoints();

            if (doctor.GetComponent<EmployeeComponent>().HasSkill(Skills.Vanilla.SKILL_DOC_SPEC_ACUTE_MEDICINE))
            {
                doctor.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_DOC_SPEC_ACUTE_MEDICINE, points, true);
            }
            else
            {
                doctor.GetComponent<EmployeeComponent>().AddSkillPointsToMainQualification(points);
            }

            this.GetNurse().GetComponent<EmployeeComponent>().AddSkillPointsToMainQualification(points);

            if (behaviorPatient.m_state.m_collapseProcedure != null)
            {
                // the collapse is over; vanilla death (m_willSurviveCollapse) is not solved yet, the patient always survives
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, end of collapse {behaviorPatient.m_state.m_collapseProcedure.Entry.DatabaseID}, vanilla survival {behaviorPatient.m_state.m_willSurviveCollapse} (not used)");

                behaviorPatient.m_state.m_collapseProcedure = null;
                doctor.GetComponent<BehaviorDoctor>().m_state.m_todaysStatistics.m_savedCollapses++;
            }

            behaviorPatient.m_state.m_waitingForPlayer = false;
            hospitalization.m_state.m_traumaStabilization = false;
            patient.GetComponent<AnimModelComponent>().PlayLyingAnimation(Animations.Vanilla.LieOperatingTableOxygen, behaviorPatient.GetLyingAnimationSuffix(), true);
            hospitalization.SwitchState(HospitalizationState.InBed);

            this.Finish("stabilized");
        }

        /// <summary>
        /// Checks if the employee came to the place, then turns him/her to the object (only once).
        /// </summary>
        private bool CheckArrival(Entity employee, TileObject target, int access, int parameter, string animation)
        {
            if (employee.GetComponent<WalkComponent>().IsBusy())
            {
                return false;
            }

            if (this.m_stateData.m_params[parameter] < 1f)
            {
                this.m_stateData.m_params[parameter] = 1f;

                employee.GetComponent<AnimModelComponent>().SetDirection(target.GetAccessOrientation(target.GetAccessTile(access)));
                employee.GetComponent<AnimModelComponent>().PlayAnimation(animation, true);
            }

            return true;
        }

        /// <summary>
        /// The patient died, is leaving, does not need the stabilization anymore or was moved to another place.
        /// </summary>
        private bool IsCancelled()
        {
            HospitalizationComponent hospitalization = this.GetPatient()?.GetComponent<HospitalizationComponent>();

            if ((hospitalization == null)
                || hospitalization.m_state.m_dead
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>())
                || (!TraumaStabilizationHelper.IsInTraumaCenter(hospitalization)))
            {
                return true;
            }

            if (this.m_stateData.m_state != ProcedureScriptTraumaStabilization.STATE_WAITING_FOR_PATIENT)
            {
                return hospitalization.m_state.m_hospitalizationState != HospitalizationState.BeingStabilized;
            }

            return (hospitalization.m_state.m_hospitalizationState != HospitalizationState.BeingTransportedBackToRoom)
                && (!ProcedureScriptTraumaStabilization.IsPatientReady(hospitalization));
        }

        private static bool IsPatientReady(HospitalizationComponent hospitalization)
        {
            return CollapseHelper.IsCollapsedWithoutHelp(hospitalization)
                || (hospitalization.m_state.m_hospitalizationState == HospitalizationState.WaitingForStabilization);
        }

        private void Finish(string result)
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            Entity nurse = this.GetNurse();
            Entity patient = this.GetPatient();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient?.Name ?? "NULL"}, stabilization in trauma center by {doctor?.Name ?? "NULL"} and {nurse?.Name ?? "NULL"} ended, {result}");

            this.SwitchState(ProcedureScriptTraumaStabilization.STATE_IDLE);

            if (patient != null)
            {
                // only when the stabilization did not finish
                TraumaStabilizationHelper.ReturnToWaiting(patient.GetComponent<HospitalizationComponent>());
            }

            this.Release(doctor);
            this.Release(nurse);
        }

        private void Release(Entity employee)
        {
            if (!ProcedureScriptTraumaStabilization.IsOverriden(employee))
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

        private Entity GetCharacter(int index)
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > index)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[index].GetEntity()
                : null;
        }

        private static bool IsOverriden(Entity employee)
        {
            return (employee?.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.OverridenByProcedureScript)
                || (employee?.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.OverridenByProcedureScript);
        }

        private static TileObject FindMachine(TileObject bed)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(bed);

            return (room == null)
                ? null
                : MapScriptInterface.Instance.FindClosestObjectWithTags(bed.GetDefaultUseTile(), room, new string[] { Tags.Vanilla.AnestheticMachine });
        }

        private static void GoToBed(Entity employee, TileObject bed, int access)
        {
            employee.GetComponent<WalkComponent>().SetDestination(
                bed.GetAccessPosition(access, ProcedureScript.STABILIZATION_DISTANCE, ProcedureScript.STABILIZATION_OFFSET_CHEST), bed.GetFloorIndex(), MovementType.RUNNING);
        }

        private static void PlayTreatmentAnimation(Entity employee)
        {
            employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandTreatmentIn, false, true);
            employee.GetComponent<AnimModelComponent>().QueueAnimation(Animations.Vanilla.StandTreatmentIdle, true, false);
        }

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float STABILIZATION_TIME = 20f;

        private const int INDEX_PATIENT = 0;
        private const int INDEX_NURSE = 1;

        // access positions of the bed and anesthetic machine
        private const int ACCESS_NURSE = 0;
        private const int ACCESS_DOCTOR = 1;

        private const int PARAM_STABILIZATION_TIME = 0;
        private const int PARAM_DOCTOR_READY = 1;
        private const int PARAM_NURSE_READY = 2;

        public const string STATE_WAITING_FOR_PATIENT = "WAITING_FOR_PATIENT";
        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_STABILIZING = "STABILIZING";
        public const string STATE_IDLE = "IDLE";
    }
}
