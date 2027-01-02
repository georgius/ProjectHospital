using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Hospitalized patients in the queue of the waiting room in radiology. They are in the same queue as clinic patients (<see cref="RoomPatch.CompareInQueue"/>).
    /// The employee who brought the patient uses the queue machine instead of the patient and leaves.
    /// </summary>
    /// <remarks>
    /// The step is given by data saved by the game: queue machine reserved (walking to it) or used by the employee, <see cref="BehaviorPatientStateData.m_usedQueueMachine"/>
    /// of the patient (the employee already used it) and the waiting room of the patient (the patient is in the queue).
    /// </remarks>
    public static class RadiologyQueueHelper
    {
        // the last known order of the queue and priority by entity ID of the patient, not saved
        private static readonly Dictionary<uint, string> m_lastOrders = new Dictionary<uint, string>();
        private static readonly Dictionary<uint, int> m_lastPriorities = new Dictionary<uint, int>();

        /// <summary>
        /// Called in every update while the vehicle with the patient is placed in the waiting room and the employee is still there.
        /// </summary>
        /// <returns><c>true</c> when the employee can leave.</returns>
        public static bool UpdateRegistration(StretcherComponent stretcherComponent)
        {
            Entity patient = stretcherComponent.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            Entity employee = stretcherComponent.m_state.m_movingCharacter.GetEntity();
            UseComponent useComponent = employee?.GetComponent<UseComponent>();

            if (useComponent == null)
            {
                return true;
            }

            if (useComponent.IsBusy())
            {
                return false;
            }

            WalkComponent walkComponent = employee.GetComponent<WalkComponent>();
            TileObject queueMachine = useComponent.m_state.m_reservedObject.GetEntity();

            if ((queueMachine != null) && queueMachine.HasTag(Tags.Vanilla.Queue))
            {
                if (walkComponent.IsBusy())
                {
                    return false;
                }

                if (((walkComponent.GetCurrentTile() - queueMachine.GetDefaultUsePosition().ToVector2i(false)).LengthSquared() <= 1)
                    && (walkComponent.GetFloorIndex() == queueMachine.GetFloorIndex()))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {employee.Name} uses queue machine");

                    useComponent.Activate(UseComponentMode.SINGLE_USE);
                    behaviorPatient.m_state.m_usedQueueMachine = true;
                    return false;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {employee.Name} can not reach queue machine");

                ProcedureScriptHelper.ReleaseObject(employee, queueMachine);
                useComponent.m_state.m_reservedObject = null;
                behaviorPatient.m_state.m_usedQueueMachine = true;
            }

            if ((!behaviorPatient.m_state.m_usedQueueMachine) && RadiologyQueueHelper.IsNeeded(patient))
            {
                Room room = RadiologyQueueHelper.GetWaitingRoom(patient);

                // the same as clinic patients: without a free queue machine the patient only joins the queue
                queueMachine = (room == null) ? null : MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                    employee, null, walkComponent.GetCurrentTile(), room, Tags.Vanilla.Queue, AccessRights.STAFF, false, null, false);

                if (queueMachine != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {employee.Name} is going to queue machine at {queueMachine.m_state.m_position.m_x}, {queueMachine.m_state.m_position.m_y}");

                    useComponent.ReserveObject(queueMachine);
                    walkComponent.SetDestination(queueMachine.GetDefaultUsePosition(), queueMachine.GetFloorIndex(), MovementType.WALKING);
                    return false;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no free queue machine");
            }

            // animation of the queue machine is looping, it would be repeated until the employee starts to walk
            employee.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);

            behaviorPatient.m_state.m_usedQueueMachine = false;
            RadiologyQueueHelper.Join(behaviorPatient);
            return true;
        }

        /// <summary>
        /// Checks whether the employee is walking to the queue machine, the vehicle with the patient is already placed.
        /// </summary>
        public static bool IsGoingToQueueMachine(Entity employee)
        {
            return employee.GetComponent<UseComponent>()?.m_state.m_reservedObject.GetEntity()?.HasTag(Tags.Vanilla.Queue) ?? false;
        }

        /// <summary>
        /// Called in every update of the patient when the game is not paused. Keeps the patient in the queue while he/she waits for radiology, and only then.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            if (HospitalizedPatientRadiologyHelper.IsOnTheWay(patient))
            {
                // vanilla counts it only for patients in bed
                foreach (PlannedExaminationState planned in HospitalizedPatientRadiologyHelper.GetPlannedStates(patient))
                {
                    planned.m_waitTime += deltaTime;
                }
            }

            if (HospitalizedPatientRadiologyHelper.IsWaiting(patient) && RadiologyQueueHelper.IsNeeded(patient))
            {
                // also after the waiting room was rebuilt
                RadiologyQueueHelper.Join(behaviorPatient);
                RadiologyQueueHelper.CheckOrder(behaviorPatient);
                return;
            }

            if (hospitalization.IsHospitalized()
                && (behaviorPatient.m_state.m_waitingRoom.GetEntity() != null)
                && RadiologyHelper.IsRadiologyDepartment(behaviorPatient.m_state.m_waitingRoom.GetEntity().m_roomPersistentData.m_department.GetEntity()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, leaves the queue in radiology");

                behaviorPatient.FreeWaitingRoom();
                m_lastOrders.Remove(patient.GetEntityID());
                m_lastPriorities.Remove(patient.GetEntityID());
            }
        }

        private static bool IsNeeded(Entity patient)
        {
            return (!patient.GetComponent<HospitalizationComponent>().m_state.m_dead)
                && HospitalizedPatientRadiologyHelper.GetPlannedStates(patient).Any();
        }

        private static void Join(BehaviorPatient patient)
        {
            Room room = RadiologyQueueHelper.IsNeeded(patient.m_entity) ? RadiologyQueueHelper.GetWaitingRoom(patient.m_entity) : null;

            if ((room == null)
                || ((patient.m_state.m_waitingRoom.GetEntity() == room) && (RadiologyQueueHelper.GetPlace(room, patient.m_entity) >= 0)))
            {
                return;
            }

            patient.FreeWaitingRoom();
            patient.m_state.m_waitingRoom = room;

            // vanilla Room.EnqueueCharacter uses another queue when the patient has a lab specialist of medical laboratories
            List<EntityIDPointer<Entity>> queue = room.m_roomPersistentData.m_characterQueue;

            queue.Add(patient.m_entity);
            room.CheckQueue(queue);
            room.SortQueue(queue);

            m_lastOrders[patient.m_entity.GetEntityID()] = RadiologyQueueHelper.GetOrder(room);
            m_lastPriorities[patient.m_entity.GetEntityID()] = PatientOrderHelper.GetPriority(patient);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, in queue of waiting room {room.GetEntityID()}: {RadiologyQueueHelper.Describe(room)}");
        }

        /// <summary>
        /// Sorts the queue when the priority of the patient changed (new symptom, code blue) and writes changes of the order to the log.
        /// </summary>
        private static void CheckOrder(BehaviorPatient patient)
        {
            Room room = patient.m_state.m_waitingRoom.GetEntity();

            if (room == null)
            {
                return;
            }

            uint id = patient.m_entity.GetEntityID();
            int priority = PatientOrderHelper.GetPriority(patient);
            int last;

            if ((!m_lastPriorities.TryGetValue(id, out last)) || (last != priority))
            {
                m_lastPriorities[id] = priority;
                room.SortQueue(room.m_roomPersistentData.m_characterQueue);
            }

            string order = RadiologyQueueHelper.GetOrder(room);
            string lastOrder;

            if ((!m_lastOrders.TryGetValue(id, out lastOrder)) || (lastOrder != order))
            {
                m_lastOrders[id] = order;
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, place {RadiologyQueueHelper.GetPlace(room, patient.m_entity) + 1} in queue of waiting room {room.GetEntityID()}: {RadiologyQueueHelper.Describe(room)}");
            }
        }

        private static int GetPlace(Room room, Entity patient)
        {
            return room.m_roomPersistentData.m_characterQueue.FindIndex(c => c.GetEntity() == patient);
        }

        private static string GetOrder(Room room)
        {
            return string.Join(",", room.m_roomPersistentData.m_characterQueue.Select(c => c.GetEntity()?.GetEntityID().ToString()).ToArray());
        }

        /// <summary>
        /// Gets the radiology waiting room in which the patient is, <c>null</c> when it was removed.
        /// </summary>
        private static Room GetWaitingRoom(Entity patient)
        {
            Room room = MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>());

            return ((room != null)
                && (room.m_roomPersistentData.m_roomType.Entry == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom))
                && RadiologyHelper.IsRadiologyDepartment(room.m_roomPersistentData.m_department.GetEntity())) ? room : null;
        }

        private static string Describe(Room room)
        {
            return string.Join("; ", room.m_roomPersistentData.m_characterQueue
                .Select(c => c.GetEntity()?.GetComponent<BehaviorPatient>())
                .Where(p => p != null)
                .Select((p, i) => $"{i + 1}. {p.m_entity.Name} ({RoomPatch.DescribeInQueue(p)})")
                .ToArray());
        }
    }
}
