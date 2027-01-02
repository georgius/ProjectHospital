namespace ModAdvancedGameChanges.Constants
{
    public static class Localizations
    {
        public static class Mod
        {
            public const string AGC_DOCTOR_DESCRIPTION = "AGC_DOCTOR_DESCRIPTION";
            public const string AGC_NURSE_DESCRIPTION = "AGC_NURSE_DESCRIPTION";
            public const string AGC_LAB_SPECIALIST_DESCRIPTION = "AGC_LAB_SPECIALIST_DESCRIPTION";
            public const string AGC_JANITOR_DESCRIPTION = "AGC_JANITOR_DESCRIPTION";

            public const string AGC_PATIENT_STATE_GOING_TO_EXAMINATION = "AGC_PATIENT_STATE_GOING_TO_EXAMINATION";
            public const string AGC_PATIENT_STATE_WAITING_FOR_EXAMINATION = "AGC_PATIENT_STATE_WAITING_FOR_EXAMINATION";
            public const string AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY = "AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY";
            public const string AGC_PATIENT_STATE_RADIOLOGY_EXAMINATION = "AGC_PATIENT_STATE_RADIOLOGY_EXAMINATION";
            public const string AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY_REPORT = "AGC_PATIENT_STATE_WAITING_FOR_RADIOLOGY_REPORT";
            public const string AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_COLLECTION = "AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_COLLECTION";
            public const string AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_TEST = "AGC_PATIENT_STATE_LAB_SAMPLE_WAITING_FOR_TEST";
            public const string AGC_PATIENT_STATE_LAB_SAMPLE_BEING_TESTED = "AGC_PATIENT_STATE_LAB_SAMPLE_BEING_TESTED";
            public const string AGC_PATIENT_STATE_LAB_SAMPLE_REPORT = "AGC_PATIENT_STATE_LAB_SAMPLE_REPORT";
            public const string AGC_PATIENT_STATE_NURSE_ADMISSION_WAITING = "AGC_PATIENT_STATE_NURSE_ADMISSION_WAITING";
            public const string AGC_PATIENT_STATE_NURSE_ADMISSION_TALKING = "AGC_PATIENT_STATE_NURSE_ADMISSION_TALKING";
            public const string AGC_PATIENT_STATE_NURSE_ADMISSION_DOCUMENTATION = "AGC_PATIENT_STATE_NURSE_ADMISSION_DOCUMENTATION";
            public const string AGC_PATIENT_STATE_WAITING_FOR_REGISTRATION = "AGC_PATIENT_STATE_WAITING_FOR_REGISTRATION";

            public const string AGC_ROOM_NO_FREE_EXAM_ROOM = "AGC_ROOM_NO_FREE_EXAM_ROOM";

            public static class Scripts
            {
                public static class TraumaStabilization
                {
                    public const string AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_GOING_PATIENT = "AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_WAITING_PATIENT = "AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_WAITING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_STABILIZING_PATIENT = "AGC_EMPLOYEE_STATE_TRAUMA_STABILIZATION_STABILIZING_PATIENT";
                }

                public static class CollapseIdentification
                {
                    public const string AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_GOING_PATIENT = "AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_EXAMINING_PATIENT = "AGC_EMPLOYEE_STATE_COLLAPSE_IDENTIFICATION_EXAMINING_PATIENT";
                }

                public static class CollapseResuscitation
                {
                    public const string AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_GOING_PATIENT = "AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RESUSCITATING_PATIENT = "AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RESUSCITATING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RETURNING_DEFIBRILLATOR = "AGC_EMPLOYEE_STATE_COLLAPSE_RESUSCITATION_RETURNING_DEFIBRILLATOR";
                }

                public static class DoctorDiagnosis
                {
                    public const string AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_GOING_PATIENT = "AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_TALKING_PATIENT = "AGC_EMPLOYEE_STATE_DOCTOR_DIAGNOSIS_TALKING_PATIENT";
                }

                public static class DoctorRelease
                {
                    public const string AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_GOING_PATIENT = "AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_TALKING_PATIENT = "AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_TALKING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_WRITING_PATIENT = "AGC_EMPLOYEE_STATE_DOCTOR_RELEASE_WRITING_PATIENT";
                }

                public static class JanitorCleaning
                {
                    public const string AGC_EMPLOYEE_STATE_JANITOR_SEARCHING = "AGC_EMPLOYEE_STATE_JANITOR_SEARCHING";
                    public const string AGC_EMPLOYEE_STATE_JANITOR_GOING = "AGC_EMPLOYEE_STATE_JANITOR_GOING";
                    public const string AGC_EMPLOYEE_STATE_JANITOR_CLEANING = "AGC_EMPLOYEE_STATE_JANITOR_CLEANING";
                    public const string AGC_EMPLOYEE_STATE_JANITOR_IDLE = "AGC_EMPLOYEE_STATE_JANITOR_IDLE";
                }

                public static class LabTestReport
                {
                    public const string AGC_EMPLOYEE_STATE_LAB_TEST_REPORT = "AGC_EMPLOYEE_STATE_LAB_TEST_REPORT";
                    public const string AGC_EMPLOYEE_STATE_LAB_TEST_REPORT_PATIENT = "AGC_EMPLOYEE_STATE_LAB_TEST_REPORT_PATIENT";
                }

                public static class PharmacyReport
                {
                    public const string AGC_EMPLOYEE_STATE_PHARMACY_NEEDS_BETWEEN_DRUGS = "AGC_EMPLOYEE_STATE_PHARMACY_NEEDS_BETWEEN_DRUGS";
                    public const string AGC_EMPLOYEE_STATE_PHARMACY_REPORT = "AGC_EMPLOYEE_STATE_PHARMACY_REPORT";
                    public const string AGC_EMPLOYEE_STATE_PHARMACY_REPORT_PATIENT = "AGC_EMPLOYEE_STATE_PHARMACY_REPORT_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS = "AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS";
                    public const string AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS_PATIENT = "AGC_EMPLOYEE_STATE_PHARMACY_REPORT_NEEDS_PATIENT";
                }

                public static class NurseAdmission
                {
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING";
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING_PATIENT = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_GOING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING";
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING_PATIENT = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_TALKING_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION";
                    public const string AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION_PATIENT = "AGC_EMPLOYEE_STATE_NURSE_ADMISSION_DOCUMENTATION_PATIENT";
                }

                public static class NurseFoodDelivery
                {
                    public const string AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY = "AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY";
                    public const string AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_TAKING = "AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_TAKING";
                    public const string AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_PATIENT = "AGC_EMPLOYEE_STATE_NURSE_FOOD_DELIVERY_PATIENT";
                }

                public static class ReceptionRegistration
                {
                    public const string AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION = "AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION";
                    public const string AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION_PATIENT = "AGC_EMPLOYEE_STATE_RECEPTION_REGISTRATION_PATIENT";
                }

                public static class RadiologyReport
                {
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT = "AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT";
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_PATIENT = "AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_PATIENT";
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS = "AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS";
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS_PATIENT = "AGC_EMPLOYEE_STATE_RADIOLOGY_REPORT_NEEDS_PATIENT";
                }

                public static class RadiologyTransfer
                {
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_WHEELCHAIR = "AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_WHEELCHAIR";
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_STRETCHER = "AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_GETTING_STRETCHER";
                    public const string AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_MOVING_PATIENT = "AGC_EMPLOYEE_STATE_RADIOLOGY_TRANSFER_MOVING_PATIENT";
                }

                public static class TraineeExam
                {
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_WORKPLACE = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_WORKPLACE";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_EXAM_ROOM = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_GOING_TO_EXAM_ROOM";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING_FOR_COMMITTEE = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_WAITING_FOR_COMMITTEE";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_WAITING = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_WAITING";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GOING = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GOING";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_EXAM = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_EXAM";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_RESERVED = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_RESERVED";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GIVING_SPEECH = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_GIVING_SPEECH";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_SPEECH = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_SPEECH";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_SPEECH = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_SPEECH";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_CONSULTANT_SPEECH = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_LISTENING_CONSULTANT_SPEECH";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_CONSULTANT_SPEECH = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_LISTENING_CONSULTANT_SPEECH";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK";
                    public const string AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK_NEEDS = "AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_BREAK_NEEDS";
                    public const string AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK_NEEDS = "AGC_EMPLOYEE_STATE_TRAINEE_EXAM_BREAK_NEEDS";
                    public const string AGC_TRAINEE_EXAM_NOT_ENOUGH_SKILL = "AGC_TRAINEE_EXAM_NOT_ENOUGH_SKILL";
                    public const string AGC_TRAINEE_EXAM_RESULT_FAILED = "AGC_TRAINEE_EXAM_RESULT_FAILED";
                    public const string AGC_TRAINEE_EXAM_RESULT_PASSED = "AGC_TRAINEE_EXAM_RESULT_PASSED";
                    public const string AGC_TRAINEE_EXAM_RESULT_MAGNA_CUM_LAUDE = "AGC_TRAINEE_EXAM_RESULT_MAGNA_CUM_LAUDE";
                    public const string AGC_TRAINEE_EXAM_RESULT_SUMMA_CUM_LAUDE = "AGC_TRAINEE_EXAM_RESULT_SUMMA_CUM_LAUDE";
                }

                public static class ConsultantActivity
                {
                    public const string AGC_EMPLOYEE_STATE_CONSULTANT_READING = "AGC_EMPLOYEE_STATE_CONSULTANT_READING";
                    public const string AGC_EMPLOYEE_STATE_CONSULTANT_PRINTING = "AGC_EMPLOYEE_STATE_CONSULTANT_PRINTING";
                    public const string AGC_EMPLOYEE_STATE_ON_CALL_RESTING = "AGC_EMPLOYEE_STATE_ON_CALL_RESTING";
                    public const string AGC_EMPLOYEE_STATE_ON_CALL_WATCHING_TV = "AGC_EMPLOYEE_STATE_ON_CALL_WATCHING_TV";
                    public const string AGC_EMPLOYEE_STATE_NURSE_SUPPLY_CHECK = "AGC_EMPLOYEE_STATE_NURSE_SUPPLY_CHECK";
                }

                public static class TraineeConsultation
                {
                    public const string AGC_EMPLOYEE_STATE_CONSULTATION_PRINTING = "AGC_EMPLOYEE_STATE_CONSULTATION_PRINTING";
                    public const string AGC_EMPLOYEE_STATE_CONSULTATION_GOING = "AGC_EMPLOYEE_STATE_CONSULTATION_GOING";
                    public const string AGC_EMPLOYEE_STATE_CONSULTATION_WAITING = "AGC_EMPLOYEE_STATE_CONSULTATION_WAITING";
                    public const string AGC_EMPLOYEE_STATE_CONSULTATION_TRAINEE = "AGC_EMPLOYEE_STATE_CONSULTATION_TRAINEE";
                    public const string AGC_EMPLOYEE_STATE_CONSULTATION_CONSULTANT = "AGC_EMPLOYEE_STATE_CONSULTATION_CONSULTANT";
                }
            }
        }

        public static class Vanilla
        {
            public const string DOCTOR = "DOCTOR";
            public const string DOCTOR_STATE_Idle = "DOCTOR_STATE_Idle";
            public const string DOCTORS = "DOCTORS";

            public const string NURSE = "NURSE";
            public const string NURSES = "NURSES";

            public const string LAB_TECHNOLOGIST = "LAB_TECHNOLOGIST";
            public const string LAB_TECHNOLOGIST_CARDIO = "LAB_TECHNOLOGIST_CARDIO";
            public const string LAB_TECHNOLOGIST_NEURO = "LAB_TECHNOLOGIST_NEURO";
            public const string LAB_TECHNOLOGIST_RADIOLOGIST = "LAB_TECHNOLOGIST_RADIOLOGIST";
            public const string LAB_TECH_USG = "LAB_TECH_USG";
            public const string LAB_TECHNOLOGISTS = "LAB_TECHNOLOGISTS";
            public const string LAB_BIOCHEMISTRY = "SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY";
            public const string LAB_BIOCHEMISTRY_DESCRIPTION = "SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY_DESCRIPTION";
            public const string DLC_PHARMACOLOGIST = "DLC_PHARMACOLOGIST";

            public const string JANITOR = "JANITOR";
            public const string JANITOR_DESCRIPTION = "JANITOR_DESCRIPTION";
            public const string JANITORS = "JANITORS";
        }
    }
}