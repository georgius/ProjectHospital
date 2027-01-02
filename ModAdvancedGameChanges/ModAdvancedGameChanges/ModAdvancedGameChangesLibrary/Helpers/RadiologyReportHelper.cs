using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Reports of radiology examinations. When the examination ends, the examination room is released and the lab specialist writes the report at own desk
    /// (<see cref="ProcedureScriptRadiologyReport"/>). Results are known when the report is finished, until then no doctor calls the clinic patient,
    /// only another lab specialist can do the next planned radiology examination. Hospitalized patient is taken back to the waiting room before the report.
    /// </summary>
    public static class RadiologyReportHelper
    {
        /// <summary>
        /// Count of discovered symptoms of finished examination of hospitalized patient, whose results are not known yet. It is saved by the game,
        /// so the results are not lost when nobody can write the report (see <see cref="GiveLostResults"/>).
        /// </summary>
        public const int UnknownResults = -1;

        /// <summary>
        /// Finished examination, its script does not exist anymore when the report starts.
        /// </summary>
        public class FinishedExamination
        {
            public Entity LabSpecialist;
            public GameDBExamination Examination;
            public bool ResultsPending;
        }

        /// <summary>
        /// Checks whether the script is a radiology examination done by lab specialist of radiology, who writes a report after it.
        /// </summary>
        public static bool IsReportNeeded(ProcedureScript script)
        {
            Entity labSpecialist = script?.m_stateData.m_procedureScene?.m_labSpecialist.GetEntity();

            return (labSpecialist != null)
                && (labSpecialist.GetComponent<BehaviorLabSpecialist>() != null)
                && RadiologyHelper.IsRadiologyExamination(script.m_stateData.m_examination.Entry)
                && RadiologyHelper.IsRadiologyDepartment(labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity())
                && (!labSpecialist.GetComponent<ProcedureComponent>().IsBusy())
                && (Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.RadiologyReport) != null);
        }

        /// <summary>
        /// Checks whether the lab specialist is just doing an examination with report.
        /// </summary>
        public static bool IsReportNeeded(Entity labSpecialist)
        {
            return ProcedureManager.GetInstance().m_scriptEntities.Any(
                s => (s.m_stateData.m_procedureScene != null)
                    && (s.m_stateData.m_procedureScene.m_labSpecialist.GetEntity() == labSpecialist)
                    && RadiologyReportHelper.IsReportNeeded(s));
        }

        /// <summary>
        /// Checks whether results of the examination are known only after the report.
        /// </summary>
        public static bool AreResultsDelayed(ProcedureScript script)
        {
            return RadiologyReportHelper.IsReportNeeded(script);
        }

        /// <summary>
        /// Gets finished radiology examinations of the hospitalized patient, whose results are not known yet.
        /// </summary>
        public static List<GameDBExamination> GetUnknownResults(Entity patient)
        {
            return patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_finishedExaminations
                .Where(e => e.m_discoveredSymptoms == UnknownResults)
                .Select(e => e.m_examination.Entry)
                .Where(e => e != null)
                .ToList();
        }

        /// <summary>
        /// Gives results to the hospitalized patient when nobody will write the report, e.g. the lab specialist was fired on the way from the examination room.
        /// </summary>
        public static void GiveLostResults(BehaviorPatient patient)
        {
            List<GameDBExamination> unknown = RadiologyReportHelper.GetUnknownResults(patient.m_entity);

            if ((unknown.Count == 0) || (HospitalizedPatientRadiologyCallHelper.GetFinishedExamination(patient.m_entity) != null))
            {
                return;
            }

            List<GameDBExamination> reported = RadiologyReportHelper.GetExaminationsWithoutResults(patient);

            foreach (GameDBExamination examination in unknown.Where(e => !reported.Contains(e)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, nobody writes the report of {examination.DatabaseID}");

                RadiologyReportHelper.ApplyResults(patient, examination);
            }
        }

        /// <summary>
        /// Gets the examination of the patient, which is finished and needs a report, otherwise <c>null</c>.
        /// </summary>
        public static FinishedExamination GetFinishedExamination(ProcedureComponent procedureComponent)
        {
            ProcedureScript script = procedureComponent.m_state.m_currentProcedureScript.GetEntity();

            if ((script == null)
                || (!script.IsIdle())
                || (procedureComponent.m_state.m_procedureQueue.m_activeExamination.Entry == null)
                || (!RadiologyReportHelper.IsReportNeeded(script)))
            {
                return null;
            }

            return new FinishedExamination()
            {
                LabSpecialist = script.m_stateData.m_procedureScene.m_labSpecialist.GetEntity(),
                Examination = script.m_stateData.m_examination.Entry,
                ResultsPending = RadiologyReportHelper.AreResultsDelayed(script)
            };
        }

        /// <summary>
        /// Starts writing of the report, the examination script is already removed and the room is released.
        /// </summary>
        public static void StartReport(Entity patient, FinishedExamination finishedExamination)
        {
            Entity labSpecialist = finishedExamination.LabSpecialist;
            ProcedureComponent procedureComponent = labSpecialist.GetComponent<ProcedureComponent>();
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            BehaviorLabSpecialist behaviorLabSpecialist = labSpecialist.GetComponent<BehaviorLabSpecialist>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, report of {finishedExamination.Examination.DatabaseID}, patient {patient.Name}, patient waits for results {finishedExamination.ResultsPending}");

            // leaving patient must not release the lab specialist
            if (behaviorLabSpecialist.CurrentPatient == patient)
            {
                behaviorLabSpecialist.CurrentPatient = null;
            }

            if (behaviorPatient.m_state.m_labSpecialist.GetEntity() == labSpecialist)
            {
                behaviorPatient.m_state.m_labSpecialist = null;
            }

            procedureComponent.StartProcedure(
                Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.RadiologyReport), labSpecialist,
                labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            ProcedureScriptRadiologyReport report = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptRadiologyReport;

            if (report != null)
            {
                report.Reserve(patient, finishedExamination.Examination, finishedExamination.ResultsPending);
            }
            else if (finishedExamination.ResultsPending)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, report not started");

                RadiologyReportHelper.ApplyResults(behaviorPatient, finishedExamination.Examination);
            }
        }

        /// <summary>
        /// Checks whether any report waits for a lab specialist, because its author went to lunch with critical hunger.
        /// </summary>
        public static bool IsAnyReportWaitingForWriter()
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptRadiologyReport>()
                .Any(r => r.IsWaitingForWriter());
        }

        /// <summary>
        /// Finds a free lab specialist of radiology for the waiting report, <c>null</c> when there is nobody.
        /// </summary>
        public static Entity FindFreeWriter()
        {
            return Hospital.Instance.m_departments
                .Where(d => RadiologyHelper.IsRadiologyDepartment(d))
                .SelectMany(d => d.m_departmentPersistentData.m_labSpecialists)
                .Select(ls => ls.GetEntity()?.GetComponent<BehaviorLabSpecialist>())
                .Where(ls => (ls != null) && ls.IsFree() && (!BehaviorLabSpecialistPatch.IsNeededHandleGoHome(ls)))
                .Select(ls => ls.m_entity)
                .FirstOrDefault();
        }

        /// <summary>
        /// Checks whether the patient waits for a report of his/her radiology examination.
        /// </summary>
        public static bool IsWaitingForReport(BehaviorPatient patient)
        {
            return RadiologyReportHelper.GetAwaitedReport(patient) != null;
        }

        /// <summary>
        /// Gets the report the patient waits for, <c>null</c> when there is no such report.
        /// </summary>
        public static ProcedureScriptRadiologyReport GetAwaitedReport(BehaviorPatient patient)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                ProcedureScriptRadiologyReport report = script as ProcedureScriptRadiologyReport;

                if ((report != null) && report.IsPatientWaiting() && (report.GetPatient() == patient.m_entity))
                {
                    return report;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets radiology examinations of the patient with unfinished reports (more lab specialists can write reports of one patient).
        /// </summary>
        public static List<GameDBExamination> GetExaminationsWithoutResults(BehaviorPatient patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptRadiologyReport>()
                .Where(r => r.IsPatientWaiting() && (r.GetPatient() == patient.m_entity))
                .Select(r => r.m_stateData.m_examination.Entry)
                .ToList();
        }

        /// <summary>
        /// Gets all patients waiting for reports.
        /// </summary>
        public static HashSet<Entity> GetWaitingPatients()
        {
            return new HashSet<Entity>(ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptRadiologyReport>()
                .Where(r => r.IsPatientWaiting())
                .Select(r => r.GetPatient())
                .Where(p => p != null));
        }

        /// <summary>
        /// Uncovers symptoms found by the examination, the same way as vanilla does right after the examination
        /// (<see cref="BehaviorPatient.UncoverSymptomsFromLastExamination"/>).
        /// </summary>
        public static void ApplyResults(BehaviorPatient patient, GameDBExamination examination)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            List<Symptom> symptoms = medicalCondition.m_symptoms
                .Where(s => s.m_hidden && s.m_symptom.Entry.Examinations.Any(e => e.Entry == examination))
                .ToList();

            foreach (Symptom symptom in symptoms)
            {
                symptom.m_hidden = false;
            }

            ExaminationState examinationState = procedureComponent.m_state.m_procedureQueue.m_finishedExaminations
                .LastOrDefault(e => e.m_examination.Entry == examination);
            if (examinationState != null)
            {
                examinationState.m_discoveredSymptoms = symptoms.Count;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, results of {examination.DatabaseID}, discovered symptoms {symptoms.Count}");

            if ((symptoms.Count > 0) && patient.m_state.m_bookmarked)
            {
                NotificationManager.GetInstance().AddMessage(
                    patient.m_entity, Notifications.Vanilla.NOTIF_FAVORITE_PATIENT_LAB_UNCOVERED,
                    StringTable.GetInstance().GetLocalizedText(symptoms.Last().m_symptom.Entry.DatabaseID.ToString(), new string[0]),
                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);
            }

            GlobalEventManager.Instance.OnGlobalEvent(new GlobalEvent
            {
                m_eventType = GlobalEventType.PATIENT_RESULTS_READY
            });

            patient.GetComponent<MoodComponent>().UpdateSymptomDiscomfortModifiers();

            foreach (Symptom symptom in medicalCondition.m_symptoms)
            {
                if (procedureComponent.HasTreatmentForSymptom(symptom.m_symptom.Entry))
                {
                    symptom.m_active = false;
                }
            }

            medicalCondition.UpdatePossibleDiagnoses(patient.m_entity, true);

            // patients waiting for results are at the end of the queue
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();
            waitingRoom?.SortQueue(waitingRoom.m_roomPersistentData.m_characterQueue);
        }
    }
}
