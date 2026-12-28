using GLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Common parts of reports written by lab specialists and nurses (<see cref="ProcedureScriptReport"/>).
    /// </summary>
    public static class ReportHelper
    {
        /// <summary>
        /// Gets the unfinished report of the employee, also while he/she fulfills critical needs before writing
        /// (need procedure takes the procedure slot), <c>null</c> when there is no report.
        /// </summary>
        public static ProcedureScriptReport GetReport(Entity employee)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                ProcedureScriptReport report = script as ProcedureScriptReport;

                if ((report != null) && (!report.IsIdle()) && (report.m_stateData.m_procedureScene.MainCharacter == employee))
                {
                    return report;
                }
            }

            return null;
        }

        /// <summary>
        /// Report planned while procedure scripts are updated, started after the update in the same frame (not saved).
        /// </summary>
        private class PlannedReport
        {
            public Entity Employee;
            public string ProcedureID;
            public Entity Patient;
        }

        private static readonly List<PlannedReport> m_plannedReports = new List<PlannedReport>();

        /// <summary>
        /// Plans the report after served customer or patient. The employee must be already released from the customer or patient,
        /// but still overridden by script. Starting a procedure adds a script to the enumerated list of scripts,
        /// so it is started by <see cref="StartPlannedReports"/>.
        /// </summary>
        /// <param name="patient">Patient who waits for the report, <c>null</c> when nobody waits.</param>
        public static void PlanReport(Entity employee, string procedureID, Entity patient)
        {
            ReportHelper.m_plannedReports.Add(new PlannedReport() { Employee = employee, ProcedureID = procedureID, Patient = patient });
        }

        /// <summary>
        /// Starts planned reports, called after procedure manager updated all procedure scripts.
        /// </summary>
        public static void StartPlannedReports()
        {
            foreach (PlannedReport planned in ReportHelper.m_plannedReports)
            {
                ProcedureComponent procedureComponent = planned.Employee.GetComponent<ProcedureComponent>();
                GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(planned.ProcedureID);

                if ((procedure == null) || procedureComponent.IsBusy())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{planned.Employee.Name}, report {planned.ProcedureID} not started");

                    planned.Employee.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
                    continue;
                }

                procedureComponent.StartProcedure(
                    procedure, planned.Employee, planned.Employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                ProcedureScriptReport report = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptReport;
                report.SetPatient(planned.Patient);
                report.Reserve();
            }

            ReportHelper.m_plannedReports.Clear();
        }

        /// <summary>
        /// Need procedure of employee planned while procedure scripts are updated. Starting a procedure adds a script to the enumerated
        /// list of scripts, so it is started after the update in the same frame (not saved).
        /// </summary>
        private class PlannedNeedProcedure
        {
            public Entity Employee;
            public GameDBProcedure Procedure;
        }

        private static readonly List<PlannedNeedProcedure> m_plannedNeedProcedures = new List<PlannedNeedProcedure>();

        /// <summary>
        /// Plans the need procedure of the employee, see <see cref="StartPlannedNeedProcedures"/>.
        /// </summary>
        /// <param name="reason">When the need is fulfilled, only for the log.</param>
        /// <returns><c>false</c> when the need can not be fulfilled now.</returns>
        private static bool PlanNeedProcedure(Entity employee, Need need, string reason)
        {
            GameDBProcedure procedure = need.m_gameDBNeed.Entry.Procedure;

            if ((procedure == null)
                || (employee.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                    procedure, employee, employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) != ProcedureSceneAvailability.AVAILABLE))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employee.Name}, fulfilling critical need {need.m_gameDBNeed.Entry.DatabaseID} {reason}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");

            ReportHelper.m_plannedNeedProcedures.Add(new PlannedNeedProcedure() { Employee = employee, Procedure = procedure });
            return true;
        }

        /// <summary>
        /// Plans the first critical need of the employee (see <see cref="NeedsHelper.GetNeedsInOrder"/>), which was not fulfilled yet. The employee has to be overridden by script.
        /// </summary>
        /// <param name="finishedNeeds">Bit for each need, for which the need procedure was already started.</param>
        /// <param name="reason">When the need is fulfilled, only for the log.</param>
        /// <returns><c>false</c> when there is no other critical need, which can be fulfilled now.</returns>
        public static bool PlanNextCriticalNeed(Entity employee, ref int finishedNeeds, string reason)
        {
            List<Need> needs = employee.GetComponent<MoodComponent>().m_state.m_needs;

            foreach (Need need in NeedsHelper.GetNeedsInOrder(employee))
            {
                int needFlag = 1 << needs.IndexOf(need);

                if ((need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())
                    && ((finishedNeeds & needFlag) == 0)
                    && ReportHelper.PlanNeedProcedure(employee, need, reason))
                {
                    finishedNeeds |= needFlag;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Starts planned need procedures, called after procedure manager updated all procedure scripts.
        /// </summary>
        public static void StartPlannedNeedProcedures()
        {
            foreach (PlannedNeedProcedure planned in ReportHelper.m_plannedNeedProcedures)
            {
                planned.Employee.GetComponent<ProcedureComponent>().StartProcedure(
                    planned.Procedure, planned.Employee, planned.Employee.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
            }

            ReportHelper.m_plannedNeedProcedures.Clear();
        }
    }
}
