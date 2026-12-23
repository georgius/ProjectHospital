using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(MapEditorUIController))]
    public static class MapEditorUIControllerPatch
    {
        // vanilla: Delete key sells the object which is just being moved, without any check
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MapEditorUIController), "UpdateMouseSingleTile")]
        public static IEnumerable<CodeInstruction> UpdateMouseSingleTileTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return MapEditorUIControllerPatch.ReplaceDeleteKey(instructions, "MapEditorUIController.UpdateMouseSingleTile");
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MapEditorUIController), "UpdateMouseComposite")]
        public static IEnumerable<CodeInstruction> UpdateMouseCompositeTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return MapEditorUIControllerPatch.ReplaceDeleteKey(instructions, "MapEditorUIController.UpdateMouseComposite");
        }

        private static IEnumerable<CodeInstruction> ReplaceDeleteKey(IEnumerable<CodeInstruction> instructions, string method)
        {
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(i => i.LoadsConstant((int)KeyCode.Delete)),
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), new[] { typeof(KeyCode) })))
                .ThrowIfInvalid($"{method}: Delete key not found")
                .Advance(1)
                .SetOperandAndAdvance(AccessTools.Method(typeof(MapEditorUIControllerPatch), nameof(IsDeleteKeyDown)))
                .InstructionEnumeration();
        }

        // Replaces Input.GetKeyDown(KeyCode.Delete); same stack signature (KeyCode -> bool).
        public static bool IsDeleteKeyDown(KeyCode keyCode)
        {
            if (!Input.GetKeyDown(keyCode))
            {
                return false;
            }

            if (ViewSettingsPatch.m_enabled && SampleStorageHelper.IsHoldingSample())
            {
                UISoundManager.sm_instance.PlaySoundEvent("SFX_UI_FORBIDDEN", 1f);
                return false;
            }

            return true;
        }
    }
}
