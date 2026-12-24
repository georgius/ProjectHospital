using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using UnityEngine;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Report of the lab test, the last step of the test. Written at a desk in the laboratory, or at own desk when all desks in the laboratory are in use.
    /// Started by <see cref="LabTestReportHelper.TryStartReport"/>, which sets the patient and the examination which took the sample.
    /// </summary>
    public class ProcedureScriptLabTestReport : ProcedureScriptReport
    {
        public override string GetStatusText()
        {
            return this.GetStatusText(
                Localizations.Mod.Scripts.LabTestReport.AGC_EMPLOYEE_STATE_LAB_TEST_REPORT,
                Localizations.Mod.Scripts.LabTestReport.AGC_EMPLOYEE_STATE_LAB_TEST_REPORT_PATIENT,
                StringTable.GetInstance().GetLocalizedText(this.m_stateData.m_examination.Entry.LabTestingExaminationRef.Entry));
        }

        /// <summary>
        /// Sets the lab test and takes control of the lab specialist.
        /// </summary>
        public void Reserve(Entity patient, GameDBExamination sampling)
        {
            this.SetPatient(patient);
            this.m_stateData.m_examination = sampling;

            this.Reserve();
        }

        protected override int GetBaseMinutes()
        {
            return LabTestReportHelper.GetBaseMinutes(this.m_stateData.m_examination.Entry);
        }

        /// <summary>
        /// The time is divided only by level of the documentation skill, same as other steps of lab tests by their skills.
        /// </summary>
        protected override float GetWritingTime(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();
            float skillLevel = employeeComponent.GetSkillLevel(EmployeeComponentPatch.GetDocumentationSkill(employeeComponent));

            return DayTime.Instance.IngameTimeHoursToRealTimeSeconds(this.GetBaseMinutes() / 60f) / Mathf.Max(Skills.SkillLevelMinimum, skillLevel);
        }

        protected override int GetDocumentationSkillPoints()
        {
            return Tweakable.Mod.LabSpecialistExaminationDocumentationSkillPoints();
        }

        protected override string GetSubject()
        {
            return $"lab test {this.m_stateData.m_examination.Entry.DatabaseID}, patient {this.GetPatient()?.Name ?? "NULL"}";
        }

        /// <summary>
        /// Needs are fulfilled between steps of the test, the report waits for any lab specialist meanwhile.
        /// </summary>
        protected override bool AreNeedsFirst()
        {
            return false;
        }

        protected override bool IsCancelled()
        {
            return this.GetSample() == null;
        }

        protected override TileObject FindDesk(Entity employee)
        {
            TileObject desk = LabTestReportHelper.FindLaboratoryDesk(employee.GetComponent<BehaviorLabSpecialist>(), this.GetSample());

            if (desk == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, no free desk in laboratory, using own desk");

                return base.FindDesk(employee);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, using desk in laboratory");

            employee.GetComponent<UseComponent>().ReserveObject(desk);
            return desk;
        }

        protected override void OnFinished(bool completed)
        {
            Entity employee = this.m_stateData.m_procedureScene.MainCharacter;
            UseComponent useComponent = employee.GetComponent<UseComponent>();
            TileObject desk = this.GetDesk();

            // own desk is not reserved
            if ((desk != null) && (useComponent.m_state.m_reservedObject.GetEntity() == desk))
            {
                useComponent.Interrupt();
            }

            LabProcedure sample = this.GetSample();

            if (sample == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, lab test does not exist");
                return;
            }

            if (completed)
            {
                LabTestingHelper.FinishTest(employee.GetComponent<BehaviorLabSpecialist>(), sample);
            }
            else
            {
                // the report waits for any lab specialist
                sample.SwitchState(LabProcedureState.ProcessingResults);
            }
        }

        private LabProcedure GetSample()
        {
            return LabTestReportHelper.GetReportedSample(this.GetPatient(), this.m_stateData.m_examination.Entry);
        }
    }
}
