using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureManager))]
    public static class ProcedureManagerPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureManager), nameof(ProcedureManager.Update))]
        public static void UpdatePostfix()
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            // need procedures of trainee exam participants planned in exam break while procedure scripts were updated
            // (starting a procedure adds a script to the list of scripts enumerated in Update)
            TraineeExamHelper.StartPendingNeedProcedures();

            // critical needs of lab specialists before writing report and reports of pharmacists, for the same reason
            ReportHelper.StartPlannedNeedProcedures();
            PharmacyHelper.StartPlannedReports();

            // pending trainee exams are scheduled for the next shift, committee chiefs of scheduled exams are held from the start of the shift
            TraineeExamHelper.UpdateScheduledExams();

            // boss and room environment can change any time, not only when the employee arrives
            EmployeeSatisfactionHelper.UpdateModifiers();
        }
    }
}
