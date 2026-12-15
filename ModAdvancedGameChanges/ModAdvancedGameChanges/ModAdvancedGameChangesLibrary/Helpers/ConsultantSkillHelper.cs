using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Consultant specialization (SKILL_*_SPEC_CONSULTANT): first specialization of doctors, nurses, lab specialists and janitors,
    /// selected by the player in the character panel like vanilla specializations (it is never assigned randomly).
    /// </summary>
    public static class ConsultantSkillHelper
    {
        /// <summary>
        /// Gets consultant specialization for the employee's staff type.
        /// </summary>
        /// <returns>The skill, or <c>null</c> for an entity that is not a doctor, nurse, lab specialist or janitor.</returns>
        public static GameDBSkill GetConsultantSkill(Entity employee)
        {
            string skillID = null;

            if (employee.GetComponent<BehaviorDoctor>() != null)
            {
                skillID = Skills.Mod.SKILL_DOC_SPEC_CONSULTANT;
            }
            else if (employee.GetComponent<BehaviorNurse>() != null)
            {
                skillID = Skills.Mod.SKILL_NURSE_SPEC_CONSULTANT;
            }
            else if (employee.GetComponent<BehaviorLabSpecialist>() != null)
            {
                skillID = Skills.Mod.SKILL_LAB_SPECIALIST_SPEC_CONSULTANT;
            }
            else if (employee.GetComponent<BehaviorJanitor>() != null)
            {
                skillID = Skills.Mod.SKILL_JANITOR_SPEC_CONSULTANT;
            }

            return (skillID != null) ? Database.Instance.GetEntry<GameDBSkill>(skillID) : null;
        }
    }
}
