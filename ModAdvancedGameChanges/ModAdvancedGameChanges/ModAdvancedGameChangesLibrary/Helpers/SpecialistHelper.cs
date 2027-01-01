using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Free clinic doctor of a specialized department takes a suitable patient of emergency from the waiting room,
    /// when all patients go through emergency (option <see cref="ViewSettingsPatch.m_patientsThroughEmergency"/>).
    /// </summary>
    public static class SpecialistHelper
    {
        // rejected patient is not checked again by the same doctor for this time (game hours), the check is expensive
        private const float RejectedTimeHours = 0.5f;

        // last game minute when the doctor looked for a patient, not saved
        private static readonly Dictionary<uint, int> m_lastChecks = new Dictionary<uint, int>();

        // time when the doctor (first key) rejected the patient (second key), not saved
        private static readonly Dictionary<uint, Dictionary<uint, float>> m_rejectedPatients = new Dictionary<uint, Dictionary<uint, float>>();

        /// <summary>
        /// Tries to find a patient of emergency for the doctor sitting at workplace. The patient is transferred to the doctor's department and called.
        /// </summary>
        /// <returns><c>true</c> when the patient was called.</returns>
        public static bool TryToTakeEmergencyPatient(BehaviorDoctor doctor)
        {
            Department department = doctor.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            if (doctor.m_state.m_controlled
                || (!SpecializedClinicHelper.IsWaitingInEmergency(department))
                || department.m_departmentPersistentData.m_allPatientsControlled)
            {
                return false;
            }

            uint doctorId = doctor.m_entity.GetEntityID();
            float now = (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();
            int minute = (int)(now * 60f);
            int lastCheck;

            if (SpecialistHelper.m_lastChecks.TryGetValue(doctorId, out lastCheck) && (lastCheck == minute))
            {
                return false;
            }

            SpecialistHelper.m_lastChecks[doctorId] = minute;

            if ((!NextDepartmentHelper.IsClinicWorking(department))
                || department.m_departmentPersistentData.m_patients.Any(p => SpecialistHelper.IsDoctorNeeded(p.GetEntity(), doctor.m_entity)))
            {
                return false;
            }

            Department emergency = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));

            if (emergency == null)
            {
                return false;
            }

            Dictionary<uint, float> rejectedPatients = SpecialistHelper.GetRejectedPatients(doctorId, now);

            foreach (BehaviorPatient patient in SpecialistHelper.GetCandidates(doctor.m_entity, emergency, department, rejectedPatients))
            {
                if (SpecializedClinicHelper.FindFreeDoctor(patient) != null)
                {
                    // doctors of emergency are free, they call patients themselves
                    return false;
                }

                if (!NextDepartmentHelper.CanContinueInDepartment(patient, department, doctor.m_entity))
                {
                    rejectedPatients[patient.m_entity.GetEntityID()] = now;

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.m_entity.Name}, nothing to examine in {department.GetDepartmentType().DatabaseID}, patient {patient.m_entity.Name} stays in emergency");
                    continue;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.m_entity.Name}, taking patient {patient.m_entity.Name} from emergency to {department.GetDepartmentType().DatabaseID}");

                SpecialistHelper.TransferWaitingPatient(patient, department);

                patient.SetDoctor(doctor.m_entity);
                patient.GetCalled(doctor.m_entity);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets patients of emergency who can be taken by the doctor, ordered by priority, then by probability of diagnosis of the department,
        /// then by the other rules of the queue (progress of the visit, waiting time, see <see cref="RoomPatch.SortQueuePrefix"/>).
        /// </summary>
        private static List<BehaviorPatient> GetCandidates(Entity doctor, Department emergency, Department department, Dictionary<uint, float> rejectedPatients)
        {
            List<Room> waitingRooms = MapScriptInterface.Instance.FindValidRoomsWithType(Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom), emergency).ToList();

            // patients of all waiting rooms are in one queue
            List<EntityIDPointer<Entity>> queue = waitingRooms
                .SelectMany(r => r.m_roomPersistentData.m_characterQueue)
                .Where(c =>
                {
                    BehaviorPatient patient = c.GetEntity()?.GetComponent<BehaviorPatient>();

                    return (patient != null)
                        && (!rejectedPatients.ContainsKey(patient.m_entity.GetEntityID()))
                        && SpecialistHelper.IsCandidate(patient, emergency, department)
                        && SpecializedClinicHelper.IsFreeClinicDoctor(doctor, patient.m_entity);
                })
                .ToList();

            if (queue.Count == 0)
            {
                return new List<BehaviorPatient>();
            }

            waitingRooms[0].SortQueue(queue);

            // patients can not be sent to departments without working clinic, their diagnoses are ignored
            HashSet<GameDBDepartment> departments = new HashSet<GameDBDepartment>(Hospital.Instance.m_departments
                .Where(d => (d == emergency) || NextDepartmentHelper.IsClinicWorking(d))
                .Select(d => d.GetDepartmentType()));

            // ordering is stable, patients with the same priority and probability stay in the order of the queue
            return queue
                .Select(c => c.GetEntity().GetComponent<BehaviorPatient>())
                .Select(p => new { Patient = p, Probability = SpecialistHelper.GetDepartmentProbability(p, department, departments) })
                .Where(p => p.Probability > 0f)
                .OrderByDescending(p => p.Patient.m_state.m_codeBlue)
                // unknown priority is the same as low priority
                .ThenByDescending(p => (p.Patient.m_state.m_priority == SymptomHazard.Unknown) ? SymptomHazard.Low : p.Patient.m_state.m_priority)
                .ThenByDescending(p => p.Probability)
                .Select(p => p.Patient)
                .ToList();
        }

        /// <summary>
        /// Checks whether the clinic patient waits (or returns to waiting room, e.g. after fulfilling needs) for this doctor or for any doctor of the department.
        /// </summary>
        private static bool IsDoctorNeeded(Entity entity, Entity doctor)
        {
            BehaviorPatient patient = entity?.GetComponent<BehaviorPatient>();

            if ((patient == null)
                || patient.m_state.m_sentHome
                || patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                || ((patient.m_state.m_doctor != null) && (patient.m_state.m_doctor.GetEntity() != doctor)))
            {
                return false;
            }

            switch (patient.m_state.m_patientState)
            {
                case PatientState.Idle:
                case PatientState.GoingToWaitingRoom:
                case PatientState.FindQueueMachine:
                case PatientState.GoToQueueMachine:
                case PatientState.UseQueueMachine:
                case PatientState.WaitingStandingIdle:
                case PatientState.FulfillingNeeds:
                    return !SpecialistHelper.IsWaitingForResults(patient);
                default:
                    return false;
            }
        }

        private static bool IsWaitingForResults(BehaviorPatient patient)
        {
            return LabResultsHelper.IsWaiting(patient)
                || ObservationHelper.IsWaitingForBed(patient)
                || RadiologyHelper.IsRadiologyNext(patient)
                || RadiologyReportHelper.IsWaitingForReport(patient);
        }

        /// <summary>
        /// Checks (without expensive availability of examinations) whether the patient can be taken from emergency to the department.
        /// </summary>
        private static bool IsCandidate(BehaviorPatient patient, Department emergency, Department department)
        {
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            return (patient.m_state.m_department.GetEntity() == emergency)
                && (patient.m_state.m_patientState == PatientState.WaitingStandingIdle)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (patient.m_state.m_doctor == null)
                && (!patient.m_state.m_sentHome)
                && (!patient.m_state.m_deathTriggered)
                && (!patient.GetComponent<WalkComponent>().IsBusy())
                && (!patient.GetComponent<ProcedureComponent>().IsBusy())
                && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (medicalCondition.m_diagnosedMedicalCondition == null)
                && (patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates.Count == 0)
                && medicalCondition.m_possibleDiagnoses.Any(pd => pd.m_diagnosis.Entry.DepartmentRef.Entry == department.GetDepartmentType())
                && (!LabResultsHelper.HasUnfinishedTest(patient))
                && (!SpecialistHelper.IsWaitingForResults(patient));
        }

        /// <summary>
        /// Gets the probability (0 - 1) that the patient has some diagnosis of the department, compared with the specified departments.
        /// Vanilla <see cref="PossibleDiagnosis.m_probability"/> can not be used, it is an average through all diagnoses
        /// evaluated before. Only known symptoms are used, because hidden symptoms are not known to be missing.
        /// </summary>
        private static float GetDepartmentProbability(BehaviorPatient patient, Department department, HashSet<GameDBDepartment> departments)
        {
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;
            List<GameDBSymptom> knownSymptoms = SpecialistHelper.GetKnownSymptoms(medicalCondition);

            Dictionary<GameDBDepartment, float> probabilities = medicalCondition.m_possibleDiagnoses
                .Select(pd => pd.m_diagnosis.Entry)
                .Where(d => departments.Contains(d.DepartmentRef.Entry))
                .GroupBy(d => d.DepartmentRef.Entry)
                .ToDictionary(g => g.Key, g => g.Sum(d => SpecialistHelper.GetProbability(d, knownSymptoms)));

            float total = probabilities.Values.Sum();
            float probability;

            if ((total <= 0f) || (!probabilities.TryGetValue(department.GetDepartmentType(), out probability)))
            {
                return 0f;
            }

            probability /= total;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, diagnosis of {department.GetDepartmentType().DatabaseID} {100f * probability:F0} %");

            return probability;
        }

        /// <summary>
        /// Gets the department with the highest probability of diagnosis, also when it does not exist in the hospital.
        /// </summary>
        /// <returns><c>null</c> when no diagnosis is possible.</returns>
        public static GameDBDepartment GetMostProbableDepartment(BehaviorPatient patient)
        {
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;
            List<GameDBSymptom> knownSymptoms = SpecialistHelper.GetKnownSymptoms(medicalCondition);

            return medicalCondition.m_possibleDiagnoses
                .Select(pd => pd.m_diagnosis.Entry)
                .GroupBy(d => d.DepartmentRef.Entry)
                .Select(g => new { Department = g.Key, Probability = g.Sum(d => SpecialistHelper.GetProbability(d, knownSymptoms)) })
                .Where(d => d.Probability > 0f)
                .OrderByDescending(d => d.Probability)
                .Select(d => d.Department)
                .FirstOrDefault();
        }

        private static List<GameDBSymptom> GetKnownSymptoms(MedicalCondition medicalCondition)
        {
            return medicalCondition.m_symptoms
                .Where(s => s.m_spawned && (!s.m_hidden) && (!s.m_fromCollapse) && (!s.m_fromSurgery))
                .Select(s => s.m_symptom.Entry)
                .ToList();
        }

        /// <summary>
        /// Relative probability of the diagnosis: its occurrence and probabilities of all known symptoms.
        /// </summary>
        private static float GetProbability(GameDBMedicalCondition diagnosis, List<GameDBSymptom> knownSymptoms)
        {
            float probability = diagnosis.OccurrenceRef?.Entry?.OccurrenceRate ?? 100f;

            foreach (GameDBSymptom symptom in knownSymptoms)
            {
                probability *= diagnosis.Symptoms.Where(r => r.GameDBSymptomRef.Entry == symptom).Sum(r => r.ProbabilityPercent) / 100f;
            }

            return probability;
        }

        /// <summary>
        /// Same as vanilla <see cref="BehaviorPatient.ChangeDepartment"/> for a patient without doctor,
        /// but the patient stays in the queue of waiting room and can be called at once.
        /// </summary>
        private static void TransferWaitingPatient(BehaviorPatient patient, Department department)
        {
            Department originalDepartment = patient.m_state.m_department.GetEntity();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();

            originalDepartment.m_departmentPersistentData.m_todaysStatistics.m_sentToOtherDepartment++;
            originalDepartment.RemovePatient(patient.m_entity);
            department.AddPatient(patient.m_entity);

            patient.m_state.m_department = department;
            patient.m_state.m_doctorAssignedByPlayer = false;
            patient.m_state.m_finishedAtReception = true;

            if (patient.m_state.m_priority == SymptomHazard.Unknown)
            {
                patient.m_state.m_priority = SymptomHazard.Low;
            }

            procedureComponent.GetAllTreatmentsForMedicalCondition(patient.m_state.m_medicalCondition, TreatmentPlanningMode.ALL_SYMPTOMS);
            procedureComponent.CancelImpossibleProcedures(HospitalizationLevel.NONE);
            procedureComponent.UpdateAllExaminationsForMedicalCondition(patient.m_state.m_medicalCondition, 8, false);

            GlobalEventManager.Instance.OnGlobalEvent(new GlobalEvent
            {
                m_eventType = GlobalEventType.PATIENT_CHANGED_DEPARTMENT,
                m_department = department.GetDepartmentType()
            });
        }

        private static Dictionary<uint, float> GetRejectedPatients(uint doctorId, float now)
        {
            Dictionary<uint, float> rejectedPatients;

            if (!SpecialistHelper.m_rejectedPatients.TryGetValue(doctorId, out rejectedPatients))
            {
                rejectedPatients = new Dictionary<uint, float>();
                SpecialistHelper.m_rejectedPatients[doctorId] = rejectedPatients;
            }

            // time can be also lower than the saved one after loading another game
            foreach (uint patientId in rejectedPatients.Where(p => (p.Value > now) || ((now - p.Value) >= RejectedTimeHours)).Select(p => p.Key).ToList())
            {
                rejectedPatients.Remove(patientId);
            }

            return rejectedPatients;
        }
    }
}
