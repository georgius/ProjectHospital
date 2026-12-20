using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Lab tests: which tests can be ordered now. Lab specialists are based in the laboratory on-call room
    /// (<see cref="DepartmentLaboratoriesHelper.MoveLabSpecialistsToOnCallRoom"/>), so vanilla availability
    /// (lab specialist working in the laboratory) can not be used.
    /// </summary>
    public static class LaboratoryHelper
    {
        /// <summary>
        /// Checks whether the procedure is a lab test done in medical laboratories (not taking of the sample).
        /// </summary>
        public static bool IsLabTest(GameDBProcedure procedure)
        {
            return (procedure != null)
                && (procedure.RequiredStatLabQualificationRef != null)
                && (procedure.RequiredRoomTags != null)
                && (procedure.FallbackLabDepartmentRef != null)
                && (procedure.FallbackLabDepartmentRef.Entry == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories));
        }

        /// <summary>
        /// Gets the lab test of the examination, <c>null</c> when the examination does not need any test in medical laboratories.
        /// </summary>
        public static GameDBProcedure GetLabTest(GameDBExamination examination)
        {
            GameDBProcedure labTest = examination?.LabTestingExaminationRef?.Entry?.Procedure;

            return LaboratoryHelper.IsLabTest(labTest) ? labTest : null;
        }

        /// <summary>
        /// Checks whether any medical laboratories can do the test now: the department is not closed, has all required rooms
        /// and a valid laboratory for the test. Lab specialists are not checked, the sample waits for them.
        /// </summary>
        public static bool CanPerformLabTest(GameDBProcedure labTest)
        {
            GameDBDepartment medicalLaboratories = Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories);

            return LaboratoryHelper.IsLabTest(labTest)
                && Hospital.Instance.m_departments.Any(d => (d.GetDepartmentType() == medicalLaboratories)
                    && (!d.IsClosed())
                    && d.m_departmentPersistentData.m_roomsValid
                    && (MapScriptInterface.Instance.FindValidRoomWithTags(labTest.RequiredRoomTags, d) != null));
        }
    }
}
