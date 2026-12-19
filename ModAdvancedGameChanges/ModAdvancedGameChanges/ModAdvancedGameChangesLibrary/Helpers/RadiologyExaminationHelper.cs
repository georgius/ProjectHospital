using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Radiology examination (X-ray, CT, MRI, angiography) in the room reserved for the patient.
    /// Vanilla scripts expect that the lab specialist works in the examination room: they take the room, equipment and desk
    /// from home room and work desk of the lab specialist. Lab specialists work in radiology on-call room, so the home room
    /// and the work desk are replaced while the vanilla code runs and restored immediately after it.
    /// </summary>
    public static class RadiologyExaminationHelper
    {
        // states of vanilla scripts
        private const string StateIdle = "IDLE";
        private const string StatePatientTakeContrast = "PATIENT_TAKE_CONTRAST";
        private const string StateEmployeeGoingToPc = "EMPLOYEE_GOING_TO_PC";

        private const string SittingAnimationPrefix = "sit_";

        /// <summary>
        /// Original workplace of the lab specialist, replaced while the vanilla script code runs.
        /// </summary>
        public class Workplace
        {
            public EmployeeComponent Employee;
            public EntityIDPointer<Room> HomeRoom;
            public EntityIDPointer<TileObject> WorkDesk;
            public string ScriptState;
        }

        /// <summary>
        /// Starts the examination in the room.
        /// </summary>
        /// <returns><c>false</c> when the examination can not start (e.g. missing or used equipment).</returns>
        public static bool StartExamination(BehaviorPatient patient, Entity labSpecialist, Room room)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            string examinationID = labSpecialist.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID;
            PlannedExaminationState plannedExamination = procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates
                .FirstOrDefault(pes => pes.m_examination.Entry.DatabaseID.ToString() == examinationID);

            if (plannedExamination == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, examination {examinationID} is not planned anymore");
                return false;
            }

            GameDBExamination examination = plannedExamination.m_examination.Entry;
            Workplace workplace = RadiologyExaminationHelper.ReplaceWorkplace(labSpecialist.GetComponent<EmployeeComponent>(), room);

            try
            {
                ProcedureSceneAvailability availability = procedureComponent.GetProcedureAvailabilty(
                    examination.Procedure, patient.m_entity, null, null, labSpecialist, AccessRights.PATIENT_PROCEDURE, room, EquipmentListRules.ONLY_FREE);

                if (availability != ProcedureSceneAvailability.AVAILABLE)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, examination {examinationID} can not start, {availability}");
                    return false;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, starting examination {examinationID}, lab specialist {labSpecialist.Name}, room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}");

                procedureComponent.StartExamination(examination, patient.m_entity, null, null, labSpecialist, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ONLY_FREE);
            }
            finally
            {
                RadiologyExaminationHelper.RestoreWorkplace(workplace);
            }

            procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Remove(plannedExamination);
            patient.GetComponent<SpeechComponent>().HideBubble();
            patient.m_state.m_waitingForPlayer = false;

            return true;
        }

        /// <summary>
        /// Checks whether the patient has a running examination.
        /// </summary>
        public static bool IsExaminationRunning(BehaviorPatient patient)
        {
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();

            return procedureComponent.IsBusy() && (procedureComponent.m_state.m_procedureQueue.m_activeExamination.Entry != null);
        }

        /// <summary>
        /// Checks whether the lab specialist is doing an examination of his/her current patient.
        /// </summary>
        public static bool IsExaminationRunning(BehaviorLabSpecialist labSpecialist)
        {
            BehaviorPatient patient = labSpecialist.CurrentPatient?.GetComponent<BehaviorPatient>();

            return (patient != null)
                && RadiologyExaminationHelper.IsExaminationRunning(patient)
                && (patient.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_procedureScene.m_labSpecialist.GetEntity() == labSpecialist.m_entity);
        }

        /// <summary>
        /// Called before update of the vanilla script.
        /// </summary>
        /// <returns>Workplace to restore after the update, <c>null</c> when the lab specialist works in the examination room (as in vanilla).</returns>
        public static Workplace BeforeScriptUpdate(ProcedureScript script)
        {
            EmployeeComponent employee = script.m_stateData.m_procedureScene.m_labSpecialist.GetEntity()?.GetComponent<EmployeeComponent>();
            Room room = script.m_stateData.m_procedureScene.m_room.GetEntity();

            if ((!ViewSettingsPatch.m_enabled)
                || (employee == null)
                || (room == null)
                || (employee.m_state.m_homeRoom.GetEntity() == room)
                || (!RadiologyHelper.IsRadiologyDepartment(employee.m_state.m_department.GetEntity())))
            {
                return null;
            }

            Workplace workplace = RadiologyExaminationHelper.ReplaceWorkplace(employee, room);
            workplace.ScriptState = script.m_stateData.m_state;
            return workplace;
        }

        /// <summary>
        /// Called after update of the vanilla script, also when it failed.
        /// </summary>
        public static void AfterScriptUpdate(ProcedureScript script, Workplace workplace)
        {
            if (workplace == null)
            {
                return;
            }

            try
            {
                RadiologyExaminationHelper.HandleDeskWithoutChair(script, workplace);

                if ((script.m_stateData.m_state == StateIdle) && (workplace.ScriptState != StateIdle))
                {
                    RadiologyExaminationHelper.FinishExamination(script, workplace.Employee);
                }
            }
            finally
            {
                RadiologyExaminationHelper.RestoreWorkplace(workplace);
            }
        }

        /// <summary>
        /// Vanilla expects that the desk has an office chair (but it is not required in the room): without it the lab specialist
        /// types sitting in the air, does not go to the desk, or the examination with contrast never continues.
        /// </summary>
        private static void HandleDeskWithoutChair(ProcedureScript script, Workplace workplace)
        {
            if (workplace.Employee.GetWorkChair() != null)
            {
                return;
            }

            Entity labSpecialist = workplace.Employee.m_entity;
            WalkComponent walkComponent = labSpecialist.GetComponent<WalkComponent>();
            AnimModelComponent animModelComponent = labSpecialist.GetComponent<AnimModelComponent>();

            if ((script.m_stateData.m_state == StatePatientTakeContrast) && (workplace.ScriptState == StatePatientTakeContrast) && animModelComponent.IsIdle())
            {
                script.SwitchState(StateEmployeeGoingToPc);
            }

            if ((script.m_stateData.m_state == StateEmployeeGoingToPc) && (workplace.ScriptState != StateEmployeeGoingToPc) && (!walkComponent.IsBusy()))
            {
                TileObject desk = workplace.Employee.m_state.m_workDesk.GetEntity();

                if (desk != null)
                {
                    walkComponent.SetDestination(desk.GetDefaultUsePosition(), desk.GetFloorIndex(), MovementType.WALKING);
                }
            }

            if ((!walkComponent.IsBusy()) && (!walkComponent.IsSitting()))
            {
                AnimationPlaybackInstance lastAnimation = animModelComponent.m_state.m_animationQueue.LastOrDefault();
                string animationID = (lastAnimation != null) ? lastAnimation.m_animationName : animModelComponent.m_state.m_currentAnimationID;

                if ((animationID != null) && animationID.StartsWith(SittingAnimationPrefix, System.StringComparison.Ordinal))
                {
                    animModelComponent.PlayAnimation(
                        Animations.Vanilla.StandIdle, (lastAnimation != null) ? lastAnimation.m_looping : animModelComponent.m_state.m_currentAnimationLooping);
                }
            }
        }

        private static void FinishExamination(ProcedureScript script, EmployeeComponent employee)
        {
            Entity patient = script.m_stateData.m_procedureScene.m_patient.GetEntity();
            BehaviorLabSpecialist labSpecialist = employee.m_entity.GetComponent<BehaviorLabSpecialist>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient?.Name ?? "NULL"}, finished examination {script.m_stateData.m_examination.Entry?.DatabaseID.ToString() ?? "NULL"}, lab specialist {employee.m_entity.Name}");

            if (labSpecialist.CurrentPatient == patient)
            {
                labSpecialist.CurrentPatient = null;
            }

            BehaviorPatient behaviorPatient = patient?.GetComponent<BehaviorPatient>();
            if ((behaviorPatient != null) && (behaviorPatient.m_state.m_labSpecialist.GetEntity() == employee.m_entity))
            {
                behaviorPatient.m_state.m_labSpecialist = null;
            }

            // computer in examination room is turned on when the lab specialist starts
            employee.m_state.m_workDesk.GetEntity()?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(0);
        }

        private static Workplace ReplaceWorkplace(EmployeeComponent employee, Room room)
        {
            Workplace workplace = new Workplace()
            {
                Employee = employee,
                HomeRoom = employee.m_state.m_homeRoom,
                WorkDesk = employee.m_state.m_workDesk
            };

            employee.m_state.m_homeRoom = room;
            employee.m_state.m_workDesk = RadiologyExaminationHelper.FindDesk(room);

            return workplace;
        }

        private static void RestoreWorkplace(Workplace workplace)
        {
            workplace.Employee.m_state.m_homeRoom = workplace.HomeRoom;
            workplace.Employee.m_state.m_workDesk = workplace.WorkDesk;
        }

        /// <summary>
        /// Finds the desk with computer in the examination room, desk with office chair is preferred.
        /// </summary>
        private static TileObject FindDesk(Room room)
        {
            List<TileObject> desks = MapScriptInterface.Instance.FindAllObjectWithTags(
                room, new string[] { Tags.Vanilla.Computer }, AccessRights.STAFF_ONLY, true);

            return desks.FirstOrDefault(d => EmployeeComponent.GetChairForItem(d) != null) ?? desks.FirstOrDefault();
        }
    }
}
