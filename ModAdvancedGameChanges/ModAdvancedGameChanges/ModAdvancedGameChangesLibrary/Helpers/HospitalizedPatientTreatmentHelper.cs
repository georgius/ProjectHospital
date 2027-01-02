using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Treatment of hospitalized patients by the assigned doctor from on-call room: treatments at the patient's bed and prescriptions.
    /// Vanilla scripts are used, only the start is different: vanilla looks for free doctors, but doctors in on-call rooms are never free for it
    /// (see <see cref="OnCallRoomHelper"/>). Surgeries, treatments in other rooms and treatments with a nurse or lab specialist are not supported yet.
    /// </summary>
    public static class HospitalizedPatientTreatmentHelper
    {
        // true only while the doctor plans treatments, see IsPlanningBlocked
        private static bool m_isPlanning = false;

        /// <summary>
        /// Starts the first planned treatment which can be done now. When the assigned doctor has no skill for any of them,
        /// another doctor of the department is assigned.
        /// </summary>
        /// <returns><c>true</c> when the treatment started.</returns>
        public static bool TryToStart(HospitalizationComponent hospitalization)
        {
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if (hospitalization.m_state.m_dead
                || hospitalization.m_state.m_oustideRoom
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || (!hospitalization.IsInOwnBed())
                || procedureComponent.IsBusy()
                || (procedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null))
            {
                return false;
            }

            if (patient.m_state.m_doctor.GetEntity() == null)
            {
                HospitalizedPatientDoctorHelper.AssignDoctor(hospitalization, hospitalization.GetHospitalizationTreatment());
            }

            Entity doctor = patient.m_state.m_doctor.GetEntity();

            if ((doctor == null) || (!OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>())))
            {
                return false;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());
            List<PlannedTreatmentState> planned = procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates;
            bool isAvailable = HospitalizedPatientTreatmentHelper.IsAvailable(doctor);
            bool isQualified = false;
            bool canStart = false;
            GameDBTreatment otherDoctorTreatment = null;

            for (int i = 0; i < planned.Count; i++)
            {
                GameDBTreatment treatment = planned[i].m_treatment.Entry;

                if ((!HospitalizedPatientTreatmentHelper.IsPrescription(treatment)) && (!HospitalizedPatientTreatmentHelper.IsBedTreatment(treatment, room)))
                {
                    continue;
                }

                if (!HospitalizedPatientTreatmentHelper.IsQualified(doctor, treatment))
                {
                    otherDoctorTreatment = otherDoctorTreatment ?? treatment;
                    continue;
                }

                if (!isQualified)
                {
                    isQualified = true;

                    PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.DoctorVisit, d => d == doctor);

                    canStart = isAvailable
                        && PatientOrderHelper.IsReady(hospitalization.m_entity, PatientWork.DoctorVisit)
                        && (!PatientOrderHelper.IsNeededByOther(hospitalization.m_entity, doctor));
                }

                if (canStart && HospitalizedPatientTreatmentHelper.TryToStartTreatment(hospitalization, doctor, room, i))
                {
                    PatientOrderHelper.Remove(hospitalization.m_entity, PatientWork.DoctorVisit);
                    return true;
                }
            }

            if (canStart)
            {
                // e.g. equipment is not free, the doctor can go to another patient
                PatientOrderHelper.SetFailed(hospitalization.m_entity, PatientWork.DoctorVisit);
            }

            if ((!isQualified) && (otherDoctorTreatment != null))
            {
                // the treatment starts in the next step of the patient
                HospitalizedPatientDoctorHelper.TryToChangeDoctor(
                    hospitalization, d => HospitalizedPatientTreatmentHelper.IsQualified(d, otherDoctorTreatment), otherDoctorTreatment.DatabaseID.ToString());
            }

            return false;
        }

        /// <summary>
        /// Checks whether the patient controlled by the hospital is in care of a doctor in the hospital, so treatments can be planned only during the doctor's visit.
        /// The patient brought by ambulance is excluded until he/she gets a bed, emergency treatments are planned by paramedics.
        /// </summary>
        public static bool IsPlanningBlocked(BehaviorPatient patient)
        {
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            return (!HospitalizedPatientTreatmentHelper.m_isPlanning)
                && hospitalization.IsHospitalized()
                && (!hospitalization.m_state.m_dead)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (!(hospitalization.m_state.m_deliveredByAmbulance && hospitalization.m_state.m_oustideRoom));
        }

        /// <summary>
        /// Checks whether the doctor would plan any treatment now. Nothing is changed.
        /// </summary>
        public static bool IsPlanningNeeded(HospitalizationComponent hospitalization)
        {
            List<PlannedTreatmentState> planned = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates;
            List<PlannedTreatmentState> original = new List<PlannedTreatmentState>(planned);

            try
            {
                HospitalizedPatientTreatmentHelper.PlanAll(hospitalization);

                // transfer alone is not a reason for the visit
                return planned.Any(p => (!original.Contains(p)) && (p.m_treatment.Entry.TreatmentType != TreatmentType.HOSPITALIZATION));
            }
            finally
            {
                HospitalizedPatientTreatmentHelper.RestorePlanned(planned, original);
            }
        }

        /// <summary>
        /// Plans treatments of the patient. Called only by the doctor who is with the patient (<see cref="ProcedureScriptDoctorDiagnosis"/>).
        /// </summary>
        public static void PlanTreatments(HospitalizationComponent hospitalization)
        {
            List<PlannedTreatmentState> planned = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates;
            List<PlannedTreatmentState> original = new List<PlannedTreatmentState>(planned);

            HospitalizedPatientTreatmentHelper.PlanAll(hospitalization);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, doctor {hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity()?.Name ?? "NULL"} planned treatments '{string.Join(", ", planned.Where(p => !original.Contains(p)).Select(p => p.m_treatment.Entry.DatabaseID.ToString()).ToArray())}'");
        }

        public static void RestorePlanned(List<PlannedTreatmentState> planned, List<PlannedTreatmentState> original)
        {
            planned.Clear();
            planned.AddRange(original);
        }

        private static void PlanAll(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;

            if (hospitalization.m_state.m_dead || (patient.GetControlMode() != PatientControlMode.AI) || NurseAdmissionHelper.IsLeaving(patient))
            {
                return;
            }

            HospitalizedPatientTreatmentHelper.m_isPlanning = true;

            try
            {
                // the same conditions as in vanilla selection of the next step
                if (patient.GetWorstKnownHazard() == SymptomHazard.High)
                {
                    procedureComponent.PlanAllTreatments(patient.m_state.m_medicalCondition, true, true);
                }

                if (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry == null)
                {
                    return;
                }

                // already planned treatments (e.g. in the clinic) stay, only the missing ones are added
                // vanilla writes a warning to the log when the treatment of the main symptom is already planned
                if ((!patient.MainSymptomTreated())
                    && (!procedureComponent.HasPlannedTreatmentForSymptom(patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry.GetMainSymptom())))
                {
                    procedureComponent.PlanAllTreatments(patient.m_state.m_medicalCondition, true, false);
                }

                foreach (GameDBTreatment treatment in HospitalizedPatientTreatmentHelper.GetTreatmentsOfUntreatedSymptoms(hospitalization))
                {
                    queue.AddPlannedTreatment(treatment);
                }
            }
            finally
            {
                HospitalizedPatientTreatmentHelper.m_isPlanning = false;
            }
        }

        /// <summary>
        /// Gets prescriptions and treatments at the bed for known symptoms of the diagnosed patient, which are not treated yet.
        /// Vanilla releases the patient from observation as soon as the main symptom is treated, without treatment of other symptoms.
        /// Only treatments which some doctor in on-call room can do are used, otherwise the patient would never be released.
        /// </summary>
        private static List<GameDBTreatment> GetTreatmentsOfUntreatedSymptoms(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            ProcedureQueue queue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;
            GameDBMedicalCondition diagnosis = medicalCondition.m_diagnosedMedicalCondition.Entry;
            Entity doctor = patient.m_state.m_doctor.GetEntity();

            if ((diagnosis?.Treatments == null) || (doctor == null))
            {
                return new List<GameDBTreatment>();
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());
            GameDBSymptom mainSymptom = diagnosis.GetMainSymptom();
            List<GameDBTreatment> planned = new List<GameDBTreatment>();

            foreach (Symptom symptom in medicalCondition.m_symptoms)
            {
                GameDBSymptom entry = symptom.m_symptom.Entry;

                if ((entry?.Treatments == null)
                    || (!symptom.m_active)
                    || ((entry != mainSymptom) && (symptom.m_hidden || (!symptom.m_spawned))))
                {
                    continue;
                }

                List<GameDBTreatment> treatments = entry.Treatments.Select(t => t.Entry).Where(t => t != null).ToList();

                if (treatments.Any(t => planned.Contains(t) || queue.HasPlannedTreatment(t) || queue.HasActiveTreatment(t) || queue.HasFinishedTreatment(t)))
                {
                    // already treated or planned
                    continue;
                }

                // in the order of the diagnosis as in vanilla
                GameDBTreatment treatment = diagnosis.Treatments
                    .Select(t => t.Entry)
                    .FirstOrDefault(t => treatments.Contains(t) && HospitalizedPatientTreatmentHelper.CanBeDone(hospitalization, doctor, room, t));

                if (treatment != null)
                {
                    planned.Add(treatment);
                }
            }

            return planned;
        }

        /// <summary>
        /// Checks whether any planned treatment is a prescription or treatment at the bed, which the assigned doctor (or another one who can be assigned) can do.
        /// </summary>
        public static bool HasPossiblePlannedTreatment(HospitalizationComponent hospitalization)
        {
            Entity doctor = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity();
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());

            return (doctor != null)
                && hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates
                    .Select(p => p.m_treatment.Entry)
                    .Any(t => (t.TreatmentType != TreatmentType.HOSPITALIZATION) && HospitalizedPatientTreatmentHelper.CanBeDone(hospitalization, doctor, room, t));
        }

        /// <summary>
        /// Checks whether the prescription or treatment at the bed can be done by the assigned doctor, or by another one who can be assigned.
        /// </summary>
        private static bool CanBeDone(HospitalizationComponent hospitalization, Entity doctor, Room room, GameDBTreatment treatment)
        {
            if (!HospitalizedPatientTreatmentHelper.IsAllowed(treatment, hospitalization.GetHospitalizationTreatment()))
            {
                return false;
            }

            Entity qualifiedDoctor = (OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>()) && HospitalizedPatientTreatmentHelper.IsQualified(doctor, treatment))
                ? doctor
                : HospitalizedPatientDoctorHelper.FindOtherDoctor(hospitalization, d => HospitalizedPatientTreatmentHelper.IsQualified(d, treatment));

            return (qualifiedDoctor != null) && HospitalizedPatientTreatmentHelper.CanBeDoneInRoom(hospitalization, qualifiedDoctor, room, treatment);
        }

        /// <summary>
        /// Checks whether the main symptom (when the diagnosis is known) or any known symptom with high hazard is not treated yet
        /// and can be treated in the room of trauma center by some doctor in the current shift.
        /// </summary>
        public static bool HasPossibleTreatmentInTraumaCenter(HospitalizationComponent hospitalization, Room room)
        {
            MedicalCondition medicalCondition = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition;
            ProcedureQueue queue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;
            GameDBSymptom mainSymptom = medicalCondition.m_diagnosedMedicalCondition.Entry?.GetMainSymptom();
            GameDBTreatment traumaCenter = Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma);

            return medicalCondition.m_symptoms
                .Where(s => s.m_active
                    && (s.m_symptom.Entry?.Treatments != null)
                    && ((s.m_symptom.Entry == mainSymptom)
                        || (s.m_spawned && (!s.m_hidden) && (s.m_symptom.Entry.Hazard == SymptomHazard.High))))
                .Select(s => s.m_symptom.Entry.Treatments.Select(t => t.Entry).Where(t => t != null).ToList())
                .Where(treatments => !treatments.Any(t => queue.HasActiveTreatment(t) || queue.HasFinishedTreatment(t)))
                .SelectMany(treatments => treatments)
                .Any(t =>
                {
                    if ((t.TreatmentType == TreatmentType.HOSPITALIZATION) || (!HospitalizedPatientTreatmentHelper.IsAllowed(t, traumaCenter)))
                    {
                        return false;
                    }

                    Entity doctor = HospitalizedPatientDoctorHelper.FindTraumaCenterDoctor(d => HospitalizedPatientTreatmentHelper.IsQualified(d, t));

                    return (doctor != null) && HospitalizedPatientTreatmentHelper.CanBeDoneInRoom(hospitalization, doctor, room, t);
                });
        }

        /// <summary>
        /// Checks whether the place of hospitalization is good enough for the treatment.
        /// </summary>
        private static bool IsAllowed(GameDBTreatment treatment, GameDBTreatment place)
        {
            GameDBTreatment requiredHospitalization = treatment.HospitalizationTreatmentRef?.Entry;

            return (requiredHospitalization == null)
                || treatment.AllowedWithAnyHospitalization
                || (place.Procedure.HospitalizationLevel >= requiredHospitalization.Procedure.HospitalizationLevel);
        }

        private static bool CanBeDoneInRoom(HospitalizationComponent hospitalization, Entity qualifiedDoctor, Room room, GameDBTreatment treatment)
        {
            if (HospitalizedPatientTreatmentHelper.IsPrescription(treatment))
            {
                return true;
            }

            // equipment has to exist in the room, it can be used by somebody else now
            return HospitalizedPatientTreatmentHelper.IsBedTreatment(treatment, room)
                && ProcedureScene.IsProcedureAvailable(hospitalization.m_entity.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                    treatment.Procedure, hospitalization.m_entity, qualifiedDoctor, null, null, AccessRights.PATIENT_PROCEDURE, room, EquipmentListRules.ANY));
        }

        /// <summary>
        /// Cancels planned examinations of the treated patient, otherwise the patient would never be released.
        /// Only the ones which can uncover hidden symptoms at the bed stay, see <see cref="HospitalizedPatientExaminationHelper.IsForHiddenSymptom"/>.
        /// </summary>
        public static void CancelExaminationsOfTreatedPatient(HospitalizationComponent hospitalization)
        {
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            List<PlannedExaminationState> planned = procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates;

            if (hospitalization.m_state.m_dead
                || (patient.GetControlMode() != PatientControlMode.AI)
                || (planned.Count == 0)
                || procedureComponent.IsBusy()
                || (procedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null)
                || (!patient.HasBeenTreated()))
            {
                return;
            }

            List<PlannedExaminationState> cancelled = planned
                .Where(p => !HospitalizedPatientExaminationHelper.IsForHiddenSymptom(hospitalization, p.m_examination.Entry))
                .ToList();

            if (cancelled.Count == 0)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, already treated, cancelled examinations '{string.Join(", ", cancelled.Select(p => p.m_examination.Entry.DatabaseID.ToString()).ToArray())}'");

            planned.RemoveAll(p => cancelled.Contains(p));
        }

        /// <summary>
        /// Checks whether own desk of the doctor exists and nobody else sits there (e.g. studying).
        /// </summary>
        public static bool IsOwnDeskFree(Entity doctor)
        {
            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();
            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();
            Entity deskUser = desk?.User;
            Entity chairUser = employeeComponent.GetWorkChair()?.User;

            return (desk != null)
                && ((deskUser == null) || (deskUser == doctor))
                && ((chairUser == null) || (chairUser == doctor));
        }

        private static bool TryToStartTreatment(HospitalizationComponent hospitalization, Entity doctor, Room room, int index)
        {
            Entity patient = hospitalization.m_entity;
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            List<PlannedTreatmentState> planned = procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates;
            GameDBTreatment treatment = planned[index].m_treatment.Entry;
            bool isPrescription = HospitalizedPatientTreatmentHelper.IsPrescription(treatment);

            if ((treatment.TreatmentType == TreatmentType.RECEIPT)
                && (!HospitalizedPatientTreatmentHelper.IsOwnDeskFree(doctor))
                && (WorkstationHelper.FindFreeMobileWorkstation(doctor, room) == null))
            {
                return false;
            }

            // computer for prescription is selected when the script starts, see ProcedureScriptTreatmentReceiptPatch
            ProcedureScene scene = ProcedureSceneFactory.CreateProcedureScene(
                treatment.Procedure, patient, doctor, null, null, AccessRights.PATIENT_PROCEDURE, room, ProcedureSceneType.INSTANTIATION,
                isPrescription ? EquipmentListRules.IGNORE : EquipmentListRules.ONLY_FREE);

            if (scene.m_availability != ProcedureSceneAvailability.AVAILABLE)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, starting treatment {treatment.DatabaseID} of {patient.Name}, {PatientOrderHelper.Describe(patient)}");

            // vanilla methods do not set the room when the doctor is known
            if (!isPrescription)
            {
                scene.m_room = room;
            }

            patient.GetComponent<SpeechComponent>().HideBubble();
            patient.GetComponent<BehaviorPatient>().m_state.m_waitingForPlayer = false;

            // prescription script reads the active treatment
            procedureComponent.SwitchToNextTreatment(index);
            if (index > 0)
            {
                planned[index - 1].m_skipped = true;
            }

            ProcedureScript script = LopitalEntityFactory.InstantiateProcedureScript(treatment.Procedure);
            script.Init(200U);
            script.m_stateData.m_procedureScene = scene;
            script.m_stateData.m_treatment = treatment;
            procedureComponent.m_state.m_currentProcedureScript = script;
            script.SetOwnerOfEquipment();
            script.SetPatientToStaff();

            try
            {
                script.Activate();
            }
            catch (Exception ex)
            {
                // the same as in vanilla, the patient continues with the next step and the doctor is released
                Debug.LogError(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor.Name}, treatment {treatment.DatabaseID} of {patient.Name} failed", ex);

                script.SwitchState(ProcedureScriptTreatmentProcedure.STATE_IDLE);
                script.SendMessage(doctor, new Message(Messages.DOCTOR_FINISHED_PROCEDURE));
            }

            hospitalization.SwitchState(HospitalizationState.BeingTreated);
            return true;
        }

        /// <summary>
        /// Checks whether the treatment is a prescription (written at a computer) or a recommendation (said at the bed). No equipment of the room is needed.
        /// </summary>
        private static bool IsPrescription(GameDBTreatment treatment)
        {
            return (treatment.TreatmentType == TreatmentType.RECEIPT) || (treatment.TreatmentType == TreatmentType.PRESCRIPTION);
        }

        /// <summary>
        /// Checks whether one doctor can do the treatment at the patient's bed. Free equipment is checked at the start.
        /// </summary>
        private static bool IsBedTreatment(GameDBTreatment treatment, Room room)
        {
            GameDBProcedure procedure = treatment.Procedure;

            return (room != null)
                && (treatment.TreatmentType != TreatmentType.HOSPITALIZATION)
                && (treatment.TreatmentType != TreatmentType.SURGERY)
                && (procedure.ProcedureScript == nameof(ProcedureScriptTreatmentProcedure))
                && (procedure.StaffSelectionRules != StaffSelectionRules.DEFAULT_ROOMS)
                && (procedure.RequiredEquipment != null)
                && (procedure.RequiredEquipment.Length >= 2)
                && ((procedure.RequiredNurseQualifications == null) || (procedure.RequiredNurseQualifications.Length == 0))
                && (procedure.RequiredStatLabQualificationRef == null)
                && (procedure.DetachedDepartmentRef == null)
                && ((procedure.RequiredRoomTags == null) || (!procedure.RequiredRoomTags.Contains(Tags.Vanilla.OperatingRoom)));
        }

        private static bool IsQualified(Entity doctor, GameDBTreatment treatment)
        {
            return HospitalizedPatientTreatmentHelper.IsQualified(doctor, treatment.Procedure);
        }

        /// <summary>
        /// Checks whether the doctor has the skill for the treatment or examination.
        /// </summary>
        public static bool IsQualified(Entity doctor, GameDBProcedure procedure)
        {
            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();

            return (procedure.RequiredDoctorQualifications != null)
                && employeeComponent.HasAnySkill(procedure.RequiredDoctorQualifications)
                && ((procedure.RequiredSkillsToPrescribe == null) || employeeComponent.HasAnySkill(procedure.RequiredSkillsToPrescribe));
        }

        /// <summary>
        /// Checks whether the patient should wait a moment for the planned treatment, examination or diagnosis before eating or getting up, because the assigned doctor
        /// is just finishing the visit or starts to walk away. The time is limited, the treatment can be blocked by something else (e.g. equipment).
        /// </summary>
        public static bool ShouldPostponeNeeds(HospitalizationComponent hospitalization)
        {
            Entity doctor = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity();
            EmployeeComponent employeeComponent = doctor?.GetComponent<EmployeeComponent>();
            DoctorState? doctorState = doctor?.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState;

            if ((hospitalization.m_state.m_timeInState > HospitalizedPatientTreatmentHelper.NeedsDelaySeconds)
                || ((doctorState != DoctorState.Idle) && (doctorState != DoctorState.GoingToWorkPlace))
                || (!OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent))
                || (employeeComponent.m_state.m_shift != DayTime.Instance.GetShift())
                || NeedsHelper.HasCriticalNeedOrBreak(doctor))
            {
                return false;
            }

            return HospitalizedPatientTreatmentHelper.HasPlannedTreatmentForDoctor(hospitalization, doctor)
                || HospitalizedPatientExaminationHelper.HasPossiblePlannedExamination(hospitalization, doctor)
                // e.g. symptoms are clear after the last examination
                || HospitalizedPatientDiagnosisHelper.IsVisitNeeded(hospitalization);
        }

        /// <summary>
        /// Checks whether any planned treatment is a prescription or treatment at the bed, for which the doctor has the skill.
        /// </summary>
        public static bool HasPlannedTreatmentForDoctor(HospitalizationComponent hospitalization, Entity doctor)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());

            return hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates
                .Select(p => p.m_treatment.Entry)
                .Any(t => (HospitalizedPatientTreatmentHelper.IsPrescription(t) || HospitalizedPatientTreatmentHelper.IsBedTreatment(t, room))
                    && HospitalizedPatientTreatmentHelper.IsQualified(doctor, t));
        }

        // real time, about 2 game minutes; the patient tries to start the treatment at least every 0.9 s
        private const float NeedsDelaySeconds = 5f;

        /// <summary>
        /// Checks whether the doctor can start the treatment or diagnosis now: idle in on-call room or on the way there,
        /// so the doctor continues with the next patient or treatment without return to the workplace.
        /// </summary>
        /// <param name="isCollapse">The work is help for a collapsed patient, which interrupts more activities (see <see cref="ConsultantActivityHelper.CanBeInterruptedByCollapse"/>).</param>
        public static bool IsAvailable(Entity doctor, bool isCollapse = false)
        {
            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();
            BehaviorDoctor behaviorDoctor = doctor.GetComponent<BehaviorDoctor>();

            return (OnCallRoomHelper.IsGoingToWorkplace(doctor)
                    || ((behaviorDoctor.m_state.m_doctorState == DoctorState.Idle)
                        && (isCollapse
                            ? ConsultantActivityHelper.CanBeInterruptedByCollapse(doctor)
                            : ((!doctor.GetComponent<WalkComponent>().IsBusy())
                                && ((!ConsultantActivityHelper.IsActive(doctor)) || ConsultantActivityHelper.CanBeInterrupted(doctor))))))
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!behaviorDoctor.GetReserved())
                && (!doctor.GetComponent<ProcedureComponent>().IsBusy())
                // for collapse it is checked above
                && (isCollapse || (!doctor.GetComponent<UseComponent>().IsBusy()))
                && (!ConsultantActivityHelper.IsNeededAtDesk(doctor))
                && (!NeedsHelper.HasCriticalNeedOrBreak(doctor));
        }
    }
}
