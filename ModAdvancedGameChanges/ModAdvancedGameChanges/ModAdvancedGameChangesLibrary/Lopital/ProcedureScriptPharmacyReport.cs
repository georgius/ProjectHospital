using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Report of dispensed drugs, written by the pharmacist at own desk in pharmacy after the customer paid and left.
    /// Started by <see cref="PharmacyHelper.StartPlannedReports"/>.
    /// </summary>
    public class ProcedureScriptPharmacyReport : ProcedureScriptReport
    {
        public override string GetStatusText()
        {
            return StringTable.GetInstance().GetLocalizedText(
                this.IsFulfillingNeeds()
                    ? Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS
                    : Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_REPORT,
                new string[0]);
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
            return "dispensed drugs";
        }
    }
}
