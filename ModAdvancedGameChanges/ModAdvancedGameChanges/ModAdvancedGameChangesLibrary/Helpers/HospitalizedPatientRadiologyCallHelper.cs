using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Hospitalized patients called from the waiting room in radiology. The lab specialist who does the examination comes for the patient
    /// and takes him/her in the same wheelchair or on the same stretcher to the examination room. The lab specialist needs the role
    /// for hospitalized patients, not the role for patient transfers.
    /// </summary>
    /// <remarks>
    /// The patient is called when the destination of the transport is in the examination room reserved for the patient (both saved by the game).
    /// The lab specialist is reserved for the examination from the call, same as for clinic patients (<see cref="RadiologyCallHelper"/>).
    /// </remarks>
    public static class HospitalizedPatientRadiologyCallHelper
    {
        private const string TransportPointTag = "transport_point";

        // patient without a place in the examination room does not block the others for this time (game minutes)
        private const int NoPlaceMinutes = 10;

        // game minute of the last selection of lab specialist and room by patient (entity ID), not saved
        private static readonly Dictionary<uint, int> m_lastSelections = new Dictionary<uint, int>();

        // game minute when there was no place in the examination room by patient (entity ID), not saved
        private static readonly Dictionary<uint, int> m_withoutPlace = new Dictionary<uint, int>();

        /// <summary>
        /// Checks whether the patient was called, is transported to the examination room or already is there.
        /// </summary>
        public static bool IsCalled(Entity patient)
        {
            return HospitalizedPatientRadiologyHelper.IsOnTheWay(patient)
                && (HospitalizedPatientRadiologyHelper.GetDestinationRoom(patient)?.m_roomPersistentData.m_reservedByCharacter.GetEntity() == patient);
        }

        /// <summary>
        /// Checks whether the called patient is in the examination room, the transport is finished.
        /// </summary>
        public static bool IsInExaminationRoom(Entity patient)
        {
            return HospitalizedPatientRadiologyCallHelper.IsCalled(patient) && patient.GetComponent<StretcherComponent>().IsIdle();
        }

        /// <summary>
        /// Checks whether the patient in the queue of the waiting room can be called.
        /// </summary>
        public static bool IsReady(Entity patient)
        {
            int minute;

            return HospitalizedPatientRadiologyHelper.IsWaiting(patient)
                && HospitalizedPatientRadiologyHelper.GetPlannedStates(patient).Any()
                && (!patient.GetComponent<HospitalizationComponent>().m_state.m_dead)
                && (!NurseAdmissionHelper.IsLeaving(patient.GetComponent<BehaviorPatient>()))
                && (!patient.GetComponent<ProcedureComponent>().IsBusy())
                && ((!m_withoutPlace.TryGetValue(patient.GetEntityID(), out minute))
                    || (System.Math.Abs(HospitalizedPatientRadiologyCallHelper.GetMinute() - minute) >= NoPlaceMinutes));
        }

        /// <summary>
        /// Gets the examination for which the patient was called, <c>null</c> when the lab specialist is not available anymore.
        /// </summary>
        public static GameDBExamination GetExamination(Entity patient)
        {
            Entity labSpecialist = patient.GetComponent<BehaviorPatient>().m_state.m_labSpecialist.GetEntity();
            string examinationID = labSpecialist?.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID;

            return string.IsNullOrEmpty(examinationID) ? null : HospitalizedPatientRadiologyHelper.GetPlannedStates(patient)
                .Select(p => p.m_examination.Entry)
                .FirstOrDefault(e => e.DatabaseID.ToString() == examinationID);
        }

        /// <summary>
        /// Calls the patient when it is his/her turn, the examination room and the lab specialist are free. Tried once in a game minute, same as for clinic patients.
        /// </summary>
        /// <returns><c>true</c> when the lab specialist goes for the patient.</returns>
        public static bool TryToCall(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if ((behaviorPatient.m_state.m_waitingRoom.GetEntity() == null)
                || (!HospitalizedPatientRadiologyCallHelper.IsTimeToSelect(patient))
                || (!HospitalizedPatientRadiologyCallHelper.IsReady(patient)))
            {
                return false;
            }

            GameDBExamination examination;
            Entity labSpecialist;
            Room room;

            if (!RadiologyHelper.SelectLabSpecialistAndRoom(behaviorPatient, out examination, out labSpecialist, out room))
            {
                return false;
            }

            TileObject vehicle = patient.GetComponent<WalkComponent>().m_state.m_objectSittingOn.GetEntity();
            bool isWheelchair = vehicle.HasTag(Tags.Vanilla.WheelchairPatient);
            Vector2i tile;
            Direction direction;

            if (!HospitalizedPatientRadiologyCallHelper.FindPlace(patient, examination, room, isWheelchair ? 1 : 2, out tile, out direction))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no place for {vehicle.m_state.m_gameDBObject.Entry.DatabaseID} in examination room {room.GetEntityID()}, other patients can go first");

                m_withoutPlace[patient.GetEntityID()] = HospitalizedPatientRadiologyCallHelper.GetMinute();
                return false;
            }

            StretcherComponent stretcherComponent = patient.GetComponent<StretcherComponent>();
            Vector2f oldDestination = stretcherComponent.m_state.m_destination;
            int oldFloor = stretcherComponent.m_state.m_destinationFloor;

            // the patient stays in the same vehicle, vanilla does not search for another one then
            stretcherComponent.m_state.m_destination = new Vector2f(tile);
            stretcherComponent.m_state.m_destinationFloor = room.GetFloorIndex();
            stretcherComponent.m_state.m_movingCharacter = labSpecialist;
            stretcherComponent.m_state.m_stretcherPatientSide = vehicle;

            if (!stretcherComponent.SetDestination(
                (TileObject)null, LyingState.COVERED, StretcherUse.LEAVE_STRETCHER, BedReservation.KEEP_BED_RESERVED, labSpecialist,
                behaviorPatient.m_state.m_codeBlue ? MovementType.RUNNING : MovementType.WALKING, isWheelchair ? Vehicle.WHEELCHAIR : Vehicle.STRETCHER))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, transport to examination room can not start");

                stretcherComponent.m_state.m_destination = oldDestination;
                stretcherComponent.m_state.m_destinationFloor = oldFloor;
                stretcherComponent.m_state.m_movingCharacter = null;
                stretcherComponent.m_state.m_stretcherPatientSide = null;
                return false;
            }

            WaitingRoomParkingHelper.Reserve(patient, tile, direction, room.GetFloorIndex(), isWheelchair ? 1 : 2);
            room.m_roomPersistentData.m_reservedByCharacter = patient;
            HospitalizedPatientRadiologyCallHelper.ReserveLabSpecialist(behaviorPatient, labSpecialist, examination);
            patient.GetComponent<SpeechComponent>().HideBubble();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {PatientOrderHelper.Describe(patient)}, called, {labSpecialist.Name} takes the patient to room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}, {examination.DatabaseID}, {stretcherComponent.m_state.m_vehicle}, place {tile.m_x}, {tile.m_y} {direction}, floor {room.GetFloorIndex()}");

            return true;
        }

        /// <summary>
        /// Called in every update while the patient is in the examination room.
        /// </summary>
        public static void UpdateInRoom(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            Room room = HospitalizedPatientRadiologyHelper.GetDestinationRoom(patient);

            GameDBExamination planned = HospitalizedPatientRadiologyHelper.GetPlannedStates(patient)
                .Select(p => p.m_examination.Entry)
                .FirstOrDefault(e => room.AllowsProcedure(e.Procedure));

            if (hospitalization.m_state.m_dead || NurseAdmissionHelper.IsLeaving(behaviorPatient) || (planned == null))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no examination in room {room.GetEntityID()} anymore");

                RadiologyCallHelper.ReleaseCall(behaviorPatient);
                return;
            }

            Entity labSpecialist = behaviorPatient.m_state.m_labSpecialist.GetEntity();

            if (HospitalizedPatientRadiologyCallHelper.IsReservedFor(labSpecialist, patient))
            {
                if (HospitalizedPatientRadiologyCallHelper.GetExamination(patient) == null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {labSpecialist.Name} does {planned.DatabaseID} instead of the cancelled examination");

                    HospitalizedPatientRadiologyCallHelper.ReserveLabSpecialist(behaviorPatient, labSpecialist, planned);
                }

                if (!labSpecialist.GetComponent<WalkComponent>().IsBusy())
                {
                    RadiologyCallHelper.StandIdle(labSpecialist);
                }

                return;
            }

            // e.g. fired lab specialist, the patient stays in the room and somebody else comes
            if (labSpecialist != null)
            {
                RadiologyCallHelper.ReleaseLabSpecialist(labSpecialist, patient);
                behaviorPatient.m_state.m_labSpecialist = null;
            }

            if (HospitalizedPatientRadiologyCallHelper.IsTimeToSelect(patient)
                && RadiologyHelper.SelectLabSpecialist(behaviorPatient, planned, room, out labSpecialist))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, in room {room.GetEntityID()} without lab specialist, {labSpecialist.Name} comes");

                HospitalizedPatientRadiologyCallHelper.ReserveLabSpecialist(behaviorPatient, labSpecialist, planned);
                RadiologyCallHelper.GoToRoom(labSpecialist, room);
            }
        }

        /// <summary>
        /// Called in every update of the patient when the game is not paused. Releases the lab specialist when the patient is not called anymore (e.g. died, removed room).
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            Entity labSpecialist = behaviorPatient.m_state.m_labSpecialist.GetEntity();

            if ((labSpecialist != null)
                && hospitalization.IsHospitalized()
                && RadiologyHelper.IsRadiologyDepartment(labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity())
                && patient.GetComponent<StretcherComponent>().IsIdle()
                && (!patient.GetComponent<ProcedureComponent>().IsBusy())
                && (!HospitalizedPatientRadiologyCallHelper.IsCalled(patient)))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, not called anymore");

                RadiologyCallHelper.ReleaseCall(behaviorPatient);
                behaviorPatient.m_state.m_labSpecialist = null;
            }
        }

        /// <summary>
        /// Finds the place for the vehicle in the examination room: next to the examination table if possible, otherwise where it does not block anything.
        /// </summary>
        public static bool FindPlace(Entity patient, GameDBExamination examination, Room room, int length, out Vector2i tile, out Direction direction)
        {
            List<string> tags = (examination.Procedure.RequiredEquipment == null)
                ? new List<string>()
                : examination.Procedure.RequiredEquipment.Select(e => e.Tag).ToList();

            // the first equipment is the place of the patient
            TileObject table = tags.Take(1)
                .SelectMany(t => HospitalizedPatientRadiologyCallHelper.FindObjects(room, t))
                .Select(o => o.GetPartWithTag(TransportPointTag))
                .FirstOrDefault(o => o != null);

            List<Vector2i> used = tags.Skip(1)
                .SelectMany(t => HospitalizedPatientRadiologyCallHelper.FindObjects(room, t))
                .Select(o => o.GetDefaultUseTile())
                .ToList();

            return WaitingRoomParkingHelper.FindPlace(room, patient, length, table, used, out tile, out direction)
                || WaitingRoomParkingHelper.FindPlaceAtTable(room, patient, length, table, out tile, out direction);
        }

        private static List<TileObject> FindObjects(Room room, string tag)
        {
            return MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { tag }, AccessRights.STAFF_ONLY, false);
        }

        private static bool IsReservedFor(Entity labSpecialist, Entity patient)
        {
            BehaviorLabSpecialist behavior = labSpecialist?.GetComponent<BehaviorLabSpecialist>();

            return (behavior != null)
                && (!labSpecialist.GetComponent<EmployeeComponent>().IsFired())
                && (behavior.CurrentPatient == patient)
                && (behavior.m_state.m_labSpecialistState == LabSpecialistState.OverridenReservedForProcedure);
        }

        private static void ReserveLabSpecialist(BehaviorPatient patient, Entity labSpecialist, GameDBExamination examination)
        {
            BehaviorLabSpecialist behavior = labSpecialist.GetComponent<BehaviorLabSpecialist>();

            patient.m_state.m_labSpecialist = labSpecialist;
            behavior.CurrentPatient = patient.m_entity;
            behavior.SetReserved(true, examination.DatabaseID.ToString(), patient.m_entity);
        }

        private static bool IsTimeToSelect(Entity patient)
        {
            int minute = HospitalizedPatientRadiologyCallHelper.GetMinute();
            int last;

            if (m_lastSelections.TryGetValue(patient.GetEntityID(), out last) && (last == minute))
            {
                return false;
            }

            m_lastSelections[patient.GetEntityID()] = minute;
            return true;
        }

        private static int GetMinute()
        {
            return DayTime.Instance.GetDay() * 1440 + (int)(DayTime.Instance.GetDayTimeHours() * 60f);
        }
    }
}
