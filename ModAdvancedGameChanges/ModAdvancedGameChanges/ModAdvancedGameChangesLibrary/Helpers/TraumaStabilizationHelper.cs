using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Stabilization of the patient in trauma center by a doctor and a nurse of emergency (<see cref="ProcedureScriptTraumaStabilization"/>).
    /// They are called when the place is reserved for the collapsed patient (<see cref="CollapseTransportHelper"/>), or when the patient already is there.
    /// The collapse ends with the stabilization, then it is decided whether the patient survives (<see cref="CollapseSurvivalHelper"/>).
    /// </summary>
    /// <remarks>
    /// Vanilla stabilization needs a free doctor and nurse too, but those in on-call rooms and nurse stations are never free for vanilla code (see <see cref="OnCallRoomHelper"/>).
    /// </remarks>
    public static class TraumaStabilizationHelper
    {
        /// <summary>
        /// Calls the doctor and nurse to the patient in trauma center, who waits for stabilization without collapse
        /// (the game wants it e.g. after return from an examination in another room).
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            float time = hospitalization.m_state.m_timeInState;

            // search of the way is slow, once in a second is enough
            if ((hospitalization.m_state.m_hospitalizationState != HospitalizationState.WaitingForStabilization)
                || ((int)time == (int)(time + deltaTime))
                || (!hospitalization.m_state.m_traumaStabilization)
                || (!TraumaStabilizationHelper.IsInTraumaCenter(hospitalization))
                || NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>())
                || hospitalization.m_entity.GetComponent<ProcedureComponent>().IsBusy())
            {
                return;
            }

            TraumaStabilizationHelper.TryToCall(hospitalization);
        }

        /// <summary>
        /// Calls the doctor and nurse to the reserved place of the patient in trauma center, when they are not called yet.
        /// The doctor is called to the collapsed patient also when no nurse is free, the nurse is called later.
        /// </summary>
        /// <returns><c>true</c> when both are called.</returns>
        public static bool TryToCall(HospitalizationComponent hospitalization)
        {
            ProcedureScriptTraumaStabilization script = TraumaStabilizationHelper.GetRunningScripts().FirstOrDefault(s => s.GetPatient() == hospitalization.m_entity);

            if ((script != null) && (!script.IsWithoutNurse()))
            {
                PatientOrderHelper.Remove(hospitalization.m_entity, PatientWork.TraumaStabilization);
                return true;
            }

            Entity patient = hospitalization.m_entity;
            Department emergency = CollapseTransportHelper.GetEmergency();
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();

            // the nurse is called after the doctor
            bool isDoctorCalled = (script != null);
            PatientOrderHelper.Add(patient, PatientWork.TraumaStabilization, e => NurseAdmissionHelper.IsFromDepartment(e, emergency)
                && (isDoctorCalled ? NurseAdmissionHelper.IsAvailable(e, EmployeeRoles.Vanilla.SurgeryNurse, true) : TraumaStabilizationHelper.IsDoctorAvailable(e)));

            Entity doctor = (script == null) ? TraumaStabilizationHelper.FindDoctor(bed, patient) : null;

            if ((script == null) && (doctor == null))
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.TraumaStabilization, emergency?.m_departmentPersistentData.m_doctors.Select(d => d.GetEntity()));
                return false;
            }

            Entity nurse = TraumaStabilizationHelper.FindNurses(bed, patient).FirstOrDefault();

            if (script != null)
            {
                if (nurse != null)
                {
                    script.AddNurse(nurse);
                }
            }
            else if ((nurse != null) || (hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure != null))
            {
                // the patient without collapse can wait without limit, so the doctor does not wait for the nurse there
                TraumaStabilizationHelper.Call(hospitalization, doctor, nurse);
            }
            else
            {
                // the doctor can work with other patients until a nurse is free
                PatientOrderHelper.SetFailed(patient, PatientWork.TraumaStabilization);
            }

            if (nurse != null)
            {
                PatientOrderHelper.Remove(patient, PatientWork.TraumaStabilization);
            }
            else if (isDoctorCalled)
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.TraumaStabilization, emergency?.m_departmentPersistentData.m_nurses.Select(n => n.GetEntity()));
            }

            return nurse != null;
        }

        /// <summary>
        /// Sends the doctor and nurse (can be <c>null</c>, called later) to the reserved place of the patient.
        /// </summary>
        private static void Call(HospitalizationComponent hospitalization, Entity doctor, Entity nurse)
        {
            ProcedureComponent procedureComponent = doctor.GetComponent<ProcedureComponent>();

            procedureComponent.StartProcedure(
                Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.TraumaStabilization), doctor, CollapseTransportHelper.GetEmergency(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptTraumaStabilization)?.Reserve(hospitalization.m_entity, nurse);
        }

        /// <summary>
        /// Finds a free doctor with the trauma center role. Doctors with the highest anesthesiology skill are preferred (doctors without it are last),
        /// then with the highest level, then with the highest experience, then the closest one.
        /// </summary>
        /// <param name="patient">Doctors needed by other patients who are before this one are skipped, not required.</param>
        public static Entity FindDoctor(TileObject bed, Entity patient = null)
        {
            Department emergency = CollapseTransportHelper.GetEmergency();

            if ((bed == null) || (emergency == null) || (Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.TraumaStabilization) == null))
            {
                return null;
            }

            return emergency.m_departmentPersistentData.m_doctors
                .Select(d => d.GetEntity())
                .Where(d => TraumaStabilizationHelper.IsDoctorAvailable(d) && ((patient == null) || (!PatientOrderHelper.IsNeededByOther(patient, d))))
                .Select(d => new { Doctor = d, Distance = WorkstationHelper.GetDistance(d, bed) })
                // negative distance = not accessible
                .Where(d => d.Distance >= 0f)
                .OrderByDescending(d => TraumaStabilizationHelper.GetAnesthesiologyLevel(d.Doctor))
                .ThenByDescending(d => d.Doctor.GetComponent<EmployeeComponent>().m_state.m_level)
                .ThenByDescending(d => d.Doctor.GetComponent<EmployeeComponent>().m_state.m_points)
                .ThenBy(d => d.Distance)
                .Select(d => d.Doctor)
                .FirstOrDefault();
        }

        /// <summary>
        /// Finds free nurses with the trauma stabilization role, ordered by the highest level, then by the highest experience, then by distance.
        /// </summary>
        /// <param name="patient">Nurses needed by other patients who are before this one are skipped, not required.</param>
        public static List<Entity> FindNurses(TileObject bed, Entity patient = null)
        {
            Department emergency = CollapseTransportHelper.GetEmergency();

            if ((bed == null) || (emergency == null))
            {
                return new List<Entity>();
            }

            return emergency.m_departmentPersistentData.m_nurses
                .Select(n => n.GetEntity())
                .Where(n => NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.SurgeryNurse, true) && ((patient == null) || (!PatientOrderHelper.IsNeededByOther(patient, n))))
                .Select(n => new { Nurse = n, Distance = WorkstationHelper.GetDistance(n, bed) })
                .Where(n => n.Distance >= 0f)
                .OrderByDescending(n => ExamLevelHelper.GetExamLevel(n.Nurse.GetComponent<EmployeeComponent>()))
                .ThenByDescending(n => n.Nurse.GetComponent<EmployeeComponent>().m_state.m_points)
                .ThenBy(n => n.Distance)
                .Select(n => n.Nurse)
                .ToList();
        }

        public static bool IsInTraumaCenter(HospitalizationComponent hospitalization)
        {
            return hospitalization.m_state.m_hospitalizationTreatment.Entry == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma);
        }

        /// <summary>
        /// Checks whether the doctor and nurse are called to the patient, or are already stabilizing him/her.
        /// </summary>
        public static bool IsRunning(Entity patient)
        {
            return TraumaStabilizationHelper.GetRunningScripts().Any(s => s.GetPatient() == patient);
        }

        /// <summary>
        /// Gets the stabilization in which the nurse takes part, otherwise <c>null</c>.
        /// </summary>
        public static ProcedureScriptTraumaStabilization GetNurseScript(Entity nurse)
        {
            return TraumaStabilizationHelper.GetRunningScripts().FirstOrDefault(s => s.GetNurse() == nurse);
        }

        /// <summary>
        /// The stabilization did not finish, the patient waits for another doctor and nurse.
        /// </summary>
        public static void ReturnToWaiting(HospitalizationComponent hospitalization)
        {
            if (hospitalization.m_state.m_hospitalizationState != HospitalizationState.BeingStabilized)
            {
                return;
            }

            bool isCollapsed = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure != null;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, waiting for stabilization again, collapsed {isCollapsed}");

            hospitalization.SwitchState(isCollapsed ? HospitalizationState.CollapsingInBed : HospitalizationState.WaitingForStabilization);
        }

        public static string DescribeNurse(Entity nurse)
        {
            EmployeeComponent employeeComponent = nurse.GetComponent<EmployeeComponent>();

            return $"nurse {nurse.Name}, level {ExamLevelHelper.GetExamLevel(employeeComponent).ToString(CultureInfo.InvariantCulture)}, experience {employeeComponent.m_state.m_points.ToString(CultureInfo.InvariantCulture)}";
        }

        public static string DescribeDoctor(Entity doctor)
        {
            EmployeeComponent doctorComponent = doctor.GetComponent<EmployeeComponent>();

            return $"doctor {doctor.Name}, level {doctorComponent.m_state.m_level.ToString(CultureInfo.InvariantCulture)}, experience {doctorComponent.m_state.m_points.ToString(CultureInfo.InvariantCulture)}, anesthesiology {TraumaStabilizationHelper.GetAnesthesiologyLevel(doctor).ToString(CultureInfo.InvariantCulture)}";
        }

        /// <summary>
        /// Checks whether the doctor or nurse of emergency should start only critical needs, because a collapsed hospitalized patient needs (or will need)
        /// the stabilization in trauma center and nobody is called yet. A need in progress is finished.
        /// </summary>
        public static bool ShouldPostponeNeeds(Entity employee)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            if ((employeeComponent == null) || (!NurseAdmissionHelper.IsFromDepartment(employee, CollapseTransportHelper.GetEmergency())))
            {
                return false;
            }

            if (OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent))
            {
                TraumaStabilizationHelper.UpdateNeededStaff();

                return m_isDoctorNeeded && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Surgery));
            }

            if (OnCallRoomHelper.IsNurseInNursesStation(employeeComponent))
            {
                TraumaStabilizationHelper.UpdateNeededStaff();

                return m_isNurseNeeded && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.SurgeryNurse));
            }

            return false;
        }

        /// <summary>
        /// Needs are checked in every update of idle employees, but patients are searched only once in a second.
        /// </summary>
        private static void UpdateNeededStaff()
        {
            double now = (DayTime.Instance.GetDay() * 24d + DayTime.Instance.GetDayTimeHours()) * DayTime.Instance.IngameTimeHoursToRealTimeSeconds(1f);

            // time is lower after loading of another game
            if ((now >= m_neededStaffTime) && ((now - m_neededStaffTime) < 1d))
            {
                return;
            }

            m_neededStaffTime = now;

            bool isDoctorNeeded = false;
            bool isNurseNeeded = false;

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                HospitalizationComponent hospitalization = character?.GetComponent<HospitalizationComponent>();

                if ((hospitalization == null) || (!TraumaStabilizationHelper.WillNeedStabilization(hospitalization)))
                {
                    continue;
                }

                ProcedureScriptTraumaStabilization script = TraumaStabilizationHelper.GetRunningScripts().FirstOrDefault(s => s.GetPatient() == character);

                isDoctorNeeded |= (script == null);
                isNurseNeeded |= (script == null) || script.IsWithoutNurse();
            }

            if ((isDoctorNeeded != m_isDoctorNeeded) || (isNurseNeeded != m_isNurseNeeded))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"staff of trauma center needed for a collapsed patient, doctor {isDoctorNeeded}, nurse {isNurseNeeded}, others needs than critical are postponed");
            }

            m_isDoctorNeeded = isDoctorNeeded;
            m_isNurseNeeded = isNurseNeeded;
        }

        /// <summary>
        /// Checks whether the patient has low or medium collapse (also not identified yet) and is not stabilized. Heart failure is solved in place.
        /// </summary>
        private static bool WillNeedStabilization(HospitalizationComponent hospitalization)
        {
            return CollapseTransportHelper.IsTransported(hospitalization)
                || (CollapseHelper.IsCollapsedWithoutHelp(hospitalization)
                    && (!NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>()))
                    && (!CollapseResuscitationHelper.IsHighCollapse(hospitalization.m_entity.GetComponent<BehaviorPatient>()))
                    && (hospitalization.m_state.m_hospitalizationTreatment.Entry != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare)));
        }

        // not saved, found again in a second
        private static double m_neededStaffTime = double.MinValue;
        private static bool m_isDoctorNeeded = false;
        private static bool m_isNurseNeeded = false;

        private static IEnumerable<ProcedureScriptTraumaStabilization> GetRunningScripts()
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptTraumaStabilization>()
                .Where(s => !s.IsIdle());
        }

        private static float GetAnesthesiologyLevel(Entity doctor)
        {
            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();

            return employeeComponent.HasSkill(Skills.Vanilla.SKILL_DOC_SPEC_ANESTHESIOLOGY)
                ? employeeComponent.GetSkillLevel(Skills.Vanilla.SKILL_DOC_SPEC_ANESTHESIOLOGY)
                : 0f;
        }

        private static bool IsDoctorAvailable(Entity doctor)
        {
            EmployeeComponent employeeComponent = doctor?.GetComponent<EmployeeComponent>();

            return (employeeComponent != null)
                && (doctor.GetComponent<BehaviorDoctor>() != null)
                && OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent)
                && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Surgery))
                && (!employeeComponent.IsFired())
                && (!employeeComponent.ShouldGoToTraining())
                && (doctor.GetComponent<BehaviorDoctor>().CurrentPatient == null)
                && HospitalizedPatientTreatmentHelper.IsAvailable(doctor, true);
        }
    }
}
