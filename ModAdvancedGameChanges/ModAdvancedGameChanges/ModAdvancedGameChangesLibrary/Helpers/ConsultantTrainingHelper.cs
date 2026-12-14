using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Employees in consultant room (doctors, nurses, lab specialists, janitors) idle at their desk for
    /// AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING game minutes go to one training session in trainee room of Training department,
    /// then they return to their workplace. Trained skill: consultant specialization until it is on maximum level,
    /// otherwise random skill (qualification or specialization) which is not on maximum level.
    /// </summary>
    public static class ConsultantTrainingHelper
    {
        // idle time tracking, not saved (after loading game the consultant waits again)
        private class IdleTime
        {
            public float m_since;
            public float m_lastSeen;
        }

        private static readonly Dictionary<Entity, IdleTime> m_idleTimes = new Dictionary<Entity, IdleTime>();

        // idle time is reset, when the consultant was not seen idle for this time (hours), e.g. after fulfilling needs
        private const float IdleGapHours = 0.1f;

        /// <summary>
        /// Checks if the employee works in consultant room.
        /// </summary>
        public static bool IsConsultant(EmployeeComponent employeeComponent)
        {
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            return (homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace);
        }

        /// <summary>
        /// Sends idle consultant to one training session in trainee room, when he/she was idle at workplace long enough.
        /// </summary>
        /// <param name="instance">Behavior of the employee.</param>
        /// <param name="idle">The employee is idle at workplace (behavior specific state).</param>
        /// <returns><c>true</c> when the consultant goes to training, the caller switches the employee to training state.</returns>
        public static bool TryStartTraining(Behavior instance, bool idle)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
            if (!ConsultantTrainingHelper.IsConsultant(employeeComponent))
            {
                ConsultantTrainingHelper.m_idleTimes.Remove(instance.m_entity);
                return false;
            }

            ProcedureComponent procedureComponent = instance.GetComponent<ProcedureComponent>();

            if ((!idle)
                || employeeComponent.ShouldGoToTraining()
                || procedureComponent.IsBusy()
                || instance.GetComponent<WalkComponent>().IsBusy()
                || employeeComponent.IsFired()
                || TraineeExamHelper.IsExamScheduled(instance.m_entity)
                || TraineeExamHelper.IsExamPending(instance.m_entity)
                || TraineeExamHelper.IsChiefHeld(instance.m_entity)
                || TraineeExamHelper.IsChiefNeededForExam(instance.m_entity)
                || TraineeExamHelper.IsCommitteeScheduled(instance.m_entity)
                || (TraineeExamHelper.GetCommitteeExam(instance.m_entity) != null))
            {
                return false;
            }

            float now = (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();

            IdleTime idleTime;
            if ((!ConsultantTrainingHelper.m_idleTimes.TryGetValue(instance.m_entity, out idleTime))
                || ((now - idleTime.m_lastSeen) > ConsultantTrainingHelper.IdleGapHours)
                || (now < idleTime.m_since))
            {
                idleTime = new IdleTime() { m_since = now, m_lastSeen = now };
                ConsultantTrainingHelper.m_idleTimes[instance.m_entity] = idleTime;
            }

            idleTime.m_lastSeen = now;

            if ((now - idleTime.m_since) < (Tweakable.Mod.ConsultantIdleMinutesBeforeTraining() / 60f))
            {
                return false;
            }

            // next training after another idle time (also when training is not possible now)
            idleTime.m_since = now;

            Skill skill = ConsultantTrainingHelper.ChooseSkill(instance.m_entity, employeeComponent);
            if (skill == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant, all skills on maximum level");
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant idle for {Tweakable.Mod.ConsultantIdleMinutesBeforeTraining().ToString(CultureInfo.InvariantCulture)} minutes, training skill {skill.m_gameDBSkill.Entry.DatabaseID}");

            // free training session in Training department (see ToggleTrainingPrefix)
            employeeComponent.ToggleTraining(skill);

            if (employeeComponent.ShouldGoToTraining() && employeeComponent.GoToTraining(procedureComponent))
            {
                ConsultantTrainingHelper.m_idleTimes.Remove(instance.m_entity);
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant, no free place in trainee room");

            ConsultantTrainingHelper.ClearTraining(employeeComponent);
            return false;
        }

        /// <summary>
        /// Cancels consultant's own training session, when the consultant is called to trainee consultation:
        /// the studied part of the session is evaluated (points multiplied by the studied part), training is cleared.
        /// The caller overrides the consultant by the consultation script.
        /// </summary>
        public static void CancelTrainingForConsultation(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant.GetComponent<EmployeeComponent>();
            DLCProcedureTraining training = consultant.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity() as DLCProcedureTraining;

            float fraction = (training != null) ? global::ModAdvancedGameChanges.DLCProcedureTrainingPatch.CancelSession(training) : 0f;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, consultant training cancelled for consultation, studied part {fraction.ToString(CultureInfo.InvariantCulture)}");

            if (fraction > 0f)
            {
                global::ModAdvancedGameChanges.Lopital.EmployeeComponentPatch.EvaluateTrainingSession(employeeComponent, fraction);
            }

            ConsultantTrainingHelper.ClearTraining(employeeComponent);
            ConsultantTrainingHelper.m_idleTimes.Remove(consultant);
        }

        /// <summary>
        /// Clears training of consultant (after one training session or when training is not possible).
        /// </summary>
        public static void ClearTraining(EmployeeComponent employeeComponent)
        {
            foreach (var skill in employeeComponent.m_state.m_trainingData.m_trainingSkillsToTrain)
            {
                employeeComponent.m_state.m_trainingData.m_trainingInitialSkillLevels.Remove(skill.Entry);
            }

            employeeComponent.m_state.m_trainingData.m_trainingSkillsToTrain.Clear();
            employeeComponent.m_state.m_trainingData.m_trainingRemainingHours = 0;
        }

        /// <summary>
        /// Consultant specialization while it is not on maximum level, otherwise random skill which is not on maximum level.
        /// </summary>
        private static Skill ChooseSkill(Entity entity, EmployeeComponent employeeComponent)
        {
            GameDBSkill consultantSkill = ConsultantSkillHelper.GetConsultantSkill(entity);
            Skill specialization1 = employeeComponent.m_state.m_skillSet.m_specialization1;

            if ((consultantSkill != null)
                && (specialization1 != null)
                && (specialization1.m_gameDBSkill.Entry == consultantSkill)
                && (specialization1.m_level < Skills.SkillLevelMaximum))
            {
                return specialization1;
            }

            List<Skill> skills = global::ModAdvancedGameChanges.Lopital.BehaviorPatch.GetSkillsToTrain(employeeComponent);

            return (skills.Count > 0) ? skills[UnityEngine.Random.Range(0, skills.Count)] : null;
        }
    }
}
