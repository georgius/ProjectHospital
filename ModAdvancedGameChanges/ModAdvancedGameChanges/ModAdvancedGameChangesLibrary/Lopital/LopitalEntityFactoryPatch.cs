using GLib;
using HarmonyLib;
using Lopital;
using System;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(LopitalEntityFactory))]
    public static class LopitalEntityFactoryPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(LopitalEntityFactory), nameof(LopitalEntityFactory.CreateCharacterPedestrian))]
        public static bool CreateCharacterPedestrianPrefix(Floor floor, Vector2i position, ref Entity __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Entity entity = new Entity("Pedestrian ", 14U);
            entity.AddComponent(new CharacterPersonalInfoComponent(entity));
            LopitalEntityFactoryExtensions.AddDefaultCharacterComponents(entity, floor, position);
            entity.AddComponent(new BehaviorPedestrian(entity));
            entity.AddComponent(new PerkComponent(entity));

            entity.GetComponent<CharacterPersonalInfoComponent>().ChooseVoice(true);
            entity.Name = "Pedestrian " + entity.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName();

            __result = entity;

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(LopitalEntityFactory), nameof(LopitalEntityFactory.InstantiateProcedureScript), new Type[] { typeof(string), typeof(ProcedureScriptPersistentData) })]
        public static bool InstantiateProcedureScriptPrefix(string scriptName, ProcedureScriptPersistentData persistentData, ref ProcedureScript __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // the original method (used when loading saved game) looks only for game types (Lopital namespace),
            // the mod procedure scripts (e.g. ProcedureScriptTraineeExam) are not found and loading crashes
            // the InstantiateProcedureScript(GameDBProcedure) overload also looks into mod types
            if ((Type.GetType("Lopital." + scriptName) != null) || (!HospitalMod.sm_modTypes.ContainsKey(scriptName)))
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"instantiating mod procedure script {scriptName}");

            ProcedureScript procedureScript = Activator.CreateInstance(HospitalMod.sm_modTypes[scriptName]) as ProcedureScript;
            if (persistentData != null)
            {
                procedureScript.m_stateData = persistentData;
                if (procedureScript.m_stateData.m_procedureScene == null)
                {
                    Debug.LogError(System.Reflection.MethodBase.GetCurrentMethod(), $"no procedure scene for {scriptName}, not loaded", null);
                }
                else
                {
                    procedureScript.m_stateData.m_procedureScene.Validate();
                    ProcedureManager.GetInstance().AddScript(procedureScript);
                }
            }
            else
            {
                ProcedureManager.GetInstance().AddScript(procedureScript);
            }

            __result = procedureScript;
            return false;
        }
    }

    public static class LopitalEntityFactoryExtensions
    {
        public static void AddDefaultCharacterComponents(Entity entity, Floor floor, Vector2i position)
        {
            MethodAccessHelper.CallStaticMethod(typeof(LopitalEntityFactory), "AddDefaultCharacterComponents", entity, floor, position);
        }
    }
}
