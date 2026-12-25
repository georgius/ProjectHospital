using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Clinic patients in observation room of emergency. Patients who require hospitalization go there from every clinic,
    /// patients with a high priority (hazard) symptom go there after the first examination finished by a clinic doctor.
    /// Trauma center is only for patients brought by ambulance and collapsed patients.
    /// Next steps after observation are not changed, vanilla code is used.
    /// </summary>
    public static class ObservationHelper
    {
        /// <summary>
        /// Checks whether the patient in doctor's office has to go to observation room and sends him/her there.
        /// Patient who requires hospitalization goes home when observation is not working, or waits for a free bed in waiting room.
        /// </summary>
        /// <returns><c>true</c> when the patient left the doctor, <c>false</c> when the visit continues in the clinic.</returns>
        public static bool TryToLeaveClinic(BehaviorPatient patient)
        {
            if (ObservationHelper.IsWaitingForBed(patient))
            {
                if (!ObservationHelper.UpdateWaitingForBed(patient))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, no free bed in observation room, going to waiting room");

                    patient.GoToWaitingRoom();
                    patient.UnreserveEmployees(true, false, false, true, false, false);
                }

                return true;
            }

            if ((!ObservationHelper.HasConfirmedHighPriority(patient)) || (!ObservationHelper.IsAvailable()))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, high priority symptom confirmed by doctor, going to observation room");

            if (!ObservationHelper.Hospitalize(patient))
            {
                // the doctor is already released
                patient.GoToWaitingRoom();
            }

            return true;
        }

        /// <summary>
        /// Checks whether the clinic patient requires hospitalization. No doctor is needed, the patient waits only for a bed in observation room.
        /// </summary>
        public static bool IsWaitingForBed(BehaviorPatient patient)
        {
            return (patient.GetControlMode() == PatientControlMode.AI)
                && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (ObservationHelper.GetTreatmentWithHospitalization(patient) != null);
        }

        /// <summary>
        /// Sends the patient who requires hospitalization to observation room, or home without treatment when observation is not working.
        /// </summary>
        /// <returns><c>false</c> when the patient has to wait for a free bed.</returns>
        public static bool UpdateWaitingForBed(BehaviorPatient patient)
        {
            GameDBTreatment treatment = ObservationHelper.GetTreatmentWithHospitalization(patient);

            if (!ObservationHelper.IsWorking())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, treatment {treatment.DatabaseID} requires hospitalization, observation is not working, sending patient home");

                NotificationManager.GetInstance().AddMessage(patient.m_entity, Notifications.Vanilla.NOTIF_NO_TREATMENT,
                    StringTable.GetInstance().GetLocalizedText(treatment.DatabaseID.ToString(), new string[0]), string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                patient.SendHome();
                patient.Leave(false, false, false);

                return true;
            }

            if (!ObservationHelper.IsAvailable())
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, treatment {treatment.DatabaseID} requires hospitalization, going to observation room");

            if (!ObservationHelper.Hospitalize(patient))
            {
                patient.GoToWaitingRoom();
            }

            return true;
        }

        /// <summary>
        /// Checks whether observation has a free bed and staff.
        /// </summary>
        public static bool IsAvailable()
        {
            return ObservationHelper.IsWorking()
                && ProcedureScene.IsProcedureAvailable(ObservationHelper.GetEmergency().CanHospitalize(ObservationHelper.GetObservation().Procedure));
        }

        /// <summary>
        /// Moves the clinic patient to observation room. The bed has to be checked before by <see cref="IsAvailable"/>.
        /// </summary>
        public static bool Hospitalize(BehaviorPatient patient)
        {
            Department emergency = ObservationHelper.GetEmergency();
            GameDBTreatment observation = ObservationHelper.GetObservation();
            ProcedureQueue procedureQueue = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            patient.FreeWaitingRoom();
            patient.UnreserveEmployees(true, false, false, true, false, false);

            if (patient.m_state.m_department.GetEntity() != emergency)
            {
                patient.ChangeDepartment(emergency, false, false, HospitalizationLevel.NONE);
            }

            // vanilla methods
            if (MethodAccessHelper.CallMethod<bool>(patient, "ObservationCheck", true))
            {
                // vanilla adds it as the last one, but CheckHospitalization needs it before treatments planned by the clinic doctor
                procedureQueue.InsertPlannedTreatmentToFront(observation);

                if (MethodAccessHelper.CallMethod<bool>(patient, "CheckHospitalization"))
                {
                    return true;
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, hospitalization in observation room failed");

            patient.m_state.m_requestedHospitalizationTreatment = null;
            procedureQueue.RemovePlannedTreatment(observation);

            return false;
        }

        /// <summary>
        /// Checks whether hospitalization in emergency works (rooms, staff, stretchers) and the observation room is valid. Beds can be occupied.
        /// </summary>
        private static bool IsWorking()
        {
            Department emergency = ObservationHelper.GetEmergency();

            return (emergency != null)
                && (!emergency.IsClosed())
                && emergency.HasWorkingHospitalization()
                && (MapScriptInterface.Instance.FindValidRoomWithType(Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.ObservationRoom), emergency) != null);
        }

        /// <summary>
        /// Gets the treatment which requires hospitalization: not finished treatment of the main symptom, or any planned treatment.
        /// </summary>
        private static GameDBTreatment GetTreatmentWithHospitalization(BehaviorPatient patient)
        {
            GameDBMedicalCondition diagnosis = patient.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry;

            if (diagnosis == null)
            {
                return null;
            }

            GameDBTreatment treatment = diagnosis.GetMainSymptom().Treatments?.FirstOrDefault()?.Entry;

            if ((treatment?.HospitalizationTreatmentRef?.Entry != null) && (!patient.MainSymptomTreated()))
            {
                return treatment;
            }

            return patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates
                .Select(pts => pts.m_treatment.Entry)
                .FirstOrDefault(t => (t.TreatmentType == TreatmentType.HOSPITALIZATION) || (t.HospitalizationTreatmentRef?.Entry != null));
        }

        /// <summary>
        /// A symptom known only from reception is not enough, a clinic doctor has to finish at least one examination.
        /// Planned radiology examinations are finished before, they are not supported for hospitalized patients yet.
        /// </summary>
        private static bool HasConfirmedHighPriority(BehaviorPatient patient)
        {
            GameDBExamination reception = Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.Reception);
            ProcedureQueue procedureQueue = patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            return (patient.GetControlMode() == PatientControlMode.AI)
                && (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (patient.GetWorstKnownHazard() == SymptomHazard.High)
                && procedureQueue.m_finishedExaminations.Any(es => es.m_examination.Entry != reception)
                && (!procedureQueue.m_plannedExaminationStates.Any(pe => RadiologyHelper.IsRadiologyExamination(pe.m_examination.Entry)));
        }

        private static Department GetEmergency()
        {
            return MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency));
        }

        private static GameDBTreatment GetObservation()
        {
            return Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationObservation);
        }
    }
}
