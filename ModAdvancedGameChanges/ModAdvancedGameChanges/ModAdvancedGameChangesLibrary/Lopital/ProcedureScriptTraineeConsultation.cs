using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Consultation of trainee (main character) with consultant of the same staff type (in indistinct employees) in exam room of Training department,
    /// it takes one training session. The trainee is in training state, the consultant is overridden by the script.
    /// Started by <see cref="TraineeConsultationHelper.TryStartConsultation"/>, which reserves the room and the consultant (see <see cref="Reserve"/>).
    /// </summary>
    public class ProcedureScriptTraineeConsultation : ProcedureScriptMod
    {
        public ProcedureScriptTraineeConsultation()
            : base()
        {
        }

        public override void Activate()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, activating script {this.m_stateData.m_scriptName}");

            // room, chairs and consultant are set by Reserve() right after the start
            this.SwitchState(ProcedureScriptTraineeConsultation.STATE_GOING_TO_ROOM);
        }

        public override bool IsIdle()
        {
            return this.m_stateData.m_state == ProcedureScriptTraineeConsultation.STATE_IDLE;
        }

        public override void ScriptUpdate(float deltaTime)
        {
            this.m_stateData.m_timeInState += deltaTime;

            if (!this.m_sittingAnimationRestored)
            {
                // first update after loading saved game (or after start): seated trainee and consultant get looping sitting animation,
                // computer work is not saved, a saved typing or non-looping animation would stay
                this.m_sittingAnimationRestored = true;

                if (this.m_stateData.m_state == ProcedureScriptTraineeConsultation.STATE_CONSULTATION)
                {
                    ProcedureScriptHelper.RestoreSittingAnimation(
                        this.m_stateData.m_procedureScene.MainCharacter,
                        this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR].GetEntity());
                    ProcedureScriptHelper.RestoreSittingAnimation(
                        this.GetConsultant(),
                        this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR].GetEntity());
                }
            }

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeConsultation.STATE_GOING_TO_ROOM:
                    this.UpdateStateGoingToRoom();
                    break;
                case ProcedureScriptTraineeConsultation.STATE_CONSULTATION:
                    this.UpdateStateConsultation(deltaTime);
                    break;
                default:
                    break;
            }
        }

        public override string GetStatusText()
        {
            Entity consultant = this.GetConsultant();
            string consultantName = (consultant != null) ? consultant.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName() : string.Empty;

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeConsultation.STATE_GOING_TO_ROOM:
                    return this.IsSeated(this.m_stateData.m_procedureScene.MainCharacter, ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR)
                        ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_WAITING, new string[] { consultantName })
                        : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_GOING, new string[0]);
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_TRAINEE, new string[] { consultantName });
            }
        }

        /// <summary>
        /// Status text of the consultant (the consultant is not main character of the script).
        /// </summary>
        public string GetConsultantStatusText()
        {
            Entity trainee = this.m_stateData.m_procedureScene.MainCharacter;
            string traineeName = (trainee != null) ? trainee.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName() : string.Empty;

            switch (this.m_stateData.m_state)
            {
                case ProcedureScriptTraineeConsultation.STATE_GOING_TO_ROOM:
                    return StringTable.GetInstance().GetLocalizedText(
                        this.IsPrinting()
                            ? Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_PRINTING
                            : Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_GOING,
                        new string[0]);
                default:
                    return StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeConsultation.AGC_EMPLOYEE_STATE_CONSULTATION_CONSULTANT, new string[] { traineeName });
            }
        }

        /// <summary>
        /// Gets the consultant (the only indistinct employee of the scene).
        /// </summary>
        public Entity GetConsultant()
        {
            List<EntityIDPointer<Entity>> employees = this.m_stateData.m_procedureScene.m_indistinctEmployees;

            return ((employees != null) && (employees.Count > 0)) ? employees[0].GetEntity() : null;
        }

        /// <summary>
        /// Reserves exam room (released automatically when the script ends) and consultant, sends trainee and consultant to the room.
        /// Consultant takes the chair at the table with computer and printer, trainee the chair at a table mess (the same as committee chairman and trainee in exam).
        /// </summary>
        public void Reserve(Room room, List<TileObject> chairs, Entity consultant)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;

            scene.m_room = new EntityIDPointer<Room>(room);

            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(consultant));

            TraineeExamHelper.CancelBrowsing(consultant);
            this.SendMessage(consultant, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            List<TileObject> freeChairs = new List<TileObject>(chairs);

            TileObject consultantChair = TraineeExamHelper.FindChairmanChair(room, freeChairs) ?? ProcedureScriptTraineeConsultation.FindClosestChair(consultant, freeChairs);
            freeChairs.Remove(consultantChair);

            TileObject traineeChair = TraineeExamHelper.FindTableMessChair(room, freeChairs, new List<TileObject>()) ?? ProcedureScriptTraineeConsultation.FindClosestChair(mainCharacter, freeChairs);
            freeChairs.Remove(traineeChair);

            scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR] = new EntityIDPointer<TileObject>(traineeChair);
            scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR] = new EntityIDPointer<TileObject>(consultantChair);

            mainCharacter.GetComponent<WalkComponent>().GoSit(traineeChair, MovementType.WALKING);

            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BUBBLE_TIME] = 0f;
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_NONE;
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BEAMER_ON] = 0f;

            this.SetOwnerOfEquipment();

            // after the owner is set, the printer is not part of the exam room
            if (!this.TryStartPrinting(consultant, consultantChair))
            {
                consultant.GetComponent<WalkComponent>().GoSit(consultantChair, MovementType.WALKING);
            }
        }

        private bool IsPrinting()
        {
            return this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] != ProcedureScriptTraineeConsultation.PRINTING_NONE;
        }

        /// <summary>
        /// Before going to the exam room the consultant prints materials on a printer in the Consultant room.
        /// </summary>
        /// <returns><c>false</c> when no printer is free, the consultant goes directly to the exam room.</returns>
        private bool TryStartPrinting(Entity consultant, TileObject consultantChair)
        {
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] = ProcedureScriptTraineeConsultation.PRINTING_NONE;

            TileObject printer = ConsultantActivityHelper.FindFreePrinter(consultant);
            if (printer == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, no free printer, materials are not printed");
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, printing materials on {printer.m_state.m_gameDBObject.Entry.DatabaseID}");

            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_PRINTER] = new EntityIDPointer<TileObject>(printer);
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] = ProcedureScriptTraineeConsultation.PRINTING_GOING;

            // the chair in exam room waits for the consultant
            consultantChair.User = consultant;

            consultant.GetComponent<UseComponent>().ReserveObject(printer);
            consultant.GetComponent<WalkComponent>().SetDestination(printer.GetDefaultUsePosition(), printer.GetFloorIndex(), MovementType.WALKING);

            return true;
        }

        /// <summary>
        /// Updates printing of materials. When the printer is not accessible or was removed, printing is skipped.
        /// </summary>
        private void UpdatePrinting(Entity consultant)
        {
            WalkComponent walkComponent = consultant.GetComponent<WalkComponent>();
            UseComponent useComponent = consultant.GetComponent<UseComponent>();
            TileObject printer = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_PRINTER].GetEntity();

            if (walkComponent.IsBusy())
            {
                return;
            }

            if ((this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] == ProcedureScriptTraineeConsultation.PRINTING_GOING)
                && (printer != null)
                && (printer.User == consultant)
                && (useComponent.m_state.m_reservedObject.GetEntity() == printer)
                && (walkComponent.m_state.m_walkState != WalkState.NoPath))
            {
                useComponent.Activate(UseComponentMode.SINGLE_USE);
                this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] = ProcedureScriptTraineeConsultation.PRINTING_USING;
                return;
            }

            if ((this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] == ProcedureScriptTraineeConsultation.PRINTING_USING) && useComponent.IsBusy())
            {
                return;
            }

            // printed (or skipped), the consultant is sent to the exam room by the caller
            this.StopPrinting(consultant);
        }

        /// <summary>
        /// Stops printing and releases the printer.
        /// </summary>
        private void StopPrinting(Entity consultant)
        {
            if (!this.IsPrinting())
            {
                return;
            }

            UseComponent useComponent = consultant?.GetComponent<UseComponent>();
            if ((useComponent != null) && ((useComponent.m_state.m_reservedObject != null) || useComponent.IsUsing()))
            {
                useComponent.Interrupt();
            }

            this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_PRINTER] = null;
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_PRINTING] = ProcedureScriptTraineeConsultation.PRINTING_NONE;
        }

        private static TileObject FindClosestChair(Entity character, List<TileObject> chairs)
        {
            Vector2f position = character.GetComponent<WalkComponent>().m_state.m_currentPosition;
            TileObject result = null;

            foreach (TileObject chair in chairs)
            {
                if ((result == null) || (chair.GetDefaultUsePosition().subtract(position).length() < result.GetDefaultUsePosition().subtract(position).length()))
                {
                    result = chair;
                }
            }

            return result;
        }

        /// <summary>
        /// Janitors use only beamer in consultation (no viewers, no computers).
        /// </summary>
        private bool IsJanitorConsultation()
        {
            return this.m_stateData.m_procedureScene.MainCharacter.GetComponent<BehaviorJanitor>() != null;
        }

        private bool IsSeated(Entity participant, int chairIndex)
        {
            TileObject chair = this.m_stateData.m_procedureScene.m_equipment[chairIndex].GetEntity();
            WalkComponent walkComponent = participant?.GetComponent<WalkComponent>();

            return (chair != null) && (walkComponent != null) && walkComponent.IsSittingOn(chair) && (!walkComponent.IsBusy());
        }

        private void UpdateStateGoingToRoom()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            if (this.CheckInterrupted())
            {
                return;
            }

            // trainee and consultant have to sit on their chairs,
            // walking is started again when it was lost (e.g. after loading saved game)
            bool allSitting = true;
            Entity[] participants = new Entity[] { mainCharacter, this.GetConsultant() };
            int[] chairIndexes = new int[] { ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR, ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR };

            for (int i = 0; i < participants.Length; i++)
            {
                TileObject chair = this.m_stateData.m_procedureScene.m_equipment[chairIndexes[i]].GetEntity();
                WalkComponent walkComponent = participants[i].GetComponent<WalkComponent>();

                if (this.IsSeated(participants[i], chairIndexes[i]))
                {
                    if (!this.IsJanitorConsultation())
                    {
                        TraineeExamHelper.SetChairComputersEnabled(this.m_stateData.m_procedureScene.m_room.GetEntity(), chair, true);
                    }
                    continue;
                }

                allSitting = false;

                if ((chairIndexes[i] == ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR) && this.IsPrinting())
                {
                    this.UpdatePrinting(participants[i]);

                    if (this.IsPrinting())
                    {
                        continue;
                    }
                }

                if ((!walkComponent.IsBusy()) && (!walkComponent.IsWalkingTo(chair)) && (!walkComponent.IsSittingOn(chair)))
                {
                    walkComponent.GoSit(chair, MovementType.WALKING);
                }
            }

            if (allSitting)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee and consultant in exam room, consultation starts");

                this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BUBBLE_TIME] = ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_INTERVAL;
                this.SwitchState(ProcedureScriptTraineeConsultation.STATE_CONSULTATION);
            }
        }

        /// <summary>
        /// Consultation takes one training session: consultant explains, trainee asks, the beamer is on, consultant works on computer from time to time,
        /// trainee (except janitor) uses viewers in the room the same way as in trainee exam.
        /// </summary>
        private void UpdateStateConsultation(float deltaTime)
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;
            Entity consultant = this.GetConsultant();
            Room room = this.m_stateData.m_procedureScene.m_room.GetEntity();

            if (this.CheckInterrupted())
            {
                return;
            }

            if (this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BEAMER_ON] == 0f)
            {
                // consultant turns on beamer screens at the start, they are on through the whole consultation
                this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BEAMER_ON] = 1f;

                if (TraineeExamHelper.SetBeamerScreensEnabled(room, true))
                {
                    consultant.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Exclamation, ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_DURATION);
                }
            }

            if (DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_timeInState) >= DLCProcedureTraining.STUDY_SESSION_HOURS)
            {
                this.FinishConsultation();
                return;
            }

            this.UpdateTraineeActivity(deltaTime);

            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BUBBLE_TIME] += deltaTime;
            if (this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BUBBLE_TIME] < ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_INTERVAL)
            {
                return;
            }
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_BUBBLE_TIME] = 0f;

            this.UpdateTalk(mainCharacter, consultant);
            this.UpdateComputerWork(consultant);
            this.TryStartTraineeActivity();
        }

        /// <summary>
        /// Consultant explains (sometimes with exclamation), trainee asks questions and reacts.
        /// </summary>
        private void UpdateTalk(Entity trainee, Entity consultant)
        {
            if (UnityEngine.Random.Range(0, 3) != 0)
            {
                consultant.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffStatement);
                consultant.GetComponent<SpeechComponent>().SetBubble(
                    (UnityEngine.Random.Range(0, 4) == 0) ? Speeches.Vanilla.Exclamation : Speeches.Vanilla.Answer,
                    ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_DURATION);

                if ((UnityEngine.Random.Range(0, 3) == 0) && (!this.IsTraineeBusyWithActivity()))
                {
                    trainee.GetComponent<SpeechComponent>().SetBubble(
                        (UnityEngine.Random.Range(0, 2) == 0) ? Speeches.Vanilla.ThumbUp : Speeches.Vanilla.Neutral,
                        ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_DURATION);
                }
            }
            else
            {
                trainee.GetComponent<SpeechComponent>().PlayDialogue(Dialogues.Vanilla.StaffStatement);
                trainee.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, ProcedureScriptTraineeConsultation.SPEECH_BUBBLE_DURATION);
            }
        }

        /// <summary>
        /// Consultant sitting at a chair with computer randomly starts and stops working on the computer (typing), not in janitor consultation.
        /// </summary>
        private void UpdateComputerWork(Entity consultant)
        {
            Room room = this.m_stateData.m_procedureScene.m_room.GetEntity();
            TileObject chair = this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR].GetEntity();

            if (this.IsJanitorConsultation()
                || (!this.IsSeated(consultant, ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR))
                || (!TraineeExamHelper.HasChairComputer(room, chair))
                || (UnityEngine.Random.Range(0, ProcedureScriptTraineeConsultation.COMPUTER_WORK_CHANGE_CHANCE) != 0))
            {
                return;
            }

            AnimModelComponent animModelComponent = consultant.GetComponent<AnimModelComponent>();

            if (this.m_consultantWorkingOnComputer)
            {
                this.StopComputerWork();
            }
            else
            {
                this.m_consultantWorkingOnComputer = true;

                animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIn, false, true);
                animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIdle, true, false);
                consultant.GetComponent<SoundSourceComponent>()?.PlaySoundEvent(Sounds.Vanilla.ComputerTyping, SoundEventCategory.SFX, 1f, 0f, true, false);
            }
        }

        private void StopComputerWork()
        {
            Entity consultant = this.GetConsultant();

            if (this.m_consultantWorkingOnComputer && (consultant != null))
            {
                AnimModelComponent animModelComponent = consultant.GetComponent<AnimModelComponent>();
                animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                // looping, the consultant keeps sitting (non-looping animation is restored as standing after loading saved game)
                animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, true, false);
            }

            this.m_consultantWorkingOnComputer = false;
        }

        private bool IsTraineeBusyWithActivity()
        {
            return (int)this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] != ProcedureScriptTraineeConsultation.ACTIVITY_NONE;
        }

        /// <summary>
        /// Trainee (except janitor) randomly goes to a free viewer (X-ray, radiology, pathology) in the room and uses it for a while
        /// (the same chance and time as in trainee exam), then returns to his/her chair.
        /// </summary>
        private void TryStartTraineeActivity()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;

            if (this.IsTraineeBusyWithActivity()
                || this.IsJanitorConsultation()
                || (UnityEngine.Random.Range(0, 100) >= Tweakable.Mod.TraineeExamViewerChancePercent())
                || (!this.IsSeated(mainCharacter, ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR)))
            {
                return;
            }

            List<TileObject> viewers = TraineeExamHelper.FindFreeViewers(scene.m_room.GetEntity());
            if (viewers.Count == 0)
            {
                return;
            }

            TileObject viewer = viewers[UnityEngine.Random.Range(0, viewers.Count)];

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, trainee going to {viewer.m_state.m_gameDBObject.Entry.DatabaseID}");

            scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_VIEWER] = new EntityIDPointer<TileObject>(viewer);
            mainCharacter.GetComponent<UseComponent>().ReserveObject(viewer);
            mainCharacter.GetComponent<WalkComponent>().SetDestination(viewer.GetDefaultUsePosition(), viewer.GetFloorIndex(), MovementType.WALKING);

            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_GOING;
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_TIME] = 0f;
            this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_MINUTES] = UnityEngine.Random.Range(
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
            TileObject viewer = scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_VIEWER].GetEntity();
            TileObject chair = scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR].GetEntity();

            switch ((int)this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY])
            {
                case ProcedureScriptTraineeConsultation.ACTIVITY_GOING:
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

                    this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_USING;
                    this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_TIME] = 0f;
                    break;

                case ProcedureScriptTraineeConsultation.ACTIVITY_USING:
                    this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_TIME] += deltaTime;

                    if ((viewer == null)
                        || ((DayTime.Instance.RealTimeSecondsToIngameTimeHours(this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_TIME]) * 60f)
                            >= this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY_MINUTES]))
                    {
                        this.StopTraineeActivity(true);
                    }
                    break;

                case ProcedureScriptTraineeConsultation.ACTIVITY_RETURNING:
                    if ((chair == null) || walkComponent.IsSittingOn(chair))
                    {
                        this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_NONE;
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
        /// Stops trainee's activity: the viewer is released (it stays on until the end of consultation), the trainee returns to his/her chair (when <paramref name="returnToChair"/>).
        /// </summary>
        private void StopTraineeActivity(bool returnToChair)
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            int activity = (int)this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY];

            TileObject viewer = scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_VIEWER].GetEntity();
            if (viewer != null)
            {
                if (!returnToChair)
                {
                    // consultation ended or interrupted, the viewer used by the trainee is turned off (other viewers are turned off with room equipment)
                    TraineeExamHelper.SetViewerGroupEnabled(scene.m_room.GetEntity(), viewer, false);
                }

                if ((activity == ProcedureScriptTraineeConsultation.ACTIVITY_GOING) || (activity == ProcedureScriptTraineeConsultation.ACTIVITY_USING))
                {
                    mainCharacter.GetComponent<UseComponent>().Interrupt();
                }
            }
            scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_VIEWER] = null;

            if (activity == ProcedureScriptTraineeConsultation.ACTIVITY_NONE)
            {
                return;
            }

            TileObject chair = scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR].GetEntity();
            WalkComponent walkComponent = mainCharacter.GetComponent<WalkComponent>();
            if (returnToChair && (chair != null) && ((!walkComponent.IsSittingOn(chair)) || walkComponent.IsBusy()))
            {
                walkComponent.GoSit(chair, MovementType.WALKING);
                this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_RETURNING;
            }
            else
            {
                this.m_stateData.m_params[ProcedureScriptTraineeConsultation.PARAM_TRAINEE_ACTIVITY] = ProcedureScriptTraineeConsultation.ACTIVITY_NONE;
            }
        }

        /// <summary>
        /// Consultation finished: the trainee gets the consultation satisfaction bonus (until the start of his/her next shift),
        /// the consultant returns to the desk, the trainee continues with training.
        /// </summary>
        private void FinishConsultation()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;

            Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, consultation with {this.GetConsultant()?.Name ?? "NULL"} finished");

            MoodComponent moodComponent = mainCharacter.GetComponent<MoodComponent>();
            if ((moodComponent != null) && (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeConsultation)))
            {
                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeConsultation);
                moodComponent.UpdateTotalSatisfaction();
            }

            int consultantPoints = ProcedureScriptTraineeConsultation.AddConsultantPoints(this.GetConsultant());
            ProcedureScriptTraineeConsultation.AddTraineePoints(mainCharacter, this.GetConsultant(), consultantPoints);

            this.ReleaseConsultant();
            this.SwitchState(ProcedureScriptTraineeConsultation.STATE_IDLE);
        }

        /// <summary>
        /// Consultant gets AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS for finished consultation: skill points of his/her Consultant specialization
        /// (when he/she has it, see non-linear skill leveling) and the same experience points (employee level, limited by the next exam level).
        /// </summary>
        /// <returns>The consultant's points (after level ratio), 0 when none.</returns>
        private static int AddConsultantPoints(Entity consultant)
        {
            EmployeeComponent employeeComponent = consultant?.GetComponent<EmployeeComponent>();
            if (employeeComponent == null)
            {
                return 0;
            }

            // consultant with lower exam level (1 - 3) gets only part of the points (AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_X_RATIO)
            int examLevel = ExamLevelHelper.GetExamLevel(employeeComponent);
            int points = UnityEngine.Mathf.RoundToInt(Tweakable.Mod.ConsultationConsultantSkillPoints() * Tweakable.Mod.ConsultationConsultantLevelRatio(examLevel));

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, exam level {examLevel.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ratio {Tweakable.Mod.ConsultationConsultantLevelRatio(examLevel).ToString(System.Globalization.CultureInfo.InvariantCulture)}");

            if (points <= 0)
            {
                return 0;
            }

            GameDBSkill consultantSkillEntry = ConsultantSkillHelper.GetConsultantSkill(consultant);
            Skill consultantSkill = (consultantSkillEntry != null) ? employeeComponent.m_state.m_skillSet.GetSkill(consultantSkillEntry) : null;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{consultant.Name}, consultant points {points.ToString(System.Globalization.CultureInfo.InvariantCulture)}, consultant skill {((consultantSkill != null) ? consultantSkill.m_level.ToString(System.Globalization.CultureInfo.InvariantCulture) : "none")}");

            if ((consultantSkill != null) && (consultantSkill.m_level < Skills.SkillLevelMaximum))
            {
                consultantSkill.AddPoints(points, consultant);
            }

            // when level up is ready, trainee exam is pending (see EmployeeComponentPatch.AddExperiencePointsPrefix)
            employeeComponent.AddExperiencePoints(points);

            return points;
        }

        /// <summary>
        /// Trainee gets the consultant's points multiplied by (1 + consultant's Consultant specialization in percent / 100),
        /// the percent as shown in the skill panel (skill level 1.0 = 0 %, 5.0 = 100 %): skill points divided among skills
        /// like after a training session (see <see cref="EmployeeComponentPatch.AddTrainingPoints"/>) and the same experience points.
        /// </summary>
        private static void AddTraineePoints(Entity trainee, Entity consultant, int consultantPoints)
        {
            EmployeeComponent employeeComponent = trainee?.GetComponent<EmployeeComponent>();
            if ((employeeComponent == null) || (consultant == null) || (consultantPoints <= 0))
            {
                return;
            }

            GameDBSkill consultantSkillEntry = ConsultantSkillHelper.GetConsultantSkill(consultant);
            Skill consultantSkill = (consultantSkillEntry != null) ? consultant.GetComponent<EmployeeComponent>()?.m_state.m_skillSet.GetSkill(consultantSkillEntry) : null;

            float skillPercent = (consultantSkill != null)
                ? 100f * UnityEngine.Mathf.Clamp01((consultantSkill.m_level - Skills.SkillLevelMinimum) / (Skills.SkillLevelMaximum - Skills.SkillLevelMinimum))
                : 0f;
            int points = UnityEngine.Mathf.RoundToInt(consultantPoints * (1f + skillPercent / 100f));

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{trainee.Name}, consultant {consultant.Name} points {consultantPoints.ToString(System.Globalization.CultureInfo.InvariantCulture)}, consultant skill {skillPercent.ToString("0", System.Globalization.CultureInfo.InvariantCulture)} %, trainee points {points.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

            EmployeeComponentPatch.AddTrainingPoints(employeeComponent, points);
        }

        /// <summary>
        /// The consultation is interrupted (without bonus) when the trainee or the consultant is fired, the consultant is missing
        /// or Training department is closed, the trainee continues with training (or goes home).
        /// </summary>
        /// <returns><c>true</c> when the consultation was interrupted.</returns>
        private bool CheckInterrupted()
        {
            Entity mainCharacter = this.m_stateData.m_procedureScene.MainCharacter;
            Entity consultant = this.GetConsultant();
            Department trainingDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Mod.TrainingDepartment));

            if ((consultant == null)
                || (this.m_stateData.m_procedureScene.m_room.GetEntity() == null)
                || (this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_TRAINEE_CHAIR].GetEntity() == null)
                || (this.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR].GetEntity() == null)
                || TraineeExamHelper.IsFired(mainCharacter)
                || TraineeExamHelper.IsFired(consultant)
                || (trainingDepartment == null)
                || trainingDepartment.IsClosed())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, consultation interrupted");

                this.ReleaseConsultant();
                this.SwitchState(ProcedureScriptTraineeConsultation.STATE_IDLE);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Releases the consultant (returns to his/her behavior) and turns off equipment in the room.
        /// The room and the chairs are released automatically when the script ends.
        /// </summary>
        private void ReleaseConsultant()
        {
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            this.StopComputerWork();
            this.StopTraineeActivity(false);

            if (this.IsPrinting())
            {
                // interrupted before the consultant went to the exam room
                this.StopPrinting(this.GetConsultant());
                ProcedureScriptHelper.ReleaseObject(this.GetConsultant(), scene.m_equipment[ProcedureScriptTraineeConsultation.EQUIPMENT_CONSULTANT_CHAIR].GetEntity());
            }

            scene.MainCharacter?.GetComponent<SpeechComponent>().HideBubble();

            TraineeExamHelper.TurnOffRoomEquipment(scene.m_room.GetEntity());

            Entity consultant = this.GetConsultant();
            if (consultant != null)
            {
                consultant.GetComponent<SpeechComponent>().HideBubble();
                this.SendMessage(consultant, new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));

                // consultant would stay sitting in the exam room, he/she returns to the desk (fired consultant goes home by behavior)
                if (!TraineeExamHelper.IsFired(consultant))
                {
                    WorkplaceHelper.ReturnToWorkplace(consultant);
                }
            }
            scene.m_indistinctEmployees.Clear();
        }

        private const float SPEECH_BUBBLE_INTERVAL = 4f;
        private const float SPEECH_BUBBLE_DURATION = 3f;

        // chance 1 in N per bubble interval, that consultant at computer starts or stops working on it
        private const int COMPUTER_WORK_CHANGE_CHANCE = 4;

        // consultant works on computer, not saved (after loading saved game the consultant starts working on computer again randomly)
        private bool m_consultantWorkingOnComputer = false;

        // sitting animations restored after loading saved game, not saved
        private bool m_sittingAnimationRestored;

        // params (saved with the script)

        private const int PARAM_BUBBLE_TIME = 0;
        private const int PARAM_TRAINEE_ACTIVITY = 1;
        private const int PARAM_TRAINEE_ACTIVITY_TIME = 2;
        private const int PARAM_TRAINEE_ACTIVITY_MINUTES = 3;
        private const int PARAM_BEAMER_ON = 4;
        private const int PARAM_PRINTING = 5;

        // printing of materials by consultant (saved in PARAM_PRINTING)

        private const float PRINTING_NONE = 0f;
        private const float PRINTING_GOING = 1f;
        private const float PRINTING_USING = 2f;

        // trainee's activity (saved in PARAM_TRAINEE_ACTIVITY)

        private const int ACTIVITY_NONE = 0;
        private const int ACTIVITY_GOING = 1;
        private const int ACTIVITY_USING = 2;
        private const int ACTIVITY_RETURNING = 3;

        // equipment slots

        private const int EQUIPMENT_TRAINEE_CHAIR = 0;
        private const int EQUIPMENT_CONSULTANT_CHAIR = 1;
        private const int EQUIPMENT_TRAINEE_VIEWER = 2;
        private const int EQUIPMENT_PRINTER = 3;

        // states (saved with the game)

        public const string STATE_GOING_TO_ROOM = "GOING_TO_ROOM";
        public const string STATE_CONSULTATION = "CONSULTATION";
        public const string STATE_IDLE = "IDLE";
    }
}
