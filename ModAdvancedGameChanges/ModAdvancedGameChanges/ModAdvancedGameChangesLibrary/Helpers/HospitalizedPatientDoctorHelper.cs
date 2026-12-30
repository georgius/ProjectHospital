using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Assignment of doctors from on-call rooms to hospitalized patients.
    /// The doctor with the lowest number of patients is assigned, then with the lowest level, then with the lowest experience, then a random one.
    /// Patients in observation, ward and HDU get the doctor after the admission by a nurse (<see cref="NurseAdmissionHelper"/>).
    /// When the assigned doctor is not available anymore, the patient gets another one.
    /// </summary>
    public static class HospitalizedPatientDoctorHelper
    {
        /// <summary>
        /// Checks the assigned doctor of the hospitalized patient and assigns another one, when the doctor is missing or not available.
        /// Running examinations, treatments and transports are not interrupted, the doctor is checked after them.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            if (!HospitalizedPatientDoctorHelper.CanChangeDoctor(hospitalization))
            {
                return;
            }

            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            Entity doctor = patient.m_state.m_doctor.GetEntity();

            if (doctor == null)
            {
                HospitalizedPatientDoctorHelper.AssignDoctor(hospitalization, hospitalization.GetHospitalizationTreatment());
                return;
            }

            // trauma center: doctor with any of both roles can stay (vanilla)
            if (HospitalizedPatientDoctorHelper.IsAvailable(doctor, patient.GetDepartment())
                && (HospitalizedPatientDoctorHelper.HasRole(doctor, EmployeeRoles.Vanilla.Diagnostics)
                    || HospitalizedPatientDoctorHelper.HasRole(doctor, HospitalizedPatientDoctorHelper.GetRequiredRole(hospitalization.GetHospitalizationTreatment()))))
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, doctor {doctor.Name} is not available anymore");

            if (doctor.GetComponent<BehaviorDoctor>().CurrentPatient == patient.m_entity)
            {
                doctor.GetComponent<BehaviorDoctor>().CurrentPatient = null;
            }

            patient.m_state.m_doctorAssignedByPlayer = false;
            patient.SetDoctor(null);

            HospitalizedPatientDoctorHelper.AssignDoctor(hospitalization, hospitalization.GetHospitalizationTreatment());

            if ((patient.m_state.m_doctor.GetEntity() == null)
                && (!NurseAdmissionHelper.IsNeeded(hospitalization))
                && (doctor.GetComponent<EmployeeComponent>().m_state.m_shift == DayTime.Instance.GetShift()))
            {
                // vanilla notification, not used when the whole shift is missing
                NotificationManager.GetInstance().AddMessage(
                    patient.m_entity, Notifications.Vanilla.NOTIF_NO_AVAILABLE_DOCTOR,
                    StringTable.GetInstance().GetLocalizedText(patient.GetDepartment().m_departmentPersistentData.m_departmentType.Entry),
                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);
            }
        }

        /// <summary>
        /// Assigns a doctor to the hospitalized patient without doctor. The patient stays without doctor when nobody is available.
        /// </summary>
        public static void AssignDoctor(HospitalizationComponent hospitalization, GameDBTreatment hospitalizationTreatment)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            Department department = patient.GetDepartment();

            if ((department == null) || (patient.m_state.m_doctor.GetEntity() != null))
            {
                return;
            }

            if (NurseAdmissionHelper.IsNeeded(hospitalization))
            {
                // the doctor is assigned when the nurse finishes the documentation
                return;
            }

            string role = HospitalizedPatientDoctorHelper.GetRequiredRole(hospitalizationTreatment);
            List<Entity> doctors = department.m_departmentPersistentData.m_doctors
                .Select(d => d.GetEntity())
                .Where(d => HospitalizedPatientDoctorHelper.IsAvailable(d, department) && HospitalizedPatientDoctorHelper.HasRole(d, role))
                .ToList();

            if (doctors.Count == 0)
            {
                return;
            }

            Dictionary<Entity, int> patients = doctors.ToDictionary(d => d, d => HospitalizedPatientDoctorHelper.GetPatientsCount(d, department));
            int count = patients.Values.Min();
            doctors = doctors.Where(d => patients[d] == count).ToList();

            int level = doctors.Min(d => d.GetComponent<EmployeeComponent>().m_state.m_level);
            doctors = doctors.Where(d => d.GetComponent<EmployeeComponent>().m_state.m_level == level).ToList();

            // experience points in the current level
            int points = doctors.Min(d => d.GetComponent<EmployeeComponent>().m_state.m_points);
            doctors = doctors.Where(d => d.GetComponent<EmployeeComponent>().m_state.m_points == points).ToList();

            Entity doctor = doctors[UnityEngine.Random.Range(0, doctors.Count)];
            patient.SetDoctor(doctor);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, assigned doctor {doctor.Name}, level {level}, experience {points}, patients before {count}, candidates {patients.Count}");
        }

        /// <summary>
        /// Checks if the doctor can have hospitalized patients of the department: he/she has a desk in on-call room, is in the current shift,
        /// is not fired, in training (or going there) or in trainee exam (as trainee or in the committee). The role is not checked.
        /// </summary>
        private static bool IsAvailable(Entity doctor, Department department)
        {
            EmployeeComponent employeeComponent = doctor?.GetComponent<EmployeeComponent>();
            BehaviorDoctor behaviorDoctor = doctor?.GetComponent<BehaviorDoctor>();

            if ((employeeComponent == null) || (behaviorDoctor == null)
                || (employeeComponent.m_state.m_department.GetEntity() != department)
                || (employeeComponent.m_state.m_shift != DayTime.Instance.GetShift())
                || employeeComponent.IsFired()
                || (!OnCallRoomHelper.IsDoctorInOnCallRoom(employeeComponent))
                || employeeComponent.ShouldGoToTraining()
                || (behaviorDoctor.m_state.m_doctorState == DoctorState.Training))
            {
                return false;
            }

            // employees in exam are never idle, all scripts have to be searched
            return (behaviorDoctor.m_state.m_doctorState == DoctorState.Idle)
                || ((!TraineeExamHelper.IsChiefHeld(doctor))
                    && (!TraineeExamHelper.IsInActiveExam(doctor))
                    && (TraineeExamHelper.GetCommitteeExam(doctor) == null));
        }

        private static bool HasRole(Entity doctor, string role)
        {
            return doctor.GetComponent<EmployeeComponent>().HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(role));
        }

        /// <summary>
        /// Gets the role needed for a new patient, trauma center needs surgeons as in the vanilla game.
        /// </summary>
        private static string GetRequiredRole(GameDBTreatment hospitalizationTreatment)
        {
            return ((hospitalizationTreatment != null)
                    && (hospitalizationTreatment == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma)))
                ? EmployeeRoles.Vanilla.Surgery
                : EmployeeRoles.Vanilla.Diagnostics;
        }

        private static int GetPatientsCount(Entity doctor, Department department)
        {
            return department.m_departmentPersistentData.m_patients
                .Select(p => p.GetEntity())
                .Count(p => (p != null)
                    && p.GetComponent<HospitalizationComponent>().IsHospitalized()
                    && (p.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity() == doctor));
        }

        private static bool CanChangeDoctor(HospitalizationComponent hospitalization)
        {
            if ((!hospitalization.IsHospitalized()) || hospitalization.m_state.m_dead)
            {
                return false;
            }

            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.GoingToBed:
                case HospitalizationState.InBed:
                case HospitalizationState.FulfillingNeeds:
                case HospitalizationState.FillingFreeTime:
                case HospitalizationState.FillingFreeTimeLying:
                case HospitalizationState.Eating:
                case HospitalizationState.Sleeping:
                case HospitalizationState.BlockedByAmbiguousResults:
                case HospitalizationState.BlockedByNoTreatment:
                case HospitalizationState.UnclearDiagnose:
                case HospitalizationState.WaitingToBeReleased:
                    return hospitalization.m_entity.GetComponent<BehaviorPatient>().GetDepartment() != null;
                default:
                    return false;
            }
        }
    }
}
