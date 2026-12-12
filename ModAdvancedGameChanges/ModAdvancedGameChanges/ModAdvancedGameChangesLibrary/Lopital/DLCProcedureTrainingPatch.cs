using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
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
