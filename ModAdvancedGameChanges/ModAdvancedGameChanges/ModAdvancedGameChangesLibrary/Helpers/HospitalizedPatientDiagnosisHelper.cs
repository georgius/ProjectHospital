using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Diagnosis of hospitalized patients controlled by the hospital: the assigned doctor from on-call room comes to the bed,
    /// talks with the patient and states the diagnosis when symptoms are clear (<see cref="ProcedureScriptDoctorDiagnosis"/>).
    /// </summary>
    /// <remarks>
    /// Vanilla states the diagnosis at once when the patient has any doctor, wherever the doctor is.
    /// Treatments are planned only during the visit too (<see cref="HospitalizedPatientTreatmentHelper.PlanTreatments"/>).
    /// The diagnosis selected by the player does not use this code.
    /// </remarks>
    public static class HospitalizedPatientDiagnosisHelper
    {
        /// <summary>
        /// The rest of vanilla selection of the next step is done.
        /// </summary>
        public const int StepContinue = 0;

        /// <summary>
        /// Nothing was started, the patient waits.
        /// </summary>
        public const int StepWait = 1;

        /// <summary>
        /// The doctor is coming to the patient.
        /// </summary>
        public const int StepStarted = 2;

        /// <summary>
        /// Checks whether symptoms are clear enough for the diagnosis, but no doctor stated it yet.
        /// </summary>
        public static bool IsNeeded(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            return (!hospitalization.m_state.m_dead)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (medicalCondition != null)
                && (medicalCondition.m_diagnosedMedicalCondition == null)
                && medicalCondition.IsClear();
        }

        /// <summary>
        /// Checks whether the doctor has to come to the patient: the diagnosis can be stated, or a treatment has to be planned.
        /// </summary>
        public static bool IsVisitNeeded(HospitalizationComponent hospitalization)
        {
            if (HospitalizedPatientDiagnosisHelper.IsNeeded(hospitalization))
            {
                return true;
            }

            // called in every update, planning of treatments is slow, so the waiting patient is checked once in a game minute
            uint id = hospitalization.m_entity.GetEntityID();
            int minute = (DayTime.Instance.GetDay() * 24 * 60) + (int)(DayTime.Instance.GetDayTimeHours() * 60f);
            int lastMinute;

            if (HospitalizedPatientDiagnosisHelper.m_waitingMinutes.TryGetValue(id, out lastMinute) && (lastMinute == minute))
            {
                return true;
            }

            if (HospitalizedPatientTreatmentHelper.IsPlanningNeeded(hospitalization))
            {
                HospitalizedPatientDiagnosisHelper.m_waitingMinutes[id] = minute;
                return true;
            }

            HospitalizedPatientDiagnosisHelper.m_waitingMinutes.Remove(id);
            return false;
        }

        /// <summary>
        /// The doctor planned treatments, the need of the visit has to be checked again.
        /// </summary>
        public static void SetVisited(Entity patient)
        {
            HospitalizedPatientDiagnosisHelper.m_waitingMinutes.Remove(patient.GetEntityID());
        }

        /// <summary>
        /// Checks whether the patient in bed can not be released yet, because the assigned doctor has to come first.
        /// </summary>
        public static bool IsWaitingForVisit(HospitalizationComponent hospitalization)
        {
            return (hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity() != null)
                && HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization)
                && HospitalizedPatientDiagnosisHelper.IsVisitNeeded(hospitalization);
        }

        /// <summary>
        /// Selects the step of the patient instead of the immediate vanilla diagnosis.
        /// </summary>
        public static int SelectStep(HospitalizationComponent hospitalization)
        {
            // finished examination or treatment in another room, the patient can go back to bed and the doctor comes there
            bool isReturning = hospitalization.m_state.m_oustideRoom
                && ((hospitalization.m_state.m_hospitalizationState == HospitalizationState.AfterExaminationCheck)
                    || (hospitalization.m_state.m_hospitalizationState == HospitalizationState.AfterTreatmentCheck));

            if (((!isReturning) && (!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization)))
                || (!HospitalizedPatientDiagnosisHelper.IsVisitNeeded(hospitalization)))
            {
                if (!isReturning)
                {
                    HospitalizedPatientExaminationHelper.TryToPlan(hospitalization);
                }

                // e.g. patient brought by ambulance, a bed has to be found first
                return HospitalizedPatientReleaseHelper.SelectStep(hospitalization);
            }

            if (isReturning)
            {
                return HospitalizedPatientDiagnosisHelper.StepWait;
            }

            // nothing is planned without the doctor
            return ((!NurseAdmissionHelper.IsNeeded(hospitalization)) && HospitalizedPatientDiagnosisHelper.TryToStart(hospitalization))
                ? HospitalizedPatientDiagnosisHelper.StepStarted
                : HospitalizedPatientDiagnosisHelper.StepWait;
        }

        /// <summary>
        /// Checks whether any doctor is with the patient (or going there) because of the diagnosis.
        /// </summary>
        public static bool IsRunning(Entity patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptDoctorDiagnosis>()
                .Any(d => (!d.IsIdle()) && (d.GetPatient() == patient));
        }

        /// <summary>
        /// Checks whether the patient lies in own bed and nobody works with him/her.
        /// </summary>
        public static bool CanBeVisited(HospitalizationComponent hospitalization)
        {
            return (!hospitalization.m_state.m_oustideRoom)
                && (hospitalization.IsFree() || (hospitalization.m_state.m_hospitalizationState == HospitalizationState.UnclearDiagnose))
                && (hospitalization.m_state.m_bed.GetEntity() != null)
                && hospitalization.IsInOwnBed();
        }

        private static bool TryToStart(HospitalizationComponent hospitalization)
        {
            ProcedureScriptDoctorDiagnosis script = HospitalizedPatientDiagnosisHelper.StartVisit(hospitalization, Procedures.Mod.DoctorDiagnosis) as ProcedureScriptDoctorDiagnosis;

            if (script == null)
            {
                return false;
            }

            script.Reserve(hospitalization.m_entity);
            return true;
        }

        /// <summary>
        /// Starts the procedure of the assigned doctor at the patient's bed, when both are available. The patient is not reserved yet.
        /// </summary>
        /// <returns>The started script, <c>null</c> when it is not possible now.</returns>
        public static ProcedureScript StartVisit(HospitalizationComponent hospitalization, string procedureID)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent patientProcedureComponent = patient.GetComponent<ProcedureComponent>();
            Entity doctor = behaviorPatient.m_state.m_doctor.GetEntity();
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(procedureID);

            if ((doctor == null)
                || (procedure == null)
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || patientProcedureComponent.IsBusy()
                || (patientProcedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null)
                || (!OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>())))
            {
                return null;
            }

            PatientOrderHelper.Add(patient, PatientWork.DoctorVisit, d => d == doctor);

            if ((!HospitalizedPatientTreatmentHelper.IsAvailable(doctor))
                || (!PatientOrderHelper.IsReady(patient, PatientWork.DoctorVisit))
                || PatientOrderHelper.IsNeededByOther(patient, doctor))
            {
                return null;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, {procedureID} by doctor {doctor.Name}");

            PatientOrderHelper.Remove(patient, PatientWork.DoctorVisit);

            ProcedureComponent procedureComponent = doctor.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, doctor, behaviorPatient.GetDepartment(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            return procedureComponent.m_state.m_currentProcedureScript.GetEntity();
        }

        // game minute of the last check of waiting patient by entity ID, not saved
        private static readonly Dictionary<uint, int> m_waitingMinutes = new Dictionary<uint, int>();
    }
}
