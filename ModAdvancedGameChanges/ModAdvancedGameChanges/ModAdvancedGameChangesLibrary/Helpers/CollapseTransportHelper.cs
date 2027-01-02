using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Transport of the hospitalized patient after low or medium collapse, when its reason is identified (<see cref="CollapseIdentificationHelper"/>):
    /// a free nurse with a stretcher takes the patient to a free place in trauma center. When it is not possible in the maximum time, ambulance takes the patient to another hospital.
    /// A doctor and nurse for the stabilization are called in the moment when the place is reserved (<see cref="TraumaStabilizationHelper"/>). When they are not free,
    /// the transport starts without them and they are searched during the transport and after the arrival, in the same maximum time. The nurse with the stretcher can help with the stabilization too.
    /// </summary>
    /// <remarks>
    /// High collapse (heart failure) is solved in place, see <see cref="CollapseResuscitationHelper"/>.
    /// The time is <see cref="HospitalizationComponentPersistentData.m_timeInState"/>, which starts again after the identification and after the reservation of the place, and is saved.
    /// </remarks>
    public static class CollapseTransportHelper
    {
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            if (CollapseTransportHelper.IsTransported(hospitalization))
            {
                CollapseTransportHelper.CallStaffDuringTransport(hospitalization, deltaTime);
                return;
            }

            if (!CollapseHelper.IsCollapsedWithoutHelp(hospitalization))
            {
                return;
            }

            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if (behaviorPatient.m_state.m_sentAway)
            {
                // decided by the player, or the department was closed
                CollapseTransportHelper.CallAmbulance(hospitalization);
                return;
            }

            float time = hospitalization.m_state.m_timeInState;

            // search of the way is slow, once in a second is enough
            if (((int)time == (int)(time + deltaTime))
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || (behaviorPatient.m_state.m_collapseProcedure.Entry == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh))
                || (CollapseIdentificationHelper.GetHiddenReason(patient) != null))
            {
                return;
            }

            if (hospitalization.m_state.m_hospitalizationTreatment.Entry == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare))
            {
                // no transport is needed; the patient stays collapsed
                return;
            }

            if (TraumaStabilizationHelper.IsInTraumaCenter(hospitalization)
                // transported (the doctor and nurse can be already called), or collapsed there
                ? TraumaStabilizationHelper.TryToCall(hospitalization)
                : CollapseTransportHelper.TryToStartTransport(hospitalization))
            {
                return;
            }

            if (time >= DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.CollapseTransportMaximumWaitMinutes() / 60f))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no help in trauma center in {Tweakable.Mod.CollapseTransportMaximumWaitMinutes().ToString(CultureInfo.InvariantCulture)} minutes, free place {CollapseTransportHelper.FindBed(hospitalization) != null}, free nurse with stretcher {CollapseTransportHelper.FindNurse(hospitalization, null, CollapseTransportHelper.GetNurseDepartments(hospitalization), true) != null}, free doctor {CollapseTransportHelper.FindStabilizationDoctor(hospitalization) != null}, free nurses for stabilization {CollapseTransportHelper.FindStabilizationNurses(hospitalization).Count.ToString(CultureInfo.InvariantCulture)}");

                CollapseTransportHelper.TakeToAnotherHospital(hospitalization);
            }
        }

        /// <summary>
        /// Nobody can help the collapsed patient in the maximum time.
        /// </summary>
        public static void TakeToAnotherHospital(HospitalizationComponent hospitalization)
        {
            NotificationManager.GetInstance().AddMessage(
                hospitalization.m_entity, Notifications.Vanilla.NOTIF_COLLAPSE_TAKEN_AWAY, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

            hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_sentAway = true;
            CollapseTransportHelper.CallAmbulance(hospitalization);
        }

        /// <summary>
        /// Checks whether the nurse is transporting the collapsed patient to trauma center. The mark of collapse is kept (and saved) during the transport.
        /// </summary>
        public static bool IsTransported(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            return (hospitalization.m_state.m_hospitalizationState == HospitalizationState.BeingTransportedBackToRoom)
                && (hospitalization.m_state.m_hospitalizationTreatment.Entry == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma))
                && (patient.m_state.m_collapseProcedure != null)
                // the mark alone can come from a new symptom of a patient who did not collapse yet
                && (patient.m_state.m_collapseCount > 0)
                && (!CollapseRecoveryHelper.IsTransported(hospitalization));
        }

        /// <summary>
        /// Same as vanilla <see cref="HospitalizationComponent.UpdateStateBeingTransportedBackToRoom"/>, but there is no stabilization
        /// by the vanilla script and the patient is collapsed again after the arrival, until the called doctor and nurse start the stabilization.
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

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, arrived to trauma center, doctor and nurse called {TraumaStabilizationHelper.IsRunning(hospitalization.m_entity)}");

            hospitalization.GetMonitored();
            hospitalization.m_state.m_oustideRoom = false;
            hospitalization.m_state.m_waitingForBedReported = false;
            hospitalization.m_state.m_visitedEmergency = true;

            // the doctor and nurse are searched from the reservation of the place, the time continues
            float time = hospitalization.m_state.m_timeInState;
            hospitalization.SwitchState(HospitalizationState.CollapsingInBed);
            hospitalization.m_state.m_timeInState = time;
        }

        /// <summary>
        /// Calls the doctor and nurse who were not free when the transport started.
        /// </summary>
        private static void CallStaffDuringTransport(HospitalizationComponent hospitalization, float deltaTime)
        {
            float time = hospitalization.m_state.m_timeInState;

            // search of the way is slow, once in a second is enough
            if (((int)time != (int)(time + deltaTime))
                && (!NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>())))
            {
                TraumaStabilizationHelper.TryToCall(hospitalization);
            }
        }

        /// <summary>
        /// The place and the nurse with the stretcher are reserved together. The doctor and nurse for the stabilization are called at once when they are free,
        /// but the transport does not wait for them.
        /// </summary>
        private static bool TryToStartTransport(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            TileObject bed = CollapseTransportHelper.FindBed(hospitalization);
            Department[] departments = CollapseTransportHelper.GetNurseDepartments(hospitalization);

            CollapseTransportHelper.AddRequests(hospitalization, bed, departments);

            if ((bed == null) || PatientOrderHelper.IsNeededByOther(patient, bed))
            {
                return false;
            }

            // the best nurse for the stabilization is left for it; when nobody else can transport the patient, he/she does it
            // and the next one stabilizes, or the same one after the return of the stretcher
            Entity stabilizationNurse = TraumaStabilizationHelper.FindNurses(bed).FirstOrDefault();
            Entity nurse = CollapseTransportHelper.FindNurse(hospitalization, stabilizationNurse, departments, true)
                ?? CollapseTransportHelper.FindNurse(hospitalization, null, departments, true);

            // patients in trauma center are not covered (vanilla)
            if ((nurse == null)
                || (!patient.GetComponent<StretcherComponent>().SetDestination(
                    bed, LyingState.UNCOVERED, StretcherUse.RETURN_STRETCHER, BedReservation.FREE_BED, nurse, MovementType.RUNNING, Vehicle.STRETCHER)))
            {
                // the next patient can have a nurse from another department
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseBed);
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseTransport, departments.SelectMany(d => d.m_departmentPersistentData.m_nurses).Select(n => n.GetEntity()));
                return false;
            }

            PatientOrderHelper.Remove(patient, PatientWork.CollapseBed);
            PatientOrderHelper.Remove(patient, PatientWork.CollapseTransport);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, nurse {nurse.Name} transports the patient to trauma center, {PatientOrderHelper.Describe(patient)}, waiting {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(hospitalization.m_state.m_timeInState) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

            GameDBTreatment trauma = Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma);

            patient.GetComponent<SpeechComponent>().HideBubble();

            // the patient belongs to emergency from now
            hospitalization.SetHospitalized(trauma, null);
            hospitalization.m_state.m_elapsedHospitalizationTime = 0f;
            hospitalization.m_state.m_prescribedHospitalizationTime = trauma.DurationHours;
            patient.GetComponent<ProcedureComponent>().CancelImpossibleProcedures(trauma.Procedure.HospitalizationLevel);
            hospitalization.SwitchBed(bed);
            hospitalization.m_state.m_bedWaitingStatus = BedWaitingStatus.NONE;
            hospitalization.SwitchState(HospitalizationState.BeingTransportedBackToRoom);

            TraumaStabilizationHelper.TryToCall(hospitalization);

            return true;
        }

        /// <summary>
        /// The reason of the collapse was just identified. The transport is tried in the next second, until then the employee who identified the reason
        /// must not be taken by a patient who is after this one.
        /// </summary>
        public static void PrepareTransport(HospitalizationComponent hospitalization)
        {
            if ((hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure.Entry == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh))
                || (hospitalization.m_state.m_hospitalizationTreatment.Entry == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare))
                || TraumaStabilizationHelper.IsInTraumaCenter(hospitalization))
            {
                return;
            }

            CollapseTransportHelper.AddRequests(hospitalization, CollapseTransportHelper.FindBed(hospitalization), CollapseTransportHelper.GetNurseDepartments(hospitalization));
        }

        private static void AddRequests(HospitalizationComponent hospitalization, TileObject bed, Department[] departments)
        {
            // also without free bed, so the first patient in order gets it
            PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.CollapseBed, e => e is TileObject);

            if (bed != null)
            {
                PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.CollapseTransport,
                    n => departments.Any(d => NurseAdmissionHelper.IsFromDepartment(n, d)) && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers, true));
            }
        }

        private static void CallAmbulance(HospitalizationComponent hospitalization)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, ambulance to another hospital called");

            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            patient.m_state.m_collapseProcedure = null;
            patient.m_state.m_collapseSymptom = null;
            patient.GetComponent<SpeechComponent>().HideBubble();

            hospitalization.m_entity.GetComponent<ProcedureComponent>().CancelReservation();
            hospitalization.SwitchState(HospitalizationState.WaitingForTransport);
        }

        private static Entity FindStabilizationDoctor(HospitalizationComponent hospitalization)
        {
            return TraumaStabilizationHelper.FindDoctor(CollapseTransportHelper.FindBed(hospitalization) ?? hospitalization.m_state.m_bed.GetEntity());
        }

        private static List<Entity> FindStabilizationNurses(HospitalizationComponent hospitalization)
        {
            return TraumaStabilizationHelper.FindNurses(CollapseTransportHelper.FindBed(hospitalization) ?? hospitalization.m_state.m_bed.GetEntity());
        }

        /// <summary>
        /// Finds the closest free place in trauma center, <c>null</c> when there is none.
        /// </summary>
        public static TileObject FindBed(HospitalizationComponent hospitalization)
        {
            Department emergency = CollapseTransportHelper.GetEmergency();

            if ((emergency == null) || emergency.IsClosed())
            {
                return null;
            }

            WalkComponent walkComponent = hospitalization.m_entity.GetComponent<WalkComponent>();

            return MapScriptInterface.Instance.FindClosestFreeObjectWithTagsAndRoomTags(
                walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), emergency, new string[] { Tags.Vanilla.Hospitalization }, AccessRights.STAFF,
                Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma).Procedure.RequiredRoomTags);
        }

        /// <summary>
        /// Finds a free nurse of nurse station in the departments, who has the shortest way to a free stretcher of own department.
        /// </summary>
        /// <param name="excludedNurse">The nurse who should stabilize the patient, can be <c>null</c>.</param>
        /// <param name="isCollapse">Help for a collapsed patient interrupts more activities.</param>
        /// <param name="vehicle">A stretcher is used when there is no free wheelchair.</param>
        public static Entity FindNurse(HospitalizationComponent hospitalization, Entity excludedNurse, IEnumerable<Department> departments, bool isCollapse, Vehicle vehicle = Vehicle.STRETCHER)
        {
            WalkComponent walkComponent = hospitalization.m_entity.GetComponent<WalkComponent>();
            Entity closest = null;
            float shortest = float.MaxValue;

            foreach (Department department in departments)
            {
                // the same search as in StretcherComponent.SetDestination, which uses stretchers of nurse's department
                TileObject stretcher = (vehicle == Vehicle.WHEELCHAIR)
                    ? MapScriptInterface.Instance.FindClosestObjectWithTag(
                        walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), department, Tags.Vanilla.WheelchairPatient, AccessRights.STAFF, null, false, true, false, false)
                    : null;
                stretcher = stretcher ?? MapScriptInterface.Instance.FindClosestObjectWithTag(
                    walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), department, Tags.Vanilla.StretcherPatient, AccessRights.STAFF, null, false, true, false, true);

                if (stretcher == null)
                {
                    continue;
                }

                foreach (Entity nurse in department.m_departmentPersistentData.m_nurses.Select(n => n.GetEntity()))
                {
                    if ((nurse == excludedNurse) || (!NurseAdmissionHelper.IsAvailable(nurse, EmployeeRoles.Vanilla.PatientTransfers, isCollapse))
                        || PatientOrderHelper.IsNeededByOther(hospitalization.m_entity, nurse))
                    {
                        continue;
                    }

                    // negative distance = not accessible
                    float distance = WorkstationHelper.GetDistance(nurse, stretcher);

                    if ((distance >= 0f) && (distance < shortest))
                    {
                        closest = nurse;
                        shortest = distance;
                    }
                }
            }

            return closest;
        }

        private static Department[] GetNurseDepartments(HospitalizationComponent hospitalization)
        {
            return new Department[] { hospitalization.m_entity.GetComponent<BehaviorPatient>().GetDepartment(), CollapseTransportHelper.GetEmergency() }
                .Where(d => d != null)
                .Distinct()
                .ToArray();
        }

        public static Department GetEmergency()
        {
            return MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));
        }
    }
}
