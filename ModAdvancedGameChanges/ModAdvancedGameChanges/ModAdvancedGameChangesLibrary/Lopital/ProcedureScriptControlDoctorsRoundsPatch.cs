using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptControlDoctorsRounds))]
    public static class ProcedureScriptControlDoctorsRoundsPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptControlDoctorsRounds), nameof(ProcedureScriptControlDoctorsRounds.ScriptUpdate))]
        public static bool ScriptUpdatePrefix(ProcedureScriptControlDoctorsRounds __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || __instance.IsIdle() || (__instance.GetEquipment(0)?.Owner != null))
            {
                // allow original method to run
                return true;
            }

            // the bed was removed or the patient is gone, vanilla does not expect it
            Entity doctor = __instance.m_stateData.m_procedureScene.MainCharacter;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{doctor?.Name ?? "NULL"}, bed without patient, doctor's rounds cancelled");

            // the rounds start again when there are other patients
            doctor?.GetComponent<BehaviorDoctor>().ReceiveMessage(new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
            __instance.SwitchState(ProcedureScriptControlDoctorsRounds.STATE_IDLE);
            return false;
        }

        // Hospitalized patients are not examined for now (see OnCallRoomHelper) and a patient with planned examinations is not released,
        // so the doctor only visits patients who are already treated.

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptControlDoctorsRounds), "UpdateStateUsingObject")]
        public static void UpdateStateUsingObjectPrefix(ProcedureScriptControlDoctorsRounds __instance, out Visit __state)
        {
            __state = null;

            Entity patient = ViewSettingsPatch.m_enabled ? __instance.GetEquipment(0)?.Owner : null;

            if (patient?.GetComponent<HospitalizationComponent>() == null)
            {
                return;
            }

            List<PlannedExaminationState> examinations = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates;

            __state = new Visit()
            {
                m_patient = patient,
                m_examinations = examinations,
                m_count = examinations.Count
            };
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptControlDoctorsRounds), "UpdateStateUsingObject")]
        public static void UpdateStateUsingObjectPostfix(ProcedureScriptControlDoctorsRounds __instance, Visit __state)
        {
            if ((__state == null) || (!__state.m_patient.GetComponent<HospitalizationComponent>().m_state.m_finishedDoctorsRounds))
            {
                // the doctor is still at the patient
                return;
            }

            int planned = __state.m_examinations.Count - __state.m_count;
            bool treated = __state.m_patient.GetComponent<BehaviorPatient>().HasBeenTreated();

            if (treated && (planned > 0))
            {
                // new examinations are at the end
                __state.m_examinations.RemoveRange(__state.m_count, planned);
                planned = 0;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_stateData.m_procedureScene.MainCharacter.Name}, visited patient {__state.m_patient.Name}, treated {treated}, planned examinations {planned}");
        }

        public class Visit
        {
            public Entity m_patient;
            public List<PlannedExaminationState> m_examinations;
            public int m_count;
        }
    }
}
