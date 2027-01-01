using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Next place of the stabilized patient in trauma center, controlled by the hospital. Nobody is released directly from trauma center:
    /// - treated patient goes to observation room, without free bed he/she waits without limit,
    /// - patient without diagnosis is examined; when nothing more can be examined, he/she goes to HDU of the most probable department,
    /// - patient with diagnosis who can not be treated goes to ICU, or to HDU of the department of the diagnosis.
    /// Without free place the patient stays and blocks the place, after the maximum time he/she is taken to another hospital (<see cref="ObservationHelper.UpdateStay"/>).
    /// </summary>
    /// <remarks>
    /// Everything starts at once (bed, nurse and stretcher), so the patient never waits for one selected place only.
    /// Vanilla selects the place by hazard and department of the diagnosis, treated patient without working ward is taken to another hospital.
    /// </remarks>
    public static class TraumaCenterHelper
    {
        private class Place
        {
            public GameDBTreatment Treatment;
            public Department Department;
            public TileObject Bed;
        }

        /// <summary>
        /// Checks whether the next place of the patient is decided here: the patient in trauma center is stabilized and controlled by the hospital.
        /// </summary>
        public static bool IsManaged(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            return TraumaStabilizationHelper.IsInTraumaCenter(hospitalization)
                && (!hospitalization.m_state.m_dead)
                && (!hospitalization.m_state.m_traumaStabilization)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (patient.m_state.m_medicalCondition != null)
                && (patient.m_state.m_collapseProcedure == null)
                && (!NurseAdmissionHelper.IsLeaving(patient));
        }

        /// <summary>
        /// Checks whether the main symptom is treated and no known symptom has high hazard.
        /// </summary>
        public static bool IsTreated(HospitalizationComponent hospitalization)
        {
            return hospitalization.m_entity.GetComponent<BehaviorPatient>().HasBeenTreated();
        }

        /// <summary>
        /// Checks whether the patient without diagnosis lies in HDU of a specialized department, although the department of the diagnosis is not known.
        /// </summary>
        public static bool IsStayingInHighDependencyUnit(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            GameDBDepartment emergency = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency);

            return (hospitalization.m_state.m_hospitalizationTreatment.Entry == TraumaCenterHelper.GetTreatment(Treatments.Vanilla.HospitalizationHighPriority))
                && (!hospitalization.m_state.m_dead)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry == null)
                && (patient.GetDepartment().GetDepartmentType() != emergency)
                && (patient.BelongsToDepartment() == emergency);
        }

        /// <summary>
        /// Returns the patient from vanilla states, in which nothing is done until the patient is taken to another hospital.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.BlockedByAmbiguousResults:
                case HospitalizationState.BlockedByNoTreatment:
                case HospitalizationState.NoHospitalization:
                case HospitalizationState.UnclearDiagnose:
                    break;
                default:
                    return;
            }

            if ((!TraumaCenterHelper.IsManaged(hospitalization)) || (!hospitalization.IsInOwnBed()))
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, in trauma center, leaving state {hospitalization.m_state.m_hospitalizationState}");

            hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition.m_ambiguous = false;
            hospitalization.m_state.m_unclearDepartmentReported = false;
            hospitalization.SwitchState(HospitalizationState.InBed);
        }

        /// <summary>
        /// Selects the step of the managed patient, when no visit of the doctor is needed.
        /// </summary>
        /// <returns>Step constants of <see cref="HospitalizedPatientDiagnosisHelper"/>.</returns>
        public static int SelectStep(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();

            if (hospitalization.m_state.m_oustideRoom)
            {
                // after examination or treatment in another room, the patient returns to bed first
                return HospitalizedPatientDiagnosisHelper.StepContinue;
            }

            if ((!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization)) || procedureComponent.IsBusy())
            {
                return HospitalizedPatientDiagnosisHelper.StepWait;
            }

            // the place is selected here; planned hospitalization would also block the start of planned treatments
            procedureComponent.CancelPlannedHospitalizations();

            if (HospitalizedPatientTreatmentHelper.HasPossiblePlannedTreatment(hospitalization))
            {
                // the treatment starts in the vanilla method
                return HospitalizedPatientDiagnosisHelper.StepContinue;
            }

            bool isTreated = TraumaCenterHelper.IsTreated(hospitalization);

            if ((!isTreated) && (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry == null))
            {
                if (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                {
                    return HospitalizedPatientDiagnosisHelper.StepContinue;
                }

                if (LabResultsHelper.HasUnfinishedTest(patient))
                {
                    return HospitalizedPatientDiagnosisHelper.StepWait;
                }

                if (TraumaCenterHelper.TryToPlanExamination(patient))
                {
                    return HospitalizedPatientDiagnosisHelper.StepStarted;
                }
            }

            return TraumaCenterHelper.TryToMove(hospitalization, isTreated)
                ? HospitalizedPatientDiagnosisHelper.StepStarted
                : HospitalizedPatientDiagnosisHelper.StepWait;
        }

        /// <summary>
        /// Plans the examination with the highest priority, which can be done in the hospital. Examinations in radiology and with lab tests are planned too,
        /// although nobody does them for hospitalized patients yet.
        /// </summary>
        private static bool TryToPlanExamination(BehaviorPatient patient)
        {
            GameDBExamination examination = TraumaCenterHelper.FindExamination(patient, patient.GetDepartment());

            if (examination == null)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, in trauma center, planned examination {examination.DatabaseID}");

            patient.GetComponent<ProcedureComponent>().PlanExamination(examination);
            return true;
        }

        /// <summary>
        /// Finds the examination with the highest priority, which is not planned or finished and can be done in the hospital, <c>null</c> when there is none.
        /// </summary>
        public static GameDBExamination FindExamination(BehaviorPatient patient, Department department)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            procedureComponent.UpdateAllExaminationsForMedicalCondition(medicalCondition, int.MaxValue, false);

            if (medicalCondition.m_possibleDiagnoses.Count == 0)
            {
                return null;
            }

            return ProcedureComponentPatch.GetSelectableExaminations(procedureComponent, medicalCondition, department)
                // vanilla does not find lab specialists of radiology, see RadiologyHelper
                .Concat(procedureComponent.m_examinationAvailability.m_keys
                    .Where(e => RadiologyHelper.CanPerformExamination(e)
                        && ((e.AlternativeExaminationRef == null)
                            || ((!queue.HasPlannedExamination(e.AlternativeExaminationRef.Entry)) && (!queue.HasFinishedExamination(e.AlternativeExaminationRef.Entry))))))
                .Where(e => (!queue.HasFinishedExamination(e)) && (!queue.HasPlannedExamination(e)))
                .OrderByDescending(e => e.Procedure.Priority)
                .FirstOrDefault();
        }

        private static bool TryToMove(HospitalizationComponent hospitalization, bool isTreated)
        {
            Entity patient = hospitalization.m_entity;
            Place place = TraumaCenterHelper.FindPlace(hospitalization, isTreated);

            TraumaCenterHelper.LogWaiting(hospitalization, isTreated, place);

            if (place == null)
            {
                BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

                // the missing doctor can be only between shifts
                if ((!isTreated) && (behaviorPatient.m_state.m_doctor.GetEntity() != null))
                {
                    NoTreatmentNotificationHelper.Notify(behaviorPatient);
                }

                return false;
            }

            Department[] departments = new Department[] { CollapseTransportHelper.GetEmergency(), place.Department }.Distinct().ToArray();

            PatientOrderHelper.Add(patient, PatientWork.TransportToLowerCare,
                n => departments.Any(d => NurseAdmissionHelper.IsFromDepartment(n, d)) && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers));

            if (!PatientOrderHelper.IsReady(patient, PatientWork.TransportToLowerCare))
            {
                return false;
            }

            Entity nurse = CollapseTransportHelper.FindNurse(hospitalization, null, departments, false);

            if ((nurse == null)
                || (!patient.GetComponent<StretcherComponent>().SetDestination(
                    place.Bed, LyingState.COVERED, StretcherUse.RETURN_STRETCHER, BedReservation.FREE_BED, nurse,
                    isTreated ? MovementType.WALKING : MovementType.RUNNING, Vehicle.STRETCHER)))
            {
                // e.g. no free stretcher, nurses can work with other patients
                PatientOrderHelper.SetFailed(patient, PatientWork.TransportToLowerCare,
                    departments.SelectMany(d => d.m_departmentPersistentData.m_nurses).Select(n => n.GetEntity()));
                return false;
            }

            PatientOrderHelper.Remove(patient, PatientWork.TransportToLowerCare);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, {TraumaCenterHelper.GetReason(hospitalization, isTreated)}, nurse {nurse.Name} transports the patient from trauma center to {place.Treatment.DatabaseID}, {place.Department.GetDepartmentType().DatabaseID}");

            patient.GetComponent<SpeechComponent>().HideBubble();
            patient.GetComponent<ProcedureComponent>().CancelReservation();
            HospitalizedPatientTreatmentHelper.CancelExaminationsOfTreatedPatient(hospitalization);
            hospitalization.StopMonitoring();

            if (place.Treatment == TraumaCenterHelper.GetTreatment(Treatments.Vanilla.HospitalizationHighPriority))
            {
                // the other places change the department themselves
                patient.GetComponent<BehaviorPatient>().ChangeDepartment(place.Department, false);
            }

            hospitalization.SetHospitalized(place.Treatment, null);
            hospitalization.m_state.m_elapsedHospitalizationTime = 0f;
            hospitalization.m_state.m_prescribedHospitalizationTime = place.Treatment.DurationHours;
            hospitalization.SwitchBed(place.Bed);
            hospitalization.m_state.m_bedWaitingStatus = BedWaitingStatus.NONE;

            // vanilla stabilizes every patient brought to ICU and never finds a doctor for it; this patient is already stabilized.
            // With this mark nothing is prepared during the transport and the mark is cleared after the arrival to another place than trauma center
            hospitalization.m_state.m_icuStabilization = false;
            hospitalization.m_state.m_traumaStabilization = true;

            hospitalization.SwitchState(HospitalizationState.BeingTransportedBackToRoom);

            return true;
        }

        /// <summary>
        /// Finds the next place with a free bed, <c>null</c> when the patient has to stay.
        /// </summary>
        private static Place FindPlace(HospitalizationComponent hospitalization, bool isTreated)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if (isTreated)
            {
                return TraumaCenterHelper.FindFreePlace(hospitalization, Treatments.Vanilla.HospitalizationObservation, CollapseTransportHelper.GetEmergency());
            }

            GameDBMedicalCondition diagnosis = patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry;

            if (diagnosis == null)
            {
                return TraumaCenterHelper.FindHighDependencyUnit(hospitalization, SpecialistHelper.GetMostProbableDepartment(patient));
            }

            return TraumaCenterHelper.FindFreePlace(
                    hospitalization, Treatments.Vanilla.HospitalizationIntensiveCare,
                    MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.IntensiveCareUnit)))
                ?? TraumaCenterHelper.FindHighDependencyUnit(hospitalization, diagnosis.DepartmentRef.Entry);
        }

        private static Place FindHighDependencyUnit(HospitalizationComponent hospitalization, GameDBDepartment departmentType)
        {
            // emergency has no HDU, but trauma center has the same room tag
            if ((departmentType == null) || (departmentType == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency)))
            {
                return null;
            }

            return TraumaCenterHelper.FindFreePlace(
                hospitalization, Treatments.Vanilla.HospitalizationHighPriority, MapScriptInterface.Instance.GetLeastBusyDepartmentOfType(departmentType));
        }

        private static Place FindFreePlace(HospitalizationComponent hospitalization, string treatmentID, Department department)
        {
            if ((department == null) || department.IsClosed() || (!department.HasWorkingHospitalization()))
            {
                return null;
            }

            GameDBTreatment treatment = TraumaCenterHelper.GetTreatment(treatmentID);
            WalkComponent walkComponent = hospitalization.m_entity.GetComponent<WalkComponent>();

            TileObject bed = MapScriptInterface.Instance.FindClosestFreeObjectWithTagsAndRoomTags(
                walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), department, new string[] { Tags.Vanilla.Hospitalization }, AccessRights.STAFF,
                treatment.Procedure.RequiredRoomTags);

            return (bed == null) ? null : new Place() { Treatment = treatment, Department = department, Bed = bed };
        }

        private static string GetReason(HospitalizationComponent hospitalization, bool isTreated)
        {
            return isTreated
                ? "treated"
                : ((hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry == null)
                    ? "can not be diagnosed"
                    : "can not be treated");
        }

        /// <summary>
        /// Writes to the log only when something changed, the place is searched about once in a second.
        /// </summary>
        private static void LogWaiting(HospitalizationComponent hospitalization, bool isTreated, Place place)
        {
            uint id = hospitalization.m_entity.GetEntityID();
            string text = $"{TraumaCenterHelper.GetReason(hospitalization, isTreated)}, next place {place?.Treatment.DatabaseID.ToString() ?? "NULL"}, {place?.Department.GetDepartmentType().DatabaseID.ToString() ?? "NULL"}";
            string lastText;

            if (TraumaCenterHelper.m_lastTexts.TryGetValue(id, out lastText) && (lastText == text))
            {
                return;
            }

            TraumaCenterHelper.m_lastTexts[id] = text;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, in trauma center, {text}");
        }

        private static GameDBTreatment GetTreatment(string id)
        {
            return Database.Instance.GetEntry<GameDBTreatment>(id);
        }

        // last logged text by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastTexts = new Dictionary<uint, string>();
    }
}
