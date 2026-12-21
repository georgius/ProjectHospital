using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Helpers
{
    public static class PharmacyHelper
    {
        // pharmacists who start the report after the update of procedure scripts in the same frame (not saved)
        private static readonly List<Entity> m_plannedReports = new List<Entity>();

        /// <summary>
        /// Plans the report of dispensed drugs. The pharmacist must be already released from the customer, but still overridden by script.
        /// Starting a procedure adds a script to the enumerated list of scripts, so it is started by <see cref="StartPlannedReports"/>.
        /// </summary>
        public static void PlanReport(Entity pharmacist)
        {
            PharmacyHelper.m_plannedReports.Add(pharmacist);
        }

        /// <summary>
        /// Starts planned reports, called after procedure manager updated all procedure scripts.
        /// </summary>
        public static void StartPlannedReports()
        {
            foreach (Entity pharmacist in PharmacyHelper.m_plannedReports)
            {
                ProcedureComponent procedureComponent = pharmacist.GetComponent<ProcedureComponent>();
                GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.PharmacyReport);

                if ((procedure == null) || procedureComponent.IsBusy())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{pharmacist.Name}, report not started");

                    pharmacist.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT));
                    continue;
                }

                procedureComponent.StartProcedure(
                    procedure, pharmacist, pharmacist.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity(),
                    AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

                (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptPharmacyReport).Reserve();
            }

            PharmacyHelper.m_plannedReports.Clear();
        }

        /// <summary>
        /// Checks whether a customer can go to the pharmacy now.
        /// Vanilla procedure availability returns STAFF_BUSY also when the only pharmacists work in another shift
        /// (lab specialist search falls back to any shift), so STAFF_BUSY is accepted only when a pharmacist
        /// of the current shift is in the hospital.
        /// </summary>
        public static bool IsPharmacyOpen(Entity customer, Department department, GameDBProcedure procedure)
        {
            if (department == null)
            {
                return false;
            }

            ProcedureSceneAvailability availability = customer.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                procedure, customer, department, AccessRights.PATIENT, EquipmentListRules.ONLY_FREE);

            if (availability == ProcedureSceneAvailability.AVAILABLE)
            {
                return true;
            }

            return (availability == ProcedureSceneAvailability.STAFF_BUSY) && PharmacyHelper.HasPharmacistInHospital(department);
        }

        /// <summary>
        /// Checks whether a pharmacist of the current shift is in the hospital (not commuting, going home, at home or in training).
        /// </summary>
        public static bool HasPharmacistInHospital(Department department)
        {
            GameDBSkill skill = Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.DLC_SKILL_LAB_SPECIALIST_SPEC_PHARMACOLOGY);
            GameDBEmployeeRole role = Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Pharmacist);
            Shift shift = DayTime.Instance.GetShift();

            foreach (EntityIDPointer<Entity> labSpecialistPointer in department.m_departmentPersistentData.m_labSpecialists)
            {
                Entity labSpecialist = labSpecialistPointer.GetEntity();
                EmployeeComponent employeeComponent = labSpecialist?.GetComponent<EmployeeComponent>();
                BehaviorLabSpecialist behavior = labSpecialist?.GetComponent<BehaviorLabSpecialist>();

                if ((employeeComponent == null) || (behavior == null))
                {
                    continue;
                }

                if ((!employeeComponent.HasSkill(skill))
                    || ((role != null) && (!employeeComponent.HasRole(role)))
                    || employeeComponent.IsFired()
                    || (employeeComponent.m_state.m_shift != shift)
                    || (employeeComponent.m_state.m_homeRoom == null)
                    || (employeeComponent.m_state.m_homeRoom.GetEntity() == null)
                    || (!employeeComponent.m_state.m_homeRoom.GetEntity().m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Vanilla.Pharmacy)))
                {
                    continue;
                }

                switch (behavior.m_state.m_labSpecialistState)
                {
                    case LabSpecialistState.Commuting:
                    case LabSpecialistState.GoingHome:
                    case LabSpecialistState.AtHome:
                    case LabSpecialistState.FiredAtHome:
                    case LabSpecialistState.Training:
                        break;
                    default:
                        return true;
                }
            }

            return false;
        }
    }
}
