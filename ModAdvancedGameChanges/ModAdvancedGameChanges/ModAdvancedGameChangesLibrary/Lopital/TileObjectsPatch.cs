using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(TileObjects))]
    public static class TileObjectsPatch
    {
        // vanilla: objects with user or owner can not be selected for deleting; the same for objects with lab sample
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(TileObjects), nameof(TileObjects.GetTopObject))]
        public static IEnumerable<CodeInstruction> GetTopObjectTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getUser = AccessTools.PropertyGetter(typeof(TileObject), nameof(TileObject.User));

            CodeMatcher codeMatcher = new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(OpCodes.Callvirt, getUser))
                .ThrowIfInvalid("TileObjects.GetTopObject: check of object user not found");

            while (codeMatcher.IsValid)
            {
                codeMatcher
                    // parameter selectForDeletion
                    .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_2))
                    .SetInstructionAndAdvance(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(TileObjectsPatch), nameof(GetUserOrSample))))
                    .MatchStartForward(new CodeMatch(OpCodes.Callvirt, getUser));
            }

            return codeMatcher.InstructionEnumeration();
        }

        // Replaces TileObject.User in TileObjects.GetTopObject, where it is only compared with null.
        public static Entity GetUserOrSample(TileObject tileObject, bool selectForDeletion)
        {
            Entity user = tileObject.User;

            return ((user == null) && selectForDeletion && ViewSettingsPatch.m_enabled && SampleStorageHelper.HasSample(tileObject))
                ? tileObject
                : user;
        }
    }
}
