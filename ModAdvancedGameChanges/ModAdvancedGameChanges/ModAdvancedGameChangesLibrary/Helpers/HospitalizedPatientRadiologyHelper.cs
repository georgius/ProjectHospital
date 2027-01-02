using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Examinations of hospitalized patients in radiology. A lab specialist of radiology (<see cref="RadiologyTransferHelper"/>) or a nurse takes the patient
    /// in a wheelchair or on a stretcher to the waiting room closest to the examination room and leaves, the patient waits there. The bed stays reserved.
    /// </summary>
    /// <remarks>
    /// The patient is in <see cref="HospitalizationState.BeingTransportedToExamination"/> during the transport and also in the waiting room. All needed data are saved by the game.
    /// For now only planned X-ray, CT and MRI of patients in observation room. Patient without a planned examination returns to bed.
    /// </remarks>
    public static class HospitalizedPatientRadiologyHelper
    {
        private static readonly string[] m_supportedScripts = new string[]
        {
            "ProcedureScriptExaminationXray",
            // CT, CT enterography, MRI
            "ProcedureScriptExaminationRadiology"
        };

        // the last logged reason of waiting by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastReasons = new Dictionary<uint, string>();

        // the last logged step of transport by entity ID, not saved
        private static readonly Dictionary<uint, string> m_lastSteps = new Dictionary<uint, string>();

        /// <summary>
        /// Checks whether hospitalized patients can have the examination in radiology.
        /// </summary>
        public static bool IsSupported(GameDBExamination examination)
        {
            return (examination != null)
                && RadiologyHelper.IsRadiologyExamination(examination)
                && m_supportedScripts.Contains(examination.Procedure.ProcedureScript);
        }

        /// <summary>
        /// Checks whether the player can order the examination for the hospitalized patient.
        /// </summary>
        public static bool CanBeOrdered(HospitalizationComponent hospitalization, GameDBExamination examination)
        {
            return HospitalizedPatientRadiologyHelper.IsAllowedPlace(hospitalization)
                && HospitalizedPatientRadiologyHelper.IsSupported(examination)
                && RadiologyHelper.CanPerformExamination(examination)
                && RadiologyHelper.CanDoctorPrescribe(hospitalization.m_entity.GetComponent<BehaviorPatient>(), examination);
        }

        /// <summary>
        /// Gets planned examinations in radiology, which hospitalized patients can have.
        /// </summary>
        public static IEnumerable<PlannedExaminationState> GetPlannedStates(Entity patient)
        {
            return patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates
                .Where(p => HospitalizedPatientRadiologyHelper.IsSupported(p.m_examination.Entry));
        }

        /// <summary>
        /// Gets the time in real time seconds since the examination was planned, same as waiting time of clinic patients in waiting room.
        /// </summary>
        public static float GetWaitingTime(Entity patient)
        {
            return HospitalizedPatientRadiologyHelper.GetPlannedStates(patient).Select(p => p.m_waitTime).DefaultIfEmpty(0f).Max();
        }

        /// <summary>
        /// Starts the transport to the waiting room in radiology. Treatments and examinations at the bed go first, nothing in radiology is reserved.
        /// </summary>
        /// <returns><c>true</c> when the transport started.</returns>
        public static bool TryToStart(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();

            if (hospitalization.m_state.m_dead
                || (!HospitalizedPatientRadiologyHelper.IsAllowedPlace(hospitalization))
                || (!HospitalizedPatientRadiologyHelper.GetPlanned(patient).Any())
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || NurseAdmissionHelper.IsNeeded(hospitalization)
                || (!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization))
                || procedureComponent.IsBusy()
                || (procedureComponent.m_state.m_reservedProcedureScript.GetEntity() != null)
                || (!patient.GetComponent<StretcherComponent>().IsIdle())
                || HospitalizedPatientExaminationHelper.IsWaitingForBedExamination(hospitalization))
            {
                HospitalizedPatientRadiologyHelper.Cancel(patient);
                return false;
            }

            List<Room> waitingRooms = HospitalizedPatientRadiologyHelper.FindWaitingRooms(patient);

            if (waitingRooms.Count == 0)
            {
                HospitalizedPatientRadiologyHelper.Cancel(patient);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "no valid examination room or waiting room");
                return false;
            }

            Department radiology = waitingRooms[0].m_roomPersistentData.m_department.GetEntity();
            Department[] departments = HospitalizedPatientRadiologyHelper.GetNurseDepartments(behaviorPatient);

            PatientOrderHelper.Add(patient, PatientWork.ExaminationTransport, e => HospitalizedPatientRadiologyHelper.CanTransport(e, radiology, departments));

            // vanilla: wheelchair for mobile patients, stretcher for immobile ones and with code blue, high hazard, infection or after surgery
            Vehicle vehicle = MethodAccessHelper.CallMethod<Vehicle>(hospitalization, "GetTransportVehicle");

            // lab specialist can use a vehicle of any department, a nurse only of own department (vanilla)
            TileObject vehicleObject = RadiologyTransferHelper.FindVehicle(patient, departments.Concat(new Department[] { radiology }).Distinct(), vehicle);
            Entity labSpecialist = (vehicleObject != null) ? RadiologyTransferHelper.FindLabSpecialist(patient, radiology, vehicleObject) : null;
            Entity employee = labSpecialist ?? CollapseTransportHelper.FindNurse(hospitalization, null, departments, false, vehicle);

            if (employee == null)
            {
                // e.g. no free vehicle, employees can work with other patients
                PatientOrderHelper.SetFailed(patient, PatientWork.ExaminationTransport,
                    departments.SelectMany(d => d.m_departmentPersistentData.m_nurses).Concat(radiology.m_departmentPersistentData.m_labSpecialists).Select(e => e.GetEntity()));
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, (vehicleObject == null) ? "no free wheelchair or stretcher" : "no free lab specialist or nurse");
                return false;
            }

            if (!PatientOrderHelper.IsReady(patient, PatientWork.ExaminationTransport))
            {
                return false;
            }

            Vector2i tile = Vector2i.ZERO_VECTOR;
            Direction direction = Direction.None;

            // a stretcher can be taken when there is no free wheelchair
            Room room = waitingRooms.FirstOrDefault(r => WaitingRoomParkingHelper.FindPlace(r, patient, 2, out tile, out direction));

            if (room == null)
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.ExaminationTransport);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "no free place in waiting room");
                return false;
            }

            StretcherComponent stretcherComponent = patient.GetComponent<StretcherComponent>();

            stretcherComponent.m_state.m_destination = new Vector2f(tile);
            stretcherComponent.m_state.m_destinationFloor = room.GetFloorIndex();

            if (labSpecialist != null)
            {
                // vanilla does not search for another vehicle then
                vehicle = vehicleObject.HasTag(Tags.Vanilla.WheelchairPatient) ? Vehicle.WHEELCHAIR : Vehicle.STRETCHER;
                stretcherComponent.m_state.m_movingCharacter = labSpecialist;
                stretcherComponent.m_state.m_stretcherPatientSide = vehicleObject;
            }

            if (!stretcherComponent.SetDestination(
                (TileObject)null, LyingState.COVERED, StretcherUse.LEAVE_STRETCHER, BedReservation.KEEP_BED_RESERVED, employee,
                behaviorPatient.m_state.m_codeBlue ? MovementType.RUNNING : MovementType.WALKING, vehicle))
            {
                stretcherComponent.m_state.m_movingCharacter = null;
                stretcherComponent.m_state.m_stretcherPatientSide = null;
                PatientOrderHelper.SetFailed(patient, PatientWork.ExaminationTransport);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "transport can not start");
                return false;
            }

            if (labSpecialist != null)
            {
                RadiologyTransferHelper.Reserve(labSpecialist, patient);
            }

            WaitingRoomParkingHelper.Reserve(patient, tile, direction, room.GetFloorIndex(), 2);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, {employee.Name} ({employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity().GetDepartmentType().DatabaseID}) takes the patient to waiting room {room.GetEntityID()} in radiology, {stretcherComponent.m_state.m_vehicle}, place {tile.m_x}, {tile.m_y} {direction}, floor {room.GetFloorIndex()}");

            HospitalizedPatientRadiologyHelper.Cancel(patient);
            patient.GetComponent<SpeechComponent>().HideBubble();
            hospitalization.StopMonitoring();
            hospitalization.m_state.m_oustideRoom = true;
            hospitalization.SwitchState(HospitalizationState.BeingTransportedToExamination);
            return true;
        }

        /// <summary>
        /// Checks whether the patient is transported to the waiting room in radiology or already waits there.
        /// </summary>
        public static bool IsOnTheWay(Entity patient)
        {
            StretcherComponentPersistentData state = patient.GetComponent<StretcherComponent>()?.m_state;

            return (state != null)
                && (state.m_stretcherUse == StretcherUse.LEAVE_STRETCHER)
                && (state.m_destinationBed == null)
                && (patient.GetComponent<HospitalizationComponent>()?.m_state.m_hospitalizationState == HospitalizationState.BeingTransportedToExamination);
        }

        /// <summary>
        /// Gets the waiting room in radiology to which the patient is transported or where he/she waits.
        /// </summary>
        public static Room GetDestinationRoom(Entity patient)
        {
            StretcherComponentPersistentData state = patient.GetComponent<StretcherComponent>().m_state;

            return MapScriptInterface.Instance.GetRoomAt(state.m_destination.ToVector2i(false), state.m_destinationFloor);
        }

        /// <summary>
        /// Checks whether the patient waits in the waiting room in radiology in a wheelchair or on a stretcher.
        /// </summary>
        public static bool IsWaiting(Entity patient)
        {
            TileObject vehicle = patient.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity();

            return HospitalizedPatientRadiologyHelper.IsOnTheWay(patient)
                && patient.GetComponent<StretcherComponent>().IsIdle()
                && (vehicle != null)
                && (vehicle.HasTag(Tags.Vanilla.WheelchairPatient) || vehicle.HasTag(Tags.Vanilla.StretcherPatient))
                && (!HospitalizedPatientRadiologyCallHelper.IsCalled(patient));
        }

        /// <summary>
        /// Checks whether the patient on the way in radiology already is in the vehicle, which the employee just took (from the waiting room to the examination room).
        /// </summary>
        public static bool IsInVehicle(StretcherComponent stretcherComponent)
        {
            TileObject vehicle = stretcherComponent.m_state.m_stretcherPatientSide.GetEntity();

            return (vehicle != null)
                && HospitalizedPatientRadiologyHelper.IsOnTheWay(stretcherComponent.m_entity)
                && (stretcherComponent.m_entity.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity() == vehicle);
        }

        /// <summary>
        /// Checks whether the patient is transported from the waiting room in radiology back to bed in the same wheelchair or stretcher.
        /// </summary>
        public static bool IsReturning(Entity patient)
        {
            StretcherComponentPersistentData state = patient.GetComponent<StretcherComponent>()?.m_state;

            return (state != null)
                && (state.m_movingCharacter.GetEntity() != null)
                && (state.m_destinationBed.GetEntity() != null)
                && (patient.GetComponent<HospitalizationComponent>()?.m_state.m_hospitalizationState == HospitalizationState.BeingTransportedFromExamination)
                // in the last steps the patient already is in bed
                && ((state.m_stretcherState == StretcherComponentState.CoveringPatient)
                    || (state.m_stretcherState == StretcherComponentState.ReleasingMovingCharacter)
                    || (patient.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity() == state.m_stretcherPatientSide.GetEntity()));
        }

        /// <summary>
        /// Starts the transport from the waiting room back to bed when no examination in radiology is planned anymore.
        /// </summary>
        /// <returns><c>true</c> when the transport started.</returns>
        public static bool TryToReturn(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if (hospitalization.m_state.m_dead
                || (!HospitalizedPatientRadiologyHelper.IsWaiting(patient))
                || HospitalizedPatientRadiologyHelper.GetPlanned(patient).Any()
                || patient.GetComponent<ProcedureComponent>().IsBusy())
            {
                HospitalizedPatientRadiologyHelper.Cancel(patient);
                return false;
            }

            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            Department radiology = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>())?.m_roomPersistentData.m_department.GetEntity();

            if ((radiology == null) || (!RadiologyHelper.IsRadiologyDepartment(radiology)))
            {
                // the waiting room was removed
                radiology = Hospital.Instance.m_departments.FirstOrDefault(d => RadiologyHelper.IsRadiologyDepartment(d));
            }

            if ((bed == null) || (radiology == null))
            {
                HospitalizedPatientRadiologyHelper.Cancel(patient);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "return, no bed or radiology");
                return false;
            }

            Department[] departments = HospitalizedPatientRadiologyHelper.GetNurseDepartments(behaviorPatient);
            TileObject vehicle = patient.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity();

            PatientOrderHelper.Add(patient, PatientWork.ExaminationTransport, e => HospitalizedPatientRadiologyHelper.CanTransport(e, radiology, departments));

            Entity labSpecialist = RadiologyTransferHelper.FindLabSpecialist(patient, radiology, vehicle);
            Entity employee = labSpecialist ?? HospitalizedPatientRadiologyHelper.FindNurse(patient, departments, vehicle);

            if (employee == null)
            {
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "return, no free lab specialist or nurse");
                return false;
            }

            if (!PatientOrderHelper.IsReady(patient, PatientWork.ExaminationTransport))
            {
                return false;
            }

            Vector2i bedTile = bed.GetDefaultStretcherTile();
            Entity reservedBy = MapScriptInterface.Instance.GetTileReservedBy(bedTile, bed.GetFloorIndex());

            if ((MapScriptInterface.Instance.GetCenterObjectAt(bedTile, bed.GetFloorIndex()) != null)
                || ((reservedBy != null) && (reservedBy != patient)))
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.ExaminationTransport);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "return, no free place at the bed");
                return false;
            }

            StretcherComponent stretcherComponent = patient.GetComponent<StretcherComponent>();

            // the patient stays in the same vehicle, vanilla does not search for another one then
            stretcherComponent.m_state.m_movingCharacter = employee;
            stretcherComponent.m_state.m_stretcherPatientSide = vehicle;

            if (!stretcherComponent.SetDestination(
                bed, LyingState.COVERED, StretcherUse.RETURN_STRETCHER, BedReservation.KEEP_BED_RESERVED, employee,
                behaviorPatient.m_state.m_codeBlue ? MovementType.RUNNING : MovementType.WALKING,
                vehicle.HasTag(Tags.Vanilla.WheelchairPatient) ? Vehicle.WHEELCHAIR : Vehicle.STRETCHER))
            {
                stretcherComponent.m_state.m_movingCharacter = null;
                stretcherComponent.m_state.m_stretcherPatientSide = null;
                stretcherComponent.m_state.m_destinationBed = null;
                stretcherComponent.m_state.m_stretcherUse = StretcherUse.LEAVE_STRETCHER;
                PatientOrderHelper.SetFailed(patient, PatientWork.ExaminationTransport);
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "return, transport can not start");
                return false;
            }

            MapScriptInterface.Instance.ReserveTile(bedTile, patient, bed.GetFloorIndex());

            if (labSpecialist != null)
            {
                RadiologyTransferHelper.Reserve(labSpecialist, patient);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, {employee.Name} ({employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity().GetDepartmentType().DatabaseID}) takes the patient back to bed {bedTile.m_x}, {bedTile.m_y}, floor {bed.GetFloorIndex()}, {stretcherComponent.m_state.m_vehicle}");

            HospitalizedPatientRadiologyHelper.Cancel(patient);
            hospitalization.SwitchState(HospitalizationState.BeingTransportedFromExamination);
            return true;
        }

        /// <summary>
        /// Called when the employee took the vehicle with the patient, on the way to bed or to the examination room.
        /// Vanilla expects an empty vehicle and the patient in bed.
        /// </summary>
        /// <param name="originalPlace">Place from which the vehicle was taken for the patient, vanilla replaced it by the place in the waiting room.</param>
        public static void GoWithPatient(StretcherComponent stretcherComponent, VehicleReturnHelper.Place originalPlace)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;
            TileObject bed = state.m_destinationBed.GetEntity();
            TileObject patientSide = state.m_stretcherPatientSide.GetEntity();

            VehicleReturnHelper.SetOriginalPlace(stretcherComponent, originalPlace);

            // vanilla keeps the place reserved for the return of the vehicle
            HospitalizedPatientRadiologyHelper.FreeVehicleTile(patientSide);
            HospitalizedPatientRadiologyHelper.FreeVehicleTile(state.m_stretcherMovingCharacterSide.GetEntity());

            if (patientSide.HasTag(Tags.Vanilla.WheelchairPatient))
            {
                patientSide.GetComponent<AnimatedObjectComponent>().ForceFrame(StretcherComponent.WHEELCHAIR_MOVING_PATIENT);
            }

            if (bed != null)
            {
                state.m_movingCharacter.GetEntity().GetComponent<WalkComponent>().SetDestination(bed.GetDefaultStretcherTile(), bed.GetFloorIndex(), state.m_movementType);
            }
            else
            {
                if (!HospitalizedPatientRadiologyCallHelper.IsCalled(stretcherComponent.m_entity))
                {
                    // after the examination, the place in the examination room is free now
                    Room examinationRoom = RadiologyCallHelper.GetReservedRoom(stretcherComponent.m_entity);

                    if (examinationRoom != null)
                    {
                        examinationRoom.m_roomPersistentData.m_reservedByCharacter = null;
                    }
                }

                HospitalizedPatientRadiologyHelper.GoToWaitingRoom(stretcherComponent);
            }

            stretcherComponent.SwitchState(StretcherComponentState.MovingCharacterWalkingWithPatient);
        }

        /// <summary>
        /// Called when the employee starts to walk with the patient to the waiting room or to the examination room. Vanilla goes always to the ground floor.
        /// </summary>
        public static void GoToWaitingRoom(StretcherComponent stretcherComponent)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;

            state.m_movingCharacter.GetEntity().GetComponent<WalkComponent>().SetDestination(state.m_destination, state.m_destinationFloor, state.m_movementType);
        }

        /// <summary>
        /// Called when the employee with the patient is not walking anymore. Turns the employee so the vehicle is placed on reserved tiles.
        /// </summary>
        /// <returns><c>true</c> when the vehicle can be placed.</returns>
        public static bool PreparePlace(StretcherComponent stretcherComponent)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;
            Entity patient = stretcherComponent.m_entity;
            Entity employee = state.m_movingCharacter.GetEntity();
            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            Vector2i tile = state.m_destination.ToVector2i(false);
            int length = HospitalizedPatientRadiologyHelper.GetLength(stretcherComponent);

            Direction direction = WaitingRoomParkingHelper.FindReservedDirection(patient, tile, state.m_destinationFloor, length);

            if ((direction == Direction.None) || (walkComponent.GetCurrentTile() != tile) || (walkComponent.GetFloorIndex() != state.m_destinationFloor))
            {
                // the place was used or removed in the meantime, or the way is blocked
                HospitalizedPatientRadiologyHelper.FindAnotherPlace(stretcherComponent, tile);
                return false;
            }

            // a place for stretcher is always reserved, a wheelchair needs only one tile
            WaitingRoomParkingHelper.Release(patient, tile, state.m_destinationFloor, 2);

            employee.GetComponent<AnimModelComponent>().SetDirection(direction);

            // not used yet by the employee, see RadiologyQueueHelper
            patient.GetComponent<BehaviorPatient>().m_state.m_usedQueueMachine = false;
            return true;
        }

        /// <summary>
        /// The vehicle is placed, the employee leaves. Vanilla does not release the employee, releases the vehicle and shows the patient in a wheelchair as lying.
        /// </summary>
        public static void FinishTransport(StretcherComponent stretcherComponent)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;
            Entity patient = stretcherComponent.m_entity;
            Entity employee = state.m_movingCharacter.GetEntity();
            TileObject vehicle = state.m_stretcherPatientSide.GetEntity();
            Room room = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>());

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, waits in room {room?.GetEntityID()} {room?.m_roomPersistentData.m_roomType.Entry.DatabaseID}, {vehicle?.m_state.m_gameDBObject.Entry.DatabaseID} at {vehicle?.m_state.m_position.m_x}, {vehicle?.m_state.m_position.m_y}, moving: {vehicle?.m_state.m_moving}, owned: {vehicle?.Owner == patient}, {employee?.Name}");

            // in the examination room the lab specialist stays reserved for the examination
            bool isCalled = HospitalizedPatientRadiologyCallHelper.IsCalled(patient);

            // the vehicle stays owned by the patient, so nobody else takes it
            state.m_stretcherMovingCharacterSide = null;
            state.m_stretcherPatientSide = null;
            state.m_movingCharacter = null;
            stretcherComponent.SwitchState(StretcherComponentState.Idle);

            if (isCalled)
            {
                return;
            }

            BehaviorLabSpecialist labSpecialist = employee?.GetComponent<BehaviorLabSpecialist>();
            GameDBExamination finished = HospitalizedPatientRadiologyCallHelper.GetFinishedExamination(patient);

            if ((labSpecialist != null) && (labSpecialist.CurrentPatient == patient))
            {
                // after the examination, or the examination room was removed on the way
                labSpecialist.CurrentPatient = null;
                patient.GetComponent<BehaviorPatient>().m_state.m_labSpecialist = null;
            }

            employee?.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.CANCEL_OVERRIDE_BY_MOVING_STRETCHER));

            if (finished != null)
            {
                HospitalizedPatientRadiologyCallHelper.StartReport(patient, employee, finished);
            }
        }

        /// <summary>
        /// Writes every step of the transport to the log, and the position of the employee every 5 seconds of walking.
        /// </summary>
        public static void LogTransport(StretcherComponent stretcherComponent)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;
            Entity patient = stretcherComponent.m_entity;
            Entity employee = state.m_movingCharacter.GetEntity();

            if (stretcherComponent.IsIdle() || (employee == null))
            {
                m_lastSteps.Remove(patient.GetEntityID());
                return;
            }

            string step = $"{state.m_stretcherState} {(int)(state.m_timeInState / 5f)}";
            string last;

            if ((!m_lastSteps.TryGetValue(patient.GetEntityID(), out last)) || (last != step))
            {
                m_lastSteps[patient.GetEntityID()] = step;

                WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
                Vector2i tile = walkComponent.GetCurrentTile();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {state.m_stretcherState}, {state.m_timeInState:0.0} s, {employee.Name} at {tile.m_x}, {tile.m_y}, floor {walkComponent.GetFloorIndex()}, {walkComponent.m_state.m_walkState}");
            }
        }

        private static void FindAnotherPlace(StretcherComponent stretcherComponent, Vector2i oldTile)
        {
            StretcherComponentPersistentData state = stretcherComponent.m_state;
            Entity patient = stretcherComponent.m_entity;
            Vector2i tile = Vector2i.ZERO_VECTOR;
            Direction direction = Direction.None;

            WaitingRoomParkingHelper.Release(patient, oldTile, state.m_destinationFloor, 2);

            Room room = null;
            int length = 2;

            if (HospitalizedPatientRadiologyCallHelper.IsCalled(patient))
            {
                // e.g. after loading of a saved game, reservation of tiles is not saved
                GameDBExamination examination = HospitalizedPatientRadiologyCallHelper.GetExamination(patient)
                    ?? HospitalizedPatientRadiologyHelper.GetPlanned(patient).FirstOrDefault();

                room = HospitalizedPatientRadiologyHelper.GetDestinationRoom(patient);
                length = HospitalizedPatientRadiologyHelper.GetLength(stretcherComponent);

                if ((examination == null)
                    || (!HospitalizedPatientRadiologyCallHelper.FindPlace(patient, examination, room, length, out tile, out direction)))
                {
                    // not called anymore, going to waiting room
                    room.m_roomPersistentData.m_reservedByCharacter = null;
                    room = null;
                    length = 2;
                }
            }

            // after the examination the closest place is used
            bool isExamined = HospitalizedPatientRadiologyCallHelper.GetFinishedExamination(patient) != null;
            Entity employee = state.m_movingCharacter.GetEntity();

            room = room ?? HospitalizedPatientRadiologyHelper.FindWaitingRooms(patient)
                .FirstOrDefault(r => isExamined
                    ? WaitingRoomParkingHelper.FindClosestPlace(r, patient, 2, employee, out tile, out direction)
                    : WaitingRoomParkingHelper.FindPlace(r, patient, 2, out tile, out direction));

            if (room == null)
            {
                // it is tried again in the next update
                HospitalizedPatientRadiologyHelper.LogWaiting(patient, "on the way, no free place in waiting room");
                return;
            }

            HospitalizedPatientRadiologyHelper.LogWaiting(patient, $"on the way, place {oldTile.m_x}, {oldTile.m_y} can not be used, going to {tile.m_x}, {tile.m_y} {direction}, room {room.GetEntityID()}");

            WaitingRoomParkingHelper.Reserve(patient, tile, direction, room.GetFloorIndex(), length);
            state.m_destination = new Vector2f(tile);
            state.m_destinationFloor = room.GetFloorIndex();
            HospitalizedPatientRadiologyHelper.GoToWaitingRoom(stretcherComponent);
        }

        private static int GetLength(StretcherComponent stretcherComponent)
        {
            TileObject vehicle = stretcherComponent.m_state.m_stretcherPatientSide.GetEntity();

            return ((vehicle != null) && vehicle.HasTag(Tags.Vanilla.WheelchairPatient)) ? 1 : 2;
        }

        /// <summary>
        /// Finds waiting rooms of radiology departments which can do any planned (otherwise finished) examination, the closest one to its examination room first.
        /// </summary>
        public static List<Room> FindWaitingRooms(Entity patient)
        {
            GameDBRoomType waitingRoomType = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);

            // the patient returns to the waiting room also after the last examination
            IEnumerable<GameDBExamination> finished = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_finishedExaminations
                .Select(e => e.m_examination.Entry)
                .Where(e => HospitalizedPatientRadiologyHelper.IsSupported(e))
                .Reverse();

            foreach (GameDBExamination examination in HospitalizedPatientRadiologyHelper.GetPlanned(patient).Concat(finished))
            {
                Department department = Hospital.Instance.m_departments.FirstOrDefault(d => RadiologyHelper.CanPerformExamination(d, examination));

                if (department == null)
                {
                    continue;
                }

                List<Room> examinationRooms = department.m_departmentPersistentData.m_rooms
                    .Select(r => r.GetEntity())
                    .Where(r => (r != null)
                        && ((r.m_roomPersistentData.m_valid == RoomValidity.OK) || (r.m_roomPersistentData.m_valid == RoomValidity.MISSING_STAFF))
                        && examination.Procedure.RequiredRoomTags.Any(t => r.m_roomPersistentData.m_roomType.Entry.HasTag(t)))
                    .ToList();

                return MapScriptInterface.Instance.FindValidRoomsWithType(waitingRoomType, department)
                    .OrderBy(w => examinationRooms
                        .Select(r => System.Math.Abs(r.GetFloorIndex() - w.GetFloorIndex()) * 100000f + (r.GetCenter().ToVector2i(false) - w.GetCenter().ToVector2i(false)).LengthSquared())
                        .DefaultIfEmpty(float.MaxValue)
                        .Min())
                    .ToList();
            }

            return new List<Room>();
        }

        private static bool IsAllowedPlace(HospitalizationComponent hospitalization)
        {
            GameDBTreatment place = hospitalization.GetHospitalizationTreatment();

            return (place != null) && (place == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationObservation));
        }

        private static IEnumerable<GameDBExamination> GetPlanned(Entity patient)
        {
            return HospitalizedPatientRadiologyHelper.GetPlannedStates(patient).Select(p => p.m_examination.Entry);
        }

        private static bool CanTransport(Entity employee, Department radiology, Department[] departments)
        {
            return RadiologyTransferHelper.IsAvailable(employee, radiology)
                || (departments.Any(d => NurseAdmissionHelper.IsFromDepartment(employee, d)) && NurseAdmissionHelper.IsAvailable(employee, EmployeeRoles.Vanilla.PatientTransfers));
        }

        /// <summary>
        /// Finds a free nurse for the patient already sitting or lying in the vehicle, the closest one in the first department which has any.
        /// </summary>
        private static Entity FindNurse(Entity patient, Department[] departments, TileObject vehicle)
        {
            return departments
                .Select(d => d.m_departmentPersistentData.m_nurses
                    .Select(n => n.GetEntity())
                    .Where(n => NurseAdmissionHelper.IsFromDepartment(n, d)
                        && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers)
                        && (!PatientOrderHelper.IsNeededByOther(patient, n)))
                    .Select(n => new { Nurse = n, Distance = WorkstationHelper.GetDistance(n, vehicle) })
                    // negative distance = not accessible
                    .Where(n => n.Distance >= 0f)
                    .OrderBy(n => n.Distance)
                    .Select(n => n.Nurse)
                    .FirstOrDefault())
                .FirstOrDefault(n => n != null);
        }

        private static void FreeVehicleTile(TileObject vehicle)
        {
            if (MapScriptInterface.Instance.GetTileReservedBy(vehicle.m_state.m_position, vehicle.GetFloorIndex()) == vehicle)
            {
                MapScriptInterface.Instance.FreeTile(vehicle.m_state.m_position, vehicle.GetFloorIndex());
            }
        }

        private static Department[] GetNurseDepartments(BehaviorPatient patient)
        {
            return new Department[] { patient.GetDepartment(), CollapseTransportHelper.GetEmergency() }
                .Where(d => d != null)
                .Distinct()
                .ToArray();
        }

        private static void Cancel(Entity patient)
        {
            m_lastReasons.Remove(patient.GetEntityID());
            PatientOrderHelper.Remove(patient, PatientWork.ExaminationTransport);
        }

        private static void LogWaiting(Entity patient, string reason)
        {
            string last;

            if ((!m_lastReasons.TryGetValue(patient.GetEntityID(), out last)) || (last != reason))
            {
                m_lastReasons[patient.GetEntityID()] = reason;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, radiology: {reason}");
            }
        }
    }
}
