using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Undo in build mode creates new objects instead of removed ones, see <see cref="SampleStorageHelper"/>.
    /// </summary>
    [HarmonyPatch(typeof(UndoManager))]
    public static class UndoManagerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(UndoManager), nameof(UndoManager.RecallSnapshot))]
        public static bool RecallSnapshotPrefix()
        {
            if (ViewSettingsPatch.m_enabled)
            {
                SampleStorageHelper.OnUndoStarted();
            }

            // allow original method to run
            return true;
        }

        // finalizer runs also when the original method fails
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(UndoManager), nameof(UndoManager.RecallSnapshot))]
        public static void RecallSnapshotFinalizer()
        {
            SampleStorageHelper.OnUndoFinished();
        }
    }
}
