using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Shows patients with unfinished lab tests in the patient list of medical laboratories, same as <see cref="RadiologyVisitorsHelper"/>:
    /// the patients stay in their departments, the list of patients is replaced only while the UI code runs.
    /// </summary>
    public static class LaboratoryVisitorsHelper
    {
        /// <summary>
        /// Patients added to the list which is just being displayed, with their unfinished lab tests. Empty outside of the UI code.
        /// </summary>
        private static readonly Dictionary<BehaviorPatient, List<LabProcedure>> m_displayedVisitors = new Dictionary<BehaviorPatient, List<LabProcedure>>();

        /// <summary>
        /// Adds patients with unfinished lab tests to the list of patients of the active department. Must be followed by <see cref="Restore"/>.
        /// </summary>
        /// <returns>Original list or <c>null</c> when nothing was changed.</returns>
        public static RadiologyVisitorsHelper.OriginalPatients AddVisitors()
        {
            Department department = Hospital.Instance.GetActiveDepartment();

            if ((!ViewSettingsPatch.m_enabled) || (department == null)
                || (department.GetDepartmentType() != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories)))
            {
                return null;
            }

            RadiologyVisitorsHelper.OriginalPatients original = new RadiologyVisitorsHelper.OriginalPatients()
            {
                Department = department,
                Patients = department.m_departmentPersistentData.m_patients
            };

            List<EntityIDPointer<Entity>> patients = new List<EntityIDPointer<Entity>>(original.Patients);

            foreach (LabProcedure labProcedure in LabProcedureManager.Instance.m_labProcedures)
            {
                Entity patient = labProcedure.m_state.m_patient.GetEntity();

                if ((patient == null) || (!LaboratoryVisitorsHelper.IsTestUnfinished(labProcedure, department)))
                {
                    continue;
                }

                BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

                if (!LaboratoryVisitorsHelper.IsInHospital(behaviorPatient))
                {
                    continue;
                }

                if (!LaboratoryVisitorsHelper.m_displayedVisitors.ContainsKey(behaviorPatient))
                {
                    LaboratoryVisitorsHelper.m_displayedVisitors.Add(behaviorPatient, new List<LabProcedure>());

                    if (!original.Patients.Contains(patient))
                    {
                        patients.Add(patient);
                    }
                }

                LaboratoryVisitorsHelper.m_displayedVisitors[behaviorPatient].Add(labProcedure);
            }

            department.m_departmentPersistentData.m_patients = patients;

            return original;
        }

        public static void Restore(RadiologyVisitorsHelper.OriginalPatients original)
        {
            LaboratoryVisitorsHelper.m_displayedVisitors.Clear();
            RadiologyVisitorsHelper.Restore(original);
        }

        /// <summary>
        /// Gets status text with progress of lab tests, only in the patient list of medical laboratories.
        /// </summary>
        /// <returns><c>null</c> when other text should be used.</returns>
        public static string GetStatusText(BehaviorPatient patient)
        {
            List<LabProcedure> labProcedures;

            if (!LaboratoryVisitorsHelper.m_displayedVisitors.TryGetValue(patient, out labProcedures))
            {
                return null;
            }

            return string.Join(", ", labProcedures
                .Select(lp => StringTable.GetInstance().GetLocalizedText(
                    LaboratoryVisitorsHelper.GetProgressText(lp),
                    StringTable.GetInstance().GetLocalizedText(lp.m_state.m_examination.Entry.LabTestingExaminationRef.Entry)))
                .ToArray());
        }

        private static string GetProgressText(LabProcedure labProcedure)
        {
            if (labProcedure.m_state.m_labProcedureState == LabProcedureState.SamplingFinished)
            {
                return Localizations.Mod.AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_COLLECTION;
            }

            if (LabTestingHelper.IsLastStepFinished(labProcedure))
            {
                return Localizations.Mod.AGC_PATIENT_STATE_LAB_SAMPLE_REPORT;
            }

            // the first step is being done, or any step was already finished
            return ((labProcedure.m_state.m_labProcedureState == LabProcedureState.BeingTested) || (labProcedure.m_state.m_equipmentIndex > 0))
                ? Localizations.Mod.AGC_PATIENT_STATE_LAB_SAMPLE_BEING_TESTED
                : Localizations.Mod.AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_TEST;
        }

        /// <summary>
        /// Checks whether the sample was taken and results are not ready yet. A sample in a cabinet has no laboratory yet.
        /// </summary>
        private static bool IsTestUnfinished(LabProcedure labProcedure, Department department)
        {
            if ((labProcedure.m_state.m_labProcedureState == LabProcedureState.ResultsReady)
                || (labProcedure.m_state.m_labProcedureState == LabProcedureState.Finished)
                || (LaboratoryHelper.GetLabTest(labProcedure.m_state.m_examination.Entry) == null))
            {
                return false;
            }

            Room laboratory = labProcedure.m_state.m_statLab.GetEntity();

            return (laboratory == null) || (laboratory.m_roomPersistentData.m_department.GetEntity() == department);
        }

        /// <summary>
        /// Same as in radiology: patients who died, were transferred, were sent home or are leaving are not shown.
        /// </summary>
        private static bool IsInHospital(BehaviorPatient patient)
        {
            return (!patient.m_state.m_sentHome)
                && (patient.m_state.m_patientState != PatientState.Leaving)
                && (patient.m_state.m_patientState != PatientState.Left)
                && (!LaboratoryHelper.IsPatientGone(patient));
        }
    }
}
