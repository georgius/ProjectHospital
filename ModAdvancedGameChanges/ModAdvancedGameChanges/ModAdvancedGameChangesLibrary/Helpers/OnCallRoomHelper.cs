using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Doctors in on-call rooms and nurses in nurse stations have no work for now (hospitalization is not solved yet):
    /// they are never free for patients and procedures, so they only commute, sit at their desks and fulfill needs.
    /// When idle, they also read books, print documents and rest on a sofa (see <see cref="ConsultantActivityHelper"/>).
    /// The only exceptions are the admission of new patients (see <see cref="NurseAdmissionHelper"/>) and the delivery of food (see <see cref="NurseFoodDeliveryHelper"/>)
    /// and transport of patients to lower care and of collapsed patients (see <see cref="CollapseTransportHelper"/>) by nurses, the rounds of doctors (see <see cref="DoctorsRoundsHelper"/>), treatments at the bed and prescriptions
    /// (see <see cref="HospitalizedPatientTreatmentHelper"/>), releases (see <see cref="HospitalizedPatientReleaseHelper"/>)
    /// identification of the reason of collapse (see <see cref="CollapseIdentificationHelper"/>)
    /// resuscitation (see <see cref="CollapseResuscitationHelper"/>)
    /// and stabilization in trauma center (see <see cref="TraumaStabilizationHelper"/>), which do not use <see cref="Behavior.IsFree()"/>.
    /// Work which already started (e.g. in a saved game) is finished.
    /// </summary>
    public static class OnCallRoomHelper
    {
        // vanilla code which does not look for staff asks if the employee is free
        private static bool m_ignoreRoom = false;

        /// <summary>
        /// Checks whether the doctor or nurse can not be used for any work because of his/her room.
        /// </summary>
        public static bool IsWithoutWork(Entity employee)
        {
            if (OnCallRoomHelper.m_ignoreRoom)
            {
                return false;
            }

            GameDBRoomType homeRoomType = employee.GetComponent<EmployeeComponent>()?.GetHomeRoomType();

            return (homeRoomType != null)
                && ((homeRoomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.OnCallRoom))
                    || (homeRoomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.NursesStation)));
        }

        /// <summary>
        /// Checks whether the employee is a doctor in on-call room (not on-call rooms of radiology and medical laboratories).
        /// </summary>
        public static bool IsDoctorInOnCallRoom(EmployeeComponent employeeComponent)
        {
            GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();

            return (homeRoomType != null)
                && (employeeComponent.m_entity.GetComponent<BehaviorDoctor>() != null)
                && (homeRoomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.OnCallRoom));
        }

        /// <summary>
        /// Checks whether the employee is a nurse in nurse station (not a receptionist).
        /// </summary>
        public static bool IsNurseInNursesStation(EmployeeComponent employeeComponent)
        {
            GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();

            return (homeRoomType != null)
                && (employeeComponent.m_entity.GetComponent<BehaviorNurse>() != null)
                && (homeRoomType == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.NursesStation));
        }

        /// <summary>
        /// Checks whether the doctor or nurse only walks to the workplace (e.g. after finished work), so new work can start on the way.
        /// The one who already sits down or stands up is asked again when it is finished.
        /// </summary>
        public static bool IsGoingToWorkplace(Entity employee)
        {
            return ((employee.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.GoingToWorkPlace)
                    || (employee.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.GoingToWorkplace))
                && OnCallRoomHelper.IsWalkingOrStanding(employee);
        }

        /// <summary>
        /// Checks whether the employee can be sent to another place now, he/she is not sitting down or standing up.
        /// </summary>
        public static bool IsWalkingOrStanding(Entity employee)
        {
            WalkState walkState = employee.GetComponent<WalkComponent>().m_state.m_walkState;

            return (walkState == WalkState.Idle) || (walkState == WalkState.DestinationSet) || (walkState == WalkState.Walking);
        }

        /// <summary>
        /// Checks whether the employee is not doing anything, employees without work because of their room are included.
        /// </summary>
        public static bool IsFreeInAnyRoom(Behavior behavior)
        {
            OnCallRoomHelper.m_ignoreRoom = true;

            try
            {
                return behavior.IsFree();
            }
            finally
            {
                OnCallRoomHelper.m_ignoreRoom = false;
            }
        }

        /// <summary>
        /// Replaces all calls of <see cref="Behavior.IsFree()"/> by <see cref="IsFreeInAnyRoom"/>.
        /// </summary>
        public static IEnumerable<CodeInstruction> ReplaceIsFree(IEnumerable<CodeInstruction> instructions, int expectedCount, string methodName)
        {
            MethodInfo replacement = AccessTools.Method(typeof(OnCallRoomHelper), nameof(OnCallRoomHelper.IsFreeInAnyRoom));
            List<CodeInstruction> result = new List<CodeInstruction>(instructions);
            int count = 0;

            foreach (CodeInstruction instruction in result)
            {
                MethodInfo method = instruction.operand as MethodInfo;

                if ((method != null)
                    && (method.Name == nameof(Behavior.IsFree))
                    && (method.GetParameters().Length == 0)
                    && typeof(Behavior).IsAssignableFrom(method.DeclaringType))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }
            }

            if (count != expectedCount)
            {
                throw new InvalidOperationException($"{methodName}: {count} calls of IsFree found, expected {expectedCount}");
            }

            return result;
        }
    }
}
