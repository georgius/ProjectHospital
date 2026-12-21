using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScript))]
    public static class ProcedureScriptPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScript), nameof(ProcedureScript.GetActionTime))]
        public static bool GetActionTimePrefix(Entity character, int characterTimeConstant, float characterSkill, ProcedureScript __instance, ref float __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (ProcedureScriptPatch.IsRadiologyProcedure(__instance, character))
            {
                // radiology examinations and treatments have fixed base time in vanilla
                characterTimeConstant = Tweakable.Mod.RadiologyProcedureBaseTime();
            }

            __result = ProcedureScriptPatch.CalculateActionTime(character, characterTimeConstant, characterSkill);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character?.Name ?? "NULL"}, script {__instance.m_stateData.m_scriptName}, action time {__result.ToString(CultureInfo.InvariantCulture)}");

            return false;
        }

        /// <summary>
        /// Calculates the time (in seconds) of the action done by the employee.
        /// </summary>
        public static float CalculateActionTime(Entity character, float baseTime, float characterSkill)
        {
            float skillRatio = (characterSkill - Skills.SkillLevelMinimum) / (Skills.SkillLevelMaximum - Skills.SkillLevelMinimum) + Tweakable.Mod.SkillRatioMinimum();
            float actionTimeMultiplier = character.GetComponent<EmployeeComponent>().GetEfficiencyTimeMultiplier();

            float result = baseTime * actionTimeMultiplier / skillRatio;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character?.Name ?? "NULL"}, base {baseTime.ToString(CultureInfo.InvariantCulture)}, action time multiplier {actionTimeMultiplier.ToString(CultureInfo.InvariantCulture)}, skill ratio {skillRatio.ToString(CultureInfo.InvariantCulture)}, result {result.ToString(CultureInfo.InvariantCulture)}");

            return result;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScript), nameof(ProcedureScript.SwitchState))]
        public static bool SwitchStatePrefix(string state, ProcedureScript __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_stateData.m_state != state)
            {
                Entity entity = (__instance.m_stateData.m_procedureScene.m_patient != null) ? __instance.m_stateData.m_procedureScene.m_patient.GetEntity() : null;
                entity = entity ?? __instance.m_stateData.m_procedureScene.EmployeeCharacter;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{entity?.Name ?? "NULL"}, script {__instance.m_stateData.m_scriptName}, switching state from {__instance.m_stateData.m_state} to {state}");
            }

            return true;
        }

        /// <summary>
        /// X-ray, CT, MRI and angiography are done only in Radiology department. USG, elastography, ECG, echo, urgent blood analysis
        /// and shock wave lithotripsy share the scripts with procedures in other departments, so the department of the lab specialist decides.
        /// </summary>
        private static bool IsRadiologyProcedure(ProcedureScript script, Entity character)
        {
            if ((script is ProcedureScriptExaminationXray)
                || (script is ProcedureScriptExaminationRadiology)
                || (script is ProcedureScriptExaminationAngiography))
            {
                return true;
            }

            if (((!(script is ProcedureScriptExaminationGeneralEquipment)) && (!(script is ProcedureScriptTreatmentProcedure)))
                || (character.GetComponent<BehaviorLabSpecialist>() == null))
            {
                return false;
            }

            Department department = character.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            return (department != null)
                && (department.GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));
        }

        public const string STATE_RESERVED = "STATE_RESERVED";
    }
}
