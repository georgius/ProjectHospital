using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(LabProcedureManager))]
    public static class LabProcedureManagerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(LabProcedureManager), nameof(LabProcedureManager.UpdateLabProcedures))]
        public static bool UpdateLabProceduresPrefix(LabProcedureManager __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            foreach (LabProcedure labProcedure in __instance.m_labProcedures)
            {
                Entity patient = labProcedure.m_state.m_patient.GetEntity();

                if ((patient != null)
                    && (labProcedure.m_state.m_labProcedureState != LabProcedureState.Finished)
                    && LaboratoryHelper.IsPatientGone(patient.GetComponent<BehaviorPatient>()))
                {
                    LabProcedureManagerPatch.DiscardSample(labProcedure, patient);
                }
            }

            SampleStorageHelper.Update();

            // original method removes finished lab procedures
            return true;
        }

        private static void DiscardSample(LabProcedure labProcedure, Entity patient)
        {
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {patient.GetComponent<BehaviorPatient>().m_state.m_patientState}, discarded sample {labProcedure.m_state.m_examination.Entry?.DatabaseID}, state {labProcedure.m_state.m_labProcedureState}");

            switch (labProcedure.m_state.m_labProcedureState)
            {
                case LabProcedureState.ReservedForTesting:
                case LabProcedureState.BeingTested:
                    // fridge or equipment of laboratory; in other states the storage is not reserved by the sample and can be used by somebody else
                    labProcedure.FreeEquipment();
                    break;
                default:
                    break;
            }

            patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_labProcedures.Remove(labProcedure);
            labProcedure.SwitchState(LabProcedureState.Finished);
        }
    }
}
