using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(PopupPanelController))]
    public static class PopupPanelControllerPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PopupPanelController), "SetParams")]
        public static void SetParamsPostfix(NotificationMessage message, PopupPanelController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            // the game shows department icon of notification's character by IconID only,
            // departments with custom icons (e.g. Training department) show a wrong vanilla icon

            if ((message?.m_character == null) || (!__instance.m_iconDepartment.activeSelf))
            {
                return;
            }

            Entity character = message.m_character.GetEntity();
            Department department = character?.GetComponent<Behavior>()?.GetDepartment();
            GameDBDepartment departmentType = department?.GetDepartmentType();

            if (departmentType?.CustomIcon_1_DarkBackgroundAssetRef != null)
            {
                __instance.m_iconDepartment.GetComponent<IconController>().SetIcon(departmentType.CustomIcon_1_DarkBackgroundAssetRef.XmlID);
                __instance.m_iconDepartment.GetComponent<IconController>().Update();
            }
        }
    }
}
