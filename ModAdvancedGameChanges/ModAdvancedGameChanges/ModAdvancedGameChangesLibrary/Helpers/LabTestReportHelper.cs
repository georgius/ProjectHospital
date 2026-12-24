using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Reports of lab tests, the last step of every lab test (<see cref="ProcedureScriptLabTestReport"/>). Results are ready when the report is finished.
    /// </summary>
    /// <remarks>
    /// A test waiting for the report is in state <see cref="LabProcedureState.ProcessingResults"/> with all steps finished,
    /// it has no storage (the sample is already disposed). It is in state <see cref="LabProcedureState.ReservedForTesting"/> while the report is written.
    /// </remarks>
    public static class LabTestReportHelper
    {
        /// <summary>
        /// Tweakables with base time of the report by ID of the lab test, other tests (e.g. from other mods) use
        /// <see cref="Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_OTHER_MINUTES"/>.
        /// </summary>
        private static readonly Dictionary<string, string> m_minutesTweakables = new Dictionary<string, string>
        {
            { "EXM_BACTERIA_CULTIVATION_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_BACTERIA_CULTIVATION_MINUTES },
            { "EXM_FUNGAL_CULTIVATION_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_FUNGAL_CULTIVATION_MINUTES },
            { "EXM_BIOPSY_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_BIOPSY_MINUTES },
            { "EXM_PCR_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_PCR_MINUTES },
            { "EXM_RT_PCR_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_RT_PCR_MINUTES },
            { "EXM_ELISA_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_ELISA_MINUTES },
            { "EXM_SEROLOGY_TESTING_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_SEROLOGY_MINUTES },
            { "EXM_SH_GENITAL_SCREENING_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_GENITAL_SCREENING_MINUTES },
            { "EXM_SH_GENITAL_SWAB_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_GENITAL_SWAB_MINUTES },
            { "EXM_BLOOD_TEST_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_BLOOD_TEST_MINUTES },
            { "EXM_CBC_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_CBC_MINUTES },
            { "EXM_FECAL_ELASTASE_TEST_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_FECAL_ELASTASE_MINUTES },
            { "EXM_PERITONEAL_FLUID_ANALYSIS_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_PERITONEAL_FLUID_MINUTES },
            { "EXM_SPINAL_FLUID_ANALYSIS_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_SPINAL_FLUID_MINUTES },
            { "EXM_SH_SEMEN_SAMPLE_ANALYSIS_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_SEMEN_ANALYSIS_MINUTES },
            { "EXM_STOOL_ANALYSIS_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_STOOL_ANALYSIS_MINUTES },
            { "EXM_URINE_SAMPLE_ANALYSIS_TESTING", Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_URINE_ANALYSIS_MINUTES },
        };

        /// <summary>
        /// Gets all tweakables with base time of the report.
        /// </summary>
        public static IEnumerable<string> GetMinutesTweakables()
        {
            return LabTestReportHelper.m_minutesTweakables.Values
                .Concat(new[] { Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_OTHER_MINUTES });
        }

        /// <summary>
        /// Gets base time (in-game minutes) of the report.
        /// </summary>
        /// <param name="sampling">Examination which took the sample.</param>
        public static int GetBaseMinutes(GameDBExamination sampling)
        {
            string tweakable;

            if (!LabTestReportHelper.m_minutesTweakables.TryGetValue(sampling.LabTestingExaminationRef.Entry.DatabaseID.ToString(), out tweakable))
            {
                tweakable = Tweakables.Mod.AGC_TWEAKABLE_LAB_TEST_REPORT_OTHER_MINUTES;
            }

            return Tweakable.Mod.LabTestReportMinutes(tweakable);
        }

        /// <summary>
        /// The lab specialist starts writing of the report.
        /// </summary>
        /// <returns><c>false</c> when the report can not be started.</returns>
        public static bool TryStartReport(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.LabTestReport);
            ProcedureComponent procedureComponent = labSpecialist.GetComponent<ProcedureComponent>();

            if ((procedure == null) || procedureComponent.IsBusy())
            {
                return false;
            }

            procedureComponent.StartProcedure(
                procedure, labSpecialist.m_entity, labSpecialist.GetDepartment(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            ProcedureScriptLabTestReport report = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptLabTestReport;

            if (report == null)
            {
                return false;
            }

            sample.m_state.m_usedEquipment = null;
            sample.SwitchState(LabProcedureState.ReservedForTesting);

            // the script finds the test by patient and examination
            labSpecialist.m_state.m_currentLabProcedure = null;
            report.Reserve(sample.m_state.m_patient.GetEntity(), sample.m_state.m_examination.Entry);

            return true;
        }

        /// <summary>
        /// Gets the lab test whose report is just being written, <c>null</c> when it does not exist anymore (e.g. the patient died).
        /// </summary>
        public static LabProcedure GetReportedSample(Entity patient, GameDBExamination sampling)
        {
            return (patient == null)
                ? null
                : LabProcedureManager.Instance.m_labProcedures.FirstOrDefault(lp =>
                    (lp.m_state.m_labProcedureState == LabProcedureState.ReservedForTesting)
                        && (lp.m_state.m_patient.GetEntity() == patient)
                        && (lp.m_state.m_examination.Entry == sampling)
                        && LabTestingHelper.IsSampleValid(lp)
                        && LabTestingHelper.IsLastStepFinished(lp));
        }

        /// <summary>
        /// Finds a free desk with computer in the laboratory of the test, <c>null</c> when all are in use.
        /// </summary>
        public static TileObject FindLaboratoryDesk(BehaviorLabSpecialist labSpecialist, LabProcedure sample)
        {
            Room laboratory = sample?.m_state.m_statLab.GetEntity();

            if (laboratory == null)
            {
                return null;
            }

            TileObject desk = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                labSpecialist.m_entity, null, labSpecialist.GetComponent<WalkComponent>().GetCurrentTile(), laboratory, Tags.Vanilla.Computer, AccessRights.STAFF, false, null, false);

            if (desk == null)
            {
                return null;
            }

            Entity chairUser = EmployeeComponent.GetChairForItem(desk)?.User;

            return ((chairUser == null) || (chairUser == labSpecialist.m_entity)) ? desk : null;
        }
    }
}
