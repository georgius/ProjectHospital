using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Examination of hospitalized patients at the bed by the assigned doctor from on-call room. Vanilla scripts are used, only the start is different:
    /// vanilla looks for free doctors, but doctors in on-call rooms are never free for it (see <see cref="OnCallRoomHelper"/>).
    /// </summary>
    /// <remarks>
    /// For now only in observation room and trauma center. Samples for laboratories are taken at the bed too, the patient waits for results there
    /// (see <see cref="LabResultsHelper.IsWaitingInBed"/>).
    /// </remarks>
    public static class HospitalizedPatientExaminationHelper
    {
        /// <summary>
        /// Starts the first planned examination which can be done at the bed now. When the assigned doctor has no skill for any of them,
        /// another doctor of the department is assigned.
        /// </summary>
        /// <returns><c>true</c> when the examination started.</returns>
        public static bool TryToStart(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();

            if (hospitalization.m_state.m_dead
                || (!HospitalizedPatientExaminationHelper.IsAllowedPlace(hospitalization))
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || (!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization))
                || procedureComponent.IsBusy()
                || (procedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null))
            {
                return false;
            }

            if (behaviorPatient.m_state.m_doctor.GetEntity() == null)
            {
                HospitalizedPatientDoctorHelper.AssignDoctor(hospitalization, hospitalization.GetHospitalizationTreatment());
            }

            Entity doctor = behaviorPatient.m_state.m_doctor.GetEntity();

            if ((doctor == null) || (!OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>())))
            {
                return false;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>());
            List<PlannedExaminationState> planned = procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates;
            List<int> bedExaminations = Enumerable.Range(0, planned.Count)
                .Where(i => HospitalizedPatientExaminationHelper.IsBedExamination(planned[i].m_examination.Entry, patient, room))
                .ToList();
            List<int> possible = bedExaminations
                .Where(i => HospitalizedPatientTreatmentHelper.IsQualified(doctor, planned[i].m_examination.Entry.Procedure))
                .ToList();

            if (possible.Count == 0)
            {
                if (behaviorPatient.m_state.m_doctorAssignedByPlayer && (bedExaminations.Count > 0))
                {
                    HospitalizedPatientExaminationHelper.NotifyDoctorWithoutSkill(patient, doctor, planned[bedExaminations[0]].m_examination.Entry);
                }

                // treatments go first, the doctor who can do them stays (otherwise two doctors would be changed again and again)
                GameDBExamination examination = HospitalizedPatientTreatmentHelper.HasPlannedTreatmentForDoctor(hospitalization, doctor)
                    ? null
                    : bedExaminations
                        .Select(i => planned[i].m_examination.Entry)
                        .FirstOrDefault(e => HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, e));

                if (examination != null)
                {
                    // the examination starts in the next step of the patient
                    HospitalizedPatientDoctorHelper.TryToChangeDoctor(
                        hospitalization, d => HospitalizedPatientTreatmentHelper.IsQualified(d, examination.Procedure), examination.DatabaseID.ToString());
                }

                return false;
            }

            PatientOrderHelper.Add(patient, PatientWork.DoctorVisit, d => d == doctor);

            if ((!HospitalizedPatientTreatmentHelper.IsAvailable(doctor))
                || (!PatientOrderHelper.IsReady(patient, PatientWork.DoctorVisit))
                || PatientOrderHelper.IsNeededByOther(patient, doctor))
            {
                return false;
            }

            foreach (int index in possible)
            {
                if (HospitalizedPatientExaminationHelper.TryToStartExamination(hospitalization, doctor, room, index))
                {
                    PatientOrderHelper.Remove(patient, PatientWork.DoctorVisit);
                    return true;
                }
            }

            // the doctor can go to another patient
            PatientOrderHelper.SetFailed(patient, PatientWork.DoctorVisit);
            return false;
        }

        /// <summary>
        /// Plans the next examination at the bed, when no planned one can be done there:
        /// for the patient without diagnosis any examination of possible diagnoses, for the treated patient before release only the ones which can uncover
        /// hidden symptoms of the diagnosis (see <see cref="IsForHiddenSymptom"/>). Examinations which can not be done now (e.g. radiology)
        /// of the patient without diagnosis stay planned and wait, they do not block examinations at the bed.
        /// </summary>
        /// <remarks>
        /// Vanilla selects only by priority and plans nothing more until the planned examination is finished.
        /// </remarks>
        public static void TryToPlan(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;
            MedicalCondition medicalCondition = behaviorPatient.m_state.m_medicalCondition;
            Entity doctor = behaviorPatient.m_state.m_doctor.GetEntity();

            if (hospitalization.m_state.m_dead
                || (doctor == null)
                || (behaviorPatient.GetControlMode() != PatientControlMode.AI)
                || (!HospitalizedPatientExaminationHelper.IsAllowedPlace(hospitalization))
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || NurseAdmissionHelper.IsNeeded(hospitalization)
                || (!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization))
                || procedureComponent.IsBusy())
            {
                return;
            }

            bool isDiagnosed = medicalCondition.m_diagnosedMedicalCondition.Entry != null;

            if (isDiagnosed)
            {
                if (!HospitalizedPatientExaminationHelper.IsExaminedBeforeRelease(hospitalization))
                {
                    return;
                }

                // the rest from the time before the diagnosis, which would be done without any use
                HospitalizedPatientTreatmentHelper.CancelExaminationsOfTreatedPatient(hospitalization);
            }

            if (HospitalizedPatientExaminationHelper.HasPossiblePlannedExamination(hospitalization, doctor))
            {
                return;
            }

            // called in every step of the patient, selection is slow: it is repeated after each examination, otherwise once in a game minute
            string check = $"{DayTime.Instance.GetDay()} {(int)(DayTime.Instance.GetDayTimeHours() * 60f)} {queue.m_finishedExaminations.Count} {doctor.GetEntityID()}";
            string lastCheck;

            if (HospitalizedPatientExaminationHelper.m_lastChecks.TryGetValue(patient.GetEntityID(), out lastCheck) && (lastCheck == check))
            {
                return;
            }

            HospitalizedPatientExaminationHelper.m_lastChecks[patient.GetEntityID()] = check;

            GameDBExamination examination = isDiagnosed
                ? HospitalizedPatientExaminationHelper.FindExaminationOfHiddenSymptom(hospitalization, doctor)
                : HospitalizedPatientExaminationHelper.FindNextExamination(hospitalization, doctor);

            if (examination == null)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, planned examination at the bed {examination.DatabaseID}{(isDiagnosed ? " before release (hidden symptoms)" : string.Empty)}, possible diagnoses {medicalCondition.m_possibleDiagnoses.Count}, waiting examinations '{string.Join(", ", queue.m_plannedExaminationStates.Select(p => p.m_examination.Entry.DatabaseID.ToString()).ToArray())}'");

            procedureComponent.PlanExamination(examination);
        }

        /// <summary>
        /// Finds the examination of possible diagnoses with the highest priority, which the doctor can do at the bed (also samples for laboratories).
        /// When there is none, the one which another doctor of the department can do (he/she is assigned then, see <see cref="TryToStart"/>).
        /// Samples for laboratories are selected only after examinations with higher priority, also the ones of another doctor.
        /// </summary>
        private static GameDBExamination FindNextExamination(HospitalizationComponent hospitalization, Entity doctor)
        {
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());
            GameDBExamination differentialDiagnosis = Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.DifferentialDiagnosis);

            procedureComponent.UpdateAllExaminationsForMedicalCondition(
                hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition, int.MaxValue, false);

            List<GameDBExamination> examinations = procedureComponent.m_examinationAvailability.m_keys
                // it eliminates wrong diagnoses without finding symptoms, so it stays the last choice as in vanilla
                .Where(e => (e != differentialDiagnosis)
                    && (procedureComponent.m_examinationAvailability[e] != ProcedureSceneAvailability.PATIENT_CAN_NOT_TALK)
                    && (!queue.HasFinishedExamination(e))
                    && (!queue.HasPlannedExamination(e))
                    && HospitalizedPatientExaminationHelper.IsBedExamination(e, hospitalization.m_entity, room))
                .OrderByDescending(e => e.Procedure.Priority)
                .ToList();

            GameDBExamination examination = examinations.FirstOrDefault(e => HospitalizedPatientTreatmentHelper.IsQualified(doctor, e.Procedure));

            if (examination?.LabTestingExaminationRef != null)
            {
                // samples need a lot of time and can be useless after other examinations, so they wait for more important ones of another doctor
                int priority = examination.Procedure.Priority;

                if (queue.m_plannedExaminationStates.Select(p => p.m_examination.Entry).Any(e => (e.Procedure.Priority > priority)
                    && HospitalizedPatientExaminationHelper.IsBedExamination(e, hospitalization.m_entity, room)
                    && HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, e)))
                {
                    return null;
                }

                examination = examinations.FirstOrDefault(e => (e.Procedure.Priority > priority) && HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, e))
                    ?? examination;
            }

            if ((examination != null)
                // the planned one waits for another doctor
                || queue.m_plannedExaminationStates.Any(p => HospitalizedPatientExaminationHelper.IsBedExamination(p.m_examination.Entry, hospitalization.m_entity, room)
                    && HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, p.m_examination.Entry)))
            {
                return examination;
            }

            return examinations.FirstOrDefault(e => HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, e));
        }

        /// <summary>
        /// Checks whether hidden symptoms of the patient are examined before release: treated patient in observation room controlled by the hospital.
        /// Nobody is released from trauma center, the patient after surgery goes from observation to ward.
        /// </summary>
        private static bool IsExaminedBeforeRelease(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            return (hospitalization.GetHospitalizationTreatment() == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationObservation))
                && (patient.GetControlMode() == PatientControlMode.AI)
                && patient.HasBeenTreated()
                && (!hospitalization.m_entity.GetComponent<ProcedureComponent>().DidPatientHaveSurgery());
        }

        /// <summary>
        /// Checks whether the examination of the treated patient should be done before release: it can uncover a hidden symptom of the diagnosis,
        /// it was not done yet and the assigned doctor (or another one who can be assigned) can do it at the bed.
        /// </summary>
        /// <remarks>
        /// Symptoms are selected similarly to vanilla <see cref="ProcedureComponent.PlanPreemptiveExaminationsForMedicalCondition"/>: nothing is examined when
        /// the patient has no such hidden symptom, and less serious symptoms are skipped by the certainty of diagnosis set for the department.
        /// Symptoms without treatment in the diagnosis are skipped too, because nothing would be done with them.
        /// </remarks>
        public static bool IsForHiddenSymptom(HospitalizationComponent hospitalization, GameDBExamination examination)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            MedicalCondition medicalCondition = behaviorPatient.m_state.m_medicalCondition;
            GameDBMedicalCondition diagnosis = medicalCondition.m_diagnosedMedicalCondition.Entry;
            Entity doctor = behaviorPatient.m_state.m_doctor.GetEntity();

            if ((diagnosis?.Symptoms == null)
                // the patient does not wait for laboratories before release
                || (examination.LabTestingExaminationRef != null)
                || (doctor == null)
                || (!HospitalizedPatientExaminationHelper.IsExaminedBeforeRelease(hospitalization))
                || patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.HasFinishedExamination(examination)
                || (examination.PatientNeedsToBeAbleToTalk && medicalCondition.HasCanNotTalkSymptom()))
            {
                return false;
            }

            int certainty = behaviorPatient.GetDepartment().m_departmentPersistentData.m_thresholdOfCertainty;

            List<GameDBSymptom> symptoms = diagnosis.Symptoms
                .Select(r => r.GameDBSymptomRef.Entry)
                .Where(s => (s?.Examinations != null)
                    && HospitalizedPatientExaminationHelper.IsSeriousEnough(s, certainty)
                    && HospitalizedPatientExaminationHelper.HasTreatment(s, diagnosis)
                    && (!medicalCondition.HasVisibleSymptom(s)))
                .ToList();

            return medicalCondition.m_symptoms.Any(s => s.m_hidden && s.m_spawned && symptoms.Contains(s.m_symptom.Entry))
                && symptoms.Any(s => s.Examinations.Any(e => e.Entry == examination))
                && HospitalizedPatientExaminationHelper.IsBedExamination(
                    examination, patient, MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>()))
                && (HospitalizedPatientExaminationHelper.CanExamine(doctor, examination)
                    || HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, examination));
        }

        private static bool HasTreatment(GameDBSymptom symptom, GameDBMedicalCondition diagnosis)
        {
            return (symptom.Treatments != null)
                && (diagnosis.Treatments != null)
                && symptom.Treatments.Any(t => (t.Entry != null) && diagnosis.Treatments.Any(d => d.Entry == t.Entry));
        }

        /// <summary>
        /// Allows the player to order examinations at the bed, for which the assigned doctor has no skill, but another doctor who can be assigned has it
        /// (see <see cref="TryToStart"/>). Vanilla allows only examinations of the assigned doctor.
        /// </summary>
        public static void UpdateAvailability(ProcedureComponent procedureComponent)
        {
            Entity patient = procedureComponent.m_entity;
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();

            if ((patient.GetComponent<BehaviorPatient>().GetControlMode() != PatientControlMode.PlayerControl)
                || (bed == null)
                || (!HospitalizedPatientExaminationHelper.IsAllowedPlace(hospitalization)))
            {
                return;
            }

            // the patient can be elsewhere now (e.g. toilet), the examination is done after the return to bed
            Room room = MapScriptInterface.Instance.GetRoomAt(bed.m_state.m_position, bed.GetFloorIndex());
            List<string> log = new List<string>();

            foreach (GameDBExamination examination in procedureComponent.m_examinationAvailability.m_keys.ToList())
            {
                ProcedureSceneAvailability availability = procedureComponent.m_examinationAvailability[examination];

                if (((availability == ProcedureSceneAvailability.DOCTOR_CAN_NOT_PRESCRIBE) || (availability == ProcedureSceneAvailability.NOT_PRESCRIBABLE_DEPARTMENT))
                    && HospitalizedPatientExaminationHelper.IsBedExamination(examination, patient, room)
                    && HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, examination))
                {
                    availability = ProcedureSceneAvailability.AVAILABLE;
                    procedureComponent.m_examinationAvailability.Put(examination, availability);
                }

                if ((!ProcedureScene.IsProcedureAvailable(availability))
                    // vanilla reasons not related to radiology are kept
                    && (availability != ProcedureSceneAvailability.NOT_AVAILABLE_DEPARTMENT)
                    && (availability != ProcedureSceneAvailability.PATIENT_CAN_NOT_TALK)
                    && HospitalizedPatientRadiologyHelper.CanBeOrdered(hospitalization, examination))
                {
                    availability = ProcedureSceneAvailability.AVAILABLE;
                    procedureComponent.m_examinationAvailability.Put(examination, availability);
                }

                if (!ProcedureScene.IsProcedureAvailable(availability))
                {
                    log.Add($"{examination.DatabaseID} {availability}");
                }
            }

            // called in every frame when the panel of the patient is open
            string unavailable = string.Join(", ", log.ToArray());
            string lastUnavailable;

            if ((!HospitalizedPatientExaminationHelper.m_lastUnavailable.TryGetValue(patient.GetEntityID(), out lastUnavailable)) || (lastUnavailable != unavailable))
            {
                HospitalizedPatientExaminationHelper.m_lastUnavailable[patient.GetEntityID()] = unavailable;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, controlled by the player, examinations which can not be ordered '{unavailable}'");
            }
        }

        private static bool IsSeriousEnough(GameDBSymptom symptom, int certainty)
        {
            SymptomHazard hazard = (symptom.Hazard > symptom.DiscomfortLevel) ? symptom.Hazard : symptom.DiscomfortLevel;

            return (hazard == SymptomHazard.High)
                || ((certainty > 33) && (hazard >= SymptomHazard.Medium))
                || (certainty > 66);
        }

        private static bool CanExamine(Entity doctor, GameDBExamination examination)
        {
            return OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>())
                && HospitalizedPatientTreatmentHelper.IsQualified(doctor, examination.Procedure);
        }

        /// <summary>
        /// Finds the examination of hidden symptoms with the highest priority, the ones of the assigned doctor go first.
        /// </summary>
        private static GameDBExamination FindExaminationOfHiddenSymptom(HospitalizationComponent hospitalization, Entity doctor)
        {
            ProcedureQueue queue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;
            GameDBMedicalCondition diagnosis = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry;

            if ((diagnosis.Examinations == null)
                // only useful examinations are left, this one waits for another doctor
                || (queue.m_plannedExaminationStates.Count > 0))
            {
                return null;
            }

            return diagnosis.Examinations
                .Select(e => e.Entry)
                .Where(e => (e != null) && HospitalizedPatientExaminationHelper.IsForHiddenSymptom(hospitalization, e))
                .OrderByDescending(e => HospitalizedPatientExaminationHelper.CanExamine(doctor, e))
                .ThenByDescending(e => e.Procedure.Priority)
                .FirstOrDefault();
        }

        private static bool HasOtherDoctor(HospitalizationComponent hospitalization, GameDBExamination examination)
        {
            return HospitalizedPatientDoctorHelper.FindOtherDoctor(
                hospitalization, d => HospitalizedPatientTreatmentHelper.IsQualified(d, examination.Procedure)) != null;
        }

        /// <summary>
        /// Checks whether any planned examination can be done at the bed by the assigned doctor or another one who can be assigned.
        /// </summary>
        public static bool IsWaitingForBedExamination(HospitalizationComponent hospitalization)
        {
            Entity doctor = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity();
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());

            return ((doctor != null) && HospitalizedPatientExaminationHelper.HasPossiblePlannedExamination(hospitalization, doctor))
                || hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates
                    .Select(p => p.m_examination.Entry)
                    .Any(e => HospitalizedPatientExaminationHelper.IsBedExamination(e, hospitalization.m_entity, room)
                        && HospitalizedPatientExaminationHelper.HasOtherDoctor(hospitalization, e));
        }

        /// <summary>
        /// Checks whether any planned examination can be done at the bed by the doctor.
        /// </summary>
        public static bool HasPossiblePlannedExamination(HospitalizationComponent hospitalization, Entity doctor)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());

            return HospitalizedPatientExaminationHelper.IsAllowedPlace(hospitalization)
                && hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates
                    .Select(p => p.m_examination.Entry)
                    .Any(e => HospitalizedPatientTreatmentHelper.IsQualified(doctor, e.Procedure)
                        && HospitalizedPatientExaminationHelper.IsBedExamination(e, hospitalization.m_entity, room));
        }

        /// <summary>
        /// Writes the result of the finished examination to the log.
        /// </summary>
        public static void LogFinished(HospitalizationComponent hospitalization)
        {
            ProcedureQueue queue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;
            MedicalCondition medicalCondition = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition;
            ExaminationState examination = queue.m_finishedExaminations.LastOrDefault();

            if (examination != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, finished examination {examination.m_examination.Entry.DatabaseID}, discovered symptoms {examination.m_discoveredSymptoms}, known symptoms '{string.Join(", ", medicalCondition.m_symptoms.Where(s => s.m_spawned && (!s.m_hidden)).Select(s => s.m_symptom.Entry.DatabaseID.ToString()).ToArray())}', possible diagnoses {medicalCondition.m_possibleDiagnoses.Count}, still planned '{string.Join(", ", queue.m_plannedExaminationStates.Select(p => p.m_examination.Entry.DatabaseID.ToString()).ToArray())}'");
            }
        }

        /// <summary>
        /// Shows the notification that the doctor selected by the player has no skill for the planned examination. Such doctor is never changed,
        /// so the examination would wait without any reason visible for the player. It is shown once for the same doctor and examination.
        /// </summary>
        private static void NotifyDoctorWithoutSkill(Entity patient, Entity doctor, GameDBExamination examination)
        {
            string text = $"{doctor.GetEntityID()}, {examination.DatabaseID}";
            float hours = (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();
            KeyValuePair<string, float> last;

            // time is lower after loading of a saved game
            bool isShown = HospitalizedPatientExaminationHelper.m_lastNotifications.TryGetValue(patient.GetEntityID(), out last)
                && (last.Key == text)
                && (last.Value <= hours);

            HospitalizedPatientExaminationHelper.m_lastNotifications[patient.GetEntityID()] = new KeyValuePair<string, float>(text, hours);

            if (isShown)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, doctor {doctor.Name} selected by the player has no skill for {examination.DatabaseID}");

            NotificationManager.GetInstance().AddMessage(
                patient, Notifications.Mod.AGC_NOTIF_HOSPITALIZED_DOCTOR_WITHOUT_SKILL,
                StringTable.GetInstance().GetLocalizedText(examination.DatabaseID.ToString(), new string[0]),
                string.Empty, string.Empty, 0, 0, 0, 0, null, null);
        }

        private static bool IsAllowedPlace(HospitalizationComponent hospitalization)
        {
            GameDBTreatment place = hospitalization.GetHospitalizationTreatment();

            return (place != null)
                && ((place == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationObservation))
                    || (place == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma)));
        }

        /// <summary>
        /// Checks whether one doctor can do the examination at the patient's bed. All needed equipment has to exist in the room,
        /// free equipment is checked at the start.
        /// </summary>
        private static bool IsBedExamination(GameDBExamination examination, Entity patient, Room room)
        {
            GameDBProcedure procedure = examination.Procedure;

            return (room != null)
                && (examination.ExaminationType != ExaminationType.OBSERVATION)
                && ((examination.LabTestingExaminationRef == null) || HospitalizedPatientExaminationHelper.IsSampleTakenAtBed(examination))
                && (procedure.RequiredDoctorQualifications != null)
                && (procedure.RequiredDoctorQualifications.Length > 0)
                && ((procedure.RequiredNurseQualifications == null) || (procedure.RequiredNurseQualifications.Length == 0))
                && (procedure.RequiredStatLabQualificationRef == null)
                && (procedure.DetachedDepartmentRef == null)
                // place for the patient, it is a part of each bed
                && (procedure.RequiredEquipment != null)
                && (procedure.RequiredEquipment.Length > 0)
                && (procedure.RequiredEquipment[0].Tag == PatientPlaceTag)
                && MapScriptInterface.Instance.IsRoomValidForExamination(room, examination)
                && procedure.RequiredEquipment.Skip(1).All(e => MapScriptInterface.Instance.FindClosestObjectWithTags(
                    patient.GetComponent<WalkComponent>().GetCurrentTile(), room, new string[] { e.Tag }) != null);
        }

        /// <summary>
        /// Checks whether the sample can be taken at the bed: a laboratory for its test has to exist (lab specialists are not checked, the sample waits for them).
        /// The sample is stored in the cabinet of the room and collected from there as samples of clinic patients.
        /// </summary>
        private static bool IsSampleTakenAtBed(GameDBExamination examination)
        {
            return LaboratoryHelper.CanPerformLabTest(LaboratoryHelper.GetLabTest(examination));
        }

        private static bool TryToStartExamination(HospitalizationComponent hospitalization, Entity doctor, Room room, int index)
        {
            Entity patient = hospitalization.m_entity;
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;
            GameDBExamination examination = queue.m_plannedExaminationStates[index].m_examination.Entry;

            ProcedureScene scene = ProcedureSceneFactory.CreateProcedureScene(
                examination.Procedure, patient, doctor, null, null, AccessRights.PATIENT_PROCEDURE, room, ProcedureSceneType.INSTANTIATION, EquipmentListRules.ONLY_FREE);

            if (scene.m_availability != ProcedureSceneAvailability.AVAILABLE)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, starting examination {examination.DatabaseID} of {patient.Name}, {PatientOrderHelper.Describe(patient)}");

            // vanilla methods do not set the room when the doctor is known
            scene.m_room = room;

            patient.GetComponent<SpeechComponent>().HideBubble();
            patient.GetComponent<BehaviorPatient>().m_state.m_waitingForPlayer = false;

            queue.m_plannedExaminationStates.RemoveAt(index);
            if (index > 0)
            {
                queue.m_plannedExaminationStates[index - 1].m_skipped = true;
            }

            ProcedureScript script = LopitalEntityFactory.InstantiateProcedureScript(examination.Procedure);
            script.Init(200U);
            script.m_stateData.m_procedureScene = scene;
            script.m_stateData.m_examination = examination;
            procedureComponent.m_state.m_currentProcedureScript = script;
            queue.m_activeExamination = examination;
            script.SetOwnerOfEquipment();
            script.SetPatientToStaff();

            try
            {
                script.Activate();
            }
            catch (Exception ex)
            {
                // the same as in vanilla, the patient continues with the next step and the doctor is released
                Debug.LogError(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, examination {examination.DatabaseID} of {patient.Name} failed", ex);

                script.SwitchState(ProcedureScriptTreatmentProcedure.STATE_IDLE);
                script.SendMessage(doctor, new Message(Messages.DOCTOR_FINISHED_PROCEDURE));
            }

            hospitalization.SwitchState(HospitalizationState.BeingExamined);
            return true;
        }

        /// <summary>
        /// Checks whether no examination was found for the patient in this game minute. Vanilla selects again in every step of the waiting patient
        /// and the selection is slow. It is repeated at once after any new result or when the doctor changes.
        /// </summary>
        public static bool IsNothingToSelect(BehaviorPatient patient)
        {
            string check;

            return HospitalizedPatientExaminationHelper.m_lastEmptySelections.TryGetValue(patient.m_entity.GetEntityID(), out check)
                && (check == HospitalizedPatientExaminationHelper.GetSelectionCheck(patient));
        }

        public static void SetNothingToSelect(BehaviorPatient patient)
        {
            HospitalizedPatientExaminationHelper.m_lastEmptySelections[patient.m_entity.GetEntityID()] = HospitalizedPatientExaminationHelper.GetSelectionCheck(patient);
        }

        private static string GetSelectionCheck(BehaviorPatient patient)
        {
            return $"{DayTime.Instance.GetDay()} {(int)(DayTime.Instance.GetDayTimeHours() * 60f)}"
                + $" {patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_finishedExaminations.Count} {patient.m_state.m_doctor.GetEntity()?.GetEntityID()}";
        }

        private const string PatientPlaceTag = "sit_exam";

        // the last selection without any result by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastEmptySelections = new Dictionary<uint, string>();

        // the last selection of examination by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastChecks = new Dictionary<uint, string>();

        // the last notification about the doctor without skill and its time by entity ID, not saved
        private static readonly Dictionary<uint, KeyValuePair<string, float>> m_lastNotifications = new Dictionary<uint, KeyValuePair<string, float>>();

        // the last logged examinations which the player can not order by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastUnavailable = new Dictionary<uint, string>();
    }
}
