using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(ObjectRenderer))]
    public static class ObjectRendererPatch
    {
        // vanilla: a wheelchair standing on its tile is drawn in two layers, with a patient both are the same picture (forced frame) and the front one covers the patient.
        // Vanilla patients sit only in a moving wheelchair, so the wheelchair of a waiting patient is drawn in the same way as the moving one.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ObjectRenderer), "RenderLayeredObject")]
        public static bool RenderLayeredObjectPrefix(ObjectData objectData, Floor floor, LightMap2DUnity lightMap, ObjectRenderer __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!ObjectRendererPatch.IsWheelchairWithPatient(objectData.m_tileObject)))
            {
                // allow original method to run
                return true;
            }

            MethodAccessHelper.CallMethod(__instance, "RenderObjectAttachedToCharacter", objectData, floor, lightMap);
            return false;
        }

        private static bool IsWheelchairWithPatient(TileObject tileObject)
        {
            AnimatedObjectComponent animatedObject = tileObject.GetComponent<AnimatedObjectComponent>();

            return (animatedObject != null)
                && (animatedObject.m_state.m_mode == AnimatedObjectAnimationMode.FORCED_FRAME)
                && (animatedObject.m_state.m_forcedFrame == StretcherComponent.WHEELCHAIR_MOVING_PATIENT)
                && tileObject.HasTag(Tags.Vanilla.WheelchairPatient);
        }
    }
}
