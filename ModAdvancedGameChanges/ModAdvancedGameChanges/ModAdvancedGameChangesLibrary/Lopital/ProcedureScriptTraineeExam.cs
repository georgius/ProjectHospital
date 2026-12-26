using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    public class ProcedureScriptTraineeExam : ProcedureScriptMod
    {
        public ProcedureScriptTraineeExam()
            : base()
        {
        }

        public override void Activate()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, activating script {this.m_stateData.m_scriptName}");

            // first step, trainee returns to his/her workplace
            this.SwitchState(ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptTraineeExam.STATE_IDLE;
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            // in break the trainee fulfills needs with a need procedure, which temporarily takes trainee's procedure slot
            // (the exam script keeps running in procedure manager), the slot is given back to the exam after the need procedure
            ProcedureComponent procedureComponent = this.m_stateData.m_procedureScene.MainCharacter.GetComponent<ProcedureComponent>();
            ProcedureScript currentScript = procedureComponent.m_state.m_currentProcedureScript.GetEntity();
            if ((currentScript == null) && (!this.IsIdle()))
            {
                procedureComponent.m_state.m_currentProcedureScript = this;
            }
            else if ((currentScript != null) && (currentScript != this) && (this.m_stateData.m_state != ProcedureScriptTraineeExam.STATE_EXAM_BREAK))
            {
                // trainee still fulfills need after break was interrupted (e.g. committee member fired), wait
                return;
            }

            if (!this.m_sittingAnimationRestored)
            {
                // first update after loading saved game (or after start): seated participants get looping sitting animation,
                // nobody works on computer after loading (not saved), a saved typing or non-looping animation would stay
                this.m_sittingAnimationRestored = true;
                this.RestoreSittingAnimations();
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE:
                    this.UpdateStateGoingToWorkplace();
                    break;
                case ProcedureScriptTraineeExam.STATE_AT_WORKPLACE:
                    this.UpdateStateAtWorkplace(deltaTime);
                    break;
                case ProcedureScriptTraineeExam.STATE_GOING_TO_EXAM_ROOM:
                    this.UpdateStateGoingToExamRoom();
                    break;
                case ProcedureScriptTraineeExam.STATE_COMMITTEE_CHIEF_SPEECH:
                    this.UpdateStateCommitteeChiefSpeech(deltaTime);
                    break;
                case ProcedureScriptTraineeExam.STATE_CONSULTANT_SPEECH:
                    this.UpdateStateConsultantSpeech(deltaTime);
                    break;
                case ProcedureScriptTraineeExam.STATE_EXAM_QUESTION:
                    this.UpdateStateExamQuestion(deltaTime);
                    break;
                case ProcedureScriptTraineeExam.STATE_EXAM_BREAK:
                    this.UpdateStateExamBreak(deltaTime);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Status text of exam committee member (the member is not main character of the script).
        /// </summary>
        public string GetCommitteeStatusText(Entity member)
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_COMMITTEE_CHIEF_SPEECH:
                    return (member == this.GetParticipant(this.GetParticipants(), ProcedureScriptTraineeExam.PARAM_CHAIRMAN))
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GIVING_SPEECH, new string[0])
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_SPEECH, new string[0]);
                case ProcedureScriptTraineeExam.STATE_CONSULTANT_SPEECH:
                    return (member == this.GetParticipant(this.GetParticipants(), ProcedureScriptTraineeExam.PARAM_CONSULTANT))
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GIVING_SPEECH, new string[0])
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_CONSULTANT_SPEECH, new string[0]);
                case ProcedureScriptTraineeExam.STATE_EXAM_BREAK:
                    return TraineeExamHelper.IsFulfillingNeed(member)
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK_NEEDS, new string[0])
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK, new string[0]);
                case ProcedureScriptTraineeExam.STATE_EXAM_QUESTION:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_EXAM, new string[0]);
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GOING, new string[0]);
            }
        }

        public override string GetStatusText()
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_WORKPLACE, new string[0]);
                case ProcedureScriptTraineeExam.STATE_AT_WORKPLACE:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING, new string[0]);
                case ProcedureScriptTraineeExam.STATE_GOING_TO_EXAM_ROOM:
                    // trainee sits on his/her chair, committee is still coming
                    return this.m_stateData.m_procedureScene.MainCharacter.GetComponent<WalkComponent>().IsSittingOn(this.m_stateData.m_procedureScene.m_equipment[0].GetEntity())
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING_FOR_COMMITTEE, new string[0])
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_EXAM_ROOM, new string[0]);
                case ProcedureScriptTraineeExam.STATE_COMMITTEE_CHIEF_SPEECH:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_SPEECH, new string[0]);
                case ProcedureScriptTraineeExam.STATE_CONSULTANT_SPEECH:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_CONSULTANT_SPEECH, new string[0]);
                case ProcedureScriptTraineeExam.STATE_EXAM_BREAK:
                    return TraineeExamHelper.IsFulfillingNeed(this.m_stateData.m_procedureScene.MainCharacter)
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK_NEEDS, this.GetProgressTextParams(false))
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK, this.GetProgressTextParams(false));
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_TRAINEE_EXAM, this.GetProgressTextParams(true));
            }
        }

        /// <summary>
        /// Exam progress for trainee's status: question, count of questions and exam rating (gained points in percent of maximum points of finished questions).
        /// </summary>
        /// <param name="inQuestion"><c>true</c> in exam question (the current question is the next one), <c>false</c> in break (the last finished question).</param>
        private string[] GetProgressTextParams(bool inQuestion)
        {
            int finishedQuestions = (int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_FINISHED_QUESTIONS];
            int questionsCount = this.GetExamQuestionsCount();
            int question = System.Math.Min(inQuestion ? (finishedQuestions + 1) : finishedQuestions, questionsCount);

            int maximumPoints = TraineeExamHelper.GetExamMaximumPoints(finishedQuestions);
            string rating = (maximumPoints > 0)
                ? (UnityEngine.Mathf.RoundToInt(this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_POINTS] * 100f / maximumPoints).ToString(CultureInfo.InvariantCulture) + " %")
                : "-";

            return new string[] { question.ToString(CultureInfo.InvariantCulture), questionsCount.ToString(CultureInfo.InvariantCulture), rating };
        }

        // interrupted exam (going home, fulfilling needs) stays pending and is taken again before the next training
        // (see EmployeeComponentPatch.GoToTrainingPrefix), going home and fulfilling needs are handled by employee behavior
        // after the exam script is finished

        private void UpdateStateGoingToWorkplace()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (TraineeExamHelper.IsNeededGoHome(mainCharacter))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, going home");

                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return;
            }

            if (mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            // walking finished (or was lost, e.g. after loading saved game), check if trainee is at workplace
            switch (WorkplaceHelper.GoToWorkplace(mainCharacter))
            {
                case WorkplaceWalkResult.StartedWalking:
                case WorkplaceWalkResult.AlreadyWalking:
                    break;
                default:
                    // at workplace, or no workplace (trainee stays where he/she is)
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, arrived to workplace");

                    this.SwitchState(ProcedureScriptTraineeExam.STATE_AT_WORKPLACE);
                    break;
            }
        }

        private void UpdateStateAtWorkplace(float deltaTime)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (TraineeExamHelper.IsNeededGoHome(mainCharacter))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, going home");

                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return;
            }

            // needs are checked periodically, if a need procedure is not available,
            // the trainee returns to the exam and waits until next check
            if (DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) >= TraineeExamHelper.NeedsCheckIntervalHours)
            {
                this.m_stateData.m_timeInState = 0f;

                if (TraineeExamHelper.IsNeededFulfillNeeds(mainCharacter))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam interrupted, fulfilling needs");

                    this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                    return;
                }
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            // chiefs are held for exam committee as soon as they are free (checked each update, chiefs are free only for short time)
            TraineeExamHelper.HoldAvailableChiefs(mainCharacter, trainingDepartment);

            // free exam room and exam committee are checked periodically
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_CHECK_TIME] += deltaTime;
            if (DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_CHECK_TIME]) < ProcedureScriptTraineeExam.EXAM_CHECK_INTERVAL_HOURS)
            {
                return;
            }
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_CHECK_TIME] = 0f;

            Room examRoom;
            List<TileObject> chairs = TraineeExamHelper.FindFreeExamRoomChairs(trainingDepartment, out examRoom);
            List<Entity> chiefs;
            List<Entity> pedestrians;

            if (chairs == null)
            {
                // an exam room used by trainee consultation is free again after at most one training session, the exam waits for it
                if (TraineeExamHelper.HasExamRoom(trainingDepartment)
                    && (!TraineeConsultationHelper.IsExamRoomInConsultation(trainingDepartment))
                    && TraineeExamHelper.GetAvailableCommittee(mainCharacter, trainingDepartment, out chiefs, out pedestrians))
                {
                    // the committee is ready, but all exam rooms are used by other exams: the committee is not held waiting for a room,
                    // the exam is rescheduled to trainee's next shift (held chiefs are released, the trainee continues training)
                    Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, committee ready, no free exam room, trainee exam rescheduled to next shift");

                    TraineeExamHelper.RescheduleExam(mainCharacter);
                    TraineeExamHelper.SetNoExamRoomMarker(mainCharacter, SatisfationModifiers.Mod.TraineeExamNoExamRoom, true);
                    this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                }

                // no free exam room (or no exam room at all), wait
                return;
            }

            if (!TraineeExamHelper.GetAvailableCommittee(mainCharacter, trainingDepartment, out chiefs, out pedestrians))
            {
                // exam committee not available, wait
                return;
            }

            // trainee and committee are available, reserve exam room and committee, all go to exam room
            this.ReserveExam(examRoom, chairs, chiefs, pedestrians);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam room and committee reserved, going to exam room");

            TraineeExamHelper.AddExamNotification(
                mainCharacter,
                Notifications.Mod.AGC_NOTIF_TRAINEE_EXAM_STARTED,
                TraineeExamHelper.GetNextExamLevelText(mainCharacter),
                this.GetExamQuestionsCount().ToString(CultureInfo.InvariantCulture));

            this.SwitchState(ProcedureScriptTraineeExam.STATE_GOING_TO_EXAM_ROOM);
        }

        private void UpdateStateGoingToExamRoom()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.CheckExamInterrupted())
            {
                return;
            }

            // trainee and all committee members have to sit on their chairs,
            // walking is started again when it was lost (e.g. after loading saved game)
            bool allSitting = true;
            List<Entity> participants = this.GetParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                Entity participant = participants[i];
                TileObject chair = this.m_stateData.m_procedureScene.m_equipment[i].GetEntity();

                if ((participant == null) || (chair == null))
                {
                    // committee member or chair is lost, exam continues without
                    continue;
                }

                if (participant.GetComponent<BehaviorPedestrian>() != null)
                {
                    TraineeExamHelper.RegisterCommitteePedestrian(participant);
                }

                WalkComponent walkComponent = participant.GetComponent<WalkComponent>();
                if (walkComponent.IsSittingOn(chair) && (!walkComponent.IsBusy()))
                {
                    // seated participant turns on computer at his/her chair
                    TraineeExamHelper.SetChairComputersEnabled(this.m_stateData.m_procedureScene.m_room.GetEntity(), chair, true);
                    continue;
                }

                allSitting = false;

                if ((!walkComponent.IsBusy()) && (!walkComponent.IsWalkingTo(chair)) && (!walkComponent.IsSittingOn(chair)))
                {
                    walkComponent.GoSit(chair, MovementType.WALKING);
                }
            }

            if (allSitting)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee and committee in exam room, chairman's speech");

                // the first step of exam is chairman's speech
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL;
                this.SwitchState(ProcedureScriptTraineeExam.STATE_COMMITTEE_CHIEF_SPEECH);
            }
        }

        private void UpdateStateCommitteeChiefSpeech(float deltaTime)
        {
            // chairman's speech is followed by consultant's speech
            this.UpdateStateSpeech(
                deltaTime,
                ProcedureScriptTraineeExam.PARAM_CHAIRMAN,
                Tweakable.Mod.TraineeExamCommitteeChiefSpeechMinutes(),
                ProcedureScriptTraineeExam.STATE_CONSULTANT_SPEECH);
        }

        private void UpdateStateConsultantSpeech(float deltaTime)
        {
            this.UpdateStateSpeech(
                deltaTime,
                ProcedureScriptTraineeExam.PARAM_CONSULTANT,
                Tweakable.Mod.TraineeExamConsultantSpeechMinutes(),
                ProcedureScriptTraineeExam.STATE_EXAM_QUESTION);
        }

        /// <summary>
        /// Speech of committee member (speaker saved in param), the others listen. When the speech is finished, the script switches to next state.
        /// </summary>
        private void UpdateStateSpeech(float deltaTime, int speakerParam, int speechMinutes, string nextState)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.CheckExamInterrupted())
            {
                return;
            }

            foreach (EntityIDPointer<Entity> pedestrian in this.m_stateData.m_procedureScene.m_indistinctEmployees)
            {
                TraineeExamHelper.RegisterCommitteePedestrian(pedestrian.GetEntity());
            }

            if ((DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) * 60f) >= speechMinutes)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, speech {this.m_stateData.m_state} finished");

                this.SilenceParticipants();
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL;
                this.SwitchState(nextState);
                return;
            }

            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] += deltaTime;
            if (this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] < ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL)
            {
                return;
            }
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = 0f;

            // speaker speaks, listeners react from time to time:
            // trainee is nervous, other committee members agree
            List<Entity> participants = this.GetParticipants();
            Entity speaker = this.GetParticipant(participants, speakerParam);

            if (speaker != null)
            {
                speaker.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffStatement);
                speaker.GetComponent<SpeechComponent>().SetBubble(
                    (UnityEngine.Random.Range(0, 3) == 0) ? Speeches.Vanilla.Exclamation : Speeches.Vanilla.Answer,
                    ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);
            }

            if (UnityEngine.Random.Range(0, 3) == 0)
            {
                Entity listener = participants[UnityEngine.Random.Range(0, participants.Count)];

                if ((listener != null) && (listener != speaker))
                {
                    string bubble = (listener == mainCharacter)
                        ? Speeches.Vanilla.Sweating
                        : ((UnityEngine.Random.Range(0, 2) == 0) ? Speeches.Vanilla.Neutral : Speeches.Vanilla.ThumbUp);

                    listener.GetComponent<SpeechComponent>().SetBubble(bubble, ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);
                }
            }
        }

        /// <summary>
        /// Exam questions: committee examines the trainee (questions and answers), committee members at computers work on them from time to time.
        /// Count of finished questions is saved in params, when all questions are finished, the exam ends.
        /// </summary>
        private void UpdateStateExamQuestion(float deltaTime)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.CheckExamInterrupted())
            {
                return;
            }

            foreach (EntityIDPointer<Entity> pedestrian in this.m_stateData.m_procedureScene.m_indistinctEmployees)
            {
                TraineeExamHelper.RegisterCommitteePedestrian(pedestrian.GetEntity());
            }

            if (this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BEAMER_ON] == 0f)
            {
                // trainee turns on beamer screens at the start of the first exam question, they are on through the whole exam
                // (turned off with other equipment when the committee is released)
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BEAMER_ON] = 1f;

                if (TraineeExamHelper.SetBeamerScreensEnabled(this.m_stateData.m_procedureScene.m_room.GetEntity(), true))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee turns on beamer");

                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Exclamation, ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);
                }
            }

            if ((DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) * 60f) >= Tweakable.Mod.TraineeExamQuestionMinutes())
            {
                this.m_stateData.m_timeInState = 0f;
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_FINISHED_QUESTIONS] += 1f;

                int finishedQuestions = (int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_FINISHED_QUESTIONS];
                int questionsCount = this.GetExamQuestionsCount();

                // each committee member gives the trainee points by trainee's exam skill ratio with luck (see ExamLevelHelper.GetExamSkillRatio, ExamLevelHelper.ApplyExamLuck),
                // AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS x ratio rounded randomly down or up (the expected value is exactly the ratio of maximum points)
                int maximumQuestionPoints = Tweakable.Mod.TraineeExamQuestionPoints();
                EmployeeComponent employeeComponent = mainCharacter.GetComponent<EmployeeComponent>();
                int examLevel = ExamLevelHelper.GetNextExamLevel(employeeComponent);
                Skill examSkill = ExamLevelHelper.GetExamSkill(employeeComponent, examLevel);
                float skillRatio = ExamLevelHelper.GetExamSkillRatio(employeeComponent);
                float luck = this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_LUCK];
                float pointsRatio = ExamLevelHelper.ApplyExamLuck(skillRatio, luck);
                int questionPoints = 0;
                for (int i = 0; i < TraineeExamHelper.CommitteeSize; i++)
                {
                    int memberPoints = UnityEngine.Mathf.FloorToInt((maximumQuestionPoints * pointsRatio) + UnityEngine.Random.value);
                    questionPoints += UnityEngine.Mathf.Clamp(memberPoints, 0, maximumQuestionPoints);
                }
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_POINTS] += questionPoints;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam question {finishedQuestions.ToString(CultureInfo.InvariantCulture)} of {questionsCount.ToString(CultureInfo.InvariantCulture)} finished, exam level {examLevel.ToString(CultureInfo.InvariantCulture)}, tested skill {examSkill?.m_gameDBSkill.Entry.DatabaseID.ToString() ?? "none"}, skill level {(examSkill?.m_level ?? 0f).ToString(CultureInfo.InvariantCulture)}, skill ratio {skillRatio.ToString(CultureInfo.InvariantCulture)}, luck {luck.ToString(CultureInfo.InvariantCulture)}, points ratio {pointsRatio.ToString(CultureInfo.InvariantCulture)}, question points {questionPoints.ToString(CultureInfo.InvariantCulture)}, exam points {((int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_POINTS]).ToString(CultureInfo.InvariantCulture)}");

                if (finishedQuestions >= questionsCount)
                {
                    this.FinishExam();
                    return;
                }

                if ((finishedQuestions % Tweakable.Mod.TraineeExamQuestionsBetweenBreaks()) == 0)
                {
                    // after each AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS continuous exam questions one break follows
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam break");

                    this.SilenceParticipants();
                    this.StopComputerWork();
                    this.StopTraineeActivity(true);
                    this.SwitchState(ProcedureScriptTraineeExam.STATE_EXAM_BREAK);
                    return;
                }
            }

            this.UpdateTraineeActivity(deltaTime);

            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] += deltaTime;
            if (this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] < ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL)
            {
                return;
            }
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = 0f;

            List<Entity> participants = this.GetParticipants();

            this.UpdateExamTalk(participants);
            this.UpdateComputerWork(participants);
            this.TryStartTraineeActivity();
        }

        /// <summary>
        /// Trainee randomly goes to a free viewer (X-ray, radiology, pathology) in the exam room
        /// and uses it for a while (viewers of the same group show an image), then returns to his/her chair.
        /// The activity and the used object are saved with the script.
        /// </summary>
        private void TryStartTraineeActivity()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            TileObject chair = scene.m_equipment[0].GetEntity();

            if (((int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] != ProcedureScriptTraineeExam.ACTIVITY_NONE)
                || (UnityEngine.Random.Range(0, 100) >= Tweakable.Mod.TraineeExamViewerChancePercent())
                || (chair == null) || (!mainCharacter.GetComponent<WalkComponent>().IsSittingOn(chair))
                || (mainCharacter.GetComponent<BehaviorJanitor>() != null))
            {
                // janitor trainee does not use viewers
                return;
            }

            List<TileObject> viewers = TraineeExamHelper.FindFreeViewers(scene.m_room.GetEntity());
            if (viewers.Count == 0)
            {
                return;
            }

            TileObject viewer = viewers[UnityEngine.Random.Range(0, viewers.Count)];

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee going to {viewer.m_state.m_gameDBObject.Entry.DatabaseID}");

            scene.m_equipment[ProcedureScriptTraineeExam.EQUIPMENT_TRAINEE_VIEWER] = new EntityIDPointer<TileObject>(viewer);
            mainCharacter.GetComponent<UseComponent>().ReserveObject(viewer);
            mainCharacter.GetComponent<WalkComponent>().SetDestination(viewer.GetDefaultUsePosition(), viewer.GetFloorIndex(), MovementType.WALKING);

            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_GOING;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_TIME] = 0f;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_MINUTES] = UnityEngine.Random.Range(
                Tweakable.Mod.TraineeExamViewerMinutesMinimum(), Tweakable.Mod.TraineeExamViewerMinutesMaximum() + 1);
        }

        /// <summary>
        /// Updates trainee's activity (going to viewer, using it, returning to chair).
        /// </summary>
        private void UpdateTraineeActivity(float deltaTime)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            WalkComponent walkComponent = mainCharacter.GetComponent<WalkComponent>();
            TileObject viewer = scene.m_equipment[ProcedureScriptTraineeExam.EQUIPMENT_TRAINEE_VIEWER].GetEntity();
            TileObject chair = scene.m_equipment[0].GetEntity();

            switch ((int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY])
            {
                case ProcedureScriptTraineeExam.ACTIVITY_GOING:
                    if (viewer == null)
                    {
                        this.StopTraineeActivity(true);
                        break;
                    }

                    if (walkComponent.IsBusy())
                    {
                        break;
                    }

                    TraineeExamHelper.SetViewerGroupEnabled(scene.m_room.GetEntity(), viewer, true);
                    mainCharacter.GetComponent<UseComponent>().Activate(UseComponentMode.UNTIL_INTERRUPTED);

                    this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_USING;
                    this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_TIME] = 0f;
                    break;

                case ProcedureScriptTraineeExam.ACTIVITY_USING:
                    this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_TIME] += deltaTime;

                    if ((viewer == null)
                        || ((DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_TIME]) * 60f)
                            >= this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY_MINUTES]))
                    {
                        this.StopTraineeActivity(true);
                    }
                    break;

                case ProcedureScriptTraineeExam.ACTIVITY_RETURNING:
                    if ((chair == null) || walkComponent.IsSittingOn(chair))
                    {
                        this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_NONE;
                    }
                    else if ((!walkComponent.IsBusy()) && (!walkComponent.IsWalkingTo(chair)))
                    {
                        // walking was lost (e.g. after loading saved game)
                        walkComponent.GoSit(chair, MovementType.WALKING);
                    }
                    break;

                default:
                    break;
            }
        }

        /// <summary>
        /// Stops trainee's activity: the viewer is released, the trainee returns to his/her chair (when <paramref name="returnToChair"/>).
        /// A turned on viewer stays on until the end of the exam (it is turned off only when the committee is released, <paramref name="returnToChair"/> is <c>false</c>),
        /// next use of a viewer of the same group changes the image.
        /// </summary>
        private void StopTraineeActivity(bool returnToChair)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            int activity = (int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY];

            TileObject viewer = scene.m_equipment[ProcedureScriptTraineeExam.EQUIPMENT_TRAINEE_VIEWER].GetEntity();
            if (viewer != null)
            {
                if (!returnToChair)
                {
                    // exam ended or interrupted, the viewer used by the trainee is turned off (other viewers are turned off with room equipment)
                    TraineeExamHelper.SetViewerGroupEnabled(scene.m_room.GetEntity(), viewer, false);
                }

                if ((activity == ProcedureScriptTraineeExam.ACTIVITY_GOING) || (activity == ProcedureScriptTraineeExam.ACTIVITY_USING))
                {
                    mainCharacter.GetComponent<UseComponent>().Interrupt();
                }
            }
            scene.m_equipment[ProcedureScriptTraineeExam.EQUIPMENT_TRAINEE_VIEWER] = null;

            if (activity == ProcedureScriptTraineeExam.ACTIVITY_NONE)
            {
                return;
            }

            TileObject chair = scene.m_equipment[0].GetEntity();
            WalkComponent walkComponent = mainCharacter.GetComponent<WalkComponent>();
            if (returnToChair && (chair != null) && ((!walkComponent.IsSittingOn(chair)) || walkComponent.IsBusy()))
            {
                mainCharacter.GetComponent<WalkComponent>().GoSit(chair, MovementType.WALKING);
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_RETURNING;
            }
            else
            {
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_NONE;
            }
        }

        /// <summary>
        /// Break between exam questions: the trainee and committee chiefs fulfill their needs, the break takes at least the same time as exam question
        /// and it ends when everybody sits on his/her chair again.
        /// </summary>
        private void UpdateStateExamBreak(float deltaTime)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.CheckExamInterrupted())
            {
                return;
            }

            foreach (EntityIDPointer<Entity> pedestrian in this.m_stateData.m_procedureScene.m_indistinctEmployees)
            {
                TraineeExamHelper.RegisterCommitteePedestrian(pedestrian.GetEntity());
            }

            // trainee returns to his/her chair, when the break started while using a viewer
            this.UpdateTraineeActivity(0f);

            float breakMinutes = DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) * 60f;
            bool breakTimeOver = breakMinutes >= Tweakable.Mod.TraineeExamQuestionMinutes();

            // participants can start fulfilling needs for at most two questions, so the break cannot take forever
            // (e.g. when a need procedure repeatedly fails, the object is taken by somebody else)
            bool needsTimeOver = breakMinutes >= (2f * Tweakable.Mod.TraineeExamQuestionMinutes());

            // participants fulfill their needs (need procedures), the others return to their chairs and wait
            bool checkNeeds = false;
            if (!needsTimeOver)
            {
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] += deltaTime;
                if (this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] >= ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL)
                {
                    this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = 0f;
                    checkNeeds = true;
                }
            }

            bool allReady = true;
            List<Entity> participants = this.GetParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                Entity participant = participants[i];
                TileObject chair = this.m_stateData.m_procedureScene.m_equipment[i].GetEntity();

                if ((participant == null) || (chair == null))
                {
                    continue;
                }

                if (TraineeExamHelper.IsFulfillingNeed(participant))
                {
                    allReady = false;
                    continue;
                }

                if (checkNeeds && this.TryStartParticipantNeed(participant))
                {
                    allReady = false;
                    continue;
                }

                WalkComponent walkComponent = participant.GetComponent<WalkComponent>();
                if (walkComponent.IsSittingOn(chair) && (!walkComponent.IsBusy()))
                {
                    continue;
                }

                allReady = false;

                if ((!walkComponent.IsBusy()) && (!walkComponent.IsWalkingTo(chair)))
                {
                    // returned from need procedure, back to exam chair
                    walkComponent.GoSit(chair, MovementType.WALKING);
                }
            }

            // break takes at least one question, it is longer when somebody still fulfills a need or returns to his/her chair
            if (breakTimeOver && allReady)
            {
                if ((!needsTimeOver) && (!checkNeeds))
                {
                    // last check before continuing exam, somebody can return with need still not fulfilled (e.g. food taken by another participant)
                    bool started = false;
                    foreach (Entity participant in participants)
                    {
                        if ((participant != null) && this.TryStartParticipantNeed(participant))
                        {
                            started = true;
                        }
                    }

                    if (started)
                    {
                        return;
                    }
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam break finished");

                // the break is a rest for the trainee and committee chiefs (pedestrians have no needs)
                foreach (Entity participant in participants)
                {
                    if ((participant != null) && (participant.GetComponent<BehaviorPedestrian>() == null) && (participant.GetComponent<MoodComponent>() != null))
                    {
                        participant.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.REST_REDUCED, Tweakable.Mod.NeedRestOther()));
                    }
                }

                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BUBBLE_TIME] = ProcedureScriptTraineeExam.SPEECH_BUBBLE_INTERVAL;
                this.SwitchState(ProcedureScriptTraineeExam.STATE_EXAM_QUESTION);
            }
        }

        /// <summary>
        /// Exam participant (the trainee or a committee chief, pedestrians have no needs) starts fulfilling a need in exam break.
        /// </summary>
        /// <returns><c>true</c> when a need procedure was started.</returns>
        private bool TryStartParticipantNeed(Entity participant)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if ((participant.GetComponent<BehaviorPedestrian>() != null) || (!TraineeExamHelper.TryStartNeedProcedure(participant)))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam break, {participant.Name} fulfilling need");

            participant.GetComponent<SpeechComponent>().HideBubble();
            if (participant == mainCharacter)
            {
                // trainee does not return to chair from viewer, need procedure takes control of walking
                this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_NONE;
            }

            return true;
        }

        /// <summary>
        /// Participants seated on their chairs (in exam room, from chairman's speech on) get looping sitting animation.
        /// </summary>
        private void RestoreSittingAnimations()
        {
            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeExam.STATE_COMMITTEE_CHIEF_SPEECH:
                case ProcedureScriptTraineeExam.STATE_CONSULTANT_SPEECH:
                case ProcedureScriptTraineeExam.STATE_EXAM_QUESTION:
                case ProcedureScriptTraineeExam.STATE_EXAM_BREAK:
                    break;
                default:
                    return;
            }

            List<Entity> participants = this.GetParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                ProcedureScriptHelper.RestoreSittingAnimation(participants[i], this.m_stateData.m_procedureScene.m_equipment[i].GetEntity());
            }
        }

        /// <summary>
        /// Committee members working on computer stop working.
        /// </summary>
        private void StopComputerWork()
        {
            foreach (Entity member in this.m_workingOnComputer)
            {
                if (member == null)
                {
                    continue;
                }

                AnimModelComponent animModelComponent = member.GetComponent<AnimModelComponent>();
                animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                // looping, the member keeps sitting (non-looping animation is restored as standing after loading saved game)
                animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, true, false);
            }

            this.m_workingOnComputer.Clear();
        }

        /// <summary>
        /// Committee asks questions, trainee answers, other committee members react from time to time.
        /// </summary>
        private void UpdateExamTalk(List<Entity> participants)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            List<Entity> committee = participants.FindAll(p => (p != null) && (p != mainCharacter));
            if (committee.Count == 0)
            {
                return;
            }

            if (UnityEngine.Random.Range(0, 2) == 0)
            {
                // committee member asks
                Entity asking = committee[UnityEngine.Random.Range(0, committee.Count)];

                asking.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffStatement);
                asking.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);
            }
            else
            {
                // trainee answers, sometimes nervous
                int random = UnityEngine.Random.Range(0, 6);
                string bubble = (random == 0) ? Speeches.Vanilla.Sweating : ((random == 1) ? Speeches.Vanilla.Exclamation : Speeches.Vanilla.Answer);

                mainCharacter.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffStatement);
                mainCharacter.GetComponent<SpeechComponent>().SetBubble(bubble, ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);

                if (UnityEngine.Random.Range(0, 3) == 0)
                {
                    // committee member reacts to the answer
                    int reaction = UnityEngine.Random.Range(0, 4);
                    string reactionBubble = (reaction == 0) ? Speeches.Vanilla.ThumbUp : ((reaction == 1) ? Speeches.Vanilla.Sad : Speeches.Vanilla.Neutral);

                    committee[UnityEngine.Random.Range(0, committee.Count)].GetComponent<SpeechComponent>().SetBubble(reactionBubble, ProcedureScriptTraineeExam.SPEECH_BUBBLE_DURATION);
                }
            }
        }

        /// <summary>
        /// Committee members sitting at a chair with computer randomly start and stop working on the computer (typing).
        /// </summary>
        private void UpdateComputerWork(List<Entity> participants)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Room examRoom = scene.m_room.GetEntity();

            // index 0 is trainee
            for (int i = 1; i < participants.Count; i++)
            {
                Entity member = participants[i];
                TileObject chair = scene.m_equipment[i].GetEntity();

                if ((member == null) || (chair == null) || (!member.GetComponent<WalkComponent>().IsSittingOn(chair))
                    || (!TraineeExamHelper.HasChairComputer(examRoom, chair)))
                {
                    continue;
                }

                if (UnityEngine.Random.Range(0, ProcedureScriptTraineeExam.COMPUTER_WORK_CHANGE_CHANCE) != 0)
                {
                    continue;
                }

                AnimModelComponent animModelComponent = member.GetComponent<AnimModelComponent>();

                if (this.m_workingOnComputer.Remove(member))
                {
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, true, false);
                }
                else
                {
                    this.m_workingOnComputer.Add(member);

                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIn, false, true);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIdle, true, false);
                    member.GetComponent<SoundSourceComponent>()?.PlaySoundEvent(Sounds.Vanilla.ComputerTyping, SoundEventCategory.SFX, 1f, 0f, true, false);
                }
            }
        }

        /// <summary>
        /// Count of exam questions by the exam level the trainee takes the exam to (trainee's exam level + 1): AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_X_QUESTIONS.
        /// The exam level is raised only after the exam is evaluated, so the count does not change during the exam.
        /// </summary>
        private int GetExamQuestionsCount()
        {
            EmployeeComponent employeeComponent = this.m_stateData.m_procedureScene.MainCharacter.GetComponent<EmployeeComponent>();

            return Tweakable.Mod.TraineeExamQuestions(ExamLevelHelper.GetExamLevel(employeeComponent) + 1);
        }

        /// <summary>
        /// All exam questions are finished: exam is not pending anymore, committee is released, trainee continues training.
        /// </summary>
        private void FinishExam()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            int points = (int)this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_POINTS];
            int maximumPoints = TraineeExamHelper.GetExamMaximumPoints(this.GetExamQuestionsCount());
            TraineeExamResult result = TraineeExamHelper.EvaluateExam(points, maximumPoints);

            Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee exam finished, points {points.ToString(CultureInfo.InvariantCulture)} of {maximumPoints.ToString(CultureInfo.InvariantCulture)}, result {result}");

            // exam level before level up
            TraineeExamHelper.AddExamNotification(
                mainCharacter,
                Notifications.Mod.AGC_NOTIF_TRAINEE_EXAM_FINISHED,
                TraineeExamHelper.GetNextExamLevelText(mainCharacter),
                TraineeExamHelper.GetExamResultText(result),
                ((maximumPoints > 0) ? UnityEngine.Mathf.RoundToInt(points * 100f / maximumPoints) : 0).ToString(CultureInfo.InvariantCulture) + " %");

            TraineeExamHelper.ClearExamPending(mainCharacter);

            if (result != TraineeExamResult.Failed)
            {
                // level up (and new specialization) waits for successful exam
                EmployeeComponentPatch.ApplyExamLevelUp(mainCharacter.GetComponent<EmployeeComponent>(), result);
            }
            else
            {
                // after failed exam the earned points are kept, the exam is pending again after ExamRetakeDays days
                TraineeExamHelper.SetExamRetakeDays(mainCharacter, TraineeExamHelper.ExamRetakeDays);
            }

            this.SilenceParticipants();
            this.ReleaseCommittee();
            this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
        }

        /// <summary>
        /// Reserves exam room (released automatically when the script ends) and committee, sends trainee and committee to exam room.
        /// Equipment: chair of trainee at index 0, chairs of committee members follow in order of participants.
        /// Committee: employees (chairman chief, consultant of any staff type) in doctors, pedestrians in indistinct employees (both saved with the script).
        /// </summary>
        private void ReserveExam(Room examRoom, List<TileObject> chairs, List<Entity> chiefs, List<Entity> pedestrians)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;

            scene.m_room = new EntityIDPointer<Room>(examRoom);

            scene.m_doctors.Clear();
            foreach (Entity chief in chiefs)
            {
                scene.m_doctors.Add(new EntityIDPointer<Entity>(chief));
                TraineeExamHelper.StopChiefWaitingForExam(chief);

                // held chief: clear reservation for committee, chief is controlled by exam script now
                if (TraineeExamHelper.IsChiefHeld(chief))
                {
                    chief.GetComponent<EmployeeComponent>().SetReserved(string.Empty, null);
                }

                // committee consultant can be any staff type (doctor, nurse, lab specialist, janitor)
                TraineeExamHelper.CancelBrowsing(chief);
                this.SendMessage(chief, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));
            }

            scene.m_indistinctEmployees.Clear();
            foreach (Entity pedestrian in pedestrians)
            {
                scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(pedestrian));

                TraineeExamHelper.RegisterCommitteePedestrian(pedestrian);
                pedestrian.GetComponent<BehaviorPedestrian>().SwitchState(BehaviorPedestrianState.Walking);
            }

            // chairman (chief of trainee's specialization department, chief of Emergency department, or the pedestrian replacing him/her)
            // gets the chair at the table with computer and printer
            Entity specializationChief = TraineeExamHelper.GetChairmanChief(mainCharacter);
            // pedestrians replace missing committee employees in order: chairman first, then consultant
            int replacementIndex = 0;
            Entity chairman = ((specializationChief != null) && chiefs.Contains(specializationChief))
                ? specializationChief
                : ((replacementIndex < pedestrians.Count) ? pedestrians[replacementIndex++] : null);

            // consultant: Training department consultant of trainee's staff type (the other committee employee than chairman, see TraineeExamHelper.GetAvailableCommittee),
            // or the pedestrian replacing him/her, gets the chair at a table mess
            Entity consultant = chiefs.Find(chief => chief != chairman)
                ?? ((replacementIndex < pedestrians.Count) ? pedestrians[replacementIndex++] : null);

            List<TileObject> freeChairs = new List<TileObject>(chairs);
            List<Entity> participants = this.GetParticipants();
            List<TileObject> usedTableMesses = new List<TileObject>();

            // speakers are saved as participant index + 1 (0 = no speaker)
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_CHAIRMAN] = participants.IndexOf(chairman) + 1;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_CONSULTANT] = participants.IndexOf(consultant) + 1;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_FINISHED_QUESTIONS] = 0f;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_POINTS] = 0f;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_EXAM_LUCK] = ExamLevelHelper.GetRandomExamLuck();
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeExam.ACTIVITY_NONE;
            this.m_stateData.m_params[ProcedureScriptTraineeExam.PARAM_BEAMER_ON] = 0f;

            TileObject chairmanChair = (chairman != null) ? TraineeExamHelper.FindChairmanChair(examRoom, freeChairs) : null;
            if (chairmanChair != null)
            {
                freeChairs.Remove(chairmanChair);
            }

            // trainee gets the chair at a table mess
            TileObject traineeChair = TraineeExamHelper.FindTableMessChair(examRoom, freeChairs, usedTableMesses);
            if (traineeChair != null)
            {
                freeChairs.Remove(traineeChair);
            }

            TileObject consultantChair = (consultant != null) ? TraineeExamHelper.FindTableMessChair(examRoom, freeChairs, usedTableMesses) : null;
            if (consultantChair != null)
            {
                freeChairs.Remove(consultantChair);
            }

            // other participants get the closest free chair
            for (int i = 0; i < participants.Count; i++)
            {
                TileObject chair;

                if ((chairmanChair != null) && (participants[i] == chairman))
                {
                    chair = chairmanChair;
                }
                else if ((traineeChair != null) && (participants[i] == mainCharacter))
                {
                    chair = traineeChair;
                }
                else if ((consultantChair != null) && (participants[i] == consultant))
                {
                    chair = consultantChair;
                }
                else
                {
                    Vector2f position = participants[i].GetComponent<WalkComponent>().m_state.m_currentPosition;

                    chair = freeChairs[0];
                    foreach (TileObject candidate in freeChairs)
                    {
                        if (candidate.GetDefaultUsePosition().subtract(position).length() < chair.GetDefaultUsePosition().subtract(position).length())
                        {
                            chair = candidate;
                        }
                    }
                    freeChairs.Remove(chair);
                }

                scene.m_equipment[i] = new EntityIDPointer<TileObject>(chair);
                participants[i].GetComponent<WalkComponent>().GoSit(chair, MovementType.WALKING);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, exam participant {participants[i].Name}{((participants[i] == chairman) ? " (chairman)" : string.Empty)}");
            }

            this.SetOwnerOfEquipment();
        }

        /// <summary>
        /// From going to exam room on, the trainee and the committee do not go home at the end of shift (going home and needs
        /// are handled by behavior after the exam). The exam is interrupted only by firing or closing training department:
        /// - fired trainee or closed training department: committee is released, trainee goes home (script ends),
        /// - fired committee chief: committee and exam room are released, trainee returns to workplace and waits for exam again.
        /// </summary>
        /// <returns><c>true</c> when the exam was interrupted.</returns>
        private bool CheckExamInterrupted()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (TraineeExamHelper.IsFired(mainCharacter))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee fired, trainee exam interrupted, going home");

                this.SilenceParticipants();
                this.ReleaseCommittee();
                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return true;
            }

            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));
            if ((trainingDepartment == null) || trainingDepartment.IsClosed())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, training department closed, trainee exam interrupted, going home");

                this.SilenceParticipants();
                this.ReleaseCommittee();
                this.SwitchState(ProcedureScriptTraineeExam.STATE_IDLE);
                return true;
            }

            foreach (EntityIDPointer<Entity> chiefPointer in this.m_stateData.m_procedureScene.m_doctors)
            {
                Entity chief = chiefPointer.GetEntity();

                if (TraineeExamHelper.IsFired(chief))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, committee member {chief.Name} fired, trainee exam interrupted, returning to workplace");

                    this.SilenceParticipants();
                    this.ReleaseCommittee();
                    this.ReleaseExamRoom();
                    this.SwitchState(ProcedureScriptTraineeExam.STATE_GOING_TO_WORKPLACE);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Releases exam room and chairs while the script continues (trainee waits for exam again).
        /// </summary>
        private void ReleaseExamRoom()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            Room room = scene.m_room.GetEntity();
            if ((room != null) && (room.m_roomPersistentData.m_currentProcedureOwner.GetEntity() == this))
            {
                room.m_roomPersistentData.m_currentProcedureOwner = null;
            }
            scene.m_room = null;

            for (int i = 0; i < scene.m_equipment.Length; i++)
            {
                TileObject chair = scene.m_equipment[i].GetEntity();
                if ((chair != null) && (chair.Owner == this))
                {
                    chair.Owner = null;
                }

                scene.m_equipment[i] = null;
            }
        }

        /// <summary>
        /// Releases committee: chiefs return to their behavior, pedestrians walk back.
        /// Exam room and chairs are released automatically when the script ends.
        /// </summary>
        private void ReleaseCommittee()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            this.m_workingOnComputer.Clear();
            this.StopTraineeActivity(false);

            // all equipment in exam room is turned off
            TraineeExamHelper.TurnOffRoomEquipment(scene.m_room.GetEntity());

            foreach (EntityIDPointer<Entity> chiefPointer in scene.m_doctors)
            {
                Entity chief = chiefPointer.GetEntity();
                if (chief != null)
                {
                    this.SendMessage(chief, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));

                    // committee employee would stay sitting in the exam room, he/she returns to workplace
                    // (fired employee or employee after his/her shift goes home by behavior, the desk can be already used by the opposite shift)
                    if (!TraineeExamHelper.IsShiftOver(chief))
                    {
                        WorkplaceHelper.ReturnToWorkplace(chief);
                    }
                }
            }
            scene.m_doctors.Clear();

            foreach (EntityIDPointer<Entity> pedestrianPointer in scene.m_indistinctEmployees)
            {
                Entity pedestrian = pedestrianPointer.GetEntity();
                if (pedestrian != null)
                {
                    TraineeExamHelper.UnregisterCommitteePedestrian(pedestrian);

                    pedestrian.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.DEBUG_GetPedestiranSpawnPosition(), 0, MovementType.WALKING);
                    pedestrian.GetComponent<BehaviorPedestrian>().SwitchState(BehaviorPedestrianState.WalkingBack);
                }
            }
            scene.m_indistinctEmployees.Clear();
        }

        /// <summary>
        /// Gets trainee (index 0) and committee members (chiefs, pedestrians), the index is the index of the chair in equipment.
        /// </summary>
        private List<Entity> GetParticipants()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            List<Entity> participants = new List<Entity>();
            participants.Add(scene.MainCharacter);
            scene.m_doctors.ForEach(p => participants.Add(p.GetEntity()));
            scene.m_indistinctEmployees.ForEach(p => participants.Add(p.GetEntity()));

            return participants;
        }

        /// <summary>
        /// Gets committee member saved in params as participant index + 1: chairman (<see cref="PARAM_CHAIRMAN"/>, chief of trainee's
        /// specialization department) or consultant (<see cref="PARAM_CONSULTANT"/>, Training department consultant of trainee's staff type), or pedestrian replacing him/her.
        /// </summary>
        private Entity GetParticipant(List<Entity> participants, int param)
        {
            int index = (int)this.m_stateData.m_params[param] - 1;

            // index 0 is trainee, never a committee member
            return ((index > 0) && (index < participants.Count)) ? participants[index] : null;
        }

        private void SilenceParticipants()
        {
            foreach (Entity participant in this.GetParticipants())
            {
                participant?.GetComponent<SpeechComponent>().HideBubble();
            }
        }

        // when the exam is passed (not interrupted), TraineeExamHelper.ClearExamPending() has to be called

        private const float EXAM_CHECK_INTERVAL_HOURS = 1f / 60f;

        private const float SPEECH_BUBBLE_INTERVAL = 4f;
        private const float SPEECH_BUBBLE_DURATION = 3f;

        // chance 1 in N per bubble interval, that committee member at computer starts or stops working on it
        private const int COMPUTER_WORK_CHANGE_CHANCE = 4;

        // committee members working on computer, not saved (after loading saved game nobody works on computer)
        private readonly HashSet<Entity> m_workingOnComputer = new HashSet<Entity>();

        // sitting animations restored after loading saved game, not saved
        private bool m_sittingAnimationRestored;

        // params (saved with the script)

        private const int PARAM_EXAM_CHECK_TIME = 0;
        private const int PARAM_CHAIRMAN = 1;
        private const int PARAM_BUBBLE_TIME = 2;
        private const int PARAM_CONSULTANT = 3;
        private const int PARAM_FINISHED_QUESTIONS = 4;
        private const int PARAM_TRAINEE_ACTIVITY = 5;
        private const int PARAM_TRAINEE_ACTIVITY_TIME = 6;
        private const int PARAM_TRAINEE_ACTIVITY_MINUTES = 7;
        private const int PARAM_BEAMER_ON = 8;
        private const int PARAM_EXAM_POINTS = 9;
        private const int PARAM_EXAM_LUCK = 10;

        // trainee's activity (saved in PARAM_TRAINEE_ACTIVITY)

        private const int ACTIVITY_NONE = 0;
        private const int ACTIVITY_GOING = 1;
        private const int ACTIVITY_USING = 2;
        private const int ACTIVITY_RETURNING = 3;

        // equipment slot of viewer used by trainee (slots 0 - 4 are chairs of participants)
        private const int EQUIPMENT_TRAINEE_VIEWER = 10;

        // states

        public const string STATE_GOING_TO_WORKPLACE = "GOING_TO_WORKPLACE";
        public const string STATE_AT_WORKPLACE = "AT_WORKPLACE";
        public const string STATE_GOING_TO_EXAM_ROOM = "GOING_TO_EXAM_ROOM";
        public const string STATE_COMMITTEE_CHIEF_SPEECH = "COMMITTEE_CHIEF_SPEECH";
        public const string STATE_CONSULTANT_SPEECH = "CONSULTANT_SPEECH";
        public const string STATE_EXAM_QUESTION = "EXAM_QUESTION";
        public const string STATE_EXAM_BREAK = "EXAM_BREAK";
        public const string STATE_IDLE = "IDLE";
    }
}
