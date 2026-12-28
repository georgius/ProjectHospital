using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Trainee consultation: once per shift (day) a trainee in training workspace of Training department has a consultation
    /// with a consultant of the same staff type (doctor, nurse, lab specialist, janitor) from the Consultant room,
    /// in a free exam room of Training department, instead of one training session (see <see cref="ProcedureScriptTraineeConsultation"/>).
    /// The consultation is marked by satisfaction modifier <see cref="SatisfationModifiers.Mod.TraineeConsultation"/> (bonus),
    /// which is cleared at the start of trainee's next shift.
    /// </summary>
    public static class TraineeConsultationHelper
    {
        /// <summary>
        /// Free office chairs in exam room needed for consultation (trainee and consultant).
        /// </summary>
        public const int ChairsNeeded = 2;

        /// <summary>
        /// Checks if the trainee already had a consultation in this shift.
        /// </summary>
        public static bool HadConsultation(Entity trainee)
        {
            MoodComponent moodComponent = trainee?.GetComponent<MoodComponent>();

            return (moodComponent != null) && moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeConsultation);
        }

        /// <summary>
        /// Starts consultation of the trainee (employee in training workspace, before the next training session), when the trainee
        /// had no consultation in this shift, a consultant of the same staff type is free and an exam room of Training department is free.
        /// Otherwise nothing happens, the trainee goes to training session and tries again before the next one.
        /// </summary>
        /// <returns><c>true</c> when the consultation was started, the trainee stays in training state until it ends.</returns>
        public static bool TryStartConsultation(EmployeeComponent trainee, ProcedureComponent procedureComponent)
        {
            if ((trainee == null) || (procedureComponent == null) || procedureComponent.IsBusy()
                || TraineeConsultationHelper.HadConsultation(trainee.m_entity)
                || trainee.IsFired()
                || TraineeExamHelper.IsExamScheduled(trainee.m_entity))
            {
                return false;
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));
            GameDBProcedure consultationProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.TraineeConsultation);
            if ((trainingDepartment == null) || trainingDepartment.IsClosed() || (consultationProcedure == null))
            {
                return false;
            }

            Entity consultant = TraineeConsultationHelper.FindFreeConsultant(trainee);
            if (consultant == null)
            {
                return false;
            }

            Room examRoom;
            List<TileObject> chairs = TraineeExamHelper.FindFreeExamRoomChairs(trainingDepartment, out examRoom, TraineeConsultationHelper.ChairsNeeded);
            if (chairs == null)
            {
                if (TraineeExamHelper.HasExamRoom(trainingDepartment))
                {
                    TraineeExamHelper.SetNoExamRoomMarker(trainee.m_entity, SatisfationModifiers.Mod.TraineeConsultationNoExamRoom, true);
                }

                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.m_entity.Name}, consultation with {consultant.Name} in exam room {examRoom.GetEntityID()}");

            if (TraineeConsultationHelper.IsConsultantInOwnTraining(consultant))
            {
                // consultant's own training session is cancelled, the studied part is evaluated
                ConsultantTrainingHelper.CancelTrainingForConsultation(consultant);
            }

            procedureComponent.StartProcedure(consultationProcedure, trainee.m_entity, trainingDepartment, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            ProcedureScriptTraineeConsultation consultation = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptTraineeConsultation;
            if (consultation == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.m_entity.Name}, consultation script not started");
                return false;
            }

            consultation.Reserve(examRoom, chairs, consultant);
            TraineeExamHelper.SetNoExamRoomMarker(trainee.m_entity, SatisfationModifiers.Mod.TraineeConsultationNoExamRoom, false);

            return true;
        }

        /// <summary>
        /// Finds a free consultant for the trainee: employee in the Consultant room of the same staff type and shift,
        /// idle at the desk, or (when nobody is idle) in his/her own training session, which is cancelled for the consultation,
        /// not needed elsewhere. The consultant with the highest level is preferred.
        /// </summary>
        public static Entity FindFreeConsultant(EmployeeComponent trainee)
        {
            Entity idleResult = null;
            Entity trainingResult = null;

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();

                if ((employeeComponent == null)
                    || (character == trainee.m_entity)
                    || (employeeComponent.m_state.m_shift != trainee.m_state.m_shift)
                    || (!TraineeConsultationHelper.IsSameStaffType(character, trainee.m_entity))
                    || (!ConsultantTrainingHelper.IsConsultant(employeeComponent)))
                {
                    continue;
                }

                if (TraineeConsultationHelper.IsConsultantFree(character))
                {
                    idleResult = TraineeConsultationHelper.GetHigherLevel(idleResult, character);
                }
                else if (TraineeConsultationHelper.IsConsultantInOwnTraining(character))
                {
                    trainingResult = TraineeConsultationHelper.GetHigherLevel(trainingResult, character);
                }
            }

            return idleResult ?? trainingResult;
        }

        private static Entity GetHigherLevel(Entity current, Entity candidate)
        {
            return ((current == null) || (candidate.GetComponent<EmployeeComponent>().m_state.m_level > current.GetComponent<EmployeeComponent>().m_state.m_level))
                ? candidate
                : current;
        }

        /// <summary>
        /// Checks if the consultant is free for consultation: idle at the desk (no patient, no procedure, not walking, not reserved)
        /// or reading or printing (see <see cref="ConsultantActivityHelper"/>),
        /// in his/her shift, without critical need, not in training, not in trainee exam (own or committee) and not in another consultation.
        /// </summary>
        public static bool IsConsultantFree(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null) || (!TraineeConsultationHelper.IsIdle(consultant)))
            {
                return false;
            }

            return (!consultant.GetComponent<ProcedureComponent>().IsBusy())
                // consultant reading or printing can be called also while walking in the room
                && (ConsultantActivityHelper.IsActive(consultant) || (!consultant.GetComponent<WalkComponent>().IsBusy()))
                && (!employeeComponent.ShouldGoToTraining())
                && TraineeConsultationHelper.IsConsultantAvailable(consultant);
        }

        /// <summary>
        /// Checks if the consultant is in his/her own training session in the trainee room (started when idle at the desk, see <see cref="ConsultantTrainingHelper"/>),
        /// which can be cancelled for consultation, and is not needed elsewhere.
        /// </summary>
        public static bool IsConsultantInOwnTraining(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant.GetComponent<EmployeeComponent>();
            DLCProcedureTraining training = consultant.GetComponent<ProcedureComponent>()?.m_state.m_currentProcedureScript.GetEntity() as DLCProcedureTraining;

            return (employeeComponent != null)
                && (training != null)
                && (!training.IsIdle())
                && TraineeConsultationHelper.IsInTrainingState(consultant)
                && (!TraineeExamHelper.IsChiefWaitingForExam(consultant))
                && TraineeConsultationHelper.IsConsultantAvailable(consultant);
        }

        /// <summary>
        /// Common conditions of consultant: not reserved, in his/her shift, without critical need, not in trainee exam (own or committee)
        /// and not in another consultation.
        /// </summary>
        private static bool IsConsultantAvailable(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant.GetComponent<EmployeeComponent>();
            Behavior behavior = consultant.GetComponent<Behavior>();

            return (behavior != null)
                && (!behavior.GetReserved())
                && (!employeeComponent.IsFired())
                && (!TraineeExamHelper.IsShiftOver(consultant))
                && (!TraineeExamHelper.IsNeededGoHome(consultant))
                && (!NeedsHelper.HasCriticalNeedOrBreak(consultant))
                && (!TraineeExamHelper.IsExamPending(consultant))
                && (!TraineeExamHelper.IsExamScheduled(consultant))
                && (!TraineeExamHelper.IsChiefHeld(consultant))
                && (!TraineeExamHelper.IsChiefNeededForExam(consultant))
                && (!TraineeExamHelper.IsCommitteeScheduled(consultant))
                && (TraineeExamHelper.GetCommitteeExam(consultant) == null)
                && (TraineeConsultationHelper.GetConsultantConsultation(consultant) == null);
        }

        /// <summary>
        /// Checks if the employee is idle at workplace by his/her behavior state (the same states as idle consultant going to training).
        /// </summary>
        public static bool IsIdle(Entity employee)
        {
            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                return (doctor.m_state.m_doctorState == DoctorState.Idle)
                    && ((doctor.m_state.m_currentPatient == null) || (doctor.m_state.m_currentPatient.GetEntity() == null));
            }

            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                return (nurse.m_state.m_nurseState == NurseState.Idle)
                    && ((nurse.m_state.m_currentPatient == null) || (nurse.m_state.m_currentPatient.GetEntity() == null));
            }

            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                return (labSpecialist.m_state.m_labSpecialistState == LabSpecialistState.Idle)
                    && ((labSpecialist.m_state.m_currentPatient == null) || (labSpecialist.m_state.m_currentPatient.GetEntity() == null));
            }

            BehaviorJanitor janitor = employee.GetComponent<BehaviorJanitor>();
            if (janitor != null)
            {
                return janitor.m_state.m_janitorState == BehaviorJanitorState.AdminIdle;
            }

            return false;
        }

        /// <summary>
        /// Checks if the employee is in training state of his/her behavior.
        /// </summary>
        private static bool IsInTrainingState(Entity employee)
        {
            BehaviorDoctor doctor = employee.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                return doctor.m_state.m_doctorState == DoctorState.Training;
            }

            BehaviorNurse nurse = employee.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                return nurse.m_state.m_nurseState == NurseState.Training;
            }

            BehaviorLabSpecialist labSpecialist = employee.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                return labSpecialist.m_state.m_labSpecialistState == LabSpecialistState.Training;
            }

            BehaviorJanitor janitor = employee.GetComponent<BehaviorJanitor>();
            if (janitor != null)
            {
                return janitor.m_state.m_janitorState == BehaviorJanitorState.Training;
            }

            return false;
        }

        /// <summary>
        /// Checks if both employees are of the same staff type (doctor, nurse, lab specialist, janitor).
        /// </summary>
        public static bool IsSameStaffType(Entity first, Entity second)
        {
            return ((first.GetComponent<BehaviorDoctor>() != null) && (second.GetComponent<BehaviorDoctor>() != null))
                || ((first.GetComponent<BehaviorNurse>() != null) && (second.GetComponent<BehaviorNurse>() != null))
                || ((first.GetComponent<BehaviorLabSpecialist>() != null) && (second.GetComponent<BehaviorLabSpecialist>() != null))
                || ((first.GetComponent<BehaviorJanitor>() != null) && (second.GetComponent<BehaviorJanitor>() != null));
        }

        /// <summary>
        /// Finds the running (not finished) consultation of the trainee.
        /// </summary>
        public static ProcedureScriptTraineeConsultation GetActiveConsultation(Entity trainee)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                if ((script is ProcedureScriptTraineeConsultation) && (!script.IsIdle()) && (script.m_stateData.m_procedureScene.MainCharacter == trainee))
                {
                    return script as ProcedureScriptTraineeConsultation;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the running (not finished) consultation, in which the employee is the consultant.
        /// </summary>
        public static ProcedureScriptTraineeConsultation GetConsultantConsultation(Entity consultant)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                ProcedureScriptTraineeConsultation consultation = script as ProcedureScriptTraineeConsultation;

                if ((consultation != null) && (!consultation.IsIdle()) && (consultation.GetConsultant() == consultant))
                {
                    return consultation;
                }
            }

            return null;
        }

        /// <summary>
        /// Checks if an exam room of Training department is used by a consultation (the room is free again after at most one training session).
        /// </summary>
        public static bool IsExamRoomInConsultation(Department trainingDepartment)
        {
            if (trainingDepartment == null)
            {
                return false;
            }

            foreach (EntityIDPointer<Room> roomPointer in trainingDepartment.m_departmentPersistentData.m_rooms)
            {
                Room room = roomPointer.GetEntity();

                if ((room != null)
                    && room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.ExamWorkspace)
                    && (room.m_roomPersistentData.m_currentProcedureOwner.GetEntity() is ProcedureScriptTraineeConsultation))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
