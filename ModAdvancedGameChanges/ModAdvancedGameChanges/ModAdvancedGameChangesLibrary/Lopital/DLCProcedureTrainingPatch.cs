using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(DLCProcedureTraining))]
    public static class DLCProcedureTrainingPatch
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(DLCProcedureTraining), nameof(DLCProcedureTraining.SelectActivity))]
        public static IEnumerable<CodeInstruction> SelectActivityTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            // vanilla: computers for studying are all free computers (with free chair) in the classroom;
            // the list is filtered right after it is created (see FilterStudyComputers)
            CodeMatcher matcher = new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(OpCodes.Ldstr, Tags.Vanilla.Computer))
                .ThrowIfInvalid("DLCProcedureTraining.SelectActivity: computer tag not found")
                .MatchStartForward(
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Enumerable), nameof(Enumerable.ToList)).MakeGenericMethod(typeof(TileObject))),
                    new CodeMatch(instruction => instruction.IsStloc()))
                .ThrowIfInvalid("DLCProcedureTraining.SelectActivity: list of free computers not found")
                .Advance(1);

            int computersLocalIndex = matcher.Instruction.LocalIndex();

            return matcher
                .Advance(1)
                .Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    CodeInstruction.LoadLocal(computersLocalIndex),
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DLCProcedureTrainingPatch), nameof(FilterStudyComputers))),
                    CodeInstruction.StoreLocal(computersLocalIndex))
                .InstructionEnumeration();
        }

        /// <summary>
        /// Trainee room of Training department: doctors, nurses and lab specialists can also study on a viewer (X-ray, radiology, pathology),
        /// as one more activity besides vanilla ones (beamer, book, computer), chosen with the same chance and not twice in a row.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DLCProcedureTraining), nameof(DLCProcedureTraining.SelectActivity))]
        public static bool SelectActivityPrefix(DLCProcedureTraining __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureScene scene = __instance.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            EmployeeComponent employeeComponent = mainCharacter?.GetComponent<EmployeeComponent>();
            Room room = scene.m_room.GetEntity();

            if ((employeeComponent == null)
                || (room == null)
                || (!DLCProcedureTrainingPatch.CanStudyOnViewer(mainCharacter, room))
                || ((!DLCProcedureTrainingPatch.m_viewerRequired)
                    && ((employeeComponent.m_state.m_trainingData.previousActivity == DLCProcedureTrainingPatch.ActivityViewer)
                        || (UnityEngine.Random.Range(0, DLCProcedureTrainingPatch.ActivityCount) != 0))))
            {
                // janitors don't use viewers, vanilla activities
                return true;
            }

            List<TileObject> viewers = TraineeExamHelper.FindFreeViewers(room);
            if (viewers.Count == 0)
            {
                return true;
            }

            TileObject viewer = viewers[UnityEngine.Random.Range(0, viewers.Count)];

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, studying on {viewer.m_state.m_gameDBObject.Entry.DatabaseID}");

            employeeComponent.m_state.m_trainingData.previousActivity = DLCProcedureTrainingPatch.ActivityViewer;

            // the same as vanilla: release objects reserved before (initial chair)
            __instance.CallMethod("ClearUsedObjects");
            scene.m_equipment[DLCProcedureTrainingPatch.EquipmentIndexInitialChair] = null;

            // viewer is in library slot (released by vanilla ClearUsedObjects at the end of session)
            scene.m_equipment[DLCProcedureTrainingPatch.EquipmentIndexViewer] = new EntityIDPointer<TileObject>(viewer);
            mainCharacter.GetComponent<UseComponent>().ReserveObject(viewer);
            mainCharacter.GetComponent<WalkComponent>().SetDestination(viewer.GetDefaultUsePosition(), viewer.GetFloorIndex(), MovementType.WALKING);

            __instance.SwitchState(DLCProcedureTrainingPatch.StateGoingToViewer);
            return false;
        }

        /// <summary>
        /// Studying on a viewer (see <see cref="SelectActivityPrefix"/>): the viewer group is turned on while used,
        /// the activity takes the same time as vanilla activities (see <see cref="ScriptUpdatePrefix"/>).
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DLCProcedureTraining), nameof(DLCProcedureTraining.ScriptUpdate))]
        public static void ScriptUpdatePostfix(DLCProcedureTraining __instance)
        {
            string state = __instance.m_stateData.m_state;
            if ((state != DLCProcedureTrainingPatch.StateGoingToViewer) && (state != DLCProcedureTrainingPatch.StateUsingViewer))
            {
                return;
            }

            ProcedureScene scene = __instance.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            Room room = scene.m_room.GetEntity();
            TileObject viewer = scene.m_equipment[DLCProcedureTrainingPatch.EquipmentIndexViewer].GetEntity();

            if (mainCharacter == null)
            {
                return;
            }

            if (viewer == null)
            {
                // viewer was removed
                mainCharacter.GetComponent<UseComponent>().Interrupt();
                __instance.SwitchState(DLCProcedureTrainingPatch.StateFinal);
                return;
            }

            if (state == DLCProcedureTrainingPatch.StateGoingToViewer)
            {
                if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
                {
                    TraineeExamHelper.SetViewerGroupEnabled(room, viewer, true);
                    mainCharacter.GetComponent<UseComponent>().Activate(UseComponentMode.UNTIL_INTERRUPTED);
                    __instance.SwitchState(DLCProcedureTrainingPatch.StateUsingViewer);
                }

                return;
            }

            if (DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_stateData.m_timeInState) > DLCProcedureTraining.STUDY_SESSION_HOURS)
            {
                mainCharacter.GetComponent<UseComponent>().Interrupt();

                if (!DLCProcedureTrainingPatch.IsViewerGroupUsedByAnother(room, viewer, mainCharacter))
                {
                    TraineeExamHelper.SetViewerGroupEnabled(room, viewer, false);
                }

                __instance.SwitchState(DLCProcedureTrainingPatch.StateFinal);
            }
        }

        /// <summary>
        /// Training session (1 hour) consists of more activities: after random AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM - MAXIMUM minutes
        /// the employee changes activity (when another one is free), the session ends after the whole studied time (without walking).
        /// Vanilla (and the viewer) ends the activity by STUDY_SESSION_HOURS, so it is set to duration of the current activity while the script is updated
        /// and set back in <see cref="ScriptUpdateFinalizer"/>; the last activity is ended by vanilla.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DLCProcedureTraining), nameof(DLCProcedureTraining.ScriptUpdate))]
        public static void ScriptUpdatePrefix(DLCProcedureTraining __instance, float deltaTime)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            ProcedureScene scene = __instance.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            ProcedureComponent procedureComponent = mainCharacter?.GetComponent<ProcedureComponent>();

            if ((procedureComponent == null) || (procedureComponent.m_state.m_currentProcedureScript.GetEntity() != __instance))
            {
                // broken script, solved by vanilla
                return;
            }

            // vanilla adds the time before it is checked
            float elapsedHours = DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_stateData.m_timeInState + deltaTime);
            float remainingHours = DLCProcedureTrainingPatch.SessionHours - __instance.GetParam(DLCProcedureTrainingPatch.ParamStudiedHours);

            if (__instance.m_stateData.m_state == DLCProcedureTrainingPatch.StateChangingActivity)
            {
                DLCProcedureTrainingPatch.UpdateChangingActivity(__instance, elapsedHours >= remainingHours);
                return;
            }

            int activity = DLCProcedureTrainingPatch.GetStudiedActivity(__instance);
            if (activity == DLCProcedureTrainingPatch.ActivityNone)
            {
                // going to activity
                return;
            }

            float activityHours = __instance.GetParam(DLCProcedureTrainingPatch.ParamActivityHours);
            if (activityHours <= 0f)
            {
                activityHours = DLCProcedureTrainingPatch.GetRandomActivityHours(remainingHours);
                __instance.SetParam(DLCProcedureTrainingPatch.ParamActivityHours, activityHours);
            }

            // tolerance: the last activity takes the whole remaining time, small rounding error is not another activity
            if ((elapsedHours > activityHours) && (activityHours < (remainingHours - DLCProcedureTrainingPatch.HoursTolerance)))
            {
                if (DLCProcedureTrainingPatch.FindFreeActivities(__instance).Exists(freeActivity => freeActivity != activity))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, changing activity {activity} after {elapsedHours.ToString(System.Globalization.CultureInfo.InvariantCulture)} hours");

                    DLCProcedureTrainingPatch.StopActivity(__instance);

                    // the finished activity is not chosen again (it is not set when all places were occupied at the start)
                    mainCharacter.GetComponent<EmployeeComponent>().m_state.m_trainingData.previousActivity = activity;

                    __instance.SetParam(DLCProcedureTrainingPatch.ParamStudiedHours, DLCProcedureTrainingPatch.SessionHours - remainingHours + elapsedHours);
                    __instance.SetParam(DLCProcedureTrainingPatch.ParamActivityHours, 0f);
                    __instance.SwitchState(DLCProcedureTrainingPatch.StateChangingActivity);
                    return;
                }

                // no other place is free, the employee continues and tries it again later
                activityHours = elapsedHours + DLCProcedureTrainingPatch.GetRandomActivityHours(remainingHours - elapsedHours);
                __instance.SetParam(DLCProcedureTrainingPatch.ParamActivityHours, activityHours);
            }

            DLCProcedureTraining.STUDY_SESSION_HOURS = activityHours;
        }

        /// <summary>
        /// Sets the vanilla duration of session back (it is static, used also elsewhere), runs also after an exception.
        /// </summary>
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(DLCProcedureTraining), nameof(DLCProcedureTraining.ScriptUpdate))]
        public static void ScriptUpdateFinalizer()
        {
            DLCProcedureTraining.STUDY_SESSION_HOURS = DLCProcedureTrainingPatch.SessionHours;
        }

        /// <summary>
        /// Waits until the used object is released (end animation), then releases the old place and goes to another activity.
        /// </summary>
        private static void UpdateChangingActivity(DLCProcedureTraining script, bool sessionFinished)
        {
            Entity mainCharacter = script.m_stateData.m_procedureScene.MainCharacter;

            if (sessionFinished || (script.m_stateData.m_procedureScene.m_room.GetEntity() == null))
            {
                script.SwitchState(DLCProcedureTrainingPatch.StateFinal);
                return;
            }

            if (mainCharacter.GetComponent<UseComponent>().IsBusy() || mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            DLCProcedureTrainingPatch.ReleaseUsedObjects(script);

            int previousActivity = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_trainingData.previousActivity;
            List<int> activities = DLCProcedureTrainingPatch.FindFreeActivities(script);
            if (activities.Count == 0)
            {
                // everything was occupied in the meantime, waiting (it is counted as studying, so the session always ends)
                return;
            }

            // vanilla selection fails without any free place for vanilla activity
            bool vanillaFree = activities.Exists(activity => activity != DLCProcedureTrainingPatch.ActivityViewer);
            bool anotherVanillaFree = activities.Exists(activity => (activity != DLCProcedureTrainingPatch.ActivityViewer) && (activity != previousActivity));
            bool viewerFree = activities.Contains(DLCProcedureTrainingPatch.ActivityViewer);

            // time of waiting
            float waitingHours = DayTime.Instance.RealTimeSecondsToIngameTimeHours(script.m_stateData.m_timeInState);
            script.SetParam(DLCProcedureTrainingPatch.ParamStudiedHours, script.GetParam(DLCProcedureTrainingPatch.ParamStudiedHours) + waitingHours);

            DLCProcedureTrainingPatch.m_viewerRequired = (!vanillaFree)
                || (viewerFree && (!anotherVanillaFree) && (previousActivity != DLCProcedureTrainingPatch.ActivityViewer));
            try
            {
                script.SelectActivity();
            }
            finally
            {
                DLCProcedureTrainingPatch.m_viewerRequired = false;
            }
        }

        /// <summary>
        /// Gets activities (beamer, book, computer, viewer) with a free place for the employee,
        /// the same conditions as in vanilla SelectActivity and <see cref="SelectActivityPrefix"/>.
        /// </summary>
        private static List<int> FindFreeActivities(DLCProcedureTraining script)
        {
            Entity mainCharacter = script.m_stateData.m_procedureScene.MainCharacter;
            Room room = script.m_stateData.m_procedureScene.m_room.GetEntity();
            List<int> activities = new List<int>();

            if (room == null)
            {
                return activities;
            }

            object[] noReservedChair = new object[] { null };

            if (script.CallMethod<object>("GetBestBeamerChair", noReservedChair) != null)
            {
                activities.Add(DLCProcedureTraining.ACTIVITY_BEAMER);
            }

            if (MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.Bookcase }, AccessRights.STAFF, true).Exists(DLCProcedureTrainingPatch.IsFree)
                && (script.CallMethod<TileObject>("GetReadingChair", noReservedChair) != null))
            {
                activities.Add(DLCProcedureTraining.ACTIVITY_BOOK);
            }

            List<TileObject> computers = MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { Tags.Vanilla.Computer }, AccessRights.STAFF, true)
                .FindAll(computer => DLCProcedureTrainingPatch.IsFree(computer) && DLCProcedureTrainingPatch.IsFree(EmployeeComponent.GetChairForItem(computer)));
            if (DLCProcedureTrainingPatch.FilterStudyComputers(script, computers).Count > 0)
            {
                activities.Add(DLCProcedureTraining.ACTIVITY_PC);
            }

            if (DLCProcedureTrainingPatch.CanStudyOnViewer(mainCharacter, room) && (TraineeExamHelper.FindFreeViewers(room).Count > 0))
            {
                activities.Add(DLCProcedureTrainingPatch.ActivityViewer);
            }

            return activities;
        }

        /// <summary>
        /// Gets the activity by state of the script, <see cref="ActivityNone"/> when the employee is not studying (e.g. still going to the place).
        /// </summary>
        private static int GetStudiedActivity(DLCProcedureTraining script)
        {
            switch (script.m_stateData.m_state)
            {
                case DLCProcedureTraining.STATE_STAFF_WATCHING_BEAMER:
                    return DLCProcedureTraining.ACTIVITY_BEAMER;
                case DLCProcedureTrainingPatch.StateStudyingWithBook:
                    return DLCProcedureTraining.ACTIVITY_BOOK;
                case DLCProcedureTraining.STATE_STAFF_STUDYING_PC:
                    return DLCProcedureTraining.ACTIVITY_PC;
                case DLCProcedureTrainingPatch.StateUsingViewer:
                    return DLCProcedureTrainingPatch.ActivityViewer;
                default:
                    return DLCProcedureTrainingPatch.ActivityNone;
            }
        }

        /// <summary>
        /// Gets random duration of the next activity in hours. The last activity takes the whole remaining time,
        /// so that no activity is shorter than the minimum.
        /// </summary>
        private static float GetRandomActivityHours(float remainingHours)
        {
            float minimumHours = Tweakable.Mod.TrainingActivityMinutesMinimum() / 60f;
            float maximumHours = Tweakable.Mod.TrainingActivityMinutesMaximum() / 60f;

            if (remainingHours <= maximumHours)
            {
                return remainingHours;
            }

            return UnityEngine.Mathf.Max(minimumHours, UnityEngine.Mathf.Min(UnityEngine.Random.Range(minimumHours, maximumHours), remainingHours - minimumHours));
        }

        /// <summary>
        /// Releases objects of the finished activity and clears equipment slots, otherwise the next release would take
        /// the objects from somebody else. The chair the employee still sits on is released by standing up.
        /// </summary>
        private static void ReleaseUsedObjects(DLCProcedureTraining script)
        {
            EntityIDPointer<TileObject>[] equipment = script.m_stateData.m_procedureScene.m_equipment;
            Entity mainCharacter = script.m_stateData.m_procedureScene.MainCharacter;
            WalkComponent walkComponent = mainCharacter.GetComponent<WalkComponent>();

            for (int i = 0; i < equipment.Length; i++)
            {
                TileObject tileObject = equipment[i].GetEntity();
                if (tileObject != null)
                {
                    if (tileObject.Owner == mainCharacter)
                    {
                        tileObject.Owner = null;
                    }

                    if ((tileObject.User == mainCharacter) && (!walkComponent.IsSittingOn(tileObject)))
                    {
                        tileObject.User = null;
                    }
                }

                equipment[i] = new EntityIDPointer<TileObject>(null);
            }
        }

        /// <summary>
        /// Stops the current activity: used object is interrupted, beamer screen and viewer turned off (when not used by another).
        /// Objects stay reserved.
        /// </summary>
        private static void StopActivity(DLCProcedureTraining script)
        {
            ProcedureScene scene = script.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            Room room = scene.m_room.GetEntity();
            string state = script.m_stateData.m_state;

            switch (state)
            {
                case DLCProcedureTraining.STATE_STAFF_GOING_TO_PC:
                case DLCProcedureTraining.STATE_STAFF_STUDYING_PC:
                case DLCProcedureTraining.STATE_STAFF_GOING_TO_BOOKSHELF:
                case DLCProcedureTraining.STATE_STAFF_BROWSING_BOOKSHELF:
                case DLCProcedureTrainingPatch.StateGoingToViewer:
                case DLCProcedureTrainingPatch.StateUsingViewer:
                    mainCharacter.GetComponent<UseComponent>().Interrupt();
                    break;
            }

            if ((state == DLCProcedureTrainingPatch.StateGoingToViewer) || (state == DLCProcedureTrainingPatch.StateUsingViewer))
            {
                TileObject viewer = scene.m_equipment[DLCProcedureTrainingPatch.EquipmentIndexViewer].GetEntity();
                if ((viewer != null) && (!DLCProcedureTrainingPatch.IsViewerGroupUsedByAnother(room, viewer, mainCharacter)))
                {
                    TraineeExamHelper.SetViewerGroupEnabled(room, viewer, false);
                }
            }

            // the same as vanilla at the end of watching beamer (other watching employees turn it on again)
            TileObject beamer = scene.m_equipment[DLCProcedureTrainingPatch.EquipmentIndexBeamer].GetEntity();
            if ((state == DLCProcedureTraining.STATE_STAFF_WATCHING_BEAMER) && (beamer != null))
            {
                beamer.GetComponent<AnimatedObjectComponent>()?.ForceFrame(0);
            }

            mainCharacter.GetComponent<SpeechComponent>()?.HideBubble();
        }

        /// <summary>
        /// Cancels running training session (e.g. consultant called to trainee consultation), the same way as vanilla ends the session:
        /// used object is released, beamer screen and viewer turned off (when not used by another), rest need restored, script switched to idle
        /// and the procedure slot of the employee released at once.
        /// </summary>
        /// <returns>Studied part of the session (0 - 1): time in all studying activities / session time, 0 when still going to the first activity.</returns>
        public static float CancelSession(DLCProcedureTraining script)
        {
            ProcedureScene scene = script.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            string state = script.m_stateData.m_state;

            // finished activities
            float studiedHours = script.GetParam(DLCProcedureTrainingPatch.ParamStudiedHours);
            switch (state)
            {
                case DLCProcedureTraining.STATE_STAFF_WATCHING_BEAMER:
                case DLCProcedureTraining.STATE_STAFF_STUDYING_PC:
                case DLCProcedureTrainingPatch.StateStudyingWithBook:
                case DLCProcedureTrainingPatch.StateUsingViewer:
                case DLCProcedureTrainingPatch.StateChangingActivity:
                    // vanilla resets time in state when the activity starts, so it is the studied time
                    studiedHours += DayTime.Instance.RealTimeSecondsToIngameTimeHours(script.m_stateData.m_timeInState);
                    break;
            }

            float fraction = UnityEngine.Mathf.Clamp01(studiedHours / DLCProcedureTrainingPatch.SessionHours);

            DLCProcedureTrainingPatch.StopActivity(script);

            // vanilla final state: release used objects, restore rest need, switch to idle
            script.CallMethod("ClearUsedObjects");
            script.CallMethod("UpdateFinalState");

            ProcedureComponent procedureComponent = mainCharacter.GetComponent<ProcedureComponent>();
            if ((procedureComponent != null) && (procedureComponent.m_state.m_currentProcedureScript.GetEntity() == script))
            {
                procedureComponent.m_state.m_currentProcedureScript = (ProcedureScript)null;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, training session cancelled in state {state}, studied part {fraction.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

            return fraction;
        }

        /// <summary>
        /// Checks if another viewer of the same group (all of them show the same image) in the room is used by somebody else.
        /// </summary>
        private static bool IsViewerGroupUsedByAnother(Room room, TileObject viewer, Entity character)
        {
            foreach (string tag in new string[] { Tags.Vanilla.XrayViewer, Tags.Vanilla.RadiologyViewer, Tags.Vanilla.PathologyViewer })
            {
                if (!viewer.m_state.m_gameDBObject.Entry.HasTag(tag))
                {
                    continue;
                }

                foreach (TileObject groupViewer in MapScriptInterface.Instance.FindAllObjectWithTags(room, new string[] { tag }, AccessRights.STAFF, true))
                {
                    if ((groupViewer != viewer) && (groupViewer.User != null) && (groupViewer.User != character))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Viewers are only in trainee room, janitors do not use them.
        /// </summary>
        private static bool CanStudyOnViewer(Entity employee, Room room)
        {
            return room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.TraineeWorkspace)
                && (employee.GetComponent<BehaviorJanitor>() == null);
        }

        private static bool IsFree(TileObject tileObject)
        {
            return (tileObject != null) && (tileObject.Owner == null) && (tileObject.User == null);
        }

        // vanilla duration of session (DLCProcedureTraining.STUDY_SESSION_HOURS)
        private const float SessionHours = 1f;
        private const float HoursTolerance = 0.001f;

        // script parameters (saved with the game, vanilla uses 0 - 4)
        private const int ParamStudiedHours = 10;
        private const int ParamActivityHours = 11;

        // viewer has to be selected by SelectActivityPrefix, nothing else is free
        private static bool m_viewerRequired = false;

        private const int ActivityNone = 0;

        // training activity: studying on a viewer (vanilla: 1 beamer, 2 book, 3 computer)
        private const int ActivityViewer = 4;
        private const int ActivityCount = 4;

        // vanilla equipment slots: 0 initial chair, 3 library (used for viewer)
        private const int EquipmentIndexInitialChair = 0;
        private const int EquipmentIndexViewer = 3;
        private const int EquipmentIndexBeamer = 4;

        // script states (saved with the game)
        private const string StateGoingToViewer = "AGC_GOING_TO_VIEWER";
        private const string StateUsingViewer = "AGC_STUDYING_VIEWER";
        private const string StateChangingActivity = "AGC_CHANGING_ACTIVITY";
        private const string StateFinal = "FINAL_STATE";

        // vanilla state without public constant
        private const string StateStudyingWithBook = "STUDYING_WITH_BOOK";

        /// <summary>
        /// Filters free computers in the classroom, which the studying employee can use:
        /// an employee with own work desk computer in the classroom (e.g. trainee in trainee room) studies only on own computer,
        /// other employees never use computer, which is work desk of another employee.
        /// </summary>
        /// <param name="script">Training script.</param>
        /// <param name="freeComputers">Free computers (with free chair) in the classroom found by vanilla code.</param>
        /// <returns>Computers available for studying.</returns>
        public static List<TileObject> FilterStudyComputers(DLCProcedureTraining script, List<TileObject> freeComputers)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return freeComputers;
            }

            Entity mainCharacter = script.m_stateData.m_procedureScene.MainCharacter;
            Room classroom = script.m_stateData.m_procedureScene.m_room.GetEntity();
            EmployeeComponent employeeComponent = mainCharacter.GetComponent<EmployeeComponent>();

            TileObject ownComputer = ((employeeComponent != null) && (employeeComponent.m_state.m_workDesk != null))
                ? employeeComponent.m_state.m_workDesk.GetEntity()
                : null;

            if ((ownComputer != null)
                && ownComputer.HasTag(Tags.Vanilla.Computer)
                && (MapScriptInterface.Instance.GetRoomAt(ownComputer) == classroom))
            {
                // own computer in classroom: the only computer to study on
                // (employee coming straight from work desk can still be its user)
                TileObject ownChair = EmployeeComponent.GetChairForItem(ownComputer);
                bool available = DLCProcedureTrainingPatch.IsFreeFor(ownComputer, mainCharacter) && DLCProcedureTrainingPatch.IsFreeFor(ownChair, mainCharacter);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, own computer {ownComputer.GetEntityID()} {(available ? "available" : "not available")} for studying");

                return available ? new List<TileObject>() { ownComputer } : new List<TileObject>();
            }

            // computers which are not work desk of another employee
            return freeComputers.FindAll(computer => !DLCProcedureTrainingPatch.IsWorkDeskOfAnother(computer, mainCharacter));
        }

        private static bool IsFreeFor(TileObject tileObject, Entity character)
        {
            return (tileObject != null)
                && ((tileObject.Owner == null) || (tileObject.Owner == character))
                && ((tileObject.User == null) || (tileObject.User == character));
        }

        private static bool IsWorkDeskOfAnother(TileObject computer, Entity character)
        {
            Entity ownerDay = computer.GetWorkspaceOwner(Shift.DAY);
            Entity ownerNight = computer.GetWorkspaceOwner(Shift.NIGHT);

            return ((ownerDay != null) && (ownerDay != character))
                || ((ownerNight != null) && (ownerNight != character));
        }
    }
}
