using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Report of finished radiology examination, written in radiology on-call room.
    /// The patient already left, results are known when the report is finished. The examination room is free for other patients.
    /// Started by <see cref="RadiologyReportHelper.StartReport"/>, which sets the examination and the patient (see <see cref="Reserve"/>).
    /// </summary>
    public class ProcedureScriptRadiologyReport : ProcedureScriptReport
    {
        public override string GetStatusText()
        {
            return this.IsFulfillingNeeds()
                ? this.GetStatusText(
                    Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS,
                    Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS_PATIENT,
                    StringTable.GetInstance().GetLocalizedText(this.m_stateData.m_examination.Entry))
                : this.GetStatusText(
                    Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT,
                    Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_PATIENT,
                    StringTable.GetInstance().GetLocalizedText(this.m_stateData.m_examination.Entry));
        }

        /// <summary>
        /// Checks whether the patient waits for results of the examination.
        /// </summary>
        public bool IsPatientWaiting()
        {
            return (!this.IsIdle()) && this.AreResultsPending();
        }

        /// <summary>
        /// Sets the examination and takes control of the lab specialist.
        /// </summary>
        /// <param name="resultsPending"><c>true</c> when the results are not known until the report is finished.</param>
        public void Reserve(Entity patient, GameDBExamination examination, bool resultsPending)
        {
            this.SetPatient(patient);
            this.m_stateData.m_examination = examination;
            this.m_stateData.m_params[ProcedureScriptReport.PARAM_RESULTS_PENDING] = resultsPending ? 1f : 0f;

            this.Reserve();
        }

        protected override bool IsHandedOverWhenHungry()
        {
            return true;
        }

        protected override Entity FindNextWriter()
        {
            return RadiologyReportHelper.FindFreeWriter();
        }

        protected override int GetBaseMinutes()
        {
            return Tweakable.Mod.RadiologyReportMinutes();
        }

        protected override int GetDocumentationSkillPoints()
        {
            return Tweakable.Mod.LabSpecialistExaminationDocumentationSkillPoints();
        }

        protected override string GetSubject()
        {
            return $"{this.m_stateData.m_examination.Entry.DatabaseID}, patient {this.GetPatient()?.Name ?? "NULL"}";
        }

        protected override void OnFinished(bool completed)
        {
            // the script is idle, the patient does not wait for this report anymore
            Entity patient = this.GetPatient();

            if (this.AreResultsPending() && (patient != null))
            {
                RadiologyReportHelper.ApplyResults(patient.GetComponent<BehaviorPatient>(), this.m_stateData.m_examination.Entry);
            }
        }

        private bool AreResultsPending()
        {
            return this.m_stateData.m_params[ProcedureScriptReport.PARAM_RESULTS_PENDING] > 0f;
        }
    }
}
