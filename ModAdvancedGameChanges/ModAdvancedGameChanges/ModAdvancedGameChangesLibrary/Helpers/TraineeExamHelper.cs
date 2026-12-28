using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Result of trainee exam by percentage of maximum exam points.
    /// </summary>
    public enum TraineeExamResult
    {
        Failed,
        Passed,
        MagnaCumLaude,
        SummaCumLaude
    }

    public static class TraineeExamHelper
    {
        // the pending trainee exam is marked by satisfaction modifier (value 0),
        // satisfaction modifiers are saved with the game, new fields cannot be saved

        /// <summary>
        /// Adds trainee exam notification of the employee (level of notification is set by player in options, messages).
        /// </summary>
        public static void AddExamNotification(Entity employee, string notification, string parameter1 = "", string parameter2 = "", string parameter3 = "")
        {
            NotificationManager.GetInstance().AddMessage(employee, notification, parameter1, parameter2, parameter3, 0, 0, 0, 0, null, null);
        }

        /// <summary>
        /// Next exam level of the employee (the level the exam is taken for) as text.
        /// </summary>
        public static string GetNextExamLevelText(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            return (employeeComponent != null) ? ExamLevelHelper.GetNextExamLevel(employeeComponent).ToString(CultureInfo.InvariantCulture) : "-";
        }

        /// <summary>
        /// Localized trainee exam result.
        /// </summary>
        public static string GetExamResultText(TraineeExamResult result)
        {
            string locID;
            switch (result)
            {
                case TraineeExamResult.SummaCumLaude:
                    locID = Localizations.Mod.Scripts.TraineeExam.AGC_TRAINEE_EXAM_RESULT_SUMMA_CUM_LAUDE;
                    break;
                case TraineeExamResult.MagnaCumLaude:
                    locID = Localizations.Mod.Scripts.TraineeExam.AGC_TRAINEE_EXAM_RESULT_MAGNA_CUM_LAUDE;
                    break;
                case TraineeExamResult.Passed:
                    locID = Localizations.Mod.Scripts.TraineeExam.AGC_TRAINEE_EXAM_RESULT_PASSED;
                    break;
                default:
                    locID = Localizations.Mod.Scripts.TraineeExam.AGC_TRAINEE_EXAM_RESULT_FAILED;
                    break;
            }

            return StringTable.GetInstance().GetLocalizedText(locID, new string[0]);
        }

        /// <summary>
        /// Checks if the employee has pending trainee exam (waiting for scheduling or scheduled).
        /// </summary>
        public static bool IsExamPending(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            return (moodComponent != null)
                && (moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending)
                    || moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled));
        }

        /// <summary>
        /// Checks if the pending trainee exam is scheduled: the exam is taken (exam room and committee are reserved)
        /// from the start of employee's shift, so the trainee and the committee chiefs are available.
        /// </summary>
        public static bool IsExamScheduled(Entity character)
        {
            return character.GetComponent<MoodComponent>()?.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled) ?? false;
        }

        /// <summary>
        /// Schedules the pending trainee exam for employee's next shift, when the employee is not in his/her shift
        /// (the shift ended or did not start yet).
        /// </summary>
        private static void ScheduleExamOffShift(Entity character, Shift currentShift)
        {
            EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if ((employeeComponent == null) || (moodComponent == null)
                || (employeeComponent.m_state.m_shift == currentShift)
                || (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending)))
            {
                return;
            }

            if (ExamLevelHelper.IsStoppedByClinicLimit(employeeComponent))
            {
                // the exam was pending before the employee came to clinic (or before the limit), level up is not possible there
                TraineeExamHelper.ClearExamPending(character);
                return;
            }

            if (!ExamLevelHelper.IsExamPassProbable(employeeComponent))
            {
                // pending exam from older saved game (or changed tweakables), the exam is pending again with better skill (see SetExamPending)
                TraineeExamHelper.ClearExamPending(character);
                return;
            }

            moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);
            if (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled))
            {
                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam scheduled for next shift");

            // committee chiefs are marked in the next update
            TraineeExamHelper.m_committeeMarkersDirty = true;
        }

        /// <summary>
        /// Reschedules the scheduled trainee exam to employee's next shift: the exam is pending again (not taken in the current shift),
        /// it is scheduled when the shift ends (see <see cref="UpdateScheduledExams"/>), committee chiefs are unmarked and released.
        /// </summary>
        public static void RescheduleExam(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if ((moodComponent == null) || (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled)))
            {
                return;
            }

            moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamScheduled);
            if (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending))
            {
                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam rescheduled to next shift");

            // committee chiefs are unmarked in the next update, held chiefs are released (not needed anymore)
            TraineeExamHelper.m_committeeMarkersDirty = true;
        }

        /// <summary>
        /// Shift in the last update, <c>null</c> after loading saved game (the first update only remembers the shift).
        /// </summary>
        private static Shift? m_lastShift = null;

        /// <summary>
        /// Schedules pending trainee exams, when the shift changes: exams of employees of the ended shift are taken in their next shift.
        /// Holds chiefs needed in committee of scheduled exams as soon as they are free at work (see <see cref="HoldChiefsForScheduledExams"/>).
        /// Called each update.
        /// </summary>
        public static void UpdateScheduledExams()
        {
            if ((Hospital.Instance == null) || (DayTime.Instance == null) || (MapScriptInterface.Instance == null))
            {
                return;
            }

            Shift currentShift = DayTime.Instance.GetShift();

            if (TraineeExamHelper.m_lastShift.HasValue && (TraineeExamHelper.m_lastShift.Value != currentShift))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"shift changed to {currentShift}, scheduling pending trainee exams");

                bool levelUpAfterExam = EmployeeComponentPatch.IsLevelUpAfterExam();

                foreach (Entity character in Hospital.Instance.m_characters)
                {
                    EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
                    if (levelUpAfterExam && (employeeComponent != null) && EmployeeComponentPatch.IsLevelUpReady(employeeComponent))
                    {
                        // the tested skill can reach the minimum probability to pass without gaining experience points
                        TraineeExamHelper.SetExamPending(character);
                    }

                    TraineeExamHelper.ScheduleExamOffShift(character, currentShift);
                }
            }

            if ((!TraineeExamHelper.m_lastShift.HasValue) || (TraineeExamHelper.m_lastShift.Value != currentShift))
            {
                TraineeExamHelper.m_committeeMarkersDirty = true;
            }

            TraineeExamHelper.m_lastShift = currentShift;

            float realTime = UnityEngine.Time.realtimeSinceStartup;
            if (TraineeExamHelper.m_committeeMarkersDirty || (realTime >= TraineeExamHelper.m_nextCommitteeMarkersSync))
            {
                TraineeExamHelper.m_committeeMarkersDirty = false;
                TraineeExamHelper.m_nextCommitteeMarkersSync = realTime + TraineeExamHelper.CommitteeMarkersSyncIntervalSeconds;

                TraineeExamHelper.SyncCommitteeMarkers();
            }

            TraineeExamHelper.HoldChiefsForScheduledExams();
        }

        /// <summary>
        /// Interval (real seconds) of synchronizing committee markers of chiefs with scheduled exams (chiefs can change any time, e.g. new chief of department).
        /// </summary>
        private const float CommitteeMarkersSyncIntervalSeconds = 1f;

        private static float m_nextCommitteeMarkersSync = 0f;

        /// <summary>
        /// Committee markers have to be synchronized in the next update (exam scheduled or cleared, shift changed, saved game loaded).
        /// </summary>
        private static bool m_committeeMarkersDirty = true;

        /// <summary>
        /// Checks if the chief is marked as committee member of a scheduled trainee exam (see <see cref="SyncCommitteeMarkers"/>).
        /// </summary>
        public static bool IsCommitteeScheduled(Entity chief)
        {
            return chief.GetComponent<MoodComponent>()?.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamCommitteeScheduled) ?? false;
        }

        /// <summary>
        /// Marks employees needed in committee of scheduled trainee exams (the chairman chief and the committee consultant in the same shift as the trainee)
        /// with satisfaction modifier <see cref="SatisfationModifiers.Mod.TraineeExamCommitteeScheduled"/> (no effect on satisfaction, saved with the game),
        /// the marker is removed from chiefs not needed anymore.
        /// </summary>
        private static void SyncCommitteeMarkers()
        {
            HashSet<Entity> needed = new HashSet<Entity>();
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            if ((trainingDepartment != null) && (!trainingDepartment.IsClosed()))
            {
                foreach (Department department in Hospital.Instance.m_departments)
                {
                    DepartmentPersistentData data = department.m_departmentPersistentData;
                    foreach (List<EntityIDPointer<Entity>> employees in new List<EntityIDPointer<Entity>>[] { data.m_doctors, data.m_nurses, data.m_labSpecialists, data.m_civilianEmployees })
                    {
                        foreach (EntityIDPointer<Entity> employeePointer in employees)
                        {
                            Entity trainee = employeePointer.GetEntity();

                            if ((trainee == null) || (!TraineeExamHelper.IsExamScheduled(trainee)))
                            {
                                continue;
                            }

                            foreach (Entity member in TraineeExamHelper.GetCommitteeEmployees(trainee))
                            {
                                needed.Add(member);
                            }
                        }
                    }
                }
            }

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                MoodComponent moodComponent = character.GetComponent<MoodComponent>();
                if (moodComponent == null)
                {
                    continue;
                }

                bool has = moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamCommitteeScheduled);
                bool should = needed.Contains(character);

                if (should && (!has))
                {
                    moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamCommitteeScheduled);
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam committee scheduled");
                }
                else if ((!should) && has)
                {
                    moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamCommitteeScheduled);
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam committee not scheduled");
                }
            }
        }

        /// <summary>
        /// Gets employees of trainee's exam committee (both in the same shift as the trainee, missing ones are replaced by pedestrians):
        /// the chairman chief (see <see cref="GetChairmanChief"/>) and the committee consultant (see <see cref="GetCommitteeConsultant"/>).
        /// </summary>
        public static List<Entity> GetCommitteeEmployees(Entity trainee)
        {
            List<Entity> members = new List<Entity>();

            Entity chairman = TraineeExamHelper.GetChairmanChief(trainee);
            if (chairman != null)
            {
                members.Add(chairman);
            }

            Entity consultant = TraineeExamHelper.GetCommitteeConsultant(trainee);
            if ((consultant != null) && (!members.Contains(consultant)))
            {
                members.Add(consultant);
            }

            return members;
        }

        /// <summary>
        /// Holds chiefs needed in committee of scheduled exams (trainee in shift, not in committee phase yet) as soon as they are free,
        /// so at the start of the shift the chiefs do not take patients and the whole committee is available.
        /// Only when Training department has an exam room (otherwise the exam cannot be taken and chiefs would wait the whole shift).
        /// </summary>
        private static void HoldChiefsForScheduledExams()
        {
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            if ((trainingDepartment == null) || trainingDepartment.IsClosed() || (!TraineeExamHelper.HasExamRoom(trainingDepartment)))
            {
                return;
            }

            foreach (Department department in Hospital.Instance.m_departments)
            {
                DepartmentPersistentData data = department.m_departmentPersistentData;
                foreach (List<EntityIDPointer<Entity>> employees in new List<EntityIDPointer<Entity>>[] { data.m_doctors, data.m_nurses, data.m_labSpecialists, data.m_civilianEmployees })
                {
                    foreach (EntityIDPointer<Entity> employeePointer in employees)
                    {
                        Entity trainee = employeePointer.GetEntity();

                        if ((trainee == null)
                            || (!TraineeExamHelper.IsExamScheduled(trainee))
                            || TraineeExamHelper.IsShiftOver(trainee))
                        {
                            continue;
                        }

                        TraineeExamHelper.HoldAvailableChiefs(trainee, trainingDepartment);
                    }
                }
            }
        }

        /// <summary>
        /// Marks the trainee who missed an exam or a consultation only because no exam room was free
        /// (<see cref="SatisfationModifiers.Mod.TraineeExamNoExamRoom"/>, <see cref="SatisfationModifiers.Mod.TraineeConsultationNoExamRoom"/>).
        /// </summary>
        public static void SetNoExamRoomMarker(Entity trainee, string marker, bool set)
        {
            MoodComponent moodComponent = trainee.GetComponent<MoodComponent>();

            if ((moodComponent == null) || (moodComponent.HasSatisfactionModifier(marker) == set))
            {
                return;
            }

            if (set)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, no free exam room, {marker}");

                moodComponent.AddSatisfactionModifier(marker);
            }
            else
            {
                moodComponent.RemoveSatisfactionModifier(marker);
            }
        }

        /// <summary>
        /// Gets count of employees marked by <see cref="SetNoExamRoomMarker"/>.
        /// </summary>
        public static int GetNoExamRoomCount(string marker)
        {
            return Hospital.Instance.m_characters.FindAll(c =>
                (c.GetComponent<EmployeeComponent>() != null) && (c.GetComponent<MoodComponent>()?.HasSatisfactionModifier(marker) ?? false)).Count;
        }

        /// <summary>
        /// Checks if Training department has an exam room for the exam (valid room with exam workspace tag and enough office chairs),
        /// regardless of whether it is reserved by another exam or the chairs are used.
        /// </summary>
        public static bool HasExamRoom(Department trainingDepartment)
        {
            if (trainingDepartment == null)
            {
                return false;
            }

            foreach (EntityIDPointer<Room> roomPointer in trainingDepartment.m_departmentPersistentData.m_rooms)
            {
                Room room = roomPointer.GetEntity();

                if ((room == null)
                    || (!room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.ExamWorkspace))
                    || ((room.m_roomPersistentData.m_valid != RoomValidity.OK) && (room.m_roomPersistentData.m_valid != RoomValidity.MISSING_STAFF)))
                {
                    continue;
                }

                if (MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.ChairOffice }, AccessRights.STAFF, true).Count >= (TraineeExamHelper.CommitteeSize + 1))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Days after failed trainee exam, before the employee can take the exam again.
        /// </summary>
        public const int ExamRetakeDays = 7;

        /// <summary>
        /// Gets remaining days until the employee can take trainee exam again after failed exam (marker AGC_SAT_MOD_TRAINEE_EXAM_RETAKE_DAYS_X).
        /// </summary>
        /// <returns>Remaining days, 0 when the employee can take the exam.</returns>
        public static int GetExamRetakeDays(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return 0;
            }

            for (int days = TraineeExamHelper.ExamRetakeDays; days > 0; days--)
            {
                if (moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamRetakeDays(days)))
                {
                    return days;
                }
            }

            return 0;
        }

        /// <summary>
        /// Sets remaining days until the employee can take trainee exam again (only one marker, none for 0 days).
        /// </summary>
        public static void SetExamRetakeDays(Entity character, int remainingDays)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return;
            }

            for (int days = 1; days <= TraineeExamHelper.ExamRetakeDays; days++)
            {
                string marker = SatisfationModifiers.Mod.TraineeExamRetakeDays(days);
                bool has = moodComponent.HasSatisfactionModifier(marker);

                if ((days == remainingDays) && (!has))
                {
                    moodComponent.AddSatisfactionModifier(marker);
                }
                else if ((days != remainingDays) && has)
                {
                    moodComponent.RemoveSatisfactionModifier(marker);
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam retake in {remainingDays.ToString(CultureInfo.InvariantCulture)} days");
        }

        /// <summary>
        /// Counts down days until trainee exam retake of all employees (once per day). When the waiting is over
        /// and the employee has enough points, the exam is pending again.
        /// </summary>
        public static void UpdateExamRetakeDays()
        {
            foreach (Entity character in Hospital.Instance.m_characters)
            {
                EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
                int days = (employeeComponent != null) ? TraineeExamHelper.GetExamRetakeDays(character) : 0;

                if (days <= 0)
                {
                    continue;
                }

                TraineeExamHelper.SetExamRetakeDays(character, days - 1);

                if ((days == 1)
                    && EmployeeComponentPatch.IsLevelUpAfterExam()
                    && EmployeeComponentPatch.IsLevelUpReady(employeeComponent))
                {
                    TraineeExamHelper.SetExamPending(character);
                }
            }
        }

        /// <summary>
        /// Sets trainee exam of employee with enough points as pending. The exam is not pending while the employee waits for retake
        /// or while the probability to pass is too low (see <see cref="ExamLevelHelper.IsExamPassProbable"/>): the employee works and trains as usual,
        /// it is checked again with each gained experience points and when the shift changes.
        /// </summary>
        public static void SetExamPending(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if (TraineeExamHelper.GetExamRetakeDays(character) > 0)
            {
                // failed exam, the employee waits before the next exam (see UpdateExamRetakeDays)
                return;
            }

            if ((moodComponent != null) && (!TraineeExamHelper.IsExamPending(character)))
            {
                EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();
                if (!ExamLevelHelper.IsExamPassProbable(employeeComponent))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam not pending, probability to pass {ExamLevelHelper.GetExamPassProbabilityPercent(employeeComponent).ToString(CultureInfo.InvariantCulture)} %, minimum {Tweakable.Mod.TraineeExamMinimumPassProbabilityPercent().ToString(CultureInfo.InvariantCulture)} %");
                    return;
                }

                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam pending");

                TraineeExamHelper.AddExamNotification(character, Notifications.Mod.AGC_NOTIF_TRAINEE_EXAM_READY, TraineeExamHelper.GetNextExamLevelText(character));

                // the exam is taken from the start of employee's next shift: when the employee is in shift,
                // the exam is scheduled when the shift ends (see UpdateScheduledExams), otherwise at once
                if (DayTime.Instance != null)
                {
                    TraineeExamHelper.ScheduleExamOffShift(character, DayTime.Instance.GetShift());
                }
            }
        }

        /// <summary>
        /// Text for employee's satisfaction tooltip, when the employee has enough points for the next exam level, but the exam is not planned,
        /// because the probability to pass is too low (see <see cref="SetExamPending"/>): the tested skill, its level and the minimum level
        /// in percent (the same way as in the skill panel, skill level 1 - 5 is 0 - 100 %).
        /// </summary>
        /// <returns>The text, or <c>null</c> when the exam is not blocked by the skill.</returns>
        public static string GetNotEnoughSkillText(Entity character)
        {
            EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null)
                || (!EmployeeComponentPatch.IsLevelUpAfterExam())
                || (!EmployeeComponentPatch.IsLevelUpReady(employeeComponent))
                || TraineeExamHelper.IsExamPending(character)
                || (TraineeExamHelper.GetExamRetakeDays(character) > 0)
                || ExamLevelHelper.IsExamPassProbable(employeeComponent))
            {
                return null;
            }

            int examLevel = ExamLevelHelper.GetNextExamLevel(employeeComponent);
            Skill skill = ExamLevelHelper.GetExamSkill(employeeComponent, examLevel);
            if (skill == null)
            {
                return null;
            }

            float skillRange = Skills.SkillLevelMaximum - Skills.SkillLevelMinimum;
            // small tolerance for rounding of float numbers
            int minimumPercent = UnityEngine.Mathf.CeilToInt(((ExamLevelHelper.GetExamMinimumSkillLevel(examLevel) - Skills.SkillLevelMinimum) * 100f / skillRange) - 0.01f);
            // rounded as in the skill panel, but always less than the minimum
            int skillPercent = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.Min(minimumPercent - 1, (int)(0.5f + ((skill.m_level - Skills.SkillLevelMinimum) * 100f / skillRange))));

            return StringTable.GetInstance().GetLocalizedText(
                Localizations.Mod.Scripts.TraineeExam.AGC_TRAINEE_EXAM_NOT_ENOUGH_SKILL,
                new string[]
                {
                    StringTable.GetInstance().GetLocalizedText(skill.m_gameDBSkill.Entry),
                    skillPercent.ToString(CultureInfo.InvariantCulture),
                    minimumPercent.ToString(CultureInfo.InvariantCulture)
                });
        }

        public static void ClearExamPending(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if ((moodComponent != null) && TraineeExamHelper.IsExamPending(character))
            {
                foreach (string marker in new string[] { SatisfationModifiers.Mod.TraineeExamPending, SatisfationModifiers.Mod.TraineeExamScheduled })
                {
                    if (moodComponent.HasSatisfactionModifier(marker))
                    {
                        moodComponent.RemoveSatisfactionModifier(marker);
                    }
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam not pending");

                // committee chiefs are unmarked in the next update
                TraineeExamHelper.m_committeeMarkersDirty = true;
            }
        }

        /// <summary>
        /// Count of exam committee members.
        /// </summary>
        public const int CommitteeSize = 4;

        /// <summary>
        /// Maximum points of trainee exam: each committee member gives at most AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS after each exam question.
        /// </summary>
        public static int GetExamMaximumPoints(int questionsCount)
        {
            return questionsCount * TraineeExamHelper.CommitteeSize * Tweakable.Mod.TraineeExamQuestionPoints();
        }

        /// <summary>
        /// Evaluates trainee exam by gained points and percentage tweakables of maximum points.
        /// </summary>
        public static TraineeExamResult EvaluateExam(int points, int maximumPoints)
        {
            // integer comparison of points / maximum >= percent / 100
            if ((points * 100) >= (Tweakable.Mod.TraineeExamSummaCumLaudePercent() * maximumPoints))
            {
                return TraineeExamResult.SummaCumLaude;
            }

            if ((points * 100) >= (Tweakable.Mod.TraineeExamMagnaCumLaudePercent() * maximumPoints))
            {
                return TraineeExamResult.MagnaCumLaude;
            }

            if ((points * 100) >= (Tweakable.Mod.TraineeExamPassPercent() * maximumPoints))
            {
                return TraineeExamResult.Passed;
            }

            return TraineeExamResult.Failed;
        }

        /// <summary>
        /// Finds a free exam room in the training department: valid room with exam workspace tag
        /// and with at least one office chair for trainee and each committee member, all chairs free.
        /// </summary>
        /// <param name="chairsNeeded">Count of free office chairs needed, by default trainee and committee (trainee consultation needs 2).</param>
        /// <returns>The free office chairs of the room, or <c>null</c> when no exam room is free.</returns>
        public static List<TileObject> FindFreeExamRoomChairs(Department trainingDepartment, out Room examRoom, int chairsNeeded = TraineeExamHelper.CommitteeSize + 1)
        {
            examRoom = null;

            if (trainingDepartment == null)
            {
                return null;
            }

            foreach (EntityIDPointer<Room> roomPointer in trainingDepartment.m_departmentPersistentData.m_rooms)
            {
                Room room = roomPointer.GetEntity();

                if ((room == null) || (!room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.ExamWorkspace)))
                {
                    // not exam room
                    continue;
                }

                if ((room.m_roomPersistentData.m_valid != RoomValidity.OK) && (room.m_roomPersistentData.m_valid != RoomValidity.MISSING_STAFF))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {room.GetEntityID()} not valid: {room.m_roomPersistentData.m_valid}");
                    continue;
                }

                if (room.m_roomPersistentData.m_currentProcedureOwner.GetEntity() != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {room.GetEntityID()} reserved by {room.m_roomPersistentData.m_currentProcedureOwner.GetEntity().Name}");
                    continue;
                }

                List<TileObject> chairs = MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.ChairOffice }, AccessRights.STAFF, true);
                int chairsCount = chairs.Count;
                chairs.RemoveAll(chair => (chair.User != null) || (chair.Owner != null));

                if (chairs.Count >= chairsNeeded)
                {
                    examRoom = room;
                    return chairs;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {room.GetEntityID()}, chairs {chairsCount.ToString(CultureInfo.InvariantCulture)}, free chairs {chairs.Count.ToString(CultureInfo.InvariantCulture)}");
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), "no free exam room");
            return null;
        }

        /// <summary>
        /// Finds the chair of committee chairman: the chair at the table with printer, table with also a computer is preferred.
        /// Without a free chair at such table it is the chair with the smallest sum of distances to the closest computer and the closest printer in the exam room.
        /// </summary>
        /// <returns>The chair, or <c>null</c> when no table with printer has a free chair and the room has no computer or no printer.</returns>
        public static TileObject FindChairmanChair(Room examRoom, List<TileObject> chairs)
        {
            List<TileObject> computers = MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { Tags.Vanilla.Computer }, AccessRights.STAFF, true);
            List<TileObject> printers = MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { Tags.Vanilla.Printer }, AccessRights.STAFF, true);

            // the closest chair can belong to the neighbouring table (tables side by side have chairs in the same distance)
            TileObject tablePrinter = printers
                .Where(printer => TraineeExamHelper.FindTableChair(printer, chairs) != null)
                .OrderBy(printer => TraineeExamHelper.GetTableParts(printer).Exists(part => computers.Contains(part.m_state.m_attachment.GetEntity())) ? 0 : 1)
                .FirstOrDefault();

            if (tablePrinter != null)
            {
                return TraineeExamHelper.FindTableChair(tablePrinter, chairs);
            }

            if ((computers.Count == 0) || (printers.Count == 0))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {examRoom.GetEntityID()}, computers {computers.Count.ToString(CultureInfo.InvariantCulture)}, printers {printers.Count.ToString(CultureInfo.InvariantCulture)}, no chairman chair");
                return null;
            }

            TileObject result = null;
            float resultDistance = float.MaxValue;

            foreach (TileObject chair in chairs)
            {
                Vector2f position = chair.GetDefaultUsePosition();
                float distance = TraineeExamHelper.GetClosestDistance(position, computers) + TraineeExamHelper.GetClosestDistance(position, printers);

                if (distance < resultDistance)
                {
                    result = chair;
                    resultDistance = distance;
                }
            }

            return result;
        }

        /// <summary>
        /// Finds the chair at the table with a randomly chosen table mess (<see cref="Objects.Vanilla.TableMess"/>) in the exam room,
        /// not used yet, or a random chair when the room has no unused table mess. Table messes on tables with a free chair are preferred,
        /// without any the chair closest to the table mess is used. The chosen table mess is added to used table messes.
        /// </summary>
        /// <returns>The chair, or <c>null</c> when there is no chair.</returns>
        public static TileObject FindTableMessChair(Room examRoom, List<TileObject> chairs, List<TileObject> usedTableMesses)
        {
            if (chairs.Count == 0)
            {
                return null;
            }

            List<TileObject> tableMesses = MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { Tags.Vanilla.Decoration }, AccessRights.STAFF, true);
            GameDBObject tableMessEntry = Database.Instance.GetEntry<GameDBObject>(Objects.Vanilla.TableMess);
            tableMesses.RemoveAll(tileObject => (tableMessEntry == null) || (tileObject.m_state.m_gameDBObject.Entry != tableMessEntry) || usedTableMesses.Contains(tileObject));

            if (tableMesses.Count == 0)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {examRoom.GetEntityID()}, no unused table mess, random chair");
                return chairs[UnityEngine.Random.Range(0, chairs.Count)];
            }

            // the closest chair can belong to the neighbouring table (tables side by side have chairs in the same distance)
            List<TileObject> tableMessesWithChair = tableMesses.FindAll(tileObject => TraineeExamHelper.FindTableChair(tileObject, chairs) != null);
            if (tableMessesWithChair.Count > 0)
            {
                TileObject tableMessWithChair = tableMessesWithChair[UnityEngine.Random.Range(0, tableMessesWithChair.Count)];
                usedTableMesses.Add(tableMessWithChair);

                return TraineeExamHelper.FindTableChair(tableMessWithChair, chairs);
            }

            TileObject tableMess = tableMesses[UnityEngine.Random.Range(0, tableMesses.Count)];
            usedTableMesses.Add(tableMess);
            List<TileObject> tableMessList = new List<TileObject>() { tableMess };

            TileObject result = null;
            float resultDistance = float.MaxValue;

            foreach (TileObject chair in chairs)
            {
                float distance = TraineeExamHelper.GetClosestDistance(chair.GetDefaultUsePosition(), tableMessList);

                if (distance < resultDistance)
                {
                    result = chair;
                    resultDistance = distance;
                }
            }

            return result;
        }

        /// <summary>
        /// Gets parts of the table where the object lies, the part with the object is first. Office desk is a composite object from two parts.
        /// </summary>
        /// <returns>The parts, empty when the object is not on a table.</returns>
        private static List<TileObject> GetTableParts(TileObject tableObject)
        {
            List<TileObject> tableParts = new List<TileObject>();

            TileObject table = tableObject.m_state.m_attachmentParent.GetEntity();
            if (table == null)
            {
                return tableParts;
            }

            tableParts.Add(table);

            CompositeObject compositeObject = table.m_state.m_compositeParent.GetEntity();
            if (compositeObject != null)
            {
                tableParts.AddRange(compositeObject.m_compositeObjectPersistentData.m_parts.Select(part => part.GetEntity()).Where(part => (part != null) && (part != table)));
            }

            return tableParts;
        }

        /// <summary>
        /// Finds the chair at the table where the object lies, the object can lie on the other part of the table than the one with the chair.
        /// </summary>
        /// <returns>The chair, or <c>null</c> when the object is not on a table or no chair from the list is at the table.</returns>
        private static TileObject FindTableChair(TileObject tableObject, List<TileObject> chairs)
        {
            return TraineeExamHelper.GetTableParts(tableObject)
                .Select(part => EmployeeComponent.GetChairForItem(part))
                .FirstOrDefault(chair => (chair != null) && chairs.Contains(chair));
        }

        /// <summary>
        /// Turns on or off computers used from the chair (the chair is at the use position of the computer),
        /// the same way as vanilla does for employee's workplace.
        /// </summary>
        public static void SetChairComputersEnabled(Room examRoom, TileObject chair, bool enabled)
        {
            foreach (TileObject computer in TraineeExamHelper.GetChairComputers(examRoom, chair))
            {
                if (computer.m_state.m_lightEnabled == enabled)
                {
                    continue;
                }

                computer.SetLightEnabled(enabled);
                computer.GetComponent<AnimatedObjectComponent>()?.ForceFrame(enabled ? 1 : 0);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {examRoom.GetEntityID()}, computer {computer.GetEntityID()} {(enabled ? "on" : "off")}");
            }
        }

        /// <summary>
        /// Checks if the exam participant runs a need procedure (in exam break), the exam script itself is not a need procedure.
        /// </summary>
        public static bool IsFulfillingNeed(Entity participant)
        {
            ProcedureComponent procedureComponent = participant.GetComponent<ProcedureComponent>();
            if (procedureComponent == null)
            {
                return false;
            }

            if (TraineeExamHelper.m_pendingNeedProcedures.Exists(p => p.m_participant == participant))
            {
                // need procedure starts after procedure scripts are updated
                return true;
            }

            ProcedureScript script = procedureComponent.m_state.m_currentProcedureScript.GetEntity();

            return (script != null) && (!(script is ProcedureScriptTraineeExam)) && (!script.IsIdle());
        }

        /// <summary>
        /// Need procedure of exam participant waiting for start. Starting a procedure adds a script to procedure manager,
        /// which is not possible while the exam script is updated by procedure manager (the list of scripts is enumerated).
        /// Not saved, the need procedures are started in the same frame.
        /// </summary>
        private class PendingNeedProcedure
        {
            public Entity m_participant;
            public GameDBProcedure m_procedure;
            public Department m_department;
        }

        private static readonly List<PendingNeedProcedure> m_pendingNeedProcedures = new List<PendingNeedProcedure>();

        /// <summary>
        /// Starts need procedures of exam participants planned in exam break, called after procedure manager updated all procedure scripts.
        /// The procedure is started only when the participant is still in the exam and the procedure is still available.
        /// </summary>
        public static void StartPendingNeedProcedures()
        {
            if (TraineeExamHelper.m_pendingNeedProcedures.Count == 0)
            {
                return;
            }

            List<PendingNeedProcedure> pending = new List<PendingNeedProcedure>(TraineeExamHelper.m_pendingNeedProcedures);
            TraineeExamHelper.m_pendingNeedProcedures.Clear();

            foreach (PendingNeedProcedure item in pending)
            {
                Entity participant = item.m_participant;
                ProcedureComponent procedureComponent = participant.GetComponent<ProcedureComponent>();
                ProcedureScriptTraineeExam exam = TraineeExamHelper.GetActiveExam(participant) ?? TraineeExamHelper.GetCommitteeExam(participant);

                if ((exam == null) || exam.IsIdle() || (exam.m_stateData.m_state != ProcedureScriptTraineeExam.STATE_EXAM_BREAK))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{participant.Name}, not in exam break anymore, need procedure not started");
                    continue;
                }

                if (procedureComponent.GetProcedureAvailabilty(item.m_procedure, participant, item.m_department, AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) != ProcedureSceneAvailability.AVAILABLE)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{participant.Name}, need procedure {item.m_procedure.DatabaseID} not available anymore");
                    continue;
                }

                procedureComponent.StartProcedure(item.m_procedure, participant, item.m_department, AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
            }
        }

        /// <summary>
        /// Plans a need procedure (bladder, hunger) of the exam participant in exam break (started by <see cref="StartPendingNeedProcedures"/>), when the need is over
        /// the fulfill needs threshold and the procedure is available. Rest has no procedure, the break itself is the rest,
        /// boredom procedure is for patients only.
        /// Rooms of Training department (where the exam room is) are preferred, rooms of participant's own department can be far away.
        /// For the trainee the need procedure temporarily takes the procedure slot of the exam script.
        /// </summary>
        /// <returns><c>true</c> when a need procedure was planned.</returns>
        public static bool TryStartNeedProcedure(Entity participant)
        {
            MoodComponent moodComponent = participant.GetComponent<MoodComponent>();
            ProcedureComponent procedureComponent = participant.GetComponent<ProcedureComponent>();
            Behavior behavior = participant.GetComponent<Behavior>();

            if ((moodComponent == null) || (procedureComponent == null) || (behavior == null) || (participant.GetComponent<EmployeeComponent>() == null)
                || TraineeExamHelper.m_pendingNeedProcedures.Exists(p => p.m_participant == participant))
            {
                return false;
            }

            Department department = TraineeExamHelper.GetExamNeedsDepartment(participant) ?? behavior.GetDepartment();
            Need bladder = moodComponent.GetNeed(Needs.Vanilla.Bladder);
            Need hunger = moodComponent.GetNeed(Needs.Vanilla.HungerStaff);

            foreach (Need need in moodComponent.GetNeedsSortedFromMostCritical())
            {
                GameDBProcedure procedure = need.m_gameDBNeed.Entry.Procedure;

                if ((procedure == null) || ((need != bladder) && (need != hunger))
                    || (need.m_currentValue <= Tweakable.Mod.FulfillNeedsThreshold()))
                {
                    continue;
                }

                if (procedureComponent.GetProcedureAvailabilty(procedure, participant, department, AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) != ProcedureSceneAvailability.AVAILABLE)
                {
                    continue;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{participant.Name}, fulfilling need {need.m_gameDBNeed.Entry.DatabaseID} in exam break, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");

                // the exam script is updated by procedure manager, the procedure is started after all scripts are updated
                TraineeExamHelper.m_pendingNeedProcedures.Add(new PendingNeedProcedure() { m_participant = participant, m_procedure = procedure, m_department = department });
                return true;
            }

            return false;
        }

        /// <summary>
        /// Department for fulfilling needs of an exam participant (the trainee or a committee member in running exam):
        /// the Training department with the exam room, rooms of participant's own department can be far away.
        /// </summary>
        /// <returns>Training department, or <c>null</c> when the character is not in running exam or there is no Training department.</returns>
        public static Department GetExamNeedsDepartment(Entity character)
        {
            ProcedureScriptTraineeExam exam = TraineeExamHelper.GetActiveExam(character) ?? TraineeExamHelper.GetCommitteeExam(character);

            if ((exam == null) || exam.IsIdle())
            {
                return null;
            }

            return MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));
        }

        /// <summary>
        /// Checks if the trainee takes a running (not finished) exam, also while his/her procedure slot is taken by a need procedure in exam break.
        /// </summary>
        public static bool IsInActiveExam(Entity trainee)
        {
            return TraineeExamHelper.GetActiveExam(trainee) != null;
        }

        /// <summary>
        /// Finds the running (not finished) exam of the trainee, also while his/her procedure slot is taken by a need procedure in exam break.
        /// </summary>
        /// <returns>The exam script, or <c>null</c> when the trainee does not take any exam.</returns>
        public static ProcedureScriptTraineeExam GetActiveExam(Entity trainee)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                if ((script is ProcedureScriptTraineeExam) && (!script.IsIdle()) && (script.m_stateData.m_procedureScene.MainCharacter == trainee))
                {
                    return script as ProcedureScriptTraineeExam;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds viewers (X-ray, radiology, pathology) in the exam room, which are not used by anybody.
        /// Beamer screens are not used by trainee, they are on through the whole exam.
        /// </summary>
        public static List<TileObject> FindFreeViewers(Room examRoom)
        {
            List<TileObject> viewers = new List<TileObject>();
            if (examRoom == null)
            {
                return viewers;
            }

            foreach (string tag in new string[] { Tags.Vanilla.XrayViewer, Tags.Vanilla.RadiologyViewer, Tags.Vanilla.PathologyViewer })
            {
                foreach (TileObject viewer in MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { tag }, AccessRights.STAFF, true))
                {
                    if ((viewer.User == null) && (!viewers.Contains(viewer)))
                    {
                        viewers.Add(viewer);
                    }
                }
            }

            return viewers;
        }

        /// <summary>
        /// Turns on or off all beamer screens in the exam room (like vanilla training does, frame 1 = on, frame 0 = off).
        /// </summary>
        /// <returns><c>true</c> when the exam room has a beamer screen.</returns>
        public static bool SetBeamerScreensEnabled(Room examRoom, bool enabled)
        {
            if (examRoom == null)
            {
                return false;
            }

            List<TileObject> screens = MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { Tags.Vanilla.BeamerScreen }, AccessRights.STAFF, true);
            if (screens.Count == 0)
            {
                return false;
            }

            TraineeExamHelper.SetViewerGroupEnabled(examRoom, screens[0], enabled);
            return true;
        }

        /// <summary>
        /// Tags of viewer groups (X-ray viewers, radiology viewers, pathology viewers, beamer screens).
        /// </summary>
        private static readonly string[] ViewerGroupTags = new string[] { Tags.Vanilla.XrayViewer, Tags.Vanilla.RadiologyViewer, Tags.Vanilla.PathologyViewer, Tags.Vanilla.BeamerScreen };

        /// <summary>
        /// Turns on or off the viewer and all viewers of the same group in the exam room (like vanilla examinations do, e.g. all X-ray viewers
        /// in X-ray room show the same image). Turned on X-ray viewers show the same random image, other viewers and beamer screens show the image.
        /// Forced animation frame (frame 0 = off), non-automatic light is switched too.
        /// </summary>
        public static void SetViewerGroupEnabled(Room examRoom, TileObject viewer, bool enabled)
        {
            GameDBObject entry = viewer.m_state.m_gameDBObject.Entry;
            string groupTag = Array.Find(TraineeExamHelper.ViewerGroupTags, tag => entry.HasTag(tag));

            // X-ray viewer has 4 images (frames 1 - 4), other viewers 1 image
            int frame = enabled ? ((groupTag == Tags.Vanilla.XrayViewer) ? UnityEngine.Random.Range(1, 5) : 1) : 0;

            List<TileObject> group = ((examRoom != null) && (groupTag != null))
                ? MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { groupTag }, AccessRights.STAFF, true)
                : new List<TileObject>();
            if (!group.Contains(viewer))
            {
                group.Add(viewer);
            }

            foreach (TileObject groupViewer in group)
            {
                GameDBObject groupEntry = groupViewer.m_state.m_gameDBObject.Entry;

                if ((groupEntry.LightRange > 0) && (!groupEntry.LightAutomatic))
                {
                    groupViewer.SetLightEnabled(enabled);
                }

                groupViewer.GetComponent<AnimatedObjectComponent>()?.ForceFrame(frame);
            }
        }

        /// <summary>
        /// Checks if the chair in the exam room has a computer (computer used from the chair).
        /// </summary>
        public static bool HasChairComputer(Room examRoom, TileObject chair)
        {
            return TraineeExamHelper.GetChairComputers(examRoom, chair).Count > 0;
        }

        /// <summary>
        /// Gets computers in the exam room, which are used from the chair.
        /// </summary>
        private static List<TileObject> GetChairComputers(Room examRoom, TileObject chair)
        {
            if ((examRoom == null) || (chair == null))
            {
                return new List<TileObject>();
            }

            return MapScriptInterface.Instance.FindAllObjectWithTags(examRoom, new string[] { Tags.Vanilla.Computer }, AccessRights.STAFF, true)
                .FindAll(computer => EmployeeComponent.GetChairForItem(computer) == chair);
        }

        /// <summary>
        /// Turns off all switchable equipment in the exam room, which is not used by anybody.
        /// The game has no flag for switchable objects; switchable are objects with light, which is not automatic
        /// (computers, laptops, TVs, X-ray viewers, lamps), and beamer screens (no light, switched by vanilla training).
        /// Turned off the same way as vanilla does: light disabled, animated object shows first frame.
        /// </summary>
        public static void TurnOffRoomEquipment(Room examRoom)
        {
            if (examRoom == null)
            {
                return;
            }

            Floor floor = Hospital.Instance.m_floors[examRoom.GetFloorIndex()];

            foreach (TileObject tileObject in examRoom.GetAllObjects(floor))
            {
                GameDBObject entry = tileObject.m_state.m_gameDBObject.Entry;
                bool switchable = ((entry.LightRange > 0) && (!entry.LightAutomatic)) || Array.Exists(TraineeExamHelper.ViewerGroupTags, tag => entry.HasTag(tag));

                if ((!switchable) || (tileObject.User != null))
                {
                    continue;
                }

                if (tileObject.m_state.m_lightEnabled)
                {
                    tileObject.SetLightEnabled(false);
                }

                AnimatedObjectComponent animatedObjectComponent = tileObject.GetComponent<AnimatedObjectComponent>();
                if (entry.m_animated && (animatedObjectComponent != null))
                {
                    animatedObjectComponent.ForceFrame(0);
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"exam room {examRoom.GetEntityID()}, equipment turned off");
        }

        private static float GetClosestDistance(Vector2f position, List<TileObject> objects)
        {
            float result = float.MaxValue;

            foreach (TileObject tileObject in objects)
            {
                result = Math.Min(result, new Vector2f(tileObject.m_state.m_position).subtract(position).length());
            }

            return result;
        }

        /// <summary>
        /// Gets available exam committee. The committee consists of the chairman chief (see <see cref="GetChairmanChief"/>),
        /// the committee consultant (see <see cref="GetCommitteeConsultant"/>) and random pedestrians up to <see cref="CommitteeSize"/> members.
        /// The chairman and the consultant (both in the same shift as the trainee) must be available (trainee waits),
        /// a missing chairman or consultant is replaced by a pedestrian.
        /// </summary>
        /// <returns><c>true</c> when the whole committee is available.</returns>
        public static bool GetAvailableCommittee(Entity trainee, Department trainingDepartment, out List<Entity> chiefs, out List<Entity> pedestrians)
        {
            chiefs = new List<Entity>();
            pedestrians = null;

            Entity chairman = TraineeExamHelper.GetChairmanChief(trainee);
            if (chairman != null)
            {
                if (!TraineeExamHelper.IsChiefAvailable(chairman))
                {
                    BehaviorDoctor doctor = chairman.GetComponent<BehaviorDoctor>();
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, chairman {chairman.Name} not available, state {((doctor != null) ? doctor.m_state.m_doctorState.ToString() : "NULL")}, reserved {((doctor != null) && doctor.GetReserved())}, procedure busy {chairman.GetComponent<ProcedureComponent>().IsBusy()}");
                    return false;
                }

                chiefs.Add(chairman);
            }

            Entity consultant = TraineeExamHelper.GetCommitteeConsultant(trainee);
            if ((consultant != null) && (!chiefs.Contains(consultant)))
            {
                if (!TraineeExamHelper.IsCommitteeConsultantAvailable(consultant))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, consultant {consultant.Name} not available, procedure busy {consultant.GetComponent<ProcedureComponent>().IsBusy()}, walking {consultant.GetComponent<WalkComponent>().IsBusy()}");
                    return false;
                }

                chiefs.Add(consultant);
            }

            int pedestriansCount = TraineeExamHelper.CommitteeSize - chiefs.Count;
            pedestrians = TraineeExamHelper.GetAvailablePedestrians(pedestriansCount);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, chiefs {chiefs.Count.ToString(CultureInfo.InvariantCulture)}, pedestrians {pedestrians.Count.ToString(CultureInfo.InvariantCulture)} of {pedestriansCount.ToString(CultureInfo.InvariantCulture)}");

            return pedestrians.Count >= pedestriansCount;
        }

        /// <summary>
        /// Interval of checking needs of trainee and chiefs waiting for exam (needs are fulfilled only while waiting).
        /// </summary>
        public const float NeedsCheckIntervalHours = 10f / 60f;

        /// <summary>
        /// Chiefs in training, which finished training session and wait for exam instead of next training session.
        /// Not saved, after loading saved game the chief starts next training session and waits again after it.
        /// </summary>
        private static readonly HashSet<Entity> m_chiefsWaitingForExam = new HashSet<Entity>();

        /// <summary>
        /// Game time (hours since game start) of next needs check of chiefs waiting for exam (in training or held).
        /// Not saved, after loading saved game the first check is after the check interval.
        /// </summary>
        private static readonly Dictionary<Entity, float> m_chiefsNextNeedsCheck = new Dictionary<Entity, float>();

        public static void StartChiefWaitingForExam(Entity chief)
        {
            TraineeExamHelper.m_chiefsWaitingForExam.Add(chief);
            TraineeExamHelper.m_chiefsNextNeedsCheck[chief] = TraineeExamHelper.GetGameTimeHours() + TraineeExamHelper.NeedsCheckIntervalHours;
        }

        /// <summary>
        /// Stops waiting of chief in training or held chief (also clears needs check).
        /// </summary>
        public static void StopChiefWaitingForExam(Entity chief)
        {
            TraineeExamHelper.m_chiefsWaitingForExam.Remove(chief);
            TraineeExamHelper.m_chiefsNextNeedsCheck.Remove(chief);
        }

        public static bool IsChiefWaitingForExam(Entity chief)
        {
            return TraineeExamHelper.m_chiefsWaitingForExam.Contains(chief);
        }

        /// <summary>
        /// Sends chief waiting for exam (in training or held) to his/her workplace, walking is started again when it was interrupted.
        /// </summary>
        public static void GoToWorkplaceWhileWaiting(Entity chief)
        {
            if (!chief.GetComponent<WalkComponent>().IsBusy())
            {
                WorkplaceHelper.GoToWorkplace(chief);
            }
        }

        /// <summary>
        /// Checks if it is time to check needs of chief waiting for exam (each <see cref="NeedsCheckIntervalHours"/>).
        /// </summary>
        public static bool IsChiefNeedsCheckTime(Entity chief)
        {
            float gameTimeHours = TraineeExamHelper.GetGameTimeHours();
            float nextNeedsCheck;

            if (!TraineeExamHelper.m_chiefsNextNeedsCheck.TryGetValue(chief, out nextNeedsCheck))
            {
                // first check (e.g. after loading saved game) after check interval
                TraineeExamHelper.m_chiefsNextNeedsCheck[chief] = gameTimeHours + TraineeExamHelper.NeedsCheckIntervalHours;
                return false;
            }

            if (gameTimeHours < nextNeedsCheck)
            {
                return false;
            }

            TraineeExamHelper.m_chiefsNextNeedsCheck[chief] = gameTimeHours + TraineeExamHelper.NeedsCheckIntervalHours;
            return true;
        }

        /// <summary>
        /// Updates chief in training waiting for exam: the chief goes to his/her workplace and waits there,
        /// needs are checked periodically (like for trainee waiting at workplace).
        /// </summary>
        /// <returns><c>true</c> when the chief has to fulfill needs (the chief has to stop waiting).</returns>
        public static bool UpdateChiefWaitingForExam(Entity chief)
        {
            TraineeExamHelper.GoToWorkplaceWhileWaiting(chief);

            return TraineeExamHelper.IsChiefNeedsCheckTime(chief) && TraineeExamHelper.IsNeededFulfillNeeds(chief);
        }

        private static float GetGameTimeHours()
        {
            return (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();
        }

        /// <summary>
        /// Checks if any trainee with scheduled exam (in the same shift, shift not over) needs the chief in exam committee.
        /// The trainee may be temporarily away (e.g. fulfilling needs), the chief keeps waiting.
        /// </summary>
        public static bool IsChiefNeededForExam(Entity chief)
        {
            return TraineeExamHelper.GetTraineeNeedingChief(chief) != null;
        }

        /// <summary>
        /// Checks if the chief has to be held for committee of scheduled exam (see <see cref="HoldChiefsForScheduledExams"/>):
        /// the chief is needed in committee and Training department has an exam room.
        /// </summary>
        public static bool IsChiefToHoldForExam(Entity chief)
        {
            if (!TraineeExamHelper.IsCommitteeScheduled(chief))
            {
                // fast path, the chief is not in committee of any scheduled exam
                return false;
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            return (trainingDepartment != null) && (!trainingDepartment.IsClosed())
                && TraineeExamHelper.HasExamRoom(trainingDepartment)
                && TraineeExamHelper.IsChiefNeededForExam(chief);
        }

        /// <summary>
        /// Gets the trainee with scheduled exam (in the same shift, shift not over), which needs the chief (chairman) or the consultant in exam committee.
        /// </summary>
        /// <returns>The trainee, or <c>null</c> when no trainee needs the chief.</returns>
        public static Entity GetTraineeNeedingChief(Entity chief)
        {
            if (!TraineeExamHelper.IsCommitteeScheduled(chief))
            {
                // the chief is not in committee of any scheduled exam (see SyncCommitteeMarkers)
                return null;
            }

            Shift chiefShift = chief.GetComponent<EmployeeComponent>().m_state.m_shift;
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            if (trainingDepartment == null)
            {
                return null;
            }

            // employees of all departments take the exam (not only trainees in training department)
            foreach (Department department in Hospital.Instance.m_departments)
            {
                DepartmentPersistentData data = department.m_departmentPersistentData;
                foreach (List<EntityIDPointer<Entity>> employees in new List<EntityIDPointer<Entity>>[] { data.m_doctors, data.m_nurses, data.m_labSpecialists, data.m_civilianEmployees })
                {
                    foreach (EntityIDPointer<Entity> employeePointer in employees)
                    {
                        Entity trainee = employeePointer.GetEntity();

                        if ((trainee == null)
                            || (trainee == chief)
                            || (trainee.GetComponent<EmployeeComponent>().m_state.m_shift != chiefShift)
                            || (!TraineeExamHelper.IsExamScheduled(trainee))
                            || TraineeExamHelper.IsShiftOver(trainee))
                        {
                            continue;
                        }

                        if (TraineeExamHelper.GetCommitteeEmployees(trainee).Contains(chief))
                        {
                            return trainee;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the exam script, where the character is a committee member.
        /// </summary>
        /// <returns>The exam script, or <c>null</c> when the character is not in any exam committee.</returns>
        public static ProcedureScriptTraineeExam GetCommitteeExam(Entity member)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                ProcedureScriptTraineeExam exam = script as ProcedureScriptTraineeExam;

                if ((exam != null)
                    && (exam.m_stateData.m_procedureScene.m_doctors.Exists(p => p.GetEntity() == member)
                        || exam.m_stateData.m_procedureScene.m_indistinctEmployees.Exists(p => p.GetEntity() == member)))
                {
                    return exam;
                }
            }

            return null;
        }

        /// <summary>
        /// Pedestrians in exam committee, they are controlled by the exam script.
        /// Not saved, exam scripts register their pedestrians on each update.
        /// </summary>
        private static readonly HashSet<Entity> m_committeePedestrians = new HashSet<Entity>();

        public static void RegisterCommitteePedestrian(Entity pedestrian)
        {
            if (pedestrian != null)
            {
                TraineeExamHelper.m_committeePedestrians.Add(pedestrian);
            }
        }

        public static void UnregisterCommitteePedestrian(Entity pedestrian)
        {
            if (pedestrian != null)
            {
                TraineeExamHelper.m_committeePedestrians.Remove(pedestrian);
            }
        }

        /// <summary>
        /// Checks if the pedestrian is a member of exam committee.
        /// </summary>
        /// <param name="searchScripts">Searches running exam scripts too (registration is lost after loading saved game).</param>
        public static bool IsCommitteePedestrian(Entity pedestrian, bool searchScripts)
        {
            if (TraineeExamHelper.m_committeePedestrians.Contains(pedestrian))
            {
                return true;
            }

            if (searchScripts)
            {
                foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
                {
                    if ((script is ProcedureScriptTraineeExam) && script.m_stateData.m_procedureScene.m_indistinctEmployees.Exists(p => p.GetEntity() == pedestrian))
                    {
                        TraineeExamHelper.RegisterCommitteePedestrian(pedestrian);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the department of trainee's specialization (second specialization preferred).
        /// </summary>
        /// <returns>The department in hospital, or <c>null</c> when trainee has no specialization or no department matches.</returns>
        public static Department GetSpecializationDepartment(Entity trainee)
        {
            SkillSet skillSet = trainee.GetComponent<EmployeeComponent>().m_state.m_skillSet;

            foreach (Skill specialization in new Skill[] { skillSet.m_specialization2, skillSet.m_specialization1 })
            {
                Department department = TraineeExamHelper.GetDepartmentOfSpecialization(specialization);
                if (department != null)
                {
                    return department;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the department of the specialization.
        /// </summary>
        /// <returns>The department in hospital, or <c>null</c> when no specialization or no department matches.</returns>
        private static Department GetDepartmentOfSpecialization(Skill specialization)
        {
            GameDBSkill skill = (specialization != null) ? specialization.m_gameDBSkill.Entry : null;
            if (skill == null)
            {
                return null;
            }

            foreach (Department department in Hospital.Instance.m_departments)
            {
                GameDBDepartment departmentType = department.GetDepartmentType();

                if (((departmentType.SecondDoctorSpecializations != null) && Array.Exists(departmentType.SecondDoctorSpecializations, s => s.Entry == skill))
                    || ((departmentType.FirstDoctorSpecialization != null) && (departmentType.FirstDoctorSpecialization.Entry == skill))
                    || ((departmentType.SurgerySpecialization != null) && (departmentType.SurgerySpecialization.Entry == skill)))
                {
                    return department;
                }
            }

            return null;
        }

        /// <summary>
        /// Checks if the member is in committee of exam of another trainee.
        /// </summary>
        public static bool IsInAnotherExam(Entity member, Entity trainee)
        {
            ProcedureScriptTraineeExam exam = TraineeExamHelper.GetCommitteeExam(member);

            return (exam != null) && (exam.m_stateData.m_procedureScene.MainCharacter != trainee);
        }

        /// <summary>
        /// Gets the committee consultant: an employee of the Consultant room of Training department of the same staff type
        /// (doctor, nurse, lab specialist, janitor) and shift as the trainee, not the trainee, not fired, without own pending exam
        /// and not in committee of another trainee's exam (so more exams run in parallel). The consultant with the highest level is chosen
        /// (the lowest entity ID when the levels are equal, so the choice is stable).
        /// </summary>
        /// <returns>The consultant, or <c>null</c> when there is none (replaced by pedestrian).</returns>
        public static Entity GetCommitteeConsultant(Entity trainee)
        {
            EmployeeComponent traineeEmployee = trainee.GetComponent<EmployeeComponent>();
            Entity chairman = TraineeExamHelper.GetChairmanChief(trainee);

            Entity best = null;
            int bestLevel = -1;

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                EmployeeComponent employeeComponent = character.GetComponent<EmployeeComponent>();

                if ((employeeComponent == null)
                    || (character == trainee)
                    || (character == chairman)
                    || (employeeComponent.m_state.m_shift != traineeEmployee.m_state.m_shift)
                    || (!ConsultantTrainingHelper.IsConsultant(employeeComponent))
                    || (!TraineeConsultationHelper.IsSameStaffType(character, trainee))
                    || employeeComponent.IsFired()
                    || TraineeExamHelper.IsExamPending(character)
                    || TraineeExamHelper.IsInAnotherExam(character, trainee))
                {
                    continue;
                }

                int level = employeeComponent.m_state.m_level;
                if ((best == null) || (level > bestLevel) || ((level == bestLevel) && (character.GetEntityID() < best.GetEntityID())))
                {
                    best = character;
                    bestLevel = level;
                }
            }

            return best;
        }

        /// <summary>
        /// Checks if the committee consultant is available for the exam: idle at workplace (no patient, no procedure, not walking, not reserved),
        /// in his/her shift, without critical need. The consultant marked for committee of scheduled exam does not start own training session
        /// nor trainee consultation (see <see cref="IsCommitteeScheduled"/>), so he/she is free after the current one.
        /// </summary>
        public static bool IsCommitteeConsultantAvailable(Entity consultant)
        {
            Behavior behavior = consultant.GetComponent<Behavior>();

            return (behavior != null)
                && (!behavior.GetReserved())
                && TraineeConsultationHelper.IsIdle(consultant)
                && (!consultant.GetComponent<ProcedureComponent>().IsBusy())
                && (!consultant.GetComponent<WalkComponent>().IsBusy())
                && (!TraineeExamHelper.IsShiftOver(consultant))
                && (!TraineeExamHelper.IsNeededGoHome(consultant))
                && (!NeedsHelper.HasCriticalNeed(consultant))
                && (TraineeExamHelper.GetCommitteeExam(consultant) == null)
                && (TraineeConsultationHelper.GetConsultantConsultation(consultant) == null);
        }

        /// <summary>
        /// Cancels browsing of committee employee (doctor, nurse, lab specialist), before he/she is controlled by procedure script.
        /// </summary>
        public static void CancelBrowsing(Entity employee)
        {
            employee.GetComponent<BehaviorDoctor>()?.CancelBrowsing();
            employee.GetComponent<BehaviorNurse>()?.CancelBrowsing();
            employee.GetComponent<BehaviorLabSpecialist>()?.CancelBrowsing();
        }

        /// <summary>
        /// Reservation (procedure loc ID) of chief held for exam committee, saved with the game.
        /// </summary>
        public const string CommitteeReservation = "AGC_TRAINEE_EXAM_COMMITTEE";

        /// <summary>
        /// Checks if the chief is available for exam committee: held for exam, free,
        /// or in training waiting for exam.
        /// </summary>
        public static bool IsChiefAvailable(Entity chief)
        {
            BehaviorDoctor doctor = chief.GetComponent<BehaviorDoctor>();

            if ((doctor == null) || chief.GetComponent<ProcedureComponent>().IsBusy())
            {
                return false;
            }

            if (TraineeExamHelper.IsChiefHeld(chief))
            {
                return true;
            }

            if ((doctor.m_state.m_doctorState == DoctorState.Training) && (!doctor.GetReserved()))
            {
                // chief in training finished training session and waits for exam
                return TraineeExamHelper.IsChiefWaitingForExam(chief);
            }

            return TraineeExamHelper.IsChiefFree(chief);
        }

        /// <summary>
        /// Checks if the chief is in hospital and not busy (no patient, no procedure, not reserved).
        /// Filing reports does not count as busy, it can be interrupted (see <see cref="HoldAvailableChiefs"/>).
        /// </summary>
        public static bool IsChiefFree(Entity chief)
        {
            BehaviorDoctor doctor = chief.GetComponent<BehaviorDoctor>();

            if ((doctor == null) || doctor.GetReserved())
            {
                return false;
            }

            if (chief.GetComponent<ProcedureComponent>().IsBusy())
            {
                return (doctor.m_state.m_doctorState == DoctorState.FilingReports) && (TraineeExamHelper.GetFilingReportsScript(chief) != null);
            }

            switch (doctor.m_state.m_doctorState)
            {
                case DoctorState.Idle:
                case DoctorState.FilingReports:
                case DoctorState.FillingFreeTime:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Checks if the chief is held for exam committee (reserved, does not take patients).
        /// </summary>
        public static bool IsChiefHeld(Entity chief)
        {
            BehaviorDoctor doctor = chief.GetComponent<BehaviorDoctor>();

            return (doctor != null)
                && (doctor.m_state.m_doctorState == DoctorState.OverridenReservedForProcedure)
                && (chief.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID == TraineeExamHelper.CommitteeReservation);
        }

        /// <summary>
        /// Holds the chairman chief needed in trainee's exam committee as soon as he/she is free, so he/she does not take new patients
        /// and waits until the whole committee is available. Chiefs in training are handled in training (see EmployeeComponentPatch).
        /// Held chief is released, when not needed anymore or his/her shift is over (see BehaviorDoctorPatch.CheckPatientReservationPrefix).
        /// The committee consultant is held only by the committee marker (see <see cref="IsCommitteeConsultantAvailable"/>).
        /// </summary>
        public static void HoldAvailableChiefs(Entity trainee, Department trainingDepartment)
        {
            Shift traineeShift = trainee.GetComponent<EmployeeComponent>().m_state.m_shift;

            List<Entity> candidates = new List<Entity>();
            TraineeExamHelper.AddChairman(candidates, trainee);

            foreach (Entity chief in candidates)
            {
                BehaviorDoctor doctor = chief.GetComponent<BehaviorDoctor>();

                if ((doctor == null)
                    || (chief.GetComponent<EmployeeComponent>().m_state.m_shift != traineeShift)
                    || (doctor.m_state.m_doctorState == DoctorState.Training)
                    || TraineeExamHelper.IsChiefHeld(chief)
                    || (!TraineeExamHelper.IsCommitteeScheduled(chief))
                    || (!TraineeExamHelper.IsChiefFree(chief)))
                {
                    continue;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, holding chief {chief.Name} for exam committee");

                // interrupt filing reports, remaining reports are filed later
                ProcedureScriptDoctorFilingReports filingReports = TraineeExamHelper.GetFilingReportsScript(chief);
                if (filingReports != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, chief {chief.Name} stops filing reports");

                    filingReports.SwitchState(ProcedureScriptDoctorFilingReports.STATE_IDLE);
                }

                doctor.CancelBrowsing();
                doctor.SetReserved(true, TraineeExamHelper.CommitteeReservation, null);
            }
        }

        private static ProcedureScriptDoctorFilingReports GetFilingReportsScript(Entity chief)
        {
            ProcedureComponent procedureComponent = chief.GetComponent<ProcedureComponent>();

            return procedureComponent.IsBusy() ? (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptDoctorFilingReports) : null;
        }

        /// <summary>
        /// Checks if the employee's shift is over (or employee is fired, department is closed), regardless of reservation.
        /// </summary>
        public static bool IsShiftOver(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            Department department = employeeComponent.m_state.m_department.GetEntity();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            return employeeComponent.IsFired()
                || ((department != null) && department.IsClosed())
                || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (UnityEngine.Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1));
        }

        /// <summary>
        /// Checks if the employee (trainee or committee member) is in running trainee exam after the end of his/her shift.
        /// The trainee waiting at workplace for free exam room and committee is not in the exam yet.
        /// </summary>
        public static bool IsInExamAfterShift(Entity employee)
        {
            if (!TraineeExamHelper.IsShiftOver(employee))
            {
                return false;
            }

            if (TraineeExamHelper.GetCommitteeExam(employee) != null)
            {
                return true;
            }

            ProcedureScriptTraineeExam exam = TraineeExamHelper.GetActiveExam(employee);

            return (exam != null)
                && (exam.m_stateData.m_state != ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE)
                && (exam.m_stateData.m_state != ProcedureScriptTraineeExam.STATE_AT_WORKPLACE);
        }

        /// <summary>
        /// Finds pedestrians, which are waiting off map or walking on the street,
        /// not doing any procedure (e.g. pharmacy) and not in another exam committee.
        /// </summary>
        public static List<Entity> GetAvailablePedestrians(int count)
        {
            List<Entity> pedestrians = new List<Entity>();

            if (count <= 0)
            {
                return pedestrians;
            }

            // pedestrians in suits are preferred, then casual pedestrians without shorts, then any pedestrians
            List<Entity> business = new List<Entity>();
            List<Entity> casual = new List<Entity>();
            List<Entity> shorts = new List<Entity>();

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                BehaviorPedestrian pedestrian = character.GetComponent<BehaviorPedestrian>();

                if (pedestrian == null)
                {
                    continue;
                }

                bool available;
                switch (pedestrian.m_state.m_state)
                {
                    case BehaviorPedestrianState.Idle:
                    case BehaviorPedestrianState.Walking:
                    case BehaviorPedestrianState.IdleAtDestination:
                    case BehaviorPedestrianState.WalkingBack:
                        available = true;
                        break;
                    default:
                        available = false;
                        break;
                }

                if (available
                    && (!character.GetComponent<ProcedureComponent>().IsBusy())
                    && (!TraineeExamHelper.IsCommitteePedestrian(character, false)))
                {
                    switch (TraineeExamHelper.GetPedestrianClothing(character))
                    {
                        case PedestrianClothing.Business:
                            business.Add(character);
                            break;
                        case PedestrianClothing.Casual:
                            casual.Add(character);
                            break;
                        default:
                            shorts.Add(character);
                            break;
                    }

                    if (business.Count >= count)
                    {
                        // enough pedestrians in suits
                        break;
                    }
                }
            }

            foreach (List<Entity> group in new List<Entity>[] { business, casual, shorts })
            {
                foreach (Entity pedestrian in group)
                {
                    if (pedestrians.Count >= count)
                    {
                        return pedestrians;
                    }

                    pedestrians.Add(pedestrian);
                }
            }

            return pedestrians;
        }

        private enum PedestrianClothing
        {
            Business,
            Casual,
            Shorts
        }

        /// <summary>
        /// Clothing of pedestrian: business style (suit), casual style without shorts, or shorts.
        /// </summary>
        private static PedestrianClothing GetPedestrianClothing(Entity pedestrian)
        {
            Clothes clothes = pedestrian.GetComponent<AnimModelComponent>()?.m_state.m_clothes;
            GameDBClothingStyle style = (clothes != null) ? clothes.m_gameDBClothingStyle.Entry : null;
            GameDBClothes bottom = (clothes != null) ? clothes.m_bottom.Entry : null;

            if ((style != null)
                && ((style.DatabaseID.ToString() == ClothingStyles.Vanilla.CLTHSTL_MALE_BUSINESS) || (style.DatabaseID.ToString() == ClothingStyles.Vanilla.CLTHSTL_FEMALE_BUSINESS)))
            {
                return PedestrianClothing.Business;
            }

            if ((bottom != null)
                && ((bottom.DatabaseID.ToString() == ClothingStyles.Vanilla.CLOTHES_MALE_SHORTS) || (bottom.DatabaseID.ToString() == ClothingStyles.Vanilla.CLOTHES_FEMALE_SHORTS)))
            {
                return PedestrianClothing.Shorts;
            }

            return PedestrianClothing.Casual;
        }

        /// <summary>
        /// Gets the chief, who is the committee chairman: the chief of the department of trainee's specialization,
        /// when he/she does not exist (no department, no chief, opposite shift than the trainee, the trainee, the training department chief, fired or with own pending exam),
        /// the chief of Emergency department (the same conditions).
        /// </summary>
        /// <returns>The chairman chief, or <c>null</c> when the chairman is replaced by a pedestrian.</returns>
        public static Entity GetChairmanChief(Entity trainee)
        {
            Shift traineeShift = trainee.GetComponent<EmployeeComponent>().m_state.m_shift;
            Entity trainingChief = TraineeExamHelper.GetChief(MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment)));

            Department[] departments = new Department[]
            {
                TraineeExamHelper.GetSpecializationDepartment(trainee),
                MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency))
            };

            foreach (Department department in departments)
            {
                Entity chief = TraineeExamHelper.GetChief(department);

                if ((chief == null)
                    || (chief == trainee)
                    || (chief == trainingChief)
                    || TraineeExamHelper.IsFired(chief)
                    || TraineeExamHelper.IsExamPending(chief)
                    || (chief.GetComponent<EmployeeComponent>().m_state.m_shift != traineeShift))
                {
                    continue;
                }

                return chief;
            }

            return null;
        }

        private static Entity GetChief(Department department)
        {
            return ((department != null) && (department.m_departmentPersistentData.m_chiefDoctor != null))
                ? department.m_departmentPersistentData.m_chiefDoctor.GetEntity()
                : null;
        }

        /// <summary>
        /// Adds the chairman chief (see <see cref="GetChairmanChief"/>) to candidates.
        /// </summary>
        private static void AddChairman(List<Entity> chiefs, Entity trainee)
        {
            Entity chief = TraineeExamHelper.GetChairmanChief(trainee);

            if ((chief != null) && (!chiefs.Contains(chief)))
            {
                chiefs.Add(chief);
            }
        }

        /// <summary>
        /// Checks if the employee is fired. Once in the exam room, the trainee and the committee ignore end of shift,
        /// only firing interrupts the exam.
        /// </summary>
        public static bool IsFired(Entity employee)
        {
            EmployeeComponent employeeComponent = employee?.GetComponent<EmployeeComponent>();

            return (employeeComponent != null) && employeeComponent.IsFired();
        }

        /// <summary>
        /// Checks if the employee has to go home (end of shift, fired, department closed).
        /// No side effects.
        /// </summary>
        public static bool IsNeededGoHome(Entity character)
        {
            BehaviorDoctor doctor = character.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                return BehaviorDoctorPatch.IsNeededHandleGoHome(doctor);
            }

            BehaviorNurse nurse = character.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                return BehaviorNursePatch.IsNeededHandleGoHome(nurse);
            }

            BehaviorLabSpecialist labSpecialist = character.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                return BehaviorLabSpecialistPatch.IsNeededHandleGoHome(labSpecialist);
            }

            BehaviorJanitor janitor = character.GetComponent<BehaviorJanitor>();
            if (janitor != null)
            {
                return BehaviorJanitorPatch.IsNeededHandleGoHome(janitor);
            }

            return false;
        }

        /// <summary>
        /// Checks if the employee wants to fulfill any need, with the same thresholds as employee behaviors.
        /// No side effects, unlike IsNeededHandleFullfillNeeds() of behaviors, which also starts the need procedure.
        /// </summary>
        public static bool IsNeededFulfillNeeds(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return false;
            }

            Need rest = moodComponent.GetNeed(Needs.Vanilla.Rest);
            bool hardWorker = character.GetComponent<PerkComponent>()?.m_perkSet.HasPerk(Perks.Vanilla.HardWorker) ?? false;

            foreach (Need need in moodComponent.GetNeedsSortedFromMostCritical())
            {
                if ((need.m_currentValue > UnityEngine.Random.Range(Tweakable.Mod.FulfillNeedsThreshold(), Needs.NeedMaximum)) || (need.m_currentValue > Tweakable.Mod.FulfillNeedsThresholdCritical()))
                {
                    if ((need == rest) && (need.m_currentValue <= Tweakable.Mod.FulfillNeedsThresholdCritical()) && hardWorker)
                    {
                        // skip rest, hard worker does not take free time breaks
                        continue;
                    }

                    if (NeedsHelper.IsWaitingForLunch(character, need))
                    {
                        // skip snack, wait for lunch
                        continue;
                    }

                    return true;
                }
            }

            return false;
        }
    }
}
