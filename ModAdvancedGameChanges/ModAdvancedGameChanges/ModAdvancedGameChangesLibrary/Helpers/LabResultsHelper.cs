using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Results of lab tests of clinic patients. When there is nothing else to examine in the department and some lab test is not finished,
    /// the patient waits for its results in the waiting room and no doctor calls the patient. The patient gets the results
    /// when he/she is in the hospital, patient at home gets them after return.
    /// </summary>
    public static class LabResultsHelper
    {
        private class Decision
        {
            public Department Department;
            public bool Waiting;
        }

        /// <summary>
        /// Patients in waiting rooms with unfinished lab tests. Not saved, decided again after load.
        /// </summary>
        private static readonly Dictionary<Entity, Decision> m_decisions = new Dictionary<Entity, Decision>();

        public static bool HasUnfinishedTest(BehaviorPatient patient)
        {
            return LabResultsHelper.GetLabProcedures(patient).Any(lp => !LabResultsHelper.IsReady(lp));
        }

        /// <summary>
        /// Checks whether the patient already got results of all lab tests and waits for doctor since then: the last finished examination is a lab test.
        /// </summary>
        public static bool IsWaitingForDoctorWithResults(BehaviorPatient patient)
        {
            GameDBExamination lastExamination = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_finishedExaminations
                .Select(es => es.m_examination.Entry)
                .LastOrDefault();

            return LaboratoryHelper.IsLabTest(lastExamination?.Procedure) && (!LabResultsHelper.HasUnfinishedTest(patient));
        }

        /// <summary>
        /// Gives finished results to the clinic patient.
        /// </summary>
        public static void GiveResults(BehaviorPatient patient)
        {
            if (patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                || (!LabResultsHelper.GetLabProcedures(patient).Any(LabResultsHelper.IsReady)))
            {
                return;
            }

            patient.GetComponent<ProcedureComponent>().FinishLabProceduresWithResultsReady();

            // the patient waits for doctor from now
            patient.m_state.m_continuousWaitingTime = 0f;

            LabResultsHelper.Forget(patient);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, got results of lab tests"
                + $", unfinished lab tests {LabResultsHelper.GetLabProcedures(patient).Count()}, possible diagnoses {patient.m_state.m_medicalCondition.m_possibleDiagnoses.Count}");

            LabResultsHelper.SortQueue(patient);
        }

        /// <summary>
        /// Sample of the patient was lost, the patient waits for doctor again (when there is no other unfinished lab test).
        /// </summary>
        public static void OnSampleLost(BehaviorPatient patient)
        {
            if (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                patient.m_state.m_continuousWaitingTime = 0f;
            }

            LabResultsHelper.Forget(patient);
            LabResultsHelper.SortQueue(patient);
        }

        /// <summary>
        /// Checks whether the patient in waiting room waits only for results of lab tests.
        /// </summary>
        public static bool UpdateWaiting(BehaviorPatient patient)
        {
            if (!LabResultsHelper.CanWait(patient))
            {
                LabResultsHelper.Forget(patient);
                return false;
            }

            Department department = patient.m_state.m_department.GetEntity();
            Decision decision;

            if ((!LabResultsHelper.m_decisions.TryGetValue(patient.m_entity, out decision)) || (decision.Department != department))
            {
                decision = new Decision()
                {
                    Department = department,
                    Waiting = patient.GetComponent<ProcedureComponent>().SelectExaminationForMedicalCondition(
                        patient.m_state.m_medicalCondition, department, null, true) == null
                };

                LabResultsHelper.m_decisions[patient.m_entity] = decision;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, unfinished lab tests, "
                    + (decision.Waiting ? "waiting for results" : "other examinations are possible, waiting for doctor"));

                LabResultsHelper.SortQueue(patient);
            }

            return decision.Waiting;
        }

        /// <summary>
        /// Checks the last decision of <see cref="UpdateWaiting"/>.
        /// </summary>
        public static bool IsWaiting(BehaviorPatient patient)
        {
            Decision decision;

            return LabResultsHelper.m_decisions.TryGetValue(patient.m_entity, out decision) && decision.Waiting;
        }

        /// <summary>
        /// Checks whether the hospitalized patient without diagnosis waits for results of lab tests or for a radiology report. Such patient is not sent from observation room
        /// to a clinic, vanilla ignores unfinished lab tests there. The maximum time in observation room is not changed.
        /// </summary>
        public static bool IsWaitingInBed(BehaviorPatient patient)
        {
            return (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                && patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                && (LabResultsHelper.HasUnfinishedTest(patient) || (RadiologyReportHelper.GetUnknownResults(patient.m_entity).Count > 0));
        }

        public static void Forget(BehaviorPatient patient)
        {
            LabResultsHelper.m_decisions.Remove(patient.m_entity);
        }

        /// <summary>
        /// Gets status text of the patient waiting for results.
        /// </summary>
        /// <returns><c>null</c> when other text should be used.</returns>
        public static string GetStatusText(BehaviorPatient patient)
        {
            if ((patient.m_state.m_patientState != PatientState.WaitingStandingIdle) || (!LabResultsHelper.IsWaiting(patient)))
            {
                return null;
            }

            string[] tests = LabResultsHelper.GetLabProcedures(patient)
                .Where(lp => lp.m_state.m_examination.Entry.LabTestingExaminationRef != null)
                .Select(lp => StringTable.GetInstance().GetLocalizedText(lp.m_state.m_examination.Entry.LabTestingExaminationRef.Entry))
                .ToArray();

            return (tests.Length == 0) ? null : StringTable.GetInstance().GetLocalizedText(
                Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY_REPORT, string.Join(", ", tests));
        }

        private static bool CanWait(BehaviorPatient patient)
        {
            ProcedureQueue procedureQueue = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            // patients controlled by player are called as usual, the player decides
            return (patient.GetControlMode() == PatientControlMode.AI)
                && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                && (!patient.m_state.m_medicalCondition.IsClear())
                && (procedureQueue.m_plannedExaminationStates.Count == 0)
                && (procedureQueue.m_plannedTreatmentStates.Count == 0)
                && LabResultsHelper.HasUnfinishedTest(patient);
        }

        private static IEnumerable<LabProcedure> GetLabProcedures(BehaviorPatient patient)
        {
            return patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_labProcedures
                .Select(lp => lp.GetEntity())
                .Where(lp => lp != null);
        }

        private static bool IsReady(LabProcedure labProcedure)
        {
            return (labProcedure.m_state.m_labProcedureState == LabProcedureState.ResultsReady)
                || (labProcedure.m_state.m_labProcedureState == LabProcedureState.Finished);
        }

        /// <summary>
        /// Patients waiting for results are at the end of the queue.
        /// </summary>
        private static void SortQueue(BehaviorPatient patient)
        {
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();
            waitingRoom?.SortQueue(waitingRoom.m_roomPersistentData.m_characterQueue);
        }
    }
}
