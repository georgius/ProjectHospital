namespace ModAdvancedGameChanges.Constants
{
    public static class EmployeeRoles
    {
        public static class Vanilla
        {
            public const string Diagnostics = "EMPL_ROLE_EXM_TRT";
            public const string LabSpecialistClinicPatients = "EMPL_ROLE_LAB";
            public const string LabSpecialistHospitalizedPatients = "EMPL_ROLE_LAB_FOR_HOSPITALIZED";
            public const string PatientCare = "EMPL_ROLE_PATIENT_CARE";
            public const string PatientTransfers = "EMPL_ROLE_PATIENT_TRANSFERS";
            public const string Pharmacist = "EMPL_ROLE_PHARMACIST";
            public const string Receptionist = "EMPL_ROLE_RECEPTIONIST";
            /// <summary>
            /// Surgery, in emergency it is shown as trauma center.
            /// </summary>
            public const string Surgery = "EMPL_ROLE_SURGERY";
            /// <summary>
            /// Surgery nurse, in emergency it is shown as trauma stabilization.
            /// </summary>
            public const string SurgeryNurse = "EMPL_ROLE_SURGERY_NURSE";
        }
    }
}
