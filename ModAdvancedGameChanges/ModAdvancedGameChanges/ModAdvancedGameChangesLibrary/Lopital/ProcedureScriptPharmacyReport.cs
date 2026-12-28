using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Report of dispensed drugs, written by the pharmacist at own desk in pharmacy after the customer paid and left (the customer is kept as patient of the report only for the status).
    /// Started by <see cref="ReportHelper.StartPlannedReports"/>.
    /// </summary>
    public class ProcedureScriptPharmacyReport : ProcedureScriptReport
    {
        public override string GetStatusText()
        {
            // customer (patient or pedestrian) can leave the map before the report is finished, the status is then without name
            return this.IsFulfillingNeeds()
                ? this.GetStatusText(
                    Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS,
                    Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS_PATIENT)
                : this.GetStatusText(
                    Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT,
                    Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT_PATIENT);
        }

        /// <summary>
        /// Nothing depends on the report, the customer is already served.
        /// </summary>
        protected override bool IsSkippedWhenHungry()
        {
            return true;
        }

        protected override int GetBaseMinutes()
        {
            return Tweakable.Mod.PharmacyReportMinutes();
        }

        protected override int GetDocumentationSkillPoints()
        {
            return Tweakable.Mod.PharmacyPharmacistDocumentationSkillPoints();
        }

        protected override string GetSubject()
        {
            return $"dispensed drugs, customer {this.GetPatient()?.Name ?? "NULL"}";
        }
    }
}
