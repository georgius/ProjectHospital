using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptExaminationDoctorsInterview))]
    public static class ProcedureScriptExaminationDoctorsInterviewPatch
    {
        // Patient who skipped reception has low priority, it is raised by the most dangerous symptom found by interview (as at reception).
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationDoctorsInterview), "UpdateStateDoctorTalking")]
        public static void UpdateStateDoctorTalkingPostfix(ProcedureScriptExaminationDoctorsInterview __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!__instance.IsIdle()))
            {
                // interview is not finished
                return;
            }

            Entity patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity();
            BehaviorPatient behaviorPatient = patient?.GetComponent<BehaviorPatient>();

            if ((behaviorPatient != null)
                && (behaviorPatient.m_state.m_patientState == PatientState.BlockedByComplicatedDiagnosis)
                && patient.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                // hospitalized patient would lose the bed, the same as in BehaviorPatientPatch.TryToScheduleTreatmentsPostfix
                behaviorPatient.SwitchState(PatientState.OverriddenByHospitalization);
            }

            if ((behaviorPatient == null)
                || behaviorPatient.m_state.m_codeBlue
                || patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                || patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.HasFinishedExamination(Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.Reception)))
            {
                return;
            }

            SymptomHazard hazard = behaviorPatient.GetWorstKnownHazard();

            if (hazard > behaviorPatient.m_state.m_priority)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, interview finished, priority changed from {behaviorPatient.m_state.m_priority} to {hazard}");

                behaviorPatient.SetPriority(hazard);
            }
        }
    }
}
