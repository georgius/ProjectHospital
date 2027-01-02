using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Role <see cref="EmployeeRoles.Vanilla.PatientTransfers"/> of lab specialists in radiology. Vanilla has it only for nurses.
    /// The role is saved by the game in the same flag as for nurses, other departments do not have it.
    /// </summary>
    public static class RadiologyTransferRoleHelper
    {
        /// <summary>
        /// Checks whether the role is the transfer role and the employee is a lab specialist in radiology, so the role can be activated by the player.
        /// </summary>
        public static bool IsAvailable(EmployeeComponent employeeComponent, GameDBEmployeeRole role)
        {
            return (role != null)
                && (employeeComponent.m_entity.GetComponent<BehaviorLabSpecialist>() != null)
                && (role == Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.PatientTransfers))
                && RadiologyHelper.IsRadiologyDepartment(employeeComponent.m_state.m_department.GetEntity());
        }
    }
}
