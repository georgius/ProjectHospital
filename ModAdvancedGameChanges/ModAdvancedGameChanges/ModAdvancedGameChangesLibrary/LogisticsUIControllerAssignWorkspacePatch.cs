using HarmonyLib;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges
{
    /// <summary>
    /// Vanilla <c>LogisticsUIController.AddWorkspacePanels</c> assigns a selected employee to a desk in a lambda
    /// (compiler generated method of a nested class), which allows only one employee per shift in a room that accepts outpatients,
    /// a janitor admin room, or a radiology room tagged lab_specialist_workspace:
    /// <code>(roomType.HasTag("lab_specialist_workspace") &amp;&amp; room.department == DPT_RADIOLOGY) =&gt; NOTIF_ROOM_FULL</code>
    /// The radiology on-call room has a workspace for each lab specialist.
    /// </summary>
    [HarmonyPatch]
    public static class LogisticsUIControllerAssignWorkspacePatch
    {
        private const string RoomFullNotification = "NOTIF_ROOM_FULL";

        public static MethodBase TargetMethod()
        {
            List<MethodInfo> methods = typeof(LogisticsUIController)
                .GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
                .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(method => (method.GetMethodBody() != null) && LoadsStrings(method, RoomFullNotification, Departments.Vanilla.Radiology))
                .ToList();

            if (methods.Count != 1)
            {
                throw new InvalidOperationException($"LogisticsUIController: expected one lambda with {RoomFullNotification} and {Departments.Vanilla.Radiology}, found {methods.Count}");
            }

            return methods[0];
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> AssignWorkspaceTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return RadiologyOnCallRoomHelper.SkipRadiologyOnCallRoomInSingleEmployeeCheck(instructions, "LogisticsUIController.AddWorkspacePanels lambda");
        }

        private static bool LoadsStrings(MethodBase method, params string[] values)
        {
            List<CodeInstruction> instructions = PatchProcessor.GetOriginalInstructions(method);

            return values.All(value => instructions.Any(instruction => (instruction.opcode == OpCodes.Ldstr) && ((instruction.operand as string) == value)));
        }
    }
}
