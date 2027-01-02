using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Lab specialists of radiology with the role for patient transfers (<see cref="RadiologyTransferRoleHelper"/>) transport patients
    /// in a wheelchair or on a stretcher. Vanilla expects a nurse or a paramedic there.
    /// Status, animation and return of the vehicle are the same for every doctor and lab specialist transporting a collapsed patient (<see cref="CollapseTransportHelper"/>).
    /// </summary>
    /// <remarks>
    /// During the transport the lab specialist is reserved for the patient (<see cref="LabSpecialistState.OverridenReservedForProcedure"/>),
    /// which is saved by the game and does not need a running script.
    /// </remarks>
    public static class RadiologyTransferHelper
    {
        /// <summary>
        /// Finds a free lab specialist of the radiology department, who has the shortest way to the vehicle.
        /// </summary>
        public static Entity FindLabSpecialist(Entity patient, Department radiology, TileObject vehicle)
        {
            return radiology.m_departmentPersistentData.m_labSpecialists
                .Select(l => l.GetEntity())
                .Where(l => RadiologyTransferHelper.IsAvailable(l, radiology) && (!PatientOrderHelper.IsNeededByOther(patient, l)))
                .Select(l => new { LabSpecialist = l, Distance = WorkstationHelper.GetDistance(l, vehicle) })
                // negative distance = not accessible
                .Where(l => l.Distance >= 0f)
                .OrderBy(l => l.Distance)
                .Select(l => l.LabSpecialist)
                .FirstOrDefault();
        }

        /// <summary>
        /// Checks whether the employee is a lab specialist of the radiology department who can transport a patient now.
        /// Waiting reports and patients who can be examined at once go first.
        /// </summary>
        public static bool IsAvailable(Entity employee, Department radiology)
        {
            BehaviorLabSpecialist behavior = employee?.GetComponent<BehaviorLabSpecialist>();
            EmployeeComponent employeeComponent = employee?.GetComponent<EmployeeComponent>();
            GameDBEmployeeRole role = Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.PatientTransfers);

            return (behavior != null)
                && (employeeComponent.m_state.m_department.GetEntity() == radiology)
                && RadiologyTransferRoleHelper.IsAvailable(employeeComponent, role)
                && employeeComponent.HasRole(role)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (employeeComponent.m_state.m_homeRoom.GetEntity() != null)
                && (!employeeComponent.IsFired())
                && (!employeeComponent.ShouldGoToTraining())
                && behavior.IsFree()
                && (!BehaviorLabSpecialistPatch.IsNeededHandleGoHome(behavior))
                && ((!ConsultantActivityHelper.IsActive(employee)) || ConsultantActivityHelper.CanBeInterrupted(employee))
                && (!RadiologyReportHelper.IsAnyReportWaitingForWriter())
                && (!RadiologyTransferHelper.IsNeededForExamination(employee, radiology));
        }

        /// <summary>
        /// Finds the closest free vehicle for the patient in the first department which has any. A stretcher is used when there is no free wheelchair.
        /// </summary>
        public static TileObject FindVehicle(Entity patient, IEnumerable<Department> departments, Vehicle vehicle)
        {
            return ((vehicle == Vehicle.WHEELCHAIR) ? RadiologyTransferHelper.FindVehicle(patient, departments, Tags.Vanilla.WheelchairPatient) : null)
                ?? RadiologyTransferHelper.FindVehicle(patient, departments, Tags.Vanilla.StretcherPatient);
        }

        /// <summary>
        /// Reserves the lab specialist or doctor for the transport. It is not a reservation for the examination, which can be done by somebody else.
        /// </summary>
        public static void Reserve(Entity employee, Entity patient)
        {
            employee.GetComponent<Behavior>().SetReserved(
                true, Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_MOVING_PATIENT, patient);
        }

        /// <summary>
        /// Gets the status text of the lab specialist or doctor transporting a patient, <c>null</c> in other cases.
        /// </summary>
        public static string GetStatusText(Entity employee)
        {
            StretcherComponent stretcherComponent = RadiologyTransferHelper.GetTransport(employee?.GetComponent<Behavior>());

            if (stretcherComponent == null)
            {
                return null;
            }

            string status = Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_MOVING_PATIENT;

            if (CollapseTransportHelper.IsTransported(stretcherComponent.m_entity.GetComponent<HospitalizationComponent>()))
            {
                bool isGettingStretcher = (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingToStretcher)
                    || (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterBringingStretcher);

                status = (isGettingStretcher && (!CollapseOutsideBedHelper.IsTransportedOnOwnStretcher(stretcherComponent)))
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_STRETCHER
                    : Localizations.Mod.Scripts.CollapseIdentification.AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_TO_TRAUMA_CENTER;
            }
            else if (HospitalizedPatientRadiologyHelper.IsReturning(stretcherComponent.m_entity))
            {
                status = (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingToStretcher)
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GOING_PATIENT
                    : Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_BACK_TO_BED;
            }
            else if (HospitalizedPatientRadiologyCallHelper.IsCalled(stretcherComponent.m_entity))
            {
                status = (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingToStretcher)
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GOING_PATIENT
                    : Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_TO_EXAMINATION;
            }
            else if (HospitalizedPatientRadiologyCallHelper.GetFinishedExamination(stretcherComponent.m_entity) != null)
            {
                status = (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingToStretcher)
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GOING_PATIENT
                    : Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_BACK_TO_WAITING_ROOM;
            }
            else if (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.WaitingOnStretcherToBeUncovered)
            {
                status = Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_REGISTERING;
            }
            else if ((stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterWalkingToStretcher)
                || (stretcherComponent.m_state.m_stretcherState == StretcherComponentState.MovingCharacterBringingStretcher))
            {
                status = (stretcherComponent.m_state.m_vehicle == Vehicle.WHEELCHAIR)
                    ? Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_WHEELCHAIR
                    : Localizations.Mod.Scripts.RadiologyTransfer.AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_STRETCHER;
            }

            return StringTable.GetInstance().GetLocalizedText(
                status, new string[] { stretcherComponent.m_entity.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName() });
        }

        /// <summary>
        /// Checks whether the lab specialist or doctor is moving the vehicle now, with or without the patient.
        /// </summary>
        public static bool IsPushing(Behavior behavior)
        {
            return RadiologyTransferHelper.GetPushedVehicle(behavior) != null;
        }

        /// <summary>
        /// Gets the animation for walking with the vehicle, same as for nurses. <c>null</c> when the employee does not move any.
        /// </summary>
        public static string GetAnimation(Behavior behavior, string animation)
        {
            TileObject vehicle = RadiologyTransferHelper.GetPushedVehicle(behavior);

            if ((vehicle == null) || ((animation != "walk") && (animation != "run")))
            {
                return null;
            }

            if (vehicle.HasTag(Tags.Vanilla.WheelchairPatient) && (animation == "walk"))
            {
                return "walk_push_wheelchair";
            }

            return (animation == "walk") ? "walk_push_stretcher" : "walk_fast_push_stretcher";
        }

        private static bool IsLabSpecialistOrDoctor(Behavior behavior)
        {
            return (behavior is BehaviorLabSpecialist) || (behavior is BehaviorDoctor);
        }

        /// <summary>
        /// Gets the transport of the patient for whom the employee is reserved, <c>null</c> when the employee does not transport anybody.
        /// </summary>
        private static StretcherComponent GetTransport(Behavior behavior)
        {
            if (!RadiologyTransferHelper.IsLabSpecialistOrDoctor(behavior))
            {
                return null;
            }

            Entity patient = behavior.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient.GetEntity();
            StretcherComponent stretcherComponent = patient?.GetComponent<StretcherComponent>();

            if ((stretcherComponent == null) || (stretcherComponent.m_state.m_movingCharacter.GetEntity() != behavior.m_entity))
            {
                return null;
            }

            return stretcherComponent;
        }

        private static TileObject GetPushedVehicle(Behavior behavior)
        {
            if (!RadiologyTransferHelper.IsLabSpecialistOrDoctor(behavior))
            {
                return null;
            }

            TileObject vehicle = RadiologyTransferHelper.GetTransport(behavior)?.m_state.m_stretcherMovingCharacterSide.GetEntity()
                ?? VehicleReturnHelper.GetScript(behavior.m_entity)?.GetEmployeeSide();

            return ((vehicle != null) && vehicle.IsAttachedToCharacter()) ? vehicle : null;
        }

        private static TileObject FindVehicle(Entity patient, IEnumerable<Department> departments, string tag)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();

            // the same search as in StretcherComponent.SetDestination, only a stretcher is a composite object
            bool onlyComposite = (tag == Tags.Vanilla.StretcherPatient);

            return departments
                .Select(d => MapScriptInterface.Instance.FindClosestObjectWithTag(
                    walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), d, tag, AccessRights.STAFF, null, false, true, false, onlyComposite))
                .FirstOrDefault(o => o != null);
        }

        private static bool IsNeededForExamination(Entity labSpecialist, Department radiology)
        {
            GameDBRoomType waitingRoomType = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);

            foreach (Room room in radiology.m_departmentPersistentData.m_rooms.Select(r => r.GetEntity()))
            {
                if ((room == null) || (room.m_roomPersistentData.m_roomType.Entry != waitingRoomType))
                {
                    continue;
                }

                foreach (Entity waiting in room.m_roomPersistentData.m_characterQueue.Select(c => c.GetEntity()))
                {
                    BehaviorPatient patient = waiting?.GetComponent<BehaviorPatient>();
                    GameDBExamination examination;
                    Entity selected;
                    Room examinationRoom;

                    if ((patient != null)
                        && (patient.m_state.m_waitingRoom.GetEntity() == room)
                        && RadiologyHelper.IsReadyForExamination(patient)
                        && RadiologyHelper.SelectLabSpecialistAndRoom(patient, out examination, out selected, out examinationRoom)
                        && (selected == labSpecialist))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
