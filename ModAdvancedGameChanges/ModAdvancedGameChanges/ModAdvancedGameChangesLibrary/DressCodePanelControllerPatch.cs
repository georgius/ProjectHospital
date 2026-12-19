using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(DressCodePanelController))]
    public static class DressCodePanelControllerPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DressCodePanelController), "Update")]
        public static void UpdatePostfix(DressCodePanelController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            // the game sets department icon by IconID only (each frame),
            // departments with custom icons (e.g. Training department) show a wrong vanilla icon

            GameDBDepartment departmentType = Hospital.Instance.GetActiveDepartment()?.GetDepartmentType();

            if (departmentType?.CustomIcon_1_DarkBackgroundAssetRef != null)
            {
                IconController iconController = __instance.m_departmentIcon.GetComponent<IconController>();

                // update immediately, so the vanilla icon is never displayed
                iconController.SetIcon(departmentType.CustomIcon_1_DarkBackgroundAssetRef.XmlID);
                iconController.Update();
            }
        }
    }
}
