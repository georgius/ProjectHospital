using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Consultant skill (SKILL_*_QUALIF_CONSULTANT): second qualification of doctors, nurses, lab specialists and janitors
    /// working in the consultant room of Training department (replaces the second vanilla qualification of doctors and janitors).
    /// It is not tested in trainee exam and it is kept when the employee leaves the consultant room.
    /// </summary>
    public static class ConsultantSkillHelper
    {
        /// <summary>
        /// Gets consultant skill ID for the employee's staff type.
        /// </summary>
        /// <returns>Skill ID, or <c>null</c> for an entity that is not a doctor, nurse, lab specialist or janitor.</returns>
        public static string GetConsultantSkillID(EmployeeComponent employeeComponent)
        {
            if (employeeComponent.m_entity.GetComponent<BehaviorDoctor>() != null)
            {
                return Skills.Mod.SKILL_DOC_QUALIF_CONSULTANT;
            }
            if (employeeComponent.m_entity.GetComponent<BehaviorNurse>() != null)
            {
                return Skills.Mod.SKILL_NURSE_QUALIF_CONSULTANT;
            }
            if (employeeComponent.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
            {
                return Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_CONSULTANT;
            }
            if (employeeComponent.m_entity.GetComponent<BehaviorJanitor>() != null)
            {
                return Skills.Mod.SKILL_JANITOR_QUALIF_CONSULTANT;
            }

            return null;
        }

        /// <summary>
        /// Checks if the skill is a consultant skill of any staff type.
        /// </summary>
        public static bool IsConsultantSkill(Skill skill)
        {
            if ((skill == null) || (skill.m_gameDBSkill == null) || (skill.m_gameDBSkill.Entry == null))
            {
                return false;
            }

            string id = skill.m_gameDBSkill.Entry.DatabaseID.ToString();

            return (id == Skills.Mod.SKILL_DOC_QUALIF_CONSULTANT)
                || (id == Skills.Mod.SKILL_NURSE_QUALIF_CONSULTANT)
                || (id == Skills.Mod.SKILL_LAB_SPECIALIST_QUALIF_CONSULTANT)
                || (id == Skills.Mod.SKILL_JANITOR_QUALIF_CONSULTANT);
        }

        /// <summary>
        /// Makes consultant skill the second qualification of the employee working in the consultant room:
        /// doctors and janitors (two vanilla qualifications) get their second qualification replaced,
        /// nurses and lab specialists (one vanilla qualification) get it added.
        /// A new consultant skill has minimum level, an existing one keeps its level.
        /// </summary>
        public static void EnsureConsultantSkill(EmployeeComponent employeeComponent)
        {
            GameDBRoomType roomType = WorkplaceHelper.GetWorkplaceRoomType(employeeComponent);
            if ((roomType == null) || (!roomType.HasTag(Tags.Mod.ConsultantWorkspace)))
            {
                return;
            }

            string skillID = ConsultantSkillHelper.GetConsultantSkillID(employeeComponent);
            if (skillID == null)
            {
                return;
            }

            GameDBSkill gameDBSkill = Database.Instance.GetEntry<GameDBSkill>(skillID);
            if (gameDBSkill == null)
            {
                return;
            }

            List<Skill> qualifications = employeeComponent.m_state.m_skillSet.m_qualifications;

            if ((qualifications.Count > 1) && (qualifications[1].m_gameDBSkill.Entry == gameDBSkill))
            {
                // already the second qualification
                return;
            }

            // consultant skill at another position (e.g. added after vanilla qualifications) is moved to the second position
            Skill consultantSkill = SkillSet.GetSkill(qualifications, gameDBSkill);
            if (consultantSkill != null)
            {
                qualifications.Remove(consultantSkill);
            }
            else
            {
                consultantSkill = new Skill(gameDBSkill, Skills.SkillLevelMinimum);
            }

            if (qualifications.Count > 1)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employeeComponent.m_entity.Name}, skill {qualifications[1].m_gameDBSkill.Entry.DatabaseID} replaced by {skillID}");

                qualifications[1] = consultantSkill;
            }
            else
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{employeeComponent.m_entity.Name}, added skill {skillID}");

                qualifications.Add(consultantSkill);
            }
        }
    }
}
