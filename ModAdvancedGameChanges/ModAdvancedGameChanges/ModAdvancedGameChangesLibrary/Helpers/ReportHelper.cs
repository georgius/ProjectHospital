using GLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Common parts of reports written by lab specialists (<see cref="ProcedureScriptReport"/>).
    /// </summary>
    public static class ReportHelper
    {
        /// <summary>
        /// Gets the unfinished report of the lab specialist, also while he/she fulfills critical needs before writing
        /// (need procedure takes the procedure slot), <c>null</c> when there is no report.
        /// </summary>
        public static ProcedureScriptReport GetReport(Entity labSpecialist)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                ProcedureScriptReport report = script as ProcedureScriptReport;

                if ((report != null) && (!report.IsIdle()) && (report.m_stateData.m_procedureScene.MainCharacter == labSpecialist))
                {
                    return report;
                }
            }

            return null;
        }

        /// <summary>
        /// Need procedure of lab specialist planned while procedure scripts are updated. Starting a procedure adds a script to the enumerated
        /// list of scripts, so it is started after the update in the same frame (not saved).
        /// </summary>
        private class PlannedNeedProcedure
        {
            public Entity LabSpecialist;
            public GameDBProcedure Procedure;
        }

        private static readonly List<PlannedNeedProcedure> m_plannedNeedProcedures = new List<PlannedNeedProcedure>();

        /// <summary>
        /// Plans the need procedure of the lab specialist, see <see cref="StartPlannedNeedProcedures"/>.
        /// </summary>
        /// <returns><c>false</c> when the need can not be fulfilled now.</returns>
        public static bool PlanNeedProcedure(Entity labSpecialist, Need need)
        {
            GameDBProcedure procedure = need.m_gameDBNeed.Entry.Procedure;

            if ((procedure == null)
                || (labSpecialist.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                    procedure, labSpecialist, labSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) != ProcedureSceneAvailability.AVAILABLE))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{labSpecialist.Name}, fulfilling critical need {need.m_gameDBNeed.Entry.DatabaseID} before report, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");

            ReportHelper.m_plannedNeedProcedures.Add(new PlannedNeedProcedure() { LabSpecialist = labSpecialist, Procedure = procedure });
            return true;
        }

        /// <summary>
        /// Starts planned need procedures, called after procedure manager updated all procedure scripts.
        /// </summary>
        public static void StartPlannedNeedProcedures()
        {
            foreach (PlannedNeedProcedure planned in ReportHelper.m_plannedNeedProcedures)
            {
                planned.LabSpecialist.GetComponent<ProcedureComponent>().StartProcedure(
                    planned.Procedure, planned.LabSpecialist, planned.LabSpecialist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
            }

            ReportHelper.m_plannedNeedProcedures.Clear();
        }
    }
}
