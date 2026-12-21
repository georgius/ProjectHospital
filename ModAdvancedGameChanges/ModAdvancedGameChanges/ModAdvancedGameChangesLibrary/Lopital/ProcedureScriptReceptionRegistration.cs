using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Registration of examined patient, done by the receptionist at own desk. The patient waits in reception until it is finished
    /// (see <see cref="ReceptionRegistrationHelper"/>).
    /// Started by <see cref="ReportHelper.StartPlannedReports"/>.
    /// </summary>
    public class ProcedureScriptReceptionRegistration : ProcedureScriptReport
    {
        public override string GetStatusText()
        {
            return this.GetStatusText(
                Localizations.Mod.Scripts.ReceptionRegistration.AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION,
                Localizations.Mod.Scripts.ReceptionRegistration.AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION_PATIENT);
        }

        /// <summary>
        /// The patient waits, critical needs are fulfilled after the registration (receptionist with critical need is not free for next patient).
        /// </summary>
        protected override bool AreNeedsFirst()
        {
            return false;
        }

        protected override int GetBaseMinutes()
        {
            return Tweakable.Mod.NurseReceptionRegistrationMinutes();
        }

        protected override int GetDocumentationSkillPoints()
        {
            return Tweakable.Mod.NurseReceptionRegistrationDocumentationSkillPoints();
        }

        protected override string GetSubject()
        {
            return $"registration, patient {this.GetPatient()?.Name ?? "NULL"}";
        }
    }
}
