using GLib;
using Lopital;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Samples of diagnosed clinic patients whose test has not started and is not needed: it cannot find anything important for the diagnosis,
    /// or the patient is cured and sent home.
    /// </summary>
    public static class UselessSampleHelper
    {
        /// <summary>
        /// Checks whether the sample waits in cabinet or fridge and its test is not needed anymore.
        /// Sample which is just being collected, carried or taken for testing is not checked, a carried sample is checked again in the fridge.
        /// </summary>
        public static bool IsUseless(LabProcedure sample, BehaviorPatient patient)
        {
            if ((sample.m_state.m_labProcedureState != LabProcedureState.SamplingFinished)
                && (sample.m_state.m_labProcedureState != LabProcedureState.DeliveredToStatLab))
            {
                return false;
            }

            // patients controlled by player are not changed, the player decides
            return (patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition != null)
                && (patient.GetControlMode() == PatientControlMode.AI)
                && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (LaboratoryHelper.GetLabTest(sample.m_state.m_examination.Entry) != null)
                && (UselessSampleHelper.IsCuredAndSentHome(patient) || (!UselessSampleHelper.CanFindImportantSymptom(sample, patient)));
        }

        /// <summary>
        /// Checks whether the patient was correctly treated and sent home. Such patient does not return for results,
        /// <see cref="InsuranceCompany.RecyclePatients"/> deletes him/her also with unfinished lab tests.
        /// </summary>
        public static bool IsCuredAndSentHome(BehaviorPatient patient)
        {
            return patient.m_state.m_sentHome && patient.HasBeenCorrectlyTreated();
        }

        /// <summary>
        /// Checks whether the test can uncover a symptom of the diagnosis which is important for the department. Same rule as in vanilla
        /// <see cref="ProcedureComponent.PlanPreemptiveExaminationsForMedicalCondition"/>, so tests ordered after the diagnosis are kept.
        /// </summary>
        private static bool CanFindImportantSymptom(LabProcedure sample, BehaviorPatient patient)
        {
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;
            Department department = patient.m_state.m_department.GetEntity();

            if (department == null)
            {
                // cannot be decided, keep the sample
                return true;
            }

            if (medicalCondition.GetNumberOfHiddenSymptoms() == 0)
            {
                return false;
            }

            GameDBExamination sampling = sample.m_state.m_examination.Entry;
            GameDBExamination test = sampling.LabTestingExaminationRef.Entry;
            int threshold = department.m_departmentPersistentData.m_thresholdOfCertainty;

            return medicalCondition.m_diagnosedMedicalCondition.Entry.Symptoms
                .Select(rules => rules.GameDBSymptomRef.Entry)
                .Any(symptom => UselessSampleHelper.IsImportant(symptom, threshold)
                    && (!medicalCondition.HasVisibleSymptom(symptom))
                    && symptom.Examinations.Any(e => (e.Entry == sampling) || (e.Entry == test)));
        }

        private static bool IsImportant(GameDBSymptom symptom, int threshold)
        {
            return (symptom.Hazard == SymptomHazard.High)
                || (symptom.DiscomfortLevel == SymptomHazard.High)
                || ((threshold > 33) && ((symptom.DiscomfortLevel >= SymptomHazard.Medium) || (symptom.Hazard >= SymptomHazard.Medium)))
                || (threshold > 66);
        }
    }
}
