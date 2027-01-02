using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Shows clinic and hospitalized patients of other departments in patient lists of the radiology department they visit.
    /// The patients stay in their departments (payment, statistics, diagnosis), radiology only displays them: the list of patients
    /// is replaced only while the UI code runs, so nothing is counted twice and nothing is saved.
    /// </summary>
    public static class RadiologyVisitorsHelper
    {
        /// <summary>
        /// Original list of patients of the department, to be restored after the UI code.
        /// </summary>
        public class OriginalPatients
        {
            public Department Department;
            public List<EntityIDPointer<Entity>> Patients;
        }

        /// <summary>
        /// Adds visitors to the list of patients of the active department. Must be followed by <see cref="Restore"/>.
        /// </summary>
        /// <param name="hospitalized">Adds also hospitalized patients. Gauges of occupied beds would count them, although their beds are in another department.</param>
        /// <returns>Original list or <c>null</c> when nothing was changed.</returns>
        public static OriginalPatients AddVisitors(bool hospitalized)
        {
            Department department = Hospital.Instance.GetActiveDepartment();

            if ((!ViewSettingsPatch.m_enabled) || (department == null) || (!RadiologyHelper.IsRadiologyDepartment(department)))
            {
                return null;
            }

            OriginalPatients original = new OriginalPatients()
            {
                Department = department,
                Patients = department.m_departmentPersistentData.m_patients
            };

            List<EntityIDPointer<Entity>> patients = new List<EntityIDPointer<Entity>>(original.Patients);

            foreach (Entity character in Hospital.Instance.m_characters)
            {
                BehaviorPatient patient = character.GetComponent<BehaviorPatient>();

                if ((patient != null)
                    && (hospitalized || (!patient.GetComponent<HospitalizationComponent>().IsHospitalized()))
                    && (RadiologyVisitorsHelper.GetVisitedDepartment(patient) == department)
                    && (!original.Patients.Contains(character)))
                {
                    patients.Add(character);
                }
            }

            department.m_departmentPersistentData.m_patients = patients;

            return original;
        }

        public static void Restore(OriginalPatients original)
        {
            if (original != null)
            {
                original.Department.m_departmentPersistentData.m_patients = original.Patients;
            }
        }

        /// <summary>
        /// Gets the radiology department where the clinic or hospitalized patient is examined, waits for examination or goes to.
        /// </summary>
        private static Department GetVisitedDepartment(BehaviorPatient patient)
        {
            PatientState state = patient.m_state.m_patientState;

            if ((state == PatientState.Leaving) || (state == PatientState.Left))
            {
                return null;
            }

            if (patient.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                // also on the way to radiology, not on the way back to bed
                return (HospitalizedPatientRadiologyHelper.IsOnTheWay(patient.m_entity) || HospitalizedPatientRadiologyExaminationHelper.IsOnTable(patient.m_entity))
                    ? RadiologyVisitorsHelper.GetRadiologyDepartment(HospitalizedPatientRadiologyHelper.GetDestinationRoom(patient.m_entity))
                    : null;
            }

            if (!RadiologyExaminationHelper.IsExaminationRunning(patient)
                && (patient.m_state.m_sentHome || (!RadiologyHelper.IsRadiologyNext(patient))))
            {
                return null;
            }

            Department department = RadiologyVisitorsHelper.GetRadiologyDepartment(MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>()))
                ?? RadiologyVisitorsHelper.GetRadiologyDepartment(patient.m_state.m_waitingRoom.GetEntity());

            if (department != null)
            {
                return department;
            }

            switch (state)
            {
                case PatientState.WaitingBeingCalled:
                case PatientState.GoingToDoctor:
                    // called by lab specialist, on the way to the examination room
                    return RadiologyVisitorsHelper.GetRadiologyDepartment(RadiologyCallHelper.GetReservedRoom(patient.m_entity));
                case PatientState.GoingToWaitingRoom:
                case PatientState.FulfillingNeeds:
                    // on the way to radiology or on a break
                    return RadiologyVisitorsHelper.GetRadiologyDepartment(RadiologyHelper.FindClosestWaitingRoom(patient));
                default:
                    return null;
            }
        }

        private static Department GetRadiologyDepartment(Room room)
        {
            Department department = room?.m_roomPersistentData.m_department.GetEntity();

            return (department != null) && RadiologyHelper.IsRadiologyDepartment(department) ? department : null;
        }

        /// <summary>
        /// Gets status text with the radiology examination the clinic patient waits for or is just undergoing.
        /// </summary>
        /// <returns><c>null</c> when the vanilla text should be used.</returns>
        public static string GetStatusText(BehaviorPatient patient)
        {
            switch (patient.m_state.m_patientState)
            {
                case PatientState.OverriddenByHospitalization:
                    if (HospitalizedPatientRadiologyExaminationHelper.IsOnTable(patient.m_entity) && RadiologyExaminationHelper.IsExaminationRunning(patient))
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.AGC_PATIENT_STATE_RADIOLOGY_EXAMINATION,
                            StringTable.GetInstance().GetLocalizedText(
                                patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_activeExamination.Entry));
                    }

                    GameDBExamination calledExamination = HospitalizedPatientRadiologyCallHelper.IsCalled(patient.m_entity)
                        ? HospitalizedPatientRadiologyCallHelper.GetExamination(patient.m_entity)
                        : null;

                    if (calledExamination != null)
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            HospitalizedPatientRadiologyCallHelper.IsInExaminationRoom(patient.m_entity)
                                ? Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_EXAMINATION
                                : Localizations.Mod.AGC_PATIENT_STATE_GOING_TO_EXAMINATION,
                            StringTable.GetInstance().GetLocalizedText(calledExamination));
                    }

                    string[] planned = HospitalizedPatientRadiologyHelper.IsWaiting(patient.m_entity)
                        ? HospitalizedPatientRadiologyHelper.GetPlannedStates(patient.m_entity)
                            .Select(e => StringTable.GetInstance().GetLocalizedText(e.m_examination.Entry))
                            .ToArray()
                        : new string[0];

                    if (planned.Length != 0)
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY, string.Join(", ", planned));
                    }

                    string[] unknownResults = HospitalizedPatientRadiologyHelper.IsWaiting(patient.m_entity)
                        ? RadiologyReportHelper.GetUnknownResults(patient.m_entity)
                            .Select(e => StringTable.GetInstance().GetLocalizedText(e))
                            .ToArray()
                        : new string[0];

                    return (unknownResults.Length == 0) ? null : StringTable.GetInstance().GetLocalizedText(
                        Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY_REPORT, string.Join(", ", unknownResults));
                case PatientState.BeingExamined:
                    if (RadiologyHelper.IsInRadiology(patient)
                        && RadiologyExaminationHelper.IsExaminationRunning(patient)
                        && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized()))
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.AGC_PATIENT_STATE_RADIOLOGY_EXAMINATION,
                            StringTable.GetInstance().GetLocalizedText(
                                patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_activeExamination.Entry));
                    }

                    return null;
                case PatientState.WaitingGoingToChair:
                case PatientState.WaitingSitting:
                case PatientState.WaitingStandingIdle:
                    ProcedureScriptRadiologyReport report = RadiologyReportHelper.GetAwaitedReport(patient);
                    if (report != null)
                    {
                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY_REPORT,
                            StringTable.GetInstance().GetLocalizedText(report.m_stateData.m_examination.Entry));
                    }

                    if (RadiologyHelper.IsInRadiology(patient) && RadiologyHelper.IsRadiologyNext(patient))
                    {
                        string[] examinations = RadiologyHelper.GetPlannedExaminations(patient)
                            .Where(RadiologyHelper.IsRadiologyExamination)
                            .Select(e => StringTable.GetInstance().GetLocalizedText(e))
                            .ToArray();

                        return StringTable.GetInstance().GetLocalizedText(
                            Localizations.Mod.AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY, string.Join(", ", examinations));
                    }

                    return null;
                default:
                    return null;
            }
        }
    }
}
