using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Admission of patients who came to observation, ward or HDU: a free nurse from nurse station talks with the patient and writes the documentation
    /// (<see cref="ProcedureScriptNurseAdmission"/>), the doctor is assigned after it (<see cref="HospitalizedPatientDoctorHelper"/>).
    /// </summary>
    /// <remarks>
    /// Finished admission is saved as satisfaction modifier <see cref="SatisfationModifiers.Mod.PatientAdmitted"/>,
    /// it is removed when the place of hospitalization changes.
    /// </remarks>
    public static class NurseAdmissionHelper
    {
        /// <summary>
        /// Checks whether the hospitalized patient still has to be admitted by a nurse (also when the admission is already running).
        /// </summary>
        public static bool IsNeeded(HospitalizationComponent hospitalization)
        {
            GameDBTreatment treatment = hospitalization.m_state.m_hospitalizationTreatment.Entry;

            if ((treatment == null) || hospitalization.m_state.m_dead
                || ((treatment != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationObservation))
                    && (treatment != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationNormal))
                    && (treatment != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationHighPriority))))
            {
                return false;
            }

            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.BlockedByAmbiguousResults:
                case HospitalizationState.BlockedByNoTreatment:
                case HospitalizationState.NoHospitalization:
                case HospitalizationState.UnclearDiagnose:
                case HospitalizationState.WaitingToBeReleased:
                    // the nurse does not come in these states, the doctor must not wait for her/him
                    return false;
                default:
                    return !hospitalization.m_entity.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Mod.PatientAdmitted);
            }
        }

        /// <summary>
        /// Starts the admission of the patient lying in bed, when a nurse is free.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            if (hospitalization.m_state.m_hospitalizationState == HospitalizationState.OverridenByNurseCheckUp)
            {
                NurseAdmissionHelper.ReleaseAbandonedPatient(hospitalization);
                return;
            }

            if (!NurseAdmissionHelper.IsWaiting(hospitalization))
            {
                return;
            }

            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            Department department = patient.GetDepartment();
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.NurseAdmission);

            if (procedure == null)
            {
                return;
            }

            PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.NurseAdmission, n => NurseAdmissionHelper.IsFromDepartment(n, department) && NurseAdmissionHelper.IsAvailable(n));

            Entity nurse = PatientOrderHelper.IsReady(hospitalization.m_entity, PatientWork.NurseAdmission)
                ? NurseAdmissionHelper.FindNurse(department, n => hospitalization.m_state.m_bed.GetEntity(), n => !PatientOrderHelper.IsNeededByOther(hospitalization.m_entity, n))
                : null;

            if (nurse == null)
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, {PatientOrderHelper.Describe(hospitalization.m_entity)}, admission by nurse {nurse.Name}");

            PatientOrderHelper.Remove(hospitalization.m_entity, PatientWork.NurseAdmission);

            ProcedureComponent procedureComponent = nurse.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, nurse, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptNurseAdmission).Reserve(hospitalization.m_entity);
        }

        public static bool IsFromDepartment(Entity employee, Department department)
        {
            return employee.GetComponent<EmployeeComponent>()?.m_state.m_department.GetEntity() == department;
        }

        /// <summary>
        /// Checks whether any patient of the department waits for a nurse and the admission is not running yet.
        /// </summary>
        public static bool IsAnyPatientWaiting(Department department)
        {
            return department.m_departmentPersistentData.m_patients
                .Select(p => p.GetEntity()?.GetComponent<HospitalizationComponent>())
                .Any(h => (h != null) && NurseAdmissionHelper.IsWaiting(h));
        }

        /// <summary>
        /// Checks whether any nurse of nurse station is free for admission.
        /// </summary>
        public static bool IsAnyNurseAvailable(Department department)
        {
            return department.m_departmentPersistentData.m_nurses.Any(n => NurseAdmissionHelper.IsAvailable(n.GetEntity()));
        }

        /// <summary>
        /// Checks whether the patient lies in bed and the admission can start.
        /// </summary>
        private static bool IsWaiting(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            // the game checks the patient (broken bed, death, transfer, ...) at least once before the nurse is called, there is no time in the state until then
            return hospitalization.IsFree()
                && (hospitalization.m_state.m_timeInState > 0f)
                && NurseAdmissionHelper.IsNeeded(hospitalization)
                && (!NurseAdmissionHelper.IsLeaving(patient))
                && (!CollapseRecoveryHelper.IsTransportPlanned(hospitalization.m_entity))
                && (patient.GetDepartment() != null)
                && (hospitalization.m_state.m_bed.GetEntity() != null)
                && hospitalization.IsInOwnBed()
                && (!hospitalization.m_entity.GetComponent<ProcedureComponent>().IsBusy())
                && (NurseAdmissionHelper.GetAdmission(hospitalization.m_entity) == null);
        }

        /// <summary>
        /// Marks the patient as admitted, the doctor is assigned in the next update of the patient.
        /// </summary>
        public static void SetFinished(Entity patient)
        {
            patient.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Mod.PatientAdmitted);
        }

        /// <summary>
        /// The patient has to be admitted again.
        /// </summary>
        public static void Reset(HospitalizationComponent hospitalization)
        {
            MoodComponent moodComponent = hospitalization.m_entity.GetComponent<MoodComponent>();

            if (moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.PatientAdmitted))
            {
                moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.PatientAdmitted);
            }
        }

        /// <summary>
        /// Checks whether the patient dies or is leaving, so the admission makes no sense.
        /// </summary>
        public static bool IsLeaving(BehaviorPatient patient)
        {
            return patient.m_state.m_sentAway || patient.m_state.m_sentHome || patient.m_state.m_deathTriggered;
        }

        /// <summary>
        /// Gets the status of the patient who is not admitted yet, <c>null</c> for other patients.
        /// </summary>
        public static string GetStatusText(BehaviorPatient patient)
        {
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            if (((!hospitalization.IsFree()) && (hospitalization.m_state.m_hospitalizationState != HospitalizationState.OverridenByNurseCheckUp))
                || NurseAdmissionHelper.IsLeaving(patient)
                || (!NurseAdmissionHelper.IsNeeded(hospitalization)))
            {
                return null;
            }

            ProcedureScriptNurseAdmission admission = NurseAdmissionHelper.GetAdmission(patient.m_entity);

            string status = ((admission == null) || admission.IsGoingToPatient())
                ? Localizations.Mod.AGC_PATIENT_STATE_NURSE_ADMISSION_WAITING
                : (admission.IsTalking()
                    ? Localizations.Mod.AGC_PATIENT_STATE_NURSE_ADMISSION_TALKING
                    : Localizations.Mod.AGC_PATIENT_STATE_NURSE_ADMISSION_DOCUMENTATION);

            return StringTable.GetInstance().GetLocalizedText(status, new string[0]);
        }

        private static ProcedureScriptNurseAdmission GetAdmission(Entity patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptNurseAdmission>()
                .FirstOrDefault(a => (!a.IsIdle()) && (a.GetPatient() == patient));
        }

        /// <summary>
        /// Finds the closest free nurse of nurse station. When more are equally close, the one with the lowest level (virtual levels included), then with the lowest experience, then a random one.
        /// </summary>
        /// <param name="getTarget">Gets the object to which the nurse has to go first.</param>
        /// <param name="condition">Additional condition for the nurse, not required.</param>
        public static Entity FindNurse(Department department, Func<Entity, TileObject> getTarget, Func<Entity, bool> condition = null)
        {
            List<Entity> nurses = department.m_departmentPersistentData.m_nurses
                .Select(n => n.GetEntity())
                .Where(n => NurseAdmissionHelper.IsAvailable(n) && ((condition == null) || condition(n)))
                .ToList();

            if (nurses.Count == 0)
            {
                return null;
            }

            int candidates = nurses.Count;
            nurses = WorkstationHelper.SelectClosest(nurses, getTarget);

            Dictionary<Entity, int> levels = nurses.ToDictionary(n => n, n => ExamLevelHelper.GetExamLevel(n.GetComponent<EmployeeComponent>()));
            int level = levels.Values.Min();
            nurses = nurses.Where(n => levels[n] == level).ToList();

            int points = nurses.Min(n => n.GetComponent<EmployeeComponent>().m_state.m_points);
            nurses = nurses.Where(n => n.GetComponent<EmployeeComponent>().m_state.m_points == points).ToList();

            Entity nurse = nurses[UnityEngine.Random.Range(0, nurses.Count)];

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"selected nurse {nurse.Name}, level {level.ToString(CultureInfo.InvariantCulture)}, experience {points.ToString(CultureInfo.InvariantCulture)}, candidates {candidates.ToString(CultureInfo.InvariantCulture)}");

            return nurse;
        }

        /// <summary>
        /// Checks if the nurse of nurse station is on the way to the workplace, or is idle and can leave the current idle activity. Checking of supplies is finished first.
        /// </summary>
        /// <param name="role">Role required for the work.</param>
        /// <param name="isCollapse">The work is help for a collapsed patient, which interrupts also checking of supplies (see <see cref="ConsultantActivityHelper.CanBeInterruptedByCollapse"/>).</param>
        public static bool IsAvailable(Entity nurse, string role = EmployeeRoles.Vanilla.PatientCare, bool isCollapse = false)
        {
            EmployeeComponent employeeComponent = nurse?.GetComponent<EmployeeComponent>();
            BehaviorNurse behaviorNurse = nurse?.GetComponent<BehaviorNurse>();

            return (employeeComponent != null)
                && (behaviorNurse != null)
                && (((behaviorNurse.m_state.m_nurseState == NurseState.Idle)
                        && (!nurse.GetComponent<WalkComponent>().IsBusy())
                        && OnCallRoomHelper.IsFreeInAnyRoom(behaviorNurse))
                    // walking nurse is never free for IsFree
                    || ((OnCallRoomHelper.IsGoingToWorkplace(nurse)
                            || (isCollapse
                                && (behaviorNurse.m_state.m_nurseState == NurseState.Idle)
                                && ConsultantActivityHelper.CanBeInterruptedByCollapse(nurse)))
                        && (behaviorNurse.CurrentPatient == null)
                        && (!behaviorNurse.GetReserved())
                        && (!NeedsHelper.HasCriticalNeedOrBreak(nurse))))
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!employeeComponent.IsFired())
                && OnCallRoomHelper.IsNurseInNursesStation(employeeComponent)
                && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(role))
                && (!employeeComponent.ShouldGoToTraining())
                && (!nurse.GetComponent<ProcedureComponent>().IsBusy())
                && (isCollapse || (!ConsultantActivityHelper.IsActive(nurse)) || ConsultantActivityHelper.CanBeInterrupted(nurse));
        }

        /// <summary>
        /// Vanilla releases the patient when the nurse is free, but nurses in nurse stations are never free for vanilla code (see <see cref="OnCallRoomHelper"/>).
        /// </summary>
        private static void ReleaseAbandonedPatient(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            Entity nurse = patient.m_state.m_nurse.GetEntity();

            if ((nurse != null) && (!nurse.GetComponent<ProcedureComponent>().IsBusy()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, nurse {nurse.Name} does not care about the patient, released");

                patient.m_state.m_nurse = null;
                hospitalization.SwitchState(HospitalizationState.InBed);
            }
        }
    }
}
