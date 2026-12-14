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
                || (!room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Mod.TraineeWorkspace))
                || (mainCharacter.GetComponent<BehaviorJanitor>() != null)
                || (employeeComponent.m_state.m_trainingData.previousActivity == DLCProcedureTrainingPatch.ActivityViewer)
                || (UnityEngine.Random.Range(0, DLCProcedureTrainingPatch.ActivityCount) != 0))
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
        /// the session takes the same time as vanilla activities.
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
        /// Cancels running training session (e.g. consultant called to trainee consultation), the same way as vanilla ends the session:
        /// used object is released, beamer screen and viewer turned off (when not used by another), rest need restored, script switched to idle
        /// and the procedure slot of the employee released at once.
        /// </summary>
        /// <returns>Studied part of the session (0 - 1): time in studying activity / session time, 0 when still going to the activity.</returns>
        public static float CancelSession(DLCProcedureTraining script)
        {
            ProcedureScene scene = script.m_stateData.m_procedureScene;
            Entity mainCharacter = scene.MainCharacter;
            Room room = scene.m_room.GetEntity();
            string state = script.m_stateData.m_state;

            float fraction = 0f;
            switch (state)
            {
                case DLCProcedureTraining.STATE_STAFF_WATCHING_BEAMER:
                case DLCProcedureTraining.STATE_STAFF_STUDYING_PC:
                case DLCProcedureTrainingPatch.StateStudyingWithBook:
                case DLCProcedureTrainingPatch.StateUsingViewer:
                    // vanilla resets time in state when the activity starts, so it is the studied time
                    fraction = UnityEngine.Mathf.Clamp01(DayTime.Instance.RealTimeSecondsToIngameTimeHours(script.m_stateData.m_timeInState) / DLCProcedureTraining.STUDY_SESSION_HOURS);
                    break;
            }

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
