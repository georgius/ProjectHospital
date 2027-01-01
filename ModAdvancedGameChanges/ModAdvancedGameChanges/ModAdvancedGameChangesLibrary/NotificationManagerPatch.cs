using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(NotificationManager))]
    public static class NotificationManagerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(NotificationManager), nameof(NotificationManager.AddMessage))]
        public static bool AddMessagePrefix(Entity character, ref string titleLocID, string textParameter)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (titleLocID != Notifications.Vanilla.NOTIF_NO_TREATMENT)
                || (!NoTreatmentNotificationHelper.IsReplaced(character)))
            {
                // allow original method to run
                return true;
            }

            if (!NoTreatmentNotificationHelper.ShouldShow(character, textParameter))
            {
                return false;
            }

            titleLocID = Notifications.Mod.AGC_NOTIF_HOSPITALIZED_NO_TREATMENT;
            return true;
        }
    }
}
