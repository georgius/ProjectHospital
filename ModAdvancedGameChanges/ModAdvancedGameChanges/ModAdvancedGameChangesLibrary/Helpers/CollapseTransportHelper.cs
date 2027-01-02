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
    /// the employee who identified it stays with the patient and takes him/her on a stretcher to a free place in trauma center, no role is needed.
    /// A free nurse is called only when nobody is with the patient (e.g. the employee was released by the game). When it is not possible in the maximum time, ambulance takes the patient to another hospital.
    /// A doctor and nurse for the stabilization are called in the moment when the place is reserved (<see cref="TraumaStabilizationHelper"/>). When they are not free,
    /// the transport starts without them and they are searched during the transport and after the arrival, the maximum time for them starts with the arrival. The nurse with the stretcher can help with the stabilization too.
    /// </summary>
    /// <remarks>
    /// High collapse (heart failure) is solved in place, see <see cref="CollapseResuscitationHelper"/>.
    /// The time is <see cref="HospitalizationComponentPersistentData.m_timeInState"/>, which starts again after the identification and after the arrival to trauma center, and is saved.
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

            // the maximum time for the doctor and nurse starts now, the way can be long
            hospitalization.SwitchState(HospitalizationState.CollapsingInBed);
            hospitalization.m_state.m_timeInState = 0f;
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

            ProcedureScriptCollapseIdentification script = CollapseIdentificationHelper.GetScript(patient);

            // the best nurse for the stabilization is left for it; when nobody else can transport the patient, he/she does it
            // and the next one stabilizes, or the same one after the return of the stretcher
            Entity stabilizationNurse = TraumaStabilizationHelper.FindNurses(bed).FirstOrDefault();
            TileObject stretcher = CollapseOutsideBedHelper.GetOwnStretcher(hospitalization);
            Entity employee;

            if (script != null)
            {
                employee = script.GetEmployee();
                stretcher = stretcher ?? CollapseTransportHelper.FindStretcher(patient, employee);

                if (stretcher == null)
                {
                    PatientOrderHelper.SetFailed(patient, PatientWork.CollapseBed);
                    return false;
                }
            }
            else
            {
                employee = (stretcher != null)
                    ? (CollapseTransportHelper.FindNurse(patient, stabilizationNurse, departments, stretcher)
                        ?? CollapseTransportHelper.FindNurse(patient, null, departments, stretcher))
                    : (CollapseTransportHelper.FindNurse(hospitalization, stabilizationNurse, departments, true)
                        ?? CollapseTransportHelper.FindNurse(hospitalization, null, departments, true));
            }

            // patients in trauma center are not covered (vanilla)
            if ((employee == null)
                || (!CollapseTransportHelper.SetDestination(patient, bed, employee, stretcher, script != null)))
            {
                // the next patient can have a nurse from another department
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseBed);
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseTransport, departments.SelectMany(d => d.m_departmentPersistentData.m_nurses).Select(n => n.GetEntity()));
                return false;
            }

            if (employee.GetComponent<BehaviorNurse>() == null)
            {
                // nurse is switched by the stretcher component
                RadiologyTransferHelper.Reserve(employee, patient);
            }

            script?.StartedTransport();

            PatientOrderHelper.Remove(patient, PatientWork.CollapseBed);
            PatientOrderHelper.Remove(patient, PatientWork.CollapseTransport);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {employee.Name} transports the patient to trauma center, {PatientOrderHelper.Describe(patient)}, waiting {(DayTime.Instance.RealTimeSecondsToIngameTimeHours(hospitalization.m_state.m_timeInState) * 60f).ToString(CultureInfo.InvariantCulture)} minutes");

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
        /// Finds the closest free stretcher of the whole hospital for the employee who is with the patient. It is returned after the transport.
        /// </summary>
        private static TileObject FindStretcher(Entity patient, Entity employee)
        {
            return Hospital.Instance.m_departments
                .Select(d => RadiologyTransferHelper.FindVehicle(patient, new Department[] { d }, Vehicle.STRETCHER))
                .Where(s => s != null)
                .Select(s => new { Stretcher = s, Distance = WorkstationHelper.GetDistance(employee, s) })
                // negative distance = not accessible
                .Where(s => s.Distance >= 0f)
                .OrderBy(s => s.Distance)
                .Select(s => s.Stretcher)
                .FirstOrDefault();
        }

        /// <param name="stretcher">The selected stretcher, also the one on which the patient already lies. <c>null</c> when vanilla finds one in the department of the nurse.</param>
        /// <param name="isAtPatient">The employee examined the patient and stays with him/her.</param>
        private static bool SetDestination(Entity patient, TileObject bed, Entity employee, TileObject stretcher, bool isAtPatient)
        {
            StretcherComponent stretcherComponent = patient.GetComponent<StretcherComponent>();
            Vector2i bedTile = bed.GetDefaultStretcherTile();

            if (stretcher != null)
            {
                // checked by vanilla only when it searches for the stretcher
                if ((MapScriptInterface.Instance.GetCenterObjectAt(bedTile, bed.GetFloorIndex()) != null)
                    || (MapScriptInterface.Instance.GetTileReservedBy(bedTile, bed.GetFloorIndex()) != null))
                {
                    return false;
                }

                stretcherComponent.m_state.m_movingCharacter = employee;
                stretcherComponent.m_state.m_stretcherPatientSide = stretcher;
            }

            if (isAtPatient)
            {
                // not looping, before the walking animation is selected
                employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, false);
            }

            bool isStarted = stretcherComponent.SetDestination(
                bed, LyingState.UNCOVERED, StretcherUse.RETURN_STRETCHER, BedReservation.FREE_BED, employee, MovementType.RUNNING, Vehicle.STRETCHER);

            if (stretcher != null)
            {
                if (isStarted)
                {
                    MapScriptInterface.Instance.ReserveTile(bedTile, patient, bed.GetFloorIndex());
                }
                else
                {
                    stretcherComponent.m_state.m_movingCharacter = null;
                    stretcherComponent.m_state.m_stretcherPatientSide = null;
                }
            }

            return isStarted;
        }

        /// <summary>
        /// The reason of the collapse was just identified. The transport is tried in the next second, until then the place in trauma center
        /// must not be taken by a patient who is after this one.
        /// </summary>
        public static void PrepareTransport(HospitalizationComponent hospitalization)
        {
            if (CollapseTransportHelper.NeedsTransport(hospitalization))
            {
                CollapseTransportHelper.AddRequests(hospitalization, CollapseTransportHelper.FindBed(hospitalization), CollapseTransportHelper.GetNurseDepartments(hospitalization));
            }
        }

        /// <summary>
        /// Checks whether the patient after low or medium collapse has to be transported to trauma center, or to another hospital when it is not possible.
        /// </summary>
        public static bool NeedsTransport(HospitalizationComponent hospitalization)
        {
            return CollapseHelper.IsCollapsedWithoutHelp(hospitalization)
                && (hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure.Entry != Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh))
                && (hospitalization.m_state.m_hospitalizationTreatment.Entry != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare))
                && (!TraumaStabilizationHelper.IsInTraumaCenter(hospitalization));
        }

        private static void AddRequests(HospitalizationComponent hospitalization, TileObject bed, Department[] departments)
        {
            // also without free bed, so the first patient in order gets it
            PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.CollapseBed, e => e is TileObject);

            // the employee who is with the patient transports him/her, no nurse is needed
            if ((bed != null) && (CollapseIdentificationHelper.GetScript(hospitalization.m_entity) == null))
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

        /// <summary>
        /// Finds a free nurse for the patient already lying on the stretcher, the closest one of all departments.
        /// </summary>
        private static Entity FindNurse(Entity patient, Entity excludedNurse, IEnumerable<Department> departments, TileObject stretcher)
        {
            return departments
                .SelectMany(d => d.m_departmentPersistentData.m_nurses)
                .Select(n => n.GetEntity())
                .Where(n => (n != excludedNurse)
                    && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers, true)
                    && (!PatientOrderHelper.IsNeededByOther(patient, n)))
                .Select(n => new { Nurse = n, Distance = WorkstationHelper.GetDistance(n, stretcher) })
                // negative distance = not accessible
                .Where(n => n.Distance >= 0f)
                .OrderBy(n => n.Distance)
                .Select(n => n.Nurse)
                .FirstOrDefault();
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
