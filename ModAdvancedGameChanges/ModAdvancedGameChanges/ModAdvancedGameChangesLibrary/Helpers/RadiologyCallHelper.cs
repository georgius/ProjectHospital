using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Calling of the patient from radiology waiting room to examination room by lab specialist of radiology on-call room.
    /// Vanilla calling procedures support only doctors, so the call is driven by state of the patient:
    /// <see cref="PatientState.WaitingBeingCalled"/> (called in waiting room) and <see cref="PatientState.GoingToDoctor"/> (walking to
    /// examination room and waiting there). Everything needed is in saved data: lab specialist of the patient, patient and examination
    /// in reservation of the lab specialist (<see cref="EmployeeComponent.SetReserved"/>) and patient in reservation of the room.
    /// Lab specialist is in state <see cref="LabSpecialistState.OverridenReservedForProcedure"/>: <see cref="LabSpecialistState.OverridenByProcedureScript"/>
    /// without running script is reset by Hospital.ValidateCharacters (on load and every day).
    /// </summary>
    public static class RadiologyCallHelper
    {
        // seconds, same as for doctors
        private const float MonitorCallTime = 2.5f;
        private const float PersonalCallTime = 2f;

        // patient returns to waiting room when the examination did not start in this time (game hours)
        private const float MaximumRoomWaitingTimeHours = 1f;

        // patients waiting in examination room, only for logging
        private static readonly HashSet<uint> m_waitingInRoom = new HashSet<uint>();

        /// <summary>
        /// Reserves lab specialist and examination room for the patient and starts the call.
        /// With ticket machine and monitor in waiting room the lab specialist goes to the examination room at once,
        /// otherwise the lab specialist calls the patient in the waiting room.
        /// </summary>
        public static void CallPatient(BehaviorPatient patient, GameDBExamination examination, Entity labSpecialist, Room room)
        {
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();
            EmployeeComponent employeeComponent = labSpecialist.GetComponent<EmployeeComponent>();
            List<float> waitingTimes = employeeComponent.m_state.m_department.GetEntity().m_departmentPersistentData.m_waitingTimesSpecialists;

            if (waitingTimes.Count > 10)
            {
                waitingTimes.RemoveAt(0);
            }
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, waited {DayTime.Instance.RealTimeSecondsToIngameTimeHours(patient.m_state.m_continuousWaitingTime)} hours");
            waitingTimes.Add(patient.m_state.m_continuousWaitingTime);
            patient.m_state.m_continuousWaitingTime = 0f;
            patient.UpdateWaitingTimeModifiers();

            patient.m_state.m_labSpecialist = labSpecialist;
            labSpecialist.GetComponent<BehaviorLabSpecialist>().CurrentPatient = patient.m_entity;
            employeeComponent.SetReserved(examination.DatabaseID.ToString(), patient.m_entity);
            room.m_roomPersistentData.m_reservedByCharacter = patient.m_entity;

            labSpecialist.GetComponent<BehaviorLabSpecialist>().SwitchState(LabSpecialistState.OverridenReservedForProcedure);

            if (RadiologyCallHelper.HasQueueMonitor(patient))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, called by queue monitor, lab specialist {labSpecialist.Name}, examination {examination.DatabaseID}, room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}");

                RadiologyCallHelper.SetQueueMonitors(waitingRoom, 2)?.PlayStartUseSound();
                RadiologyCallHelper.GoToRoom(labSpecialist, room);
            }
            else
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, lab specialist {labSpecialist.Name} is going to call the patient, examination {examination.DatabaseID}, room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}");

                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(waitingRoom, AccessRights.PATIENT);

                labSpecialist.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Answer, -1f);
                labSpecialist.GetComponent<WalkComponent>().SetDestination(
                    (position != Vector2i.ZERO_VECTOR) ? position : patient.GetComponent<WalkComponent>().GetCurrentTile(),
                    waitingRoom.GetFloorIndex(), MovementType.WALKING);
            }

            patient.SwitchState(PatientState.WaitingBeingCalled);
        }

        /// <summary>
        /// Checks whether the called patient (<see cref="PatientState.WaitingBeingCalled"/>, <see cref="PatientState.GoingToDoctor"/>)
        /// was called by lab specialist, not by doctor. It is <c>true</c> also when the lab specialist or the room does not exist anymore.
        /// </summary>
        public static bool IsCalledByLabSpecialist(BehaviorPatient patient)
        {
            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity();

            return (patient.m_state.m_doctor.GetEntity() == null)
                || ((labSpecialist != null) && RadiologyHelper.IsRadiologyDepartment(labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity()))
                || (RadiologyCallHelper.GetReservedRoom(patient.m_entity) != null);
        }

        /// <summary>
        /// Updates the patient being called in waiting room.
        /// </summary>
        public static void UpdateBeingCalled(BehaviorPatient patient)
        {
            if (BehaviorPatientPatch.HandleDiedSentHome(patient) || RadiologyCallHelper.CancelInvalidCall(patient))
            {
                return;
            }

            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity();
            WalkComponent labSpecialistWalk = labSpecialist.GetComponent<WalkComponent>();
            Room room = RadiologyCallHelper.GetReservedRoom(patient.m_entity);
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();

            if (RadiologyCallHelper.HasQueueMonitor(patient))
            {
                if (patient.m_state.m_timeInState <= RadiologyCallHelper.MonitorCallTime)
                {
                    return;
                }

                RadiologyCallHelper.SetQueueMonitors(waitingRoom, 1);
            }
            else
            {
                if (labSpecialistWalk.IsBusy())
                {
                    if (MapScriptInterface.Instance.GetRoomAt(labSpecialistWalk) == waitingRoom)
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, called by lab specialist {labSpecialist.Name}");

                        labSpecialistWalk.Stop();
                        labSpecialist.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                        labSpecialist.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.NextPatient, -1f);
                        labSpecialist.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffNext);
                    }

                    // the call starts when the lab specialist stops
                    patient.m_state.m_timeInState = 0f;
                    return;
                }

                if (patient.m_state.m_timeInState <= RadiologyCallHelper.PersonalCallTime)
                {
                    return;
                }

                labSpecialist.GetComponent<SpeechComponent>().HideBubble();
                patient.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.PatientStatement);
                RadiologyCallHelper.GoToRoom(labSpecialist, room);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, going to examination room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}");

            patient.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.NextPatient, 2.5f);
            patient.GetComponent<UseComponent>().Interrupt();
            patient.FreeWaitingRoom();

            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            Vector2i center = room.GetCenter().ToVector2i(false);
            TileObject chair = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                patient.m_entity, null, center, room, Tags.Vanilla.Sitting, AccessRights.PATIENT_PROCEDURE, false, null, false);

            if (chair != null)
            {
                walkComponent.GoSit(chair, MovementType.WALKING);
            }
            else
            {
                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, AccessRights.PATIENT_PROCEDURE);

                walkComponent.SetDestination((position != Vector2i.ZERO_VECTOR) ? position : center, room.GetFloorIndex(), MovementType.WALKING);
            }

            patient.SwitchState(PatientState.GoingToDoctor);
        }

        /// <summary>
        /// Updates the patient walking to the examination room or waiting there for the examination.
        /// </summary>
        public static void UpdateGoingToRoom(BehaviorPatient patient)
        {
            if (patient.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            if (BehaviorPatientPatch.HandleDiedSentHome(patient) || RadiologyCallHelper.CancelInvalidCall(patient))
            {
                return;
            }

            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity();

            RadiologyCallHelper.StandIdle(patient.m_entity);

            if (!labSpecialist.GetComponent<WalkComponent>().IsBusy())
            {
                RadiologyCallHelper.StandIdle(labSpecialist);

                if (RadiologyCallHelper.m_waitingInRoom.Add(patient.m_entity.GetEntityID()))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, patient and lab specialist {labSpecialist.Name} are in examination room, examination {labSpecialist.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID}");

                    patient.CheckRoomSatisfactionBonuses();
                }

                if (RadiologyExaminationHelper.StartExamination(patient, labSpecialist, RadiologyCallHelper.GetReservedRoom(patient.m_entity)))
                {
                    patient.SwitchState(PatientState.BeingExamined);
                }
                else
                {
                    RadiologyCallHelper.ReturnToWaitingRoom(patient);
                }
                return;
            }

            if (patient.m_state.m_timeInState > DayTime.Instance.IngameTimeHoursToRealTimeSeconds(RadiologyCallHelper.MaximumRoomWaitingTimeHours))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, examination did not start, returning to waiting room");

                RadiologyCallHelper.ReturnToWaitingRoom(patient);
            }
        }

        /// <summary>
        /// Releases lab specialist and examination room reserved by the called patient. Does nothing when the patient is not called.
        /// The lab specialist returns to workplace.
        /// </summary>
        public static void Release(BehaviorPatient patient)
        {
            if (RadiologyCallHelper.IsCalledState(patient.m_state.m_patientState))
            {
                RadiologyCallHelper.ReleaseCall(patient);
            }
        }

        /// <summary>
        /// Releases lab specialist and examination room reserved by the clinic or hospitalized patient.
        /// </summary>
        public static void ReleaseCall(BehaviorPatient patient)
        {
            RadiologyCallHelper.m_waitingInRoom.Remove(patient.m_entity.GetEntityID());

            Room room = RadiologyCallHelper.GetReservedRoom(patient.m_entity);
            if (room != null)
            {
                room.m_roomPersistentData.m_reservedByCharacter = null;
            }

            if (RadiologyExaminationHelper.IsExaminationRunning(patient))
            {
                // the examination started, lab specialist is controlled and released by its script
                return;
            }

            // lab specialist of the patient can be already cleared (e.g. collapse)
            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity()
                ?? room?.m_roomPersistentData.m_department.GetEntity().m_departmentPersistentData.m_labSpecialists
                    .Select(ls => ls.GetEntity())
                    .FirstOrDefault(ls => (ls != null) && (ls.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient.GetEntity() == patient.m_entity));

            if ((labSpecialist != null) && RadiologyCallHelper.ReleaseLabSpecialist(labSpecialist, patient.m_entity))
            {
                patient.m_state.m_labSpecialist = null;
            }
        }

        /// <summary>
        /// Releases the lab specialist of radiology when he/she is reserved for the patient.
        /// </summary>
        public static bool ReleaseLabSpecialist(Entity labSpecialist, Entity patient)
        {
            if (((labSpecialist.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient.GetEntity() != patient)
                    && (labSpecialist.GetComponent<BehaviorLabSpecialist>().CurrentPatient != patient))
                || (!RadiologyHelper.IsRadiologyDepartment(labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity())))
            {
                return false;
            }

            RadiologyCallHelper.ReleaseLabSpecialist(labSpecialist.GetComponent<BehaviorLabSpecialist>());
            return true;
        }

        /// <summary>
        /// Gets status of the patient walking to the examination room or waiting there, <c>null</c> in other cases
        /// (the game shows that the patient is going to see a doctor).
        /// </summary>
        public static string GetStatusText(BehaviorPatient patient)
        {
            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity();
            string examinationID = labSpecialist?.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID;

            if ((patient.m_state.m_patientState != PatientState.GoingToDoctor)
                || string.IsNullOrEmpty(examinationID)
                || (!RadiologyCallHelper.IsCalledByLabSpecialist(patient)))
            {
                return null;
            }

            return StringTable.GetInstance().GetLocalizedText(
                patient.GetComponent<WalkComponent>().IsBusy()
                    ? Localizations.Mod.AGC_PATIENT_STATE_GOING_TO_EXAMINATION
                    : Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_EXAMINATION,
                StringTable.GetInstance().GetLocalizedText(examinationID));
        }

        public static bool IsCalledState(PatientState state)
        {
            return (state == PatientState.WaitingBeingCalled) || (state == PatientState.GoingToDoctor);
        }

        /// <summary>
        /// Gets the radiology examination room reserved by the patient.
        /// </summary>
        public static Room GetReservedRoom(Entity patient)
        {
            return Hospital.Instance.m_departments
                .Where(d => RadiologyHelper.IsRadiologyDepartment(d))
                .SelectMany(d => d.m_departmentPersistentData.m_rooms)
                .Select(r => r.GetEntity())
                .FirstOrDefault(r => (r != null) && (r.m_roomPersistentData.m_reservedByCharacter.GetEntity() == patient));
        }

        private static void ReleaseLabSpecialist(BehaviorLabSpecialist labSpecialist)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.m_entity.Name}, released");

            labSpecialist.CurrentPatient = null;
            labSpecialist.GetComponent<EmployeeComponent>().SetReserved(string.Empty, null);

            // other state: the lab specialist was already released (e.g. fired)
            if (labSpecialist.m_state.m_labSpecialistState == LabSpecialistState.OverridenReservedForProcedure)
            {
                labSpecialist.GetComponent<SpeechComponent>().HideBubble();
                labSpecialist.SwitchState(LabSpecialistState.Idle);

                // fired lab specialist goes home from idle state
                if (!labSpecialist.GetComponent<EmployeeComponent>().IsFired())
                {
                    labSpecialist.GoToWorkplace();
                }
            }
        }

        /// <summary>
        /// Returns the patient to waiting room when the lab specialist (fired, deleted) or the room (removed, changed) is not available anymore.
        /// </summary>
        private static bool CancelInvalidCall(BehaviorPatient patient)
        {
            Entity labSpecialist = patient.m_state.m_labSpecialist.GetEntity();

            if ((labSpecialist != null)
                && (!labSpecialist.GetComponent<EmployeeComponent>().IsFired())
                && (labSpecialist.GetComponent<BehaviorLabSpecialist>().CurrentPatient == patient.m_entity)
                && (labSpecialist.GetComponent<BehaviorLabSpecialist>().m_state.m_labSpecialistState == LabSpecialistState.OverridenReservedForProcedure)
                && (RadiologyCallHelper.GetReservedRoom(patient.m_entity) != null))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, lab specialist or examination room not available, returning to waiting room");

            RadiologyCallHelper.ReturnToWaitingRoom(patient);
            return true;
        }

        private static void ReturnToWaitingRoom(BehaviorPatient patient)
        {
            RadiologyCallHelper.Release(patient);

            // also deleted lab specialist
            patient.m_state.m_labSpecialist = null;

            patient.FreeWaitingRoom();
            patient.GoToWaitingRoom();
        }

        public static void GoToRoom(Entity labSpecialist, Room room)
        {
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();

            if (MapScriptInterface.Instance.GetRoomAt(walkComponent) != room)
            {
                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, AccessRights.STAFF);

                walkComponent.SetDestination((position != Vector2i.ZERO_VECTOR) ? position : room.GetCenter().ToVector2i(false), room.GetFloorIndex(), MovementType.WALKING);
            }
        }

        public static void StandIdle(Entity character)
        {
            if ((!character.GetComponent<WalkComponent>().IsSitting()) && character.GetComponent<AnimModelComponent>().IsIdle())
            {
                character.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
            }
        }

        private static bool HasQueueMonitor(BehaviorPatient patient)
        {
            Room waitingRoom = patient.m_state.m_waitingRoom.GetEntity();
            Floor floor = patient.GetComponent<WalkComponent>().Floor;

            return (waitingRoom != null)
                && (waitingRoom.GetObjectCountWithTag(Tags.Vanilla.Queue, floor, true) > 0)
                && (waitingRoom.GetObjectCountWithTag(Tags.Vanilla.QueueMonitor, floor, true) > 0);
        }

        private static TileObject SetQueueMonitors(Room waitingRoom, int frame)
        {
            List<TileObject> queueMonitors = MapScriptInterface.Instance.FindAllObjectWithTags(
                waitingRoom, new string[] { Tags.Vanilla.QueueMonitor }, AccessRights.PATIENT_PROCEDURE, false);

            foreach (TileObject queueMonitor in queueMonitors)
            {
                queueMonitor.GetComponent<AnimatedObjectComponent>().ForceFrame(frame);
            }

            return queueMonitors.FirstOrDefault();
        }
    }
}
