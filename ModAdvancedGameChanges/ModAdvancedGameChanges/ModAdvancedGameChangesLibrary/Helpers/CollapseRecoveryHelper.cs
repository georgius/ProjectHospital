using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Next steps of the patient controlled by the hospital, who survived heart failure and was resuscitated in bed (<see cref="CollapseResuscitationHelper"/>).
    /// The patient is stable and stays in the bed. He/she is transported to trauma center only when a treatment or an examination is possible there,
    /// then the same rules as for other patients in trauma center are used (<see cref="TraumaCenterHelper"/>), without another stabilization.
    /// Patient without possible treatment is taken to another hospital after the maximum time of his/her place (<see cref="ObservationHelper.UpdateStay"/>, vanilla limit elsewhere).
    /// </summary>
    /// <remarks>
    /// The transport is marked by <see cref="HospitalizationComponentPersistentData.m_icuStabilization"/>, which is saved and never used for trauma center by the game.
    /// </remarks>
    public static class CollapseRecoveryHelper
    {
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            float time = hospitalization.m_state.m_timeInState;

            // the check is slow, once in a second is enough
            if (((int)time == (int)(time + deltaTime)) || (!CollapseRecoveryHelper.IsWaiting(hospitalization)))
            {
                return;
            }

            Entity patient = hospitalization.m_entity;
            TileObject bed = CollapseTransportHelper.FindBed(hospitalization);
            string reason = (bed == null) ? "no free place" : CollapseRecoveryHelper.GetReason(hospitalization, bed);

            CollapseRecoveryHelper.LogDecision(hospitalization, reason ?? "no possible treatment or examination, stays in bed");

            // collapsed patients are always first, also when this one has the same priority
            if ((bed == null) || (reason == null) || PatientOrderHelper.IsNeededByOther(null, bed))
            {
                m_plans.Remove(patient.GetEntityID());
                return;
            }

            CollapseRecoveryHelper.SetPlanned(patient);

            CollapseRecoveryHelper.TryToStartTransport(hospitalization, bed, reason);
        }

        /// <summary>
        /// Checks whether the patient waits only for a nurse who transports him/her to trauma center, so the admission in the current place makes no sense.
        /// When the transport does not start for a long time (e.g. nobody has the role or there is no stretcher), the patient is admitted.
        /// </summary>
        public static bool IsTransportPlanned(Entity patient)
        {
            double now = CollapseRecoveryHelper.GetNow();
            Plan plan;

            return m_plans.TryGetValue(patient.GetEntityID(), out plan)
                && (!CollapseRecoveryHelper.IsExpired(plan, now))
                && ((now - plan.Created) < DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.CollapseTransportMaximumWaitMinutes() / 60f));
        }

        /// <summary>
        /// Checks whether the stable patient is on the way to trauma center.
        /// </summary>
        public static bool IsTransported(HospitalizationComponent hospitalization)
        {
            return (hospitalization.m_state.m_hospitalizationState == HospitalizationState.BeingTransportedBackToRoom)
                && hospitalization.m_state.m_icuStabilization
                && TraumaStabilizationHelper.IsInTraumaCenter(hospitalization);
        }

        /// <summary>
        /// Same as vanilla <see cref="HospitalizationComponent.UpdateStateBeingTransportedBackToRoom"/>, but the patient is not stabilized after the arrival.
        /// </summary>
        public static void UpdateTransport(HospitalizationComponent hospitalization)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>());

            if (room != null)
            {
                room.m_roomPersistentData.m_currentLyingPatient = hospitalization.m_entity;
            }

            if (!hospitalization.m_entity.GetComponent<StretcherComponent>().IsIdle())
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, arrived to trauma center, already stable");

            hospitalization.GetMonitored();
            hospitalization.m_state.m_oustideRoom = false;
            hospitalization.m_state.m_waitingForBedReported = false;
            hospitalization.m_state.m_visitedEmergency = true;
            hospitalization.m_state.m_icuStabilization = false;
            hospitalization.m_state.m_traumaStabilization = false;
            hospitalization.SwitchState(HospitalizationState.InBed);
        }

        /// <summary>
        /// Checks whether the patient was resuscitated, is not treated yet and nobody works with him/her.
        /// </summary>
        private static bool IsWaiting(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();

            if ((!hospitalization.IsHospitalized())
                || hospitalization.m_state.m_dead
                || hospitalization.m_state.m_oustideRoom
                || patient.m_state.m_deathTriggered
                || (patient.GetControlMode() != PatientControlMode.AI)
                || (patient.m_state.m_medicalCondition == null)
                // the next collapse is solved first
                || (patient.m_state.m_collapseProcedure != null)
                || (patient.m_state.m_collapseSymptom != null)
                || (!procedureComponent.m_state.m_procedureQueue.HasFinishedTreatment(Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.Defibrillation)))
                || TraumaStabilizationHelper.IsInTraumaCenter(hospitalization)
                || (hospitalization.m_state.m_hospitalizationTreatment.Entry == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare))
                || NurseAdmissionHelper.IsLeaving(patient)
                || patient.HasBeenTreated()
                || procedureComponent.IsBusy()
                || (procedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null))
            {
                return false;
            }

            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.BlockedByAmbiguousResults:
                case HospitalizationState.BlockedByNoTreatment:
                case HospitalizationState.NoHospitalization:
                    return (hospitalization.m_state.m_bed.GetEntity() != null) && hospitalization.IsInOwnBed();
                default:
                    return HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization);
            }
        }

        /// <summary>
        /// Gets what can be done in trauma center, <c>null</c> when nothing.
        /// </summary>
        private static string GetReason(HospitalizationComponent hospitalization, TileObject bed)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;
            Room room = MapScriptInterface.Instance.GetRoomAt(bed.m_state.m_position, bed.GetFloorIndex());

            if (HospitalizedPatientTreatmentHelper.HasPossibleTreatmentInTraumaCenter(hospitalization, room))
            {
                return "treatment is possible";
            }

            // when symptoms are clear, the assigned doctor states the diagnosis at the current bed
            return ((medicalCondition.m_diagnosedMedicalCondition.Entry == null)
                    && (!medicalCondition.IsClear())
                    && ((hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                        || (TraumaCenterHelper.FindExamination(patient, CollapseTransportHelper.GetEmergency()) != null)))
                ? "examination is possible"
                : null;
        }

        private static void TryToStartTransport(HospitalizationComponent hospitalization, TileObject bed, string reason)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            Department[] departments = new Department[] { behaviorPatient.GetDepartment(), CollapseTransportHelper.GetEmergency() }.Where(d => d != null).Distinct().ToArray();

            PatientOrderHelper.Add(patient, PatientWork.CollapseTransport,
                n => departments.Any(d => NurseAdmissionHelper.IsFromDepartment(n, d)) && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers));

            if (!PatientOrderHelper.IsReady(patient, PatientWork.CollapseTransport))
            {
                return;
            }

            Entity nurse = CollapseTransportHelper.FindNurse(hospitalization, null, departments, false);

            // patients in trauma center are not covered (vanilla)
            if ((nurse == null)
                || (!patient.GetComponent<StretcherComponent>().SetDestination(
                    bed, LyingState.UNCOVERED, StretcherUse.RETURN_STRETCHER, BedReservation.FREE_BED, nurse, MovementType.RUNNING, Vehicle.STRETCHER)))
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseTransport, departments.SelectMany(d => d.m_departmentPersistentData.m_nurses).Select(n => n.GetEntity()));
                return;
            }

            PatientOrderHelper.Remove(patient, PatientWork.CollapseTransport);
            m_plans.Remove(patient.GetEntityID());

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, resuscitated, {reason}, nurse {nurse.Name} transports the patient to trauma center");

            GameDBTreatment trauma = Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma);

            patient.GetComponent<SpeechComponent>().HideBubble();
            procedureComponent.CancelReservation();
            procedureComponent.CancelPlannedHospitalizations();
            hospitalization.StopMonitoring();

            // the patient can be blocked in the current place
            behaviorPatient.m_state.m_medicalCondition.m_ambiguous = false;
            hospitalization.m_state.m_unclearDepartmentReported = false;

            // the patient belongs to emergency from now
            hospitalization.SetHospitalized(trauma, null);
            hospitalization.m_state.m_elapsedHospitalizationTime = 0f;
            hospitalization.m_state.m_prescribedHospitalizationTime = trauma.DurationHours;
            procedureComponent.CancelImpossibleProcedures(trauma.Procedure.HospitalizationLevel);
            hospitalization.SwitchBed(bed);
            hospitalization.m_state.m_bedWaitingStatus = BedWaitingStatus.NONE;
            hospitalization.m_state.m_traumaStabilization = false;
            hospitalization.m_state.m_icuStabilization = true;
            hospitalization.SwitchState(HospitalizationState.BeingTransportedBackToRoom);
        }

        private static void SetPlanned(Entity patient)
        {
            double now = CollapseRecoveryHelper.GetNow();
            Plan plan;

            if ((!m_plans.TryGetValue(patient.GetEntityID(), out plan)) || CollapseRecoveryHelper.IsExpired(plan, now))
            {
                plan = new Plan() { Created = now };
                m_plans[patient.GetEntityID()] = plan;
            }

            plan.Repeated = now;
        }

        private static bool IsExpired(Plan plan, double now)
        {
            // time is lower after loading of another game
            return (plan.Repeated > now) || ((now - plan.Repeated) > PlanExpirationSeconds);
        }

        private static double GetNow()
        {
            return (DayTime.Instance.GetDay() * 24d + DayTime.Instance.GetDayTimeHours()) * DayTime.Instance.IngameTimeHoursToRealTimeSeconds(1f);
        }

        private sealed class Plan
        {
            public double Created;
            public double Repeated;
        }

        // real time seconds, the plan is repeated about once in a second
        private const double PlanExpirationSeconds = 3d;

        // planned transports by entity ID, not saved (planned again in a second)
        private static readonly Dictionary<uint, Plan> m_plans = new Dictionary<uint, Plan>();

        /// <summary>
        /// Writes to the log only when something changed.
        /// </summary>
        private static void LogDecision(HospitalizationComponent hospitalization, string text)
        {
            uint id = hospitalization.m_entity.GetEntityID();
            string lastText;

            if (CollapseRecoveryHelper.m_lastTexts.TryGetValue(id, out lastText) && (lastText == text))
            {
                return;
            }

            CollapseRecoveryHelper.m_lastTexts[id] = text;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, resuscitated, transport to trauma center: {text}");
        }

        // last logged text by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastTexts = new Dictionary<uint, string>();
    }
}
