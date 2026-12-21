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
            return StringTable.GetInstance().GetLocalizedText(
                this.IsFulfillingNeeds()
                    ? Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS
                    : Localizations.Mod.Scripts.RadiologyReport.AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT,
                StringTable.GetInstance().GetLocalizedText(this.m_stateData.m_examination.Entry));
        }

        /// <summary>
        /// Gets the examined patient, <c>null</c> when the patient does not exist anymore.
        /// </summary>
        public Entity GetPatient()
        {
            return (this.m_stateData.m_procedureScene.m_indistinctEmployees.Count > 0)
                ? this.m_stateData.m_procedureScene.m_indistinctEmployees[0].GetEntity()
                : null;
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
            ProcedureScene scene = this.m_stateData.m_procedureScene;

            // the scene has no other place for the patient, main character is the lab specialist
            scene.m_indistinctEmployees.Clear();
            scene.m_indistinctEmployees.Add(new EntityIDPointer<Entity>(patient));

            this.m_stateData.m_examination = examination;
            this.m_stateData.m_params[ProcedureScriptReport.PARAM_RESULTS_PENDING] = resultsPending ? 1f : 0f;

            this.Reserve();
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

        protected override void OnFinished()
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
