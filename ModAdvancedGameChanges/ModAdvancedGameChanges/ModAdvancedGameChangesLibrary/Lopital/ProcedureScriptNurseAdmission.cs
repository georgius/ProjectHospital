using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Admission of hospitalized patient by a nurse (main character): the nurse goes to the patient's bed, talks with the patient
    /// and writes the documentation at own desk, or at a free mobile workstation in the patient's room when it is closer. The patient stays in bed during the talk and is released before the documentation.
    /// Started by <see cref="NurseAdmissionHelper.Update"/>.
    /// </summary>
    public class ProcedureScriptNurseAdmission : ProcedureScriptReport
    {
        public override void Activate()
        {
            // nurse and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptNurseAdmission.STATE_GOING_TO_PATIENT);
        }

        public override string GetStatusText()
        {
            if (this.IsGoingToPatient())
            {
                return this.GetStatusText(
                    Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING,
                    Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING_PATIENT);
            }

            if (this.IsTalking())
            {
                return this.GetStatusText(
                    Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING,
                    Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING_PATIENT);
            }

            return this.GetStatusText(
                Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION,
                Localizations.Mod.Scripts.NurseAdmission.AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION_PATIENT);
        }

        public bool IsGoingToPatient()
        {
            return this.m_stateData.m_state == ProcedureScriptNurseAdmission.STATE_GOING_TO_PATIENT;
        }

        public bool IsTalking()
        {
            return this.m_stateData.m_state == ProcedureScriptNurseAdmission.STATE_TALKING;
        }

        /// <summary>
        /// Takes control of the nurse and the patient, sends the nurse to the patient.
        /// </summary>
        public void Reserve(Entity patient)
        {
            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, going to patient {patient.Name}, {hospitalization.m_state.m_hospitalizationTreatment.Entry.DatabaseID}");

            this.SetPatient(patient);
            this.m_stateData.m_params[ProcedureScriptNurseAdmission.PARAM_HOSPITALIZATION_LEVEL] = ProcedureScriptNurseAdmission.GetHospitalizationLevel(hospitalization);
            this.Reserve();

            // vanilla state of patient checked by a nurse
            patient.GetComponent<BehaviorPatient>().m_state.m_nurse = nurse;
            hospitalization.SwitchState(HospitalizationState.OverridenByNurseCheckUp);

            // next to the bed, the same place as in vanilla check-up
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            TileObject place = bed.GetConnectedSlotObject(0) ?? bed;

            this.MoveCharacter(nurse, place.GetDefaultUsePosition(), place.GetFloorIndex());
        }

        /// <summary>
        /// The patient waits for the doctor, critical needs are fulfilled after the documentation.
        /// </summary>
        protected override bool AreNeedsFirst()
        {
            return false;
        }

        protected override int GetBaseMinutes()
        {
            return Tweakable.Mod.NurseAdmissionDocumentationMinutes();
        }

        protected override int GetDocumentationSkillPoints()
        {
            return Tweakable.Mod.NurseAdmissionDocumentationSkillPoints();
        }

        protected override string GetSubject()
        {
            return $"admission, patient {this.GetPatient()?.Name ?? "NULL"}";
        }

        /// <summary>
        /// The patient died, is leaving, was moved to another place, or the game took the patient from the nurse.
        /// </summary>
        protected override bool IsCancelled()
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (hospitalization == null)
                || hospitalization.m_state.m_dead
                || NurseAdmissionHelper.IsLeaving(patient.GetComponent<BehaviorPatient>())
                || (ProcedureScriptNurseAdmission.GetHospitalizationLevel(hospitalization) != this.m_stateData.m_params[ProcedureScriptNurseAdmission.PARAM_HOSPITALIZATION_LEVEL])
                || ((this.IsGoingToPatient() || this.IsTalking()) && ((!this.IsPatientHeld()) || (hospitalization.m_state.m_bed.GetEntity() == null)));
        }

        /// <summary>
        /// Selects the free mobile workstation in the patient's room when it is closer to the nurse than own desk, otherwise own desk.
        /// </summary>
        protected override TileObject FindDesk(Entity employee)
        {
            TileObject desk = base.FindDesk(employee);
            Room room = MapScriptInterface.Instance.GetRoomAt(this.GetPatient().GetComponent<WalkComponent>());

            if (room == null)
            {
                return desk;
            }

            TileObject workstation = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                employee, null, employee.GetComponent<WalkComponent>().GetCurrentTile(), room, Tags.Vanilla.MobileWorkstation, AccessRights.STAFF);

            if (workstation == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, no free mobile workstation in patient's room, using own desk");
                return desk;
            }

            float workstationDistance = ProcedureScriptNurseAdmission.GetDistance(employee, workstation);
            float deskDistance = (desk != null) ? ProcedureScriptNurseAdmission.GetDistance(employee, desk) : -1f;
            // negative distance = not accessible
            bool isCloser = (workstationDistance >= 0f) && ((deskDistance < 0f) || (workstationDistance < deskDistance));

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, using {(isCloser ? "mobile workstation" : "own desk")}, distance to mobile workstation {workstationDistance.ToString(CultureInfo.InvariantCulture)}, to own desk {deskDistance.ToString(CultureInfo.InvariantCulture)}");

            if (!isCloser)
            {
                return desk;
            }

            employee.GetComponent<UseComponent>().ReserveObject(workstation);
            return workstation;
        }

        protected override void UpdateStateBeforeReport(float deltaTime)
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptNurseAdmission.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient();
                    break;
                case ProcedureScriptNurseAdmission.STATE_TALKING:
                    this.UpdateStateTalking(deltaTime);
                    break;
                default:
                    break;
            }
        }

        protected override void OnFinished(bool completed)
        {
            // interrupted during the talk
            this.ReleasePatient();

            if (completed)
            {
                NurseAdmissionHelper.SetFinished(this.GetPatient());
            }
        }

        private void UpdateStateGoingToPatient()
        {
            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;

            // the talk starts anywhere when the patient can not be reached
            if (nurse.GetComponent<WalkComponent>().IsBusy() && (this.m_stateData.m_timeInState <= ProcedureScriptNurseAdmission.MAXIMUM_WALKING_TIME))
            {
                return;
            }

            TileObject bed = this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            AnimModelComponent animModelComponent = nurse.GetComponent<AnimModelComponent>();

            animModelComponent.SetDirection(bed.GetOppositeUseOrientation());
            animModelComponent.PlayAnimation(Animations.Vanilla.StandIdle, true);

            float time = ProcedureScriptPatch.CalculateActionTime(
                nurse, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NurseAdmissionTalkMinutes() / 60f),
                nurse.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE));

            this.m_stateData.m_params[ProcedureScriptNurseAdmission.PARAM_TALK_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, talking with patient {this.GetPatient().Name}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptNurseAdmission.STATE_TALKING);
        }

        private void UpdateStateTalking(float deltaTime)
        {
            Entity nurse = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();

            if (this.m_stateData.m_timeInState < this.m_stateData.m_params[ProcedureScriptNurseAdmission.PARAM_TALK_TIME])
            {
                this.UpdateSpeech(nurse, patient, deltaTime);
                return;
            }

            this.SilenceCharacter(nurse);
            this.SilenceCharacter(patient);

            int points = Tweakable.Mod.NurseAdmissionTalkSkillPoints();
            if (points > 0)
            {
                nurse.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE, points, true);
            }

            this.ReleasePatient();
            this.SwitchState(ProcedureScriptReport.STATE_FULFILLING_NEEDS);
        }

        /// <summary>
        /// The nurse asks and the patient answers in turns.
        /// </summary>
        private void UpdateSpeech(Entity nurse, Entity patient, float deltaTime)
        {
            this.m_speechTime -= deltaTime;

            if (this.m_speechTime > 0f)
            {
                return;
            }

            this.m_speechTime = ProcedureScriptNurseAdmission.SPEECH_INTERVAL;

            if (this.m_patientSpeaks)
            {
                this.SpeakCharacter(patient, Dialogues.Vanilla.PatientStatement, Speeches.Vanilla.Answer, ProcedureScriptNurseAdmission.SPEECH_DURATION);
            }
            else
            {
                this.SpeakCharacter(nurse, Dialogues.Vanilla.StaffStatement, Speeches.Vanilla.Question, ProcedureScriptNurseAdmission.SPEECH_DURATION);
            }

            this.m_patientSpeaks = !this.m_patientSpeaks;
        }

        private bool IsPatientHeld()
        {
            Entity patient = this.GetPatient();

            return (patient != null)
                && (patient.GetComponent<HospitalizationComponent>().m_state.m_hospitalizationState == HospitalizationState.OverridenByNurseCheckUp)
                && (patient.GetComponent<BehaviorPatient>().m_state.m_nurse.GetEntity() == this.m_stateData.m_procedureScene.MainCharacter);
        }

        private void ReleasePatient()
        {
            if (!this.IsPatientHeld())
            {
                return;
            }

            Entity patient = this.GetPatient();

            patient.GetComponent<BehaviorPatient>().m_state.m_nurse = null;
            patient.GetComponent<HospitalizationComponent>().SwitchState(HospitalizationState.InBed);
        }

        private static float GetDistance(Entity employee, TileObject tileObject)
        {
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();

            return GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), tileObject.GetFloorIndex(), tileObject.m_state.m_position, AccessRights.STAFF);
        }

        private static float GetHospitalizationLevel(HospitalizationComponent hospitalization)
        {
            GameDBTreatment treatment = hospitalization.m_state.m_hospitalizationTreatment.Entry;

            return (float)((treatment != null) ? treatment.Procedure.HospitalizationLevel : HospitalizationLevel.NONE);
        }

        // not saved, the talk continues with a question after loading saved game
        private float m_speechTime = 0f;
        private bool m_patientSpeaks = false;

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float SPEECH_INTERVAL = 3f;
        private const float SPEECH_DURATION = 2.5f;

        private const int PARAM_TALK_TIME = ProcedureScriptReport.PARAM_FIRST_FREE;
        // the place of hospitalization at the start
        private const int PARAM_HOSPITALIZATION_LEVEL = ProcedureScriptReport.PARAM_FIRST_FREE + 1;

        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_TALKING = "TALKING";
    }
}
