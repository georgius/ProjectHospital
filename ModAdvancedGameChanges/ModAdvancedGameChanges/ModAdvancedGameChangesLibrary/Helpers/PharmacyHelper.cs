using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    public static class PharmacyHelper
    {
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
        /// Checks whether the patient has any prescribed drug to pick up, or a symptom for which a drug is sold in the pharmacy.
        /// </summary>
        public static bool NeedsDrugs(BehaviorPatient patient)
        {
            return patient.GetComponent<ProcedureComponent>().CheckPharmacyPickUp()
                || patient.m_state.m_medicalCondition.m_symptoms
                    .Where(s => s.m_active && (s.m_symptom.Entry?.Treatments != null))
                    .SelectMany(s => s.m_symptom.Entry.Treatments)
                    .Any(t => (t.Entry != null) && t.Entry.PharmacyPickup);
        }

        /// <summary>
        /// Checks whether the pharmacist has a break for critical needs between two drugs of the served customer (or is returning from it).
        /// </summary>
        public static bool IsFulfillingNeedsBetweenDrugs(Entity employee)
        {
            foreach (ProcedureScript script in ProcedureManager.GetInstance().m_scriptEntities)
            {
                if ((script is DLCProcedureScriptPharmacy)
                    && ((script.m_stateData.m_state == DLCProcedureScriptPharmacyPatch.STATE_PHARMACIST_FULFILLING_NEEDS)
                        || (script.m_stateData.m_state == DLCProcedureScriptPharmacyPatch.STATE_PHARMACIST_RETURNING_FROM_NEEDS))
                    && (script.m_stateData.m_procedureScene.MainCharacter.GetAssignedPharmacist() == employee))
                {
                    return true;
                }
            }

            return false;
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
