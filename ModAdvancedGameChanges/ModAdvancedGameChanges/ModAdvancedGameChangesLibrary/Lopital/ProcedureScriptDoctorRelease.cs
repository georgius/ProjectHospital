using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Check of treated hospitalized patient by the assigned doctor (main character): the doctor goes to the patient's bed, shortly talks with the patient
    /// and writes the release (or the move to lower care) at own desk, or at a free mobile workstation in the patient's room when it is closer.
    /// The patient stays in bed until the end. Started by <see cref="HospitalizedPatientReleaseHelper"/>.
    /// </summary>
    public class ProcedureScriptDoctorRelease : ProcedureScriptReport
    {
        public override void Activate()
        {
            // doctor and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptDoctorRelease.STATE_GOING_TO_PATIENT);
        }

        public override string GetStatusText()
        {
            string locID = Localizations.Mod.Scripts.DoctorRelease.AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_WRITING_PATIENT;

            if (this.m_stateData.m_state == ProcedureScriptDoctorRelease.STATE_GOING_TO_PATIENT)
            {
                locID = Localizations.Mod.Scripts.DoctorRelease.AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_GOING_PATIENT;
            }
            else if (this.m_stateData.m_state == ProcedureScriptDoctorRelease.STATE_TALKING)
            {
                locID = Localizations.Mod.Scripts.DoctorRelease.AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_TALKING_PATIENT;
            }

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { this.GetPatientName() ?? string.Empty });
        }

        /// <summary>
        /// Takes control of the doctor and the patient, sends the doctor to the patient.
        /// </summary>
        public void Reserve(Entity patient)
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, going to treated patient {patient.Name}, {hospitalization.m_state.m_hospitalizationTreatment.Entry.DatabaseID}");

            this.SetPatient(patient);
            this.Reserve();

            // vanilla state of patient visited by the assigned doctor
            hospitalization.SwitchState(HospitalizationState.OverridenByDoctorsRounds);

            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            TileObject place = bed.GetConnectedSlotObject(0) ?? bed;

            this.MoveCharacter(doctor, place.GetDefaultUsePosition(), place.GetFloorIndex());
        }

        /// <summary>
        /// The patient waits in bed, critical needs are fulfilled after the release.
        /// </summary>
        protected override bool AreNeedsFirst()
        {
            return false;
        }

        protected override int GetBaseMinutes()
        {
            return Tweakable.Mod.DoctorFillingReportMinutes();
        }

        protected override float GetWritingTime(Entity employee)
        {
            // doctors have no documentation skill, the same skill as for other reports of doctors
            return ProcedureScriptPatch.CalculateActionTime(
                employee, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(this.GetBaseMinutes() / 60f),
                employee.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE));
        }

        protected override int GetDocumentationSkillPoints()
        {
            return 0;
        }

        protected override string GetSubject()
        {
            return $"release, patient {this.GetPatient()?.Name ?? "NULL"}";
        }

        /// <summary>
        /// The patient died, is leaving, has something else planned, got another doctor, or the player took over the patient.
        /// </summary>
        protected override bool IsCancelled()
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (hospitalization == null)
                || (hospitalization.m_state.m_hospitalizationState != HospitalizationState.OverridenByDoctorsRounds)
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || (patient.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity() != this.m_stateData.m_procedureScene.MainCharacter)
                || (!HospitalizedPatientReleaseHelper.IsReleasedByDoctor(hospitalization));
        }

        /// <summary>
        /// Selects the free mobile workstation in the patient's room or own desk when nobody else uses it, whichever is closer to the doctor.
        /// </summary>
        protected override TileObject FindDesk(Entity employee)
        {
            TileObject desk = base.FindDesk(employee);
            TileObject computer = WorkstationHelper.SelectCloser(
                employee, MapScriptInterface.Instance.GetRoomAt(this.GetPatient().GetComponent<WalkComponent>()),
                HospitalizedPatientTreatmentHelper.IsOwnDeskFree(employee) ? desk : null);

            if ((computer != null) && (computer != desk))
            {
                employee.GetComponent<UseComponent>().ReserveObject(computer);
            }

            // both can be taken by somebody during the talk
            return computer ?? desk;
        }

        protected override void UpdateStateBeforeReport(float deltaTime)
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptDoctorRelease.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient();
                    break;
                case ProcedureScriptDoctorRelease.STATE_TALKING:
                    this.UpdateStateTalking(deltaTime);
                    break;
                default:
                    break;
            }
        }

        protected override void OnFinished(bool completed)
        {
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            // interrupted during the talk
            this.SilenceCharacter(this.m_stateData.m_procedureScene.MainCharacter);

            if ((hospitalization == null) || (hospitalization.m_state.m_hospitalizationState != HospitalizationState.OverridenByDoctorsRounds))
            {
                return;
            }

            this.SilenceCharacter(patient);
            hospitalization.SwitchState(HospitalizationState.InBed);

            if (completed)
            {
                HospitalizedPatientReleaseHelper.PlanCompletion(patient);
            }
        }

        private void UpdateStateGoingToPatient()
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;

            // the talk starts anywhere when the patient can not be reached
            if (doctor.GetComponent<WalkComponent>().IsBusy() && (this.m_stateData.m_timeInState <= ProcedureScriptDoctorRelease.MAXIMUM_WALKING_TIME))
            {
                return;
            }

            TileObject bed = this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            AnimModelComponent animModelComponent = doctor.GetComponent<AnimModelComponent>();

            animModelComponent.SetDirection(bed.GetOppositeUseOrientation());
            animModelComponent.PlayAnimation(Animations.Vanilla.StandIdle, true);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, talking with treated patient {this.GetPatient().Name}");

            this.SwitchState(ProcedureScriptDoctorRelease.STATE_TALKING);
        }

        private void UpdateStateTalking(float deltaTime)
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();

            if (this.m_stateData.m_timeInState < DayTime.Instance.IngameTimeHoursToRealTimeSeconds(ProcedureScriptDoctorRelease.TALK_MINUTES / 60f))
            {
                this.UpdateSpeech(doctor, patient, deltaTime);
                return;
            }

            this.SilenceCharacter(doctor);
            this.SilenceCharacter(patient);
            this.SwitchState(ProcedureScriptReport.STATE_FULFILLING_NEEDS);
        }

        /// <summary>
        /// The doctor asks and the patient answers in turns.
        /// </summary>
        private void UpdateSpeech(Entity doctor, Entity patient, float deltaTime)
        {
            this.m_speechTime -= deltaTime;

            if (this.m_speechTime > 0f)
            {
                return;
            }

            this.m_speechTime = ProcedureScriptDoctorRelease.SPEECH_INTERVAL;

            if (this.m_patientSpeaks)
            {
                this.SpeakCharacter(patient, Dialogues.Vanilla.PatientStatement, Speeches.Vanilla.Answer, ProcedureScriptDoctorRelease.SPEECH_DURATION);
            }
            else
            {
                this.SpeakCharacter(doctor, Dialogues.Vanilla.StaffStatement, Speeches.Vanilla.Question, ProcedureScriptDoctorRelease.SPEECH_DURATION);
            }

            this.m_patientSpeaks = !this.m_patientSpeaks;
        }

        // not saved, the talk continues with a question after loading saved game
        private float m_speechTime = 0f;
        private bool m_patientSpeaks = false;

        // in-game minutes, only visual
        private const float TALK_MINUTES = 3f;

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float SPEECH_INTERVAL = 3f;
        private const float SPEECH_DURATION = 2.5f;

        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_TALKING = "TALKING";
    }
}
