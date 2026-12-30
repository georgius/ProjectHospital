using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Visit of hospitalized patient by the assigned doctor (main character): the doctor goes to the patient's bed, talks with the patient
    /// states the diagnosis when symptoms are clear and plans treatments. Started by <see cref="HospitalizedPatientDiagnosisHelper"/>.
    /// </summary>
    public class ProcedureScriptDoctorDiagnosis : ProcedureScriptMod
    {
        public override void Activate()
        {
            // doctor and patient are taken by Reserve() right after the start
            this.SwitchState(ProcedureScriptDoctorDiagnosis.STATE_GOING_TO_PATIENT);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptDoctorDiagnosis.STATE_IDLE;
        }

        public override string GetStatusText()
        {
            string locID = (this.m_stateData.m_state == ProcedureScriptDoctorDiagnosis.STATE_GOING_TO_PATIENT)
                ? Localizations.Mod.Scripts.DoctorDiagnosis.AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_GOING_PATIENT
                : Localizations.Mod.Scripts.DoctorDiagnosis.AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_TALKING_PATIENT;

            string patientName = this.GetPatient()?.GetComponent<CharacterPersonalInfoComponent>()?.m_personalInfo.GetFullName();

            return StringTable.GetInstance().GetLocalizedText(locID, new string[] { patientName ?? string.Empty });
        }

        /// <summary>
        /// Gets the diagnosed patient, <c>null</c> when he/she does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
        }

        /// <summary>
        /// Takes control of the doctor and the patient, sends the doctor to the patient.
        /// </summary>
        public void Reserve(Entity patient)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity doctor = scene.MainCharacter;
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, going to patient {patient.Name} ");

            // the scene has no other place for the patient, main character is the doctor
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.SendMessage(doctor, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            // vanilla state of patient visited by the assigned doctor
            hospitalization.SwitchState(HospitalizationState.OverridenByDoctorsRounds);

            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            TileObject place = bed.GetConnectedSlotObject(0) ?? bed;

            this.MoveCharacter(doctor, place.GetDefaultUsePosition(), place.GetFloorIndex());
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (this.IsIdle())
            {
                return;
            }

            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;

            if (doctor.GetComponent<BehaviorDoctor>().m_state.m_doctorState != DoctorState.OverridenByProcedureScript)
            {
                // released by the game
                this.Finish(false, "interrupted");
                return;
            }

            if (this.IsCancelled())
            {
                this.Finish(true, "cancelled");
                return;
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptDoctorDiagnosis.STATE_GOING_TO_PATIENT:
                    this.UpdateStateGoingToPatient(doctor);
                    break;
                case ProcedureScriptDoctorDiagnosis.STATE_TALKING:
                    this.UpdateStateTalking(doctor, deltaTime);
                    break;
                default:
                    break;
            }
        }

        private void UpdateStateGoingToPatient(Entity doctor)
        {
            if (doctor.GetComponent<WalkComponent>().IsBusy())
            {
                if (this.m_stateData.m_timeInState > ProcedureScriptDoctorDiagnosis.MAXIMUM_WALKING_TIME)
                {
                    // no diagnosis without the patient, it is tried again later
                    this.Finish(true, "patient not reached");
                }

                return;
            }

            TileObject bed = this.GetPatient().GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();
            AnimModelComponent animModelComponent = doctor.GetComponent<AnimModelComponent>();

            animModelComponent.SetDirection(bed.GetOppositeUseOrientation());
            animModelComponent.PlayAnimation(Animations.Vanilla.StandIdle, true);

            float time = ProcedureScriptPatch.CalculateActionTime(
                doctor, DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.DoctorDiagnosisMinutes() / 60f),
                doctor.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS));

            this.m_stateData.m_params[ProcedureScriptDoctorDiagnosis.PARAM_TALK_TIME] = time;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, talking with patient {this.GetPatient().Name}, {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(time) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            this.SwitchState(ProcedureScriptDoctorDiagnosis.STATE_TALKING);
        }

        private void UpdateStateTalking(Entity doctor, float deltaTime)
        {
            Entity patient = this.GetPatient();

            if (this.m_stateData.m_timeInState < this.m_stateData.m_params[ProcedureScriptDoctorDiagnosis.PARAM_TALK_TIME])
            {
                this.UpdateSpeech(doctor, patient, deltaTime);
                return;
            }

            // statistics, skill points and notification are solved there
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            DiagnosisResult result = HospitalizedPatientDiagnosisHelper.IsNeeded(patient.GetComponent<HospitalizationComponent>())
                ? behaviorPatient.Diagnose(behaviorPatient.GetDepartment().m_departmentPersistentData.m_thresholdOfCertainty, false)
                : DiagnosisResult.NONE;

            HospitalizedPatientTreatmentHelper.PlanTreatments(patient.GetComponent<HospitalizationComponent>());
            HospitalizedPatientDiagnosisHelper.SetVisited(patient);

            // the doctor can return from the way to the workplace for the treatment
            doctor.GetComponent<BehaviorDoctor>().m_state.m_lastProcedurePatient = patient;

            this.Finish(true, $"result {result}");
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

            this.m_speechTime = ProcedureScriptDoctorDiagnosis.SPEECH_INTERVAL;

            if (this.m_patientSpeaks)
            {
                this.SpeakCharacter(patient, Dialogues.Vanilla.PatientStatement, Speeches.Vanilla.Answer, ProcedureScriptDoctorDiagnosis.SPEECH_DURATION);
            }
            else
            {
                this.SpeakCharacter(doctor, Dialogues.Vanilla.StaffStatement, Speeches.Vanilla.Question, ProcedureScriptDoctorDiagnosis.SPEECH_DURATION);
            }

            this.m_patientSpeaks = !this.m_patientSpeaks;
        }

        /// <summary>
        /// The patient died, is leaving, got another doctor, or the player took over the patient. Also when there is nothing to diagnose or plan anymore.
        /// </summary>
        private bool IsCancelled()
        {
            Entity patient = this.GetPatient();
            BehaviorPatient behaviorPatient = patient?.GetComponent<BehaviorPatient>();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            return (behaviorPatient == null)
                || (hospitalization == null)
                || (hospitalization.m_state.m_hospitalizationState != HospitalizationState.OverridenByDoctorsRounds)
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || (behaviorPatient.GetDepartment() == null)
                || (behaviorPatient.m_state.m_doctor.GetEntity() != this.m_stateData.m_procedureScene.MainCharacter)
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || (!HospitalizedPatientDiagnosisHelper.IsVisitNeeded(hospitalization));
        }

        private void Finish(bool releaseDoctor, string reason)
        {
            Entity doctor = this.m_stateData.m_procedureScene.MainCharacter;
            Entity patient = this.GetPatient();
            HospitalizationComponent hospitalization = patient?.GetComponent<HospitalizationComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, visit of patient {patient?.Name ?? "NULL"} ended, {reason}");

            if (this.m_stateData.m_state == ProcedureScriptDoctorDiagnosis.STATE_TALKING)
            {
                this.SilenceCharacter(doctor);

                if (patient != null)
                {
                    this.SilenceCharacter(patient);
                }
            }

            this.SwitchState(ProcedureScriptDoctorDiagnosis.STATE_IDLE);

            if ((hospitalization != null) && (hospitalization.m_state.m_hospitalizationState == HospitalizationState.OverridenByDoctorsRounds))
            {
                hospitalization.SwitchState(HospitalizationState.InBed);
            }

            if (releaseDoctor)
            {
                this.SendMessage(doctor, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
            }
        }

        // not saved, the talk continues with a question after loading saved game
        private float m_speechTime = 0f;
        private bool m_patientSpeaks = false;

        // seconds
        private const float MAXIMUM_WALKING_TIME = 120f;
        private const float SPEECH_INTERVAL = 3f;
        private const float SPEECH_DURATION = 2.5f;

        private const int PARAM_TALK_TIME = 0;

        public const string STATE_GOING_TO_PATIENT = "GOING_TO_PATIENT";
        public const string STATE_TALKING = "TALKING";
        public const string STATE_IDLE = "IDLE";
    }
}
