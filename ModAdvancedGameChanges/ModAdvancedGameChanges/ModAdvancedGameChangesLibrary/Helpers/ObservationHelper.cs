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
    /// Next steps after observation are not changed, vanilla code is used. Only the maximum time in observation room is added.
    /// </summary>
    public static class ObservationHelper
    {
        private const float VanillaBlockedPatientLimitHours = 0.5f;
        private const float TreatmentCheckIntervalHours = 0.5f;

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
        /// Counts the time since the patient arrived to the bed in observation room or trauma center. When the maximum time is over,
        /// the patient is transferred to another hospital (running examination or treatment is finished before).
        /// Treated patients stay until they are cured (in trauma center until a bed is free, see <see cref="TraumaCenterHelper"/>). Patients controlled by player stay, the player decides.
        /// </summary>
        public static void UpdateStay(HospitalizationComponent hospitalization, float deltaTime)
        {
            HospitalizationComponentPersistentData state = hospitalization.m_state;
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if (state.m_dead)
            {
                // the field contains the day of death
                return;
            }

            if (patient.m_state.m_deathTriggered && (state.m_dayDead != 0) && ObservationHelper.IsBlocked(state.m_hospitalizationState))
            {
                // vanilla does not check it in these states
                MethodAccessHelper.CallMethod(hospitalization, "CheckBedCabinet", true);
                hospitalization.m_entity.GetComponent<WalkComponent>().GetReadyToLeaveBed();
                state.m_dayDead = 0;
                hospitalization.Die();
                return;
            }

            // m_dayDead is saved and vanilla uses it only for dead patients, so it keeps the arrival time in minutes (0 - not arrived).
            // m_elapsedHospitalizationTime can not be used, vanilla resets it and does not count it during transport.
            // It starts again in a new place (HospitalizationComponentPatch.SetHospitalizedPrefix).
            bool isTraumaCenter = TraumaStabilizationHelper.IsInTraumaCenter(hospitalization);

            if (patient.m_state.m_deathTriggered || ((!isTraumaCenter) && (state.m_hospitalizationTreatment.Entry != ObservationHelper.GetObservation())))
            {
                state.m_dayDead = 0;
                return;
            }

            int now = (DayTime.Instance.GetDay() * 24 * 60) + (int)(DayTime.Instance.GetDayTimeHours() * 60f);

            if (state.m_dayDead == 0)
            {
                if (state.m_hospitalizationState != HospitalizationState.InBed)
                {
                    // still on the way
                    return;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, arrived to {(isTraumaCenter ? "trauma center" : "observation room")}");

                state.m_dayDead = now;
            }

            if (!isTraumaCenter)
            {
                ObservationHelper.UpdateBlockedPatient(hospitalization, deltaTime);
            }

            if (patient.m_state.m_sentAway || patient.m_state.m_sentHome
                || (patient.GetControlMode() != PatientControlMode.AI)
                || (isTraumaCenter ? TraumaCenterHelper.IsTreated(hospitalization) : ObservationHelper.IsBeingCured(hospitalization))
                // has own maximum time, see CollapseTransportHelper
                || CollapseHelper.IsCollapsedWithoutHelp(hospitalization)
                || ((now - state.m_dayDead) < (isTraumaCenter ? Tweakable.Mod.TraumaCenterMaximumStayMinutes() : Tweakable.Mod.ObservationMaximumStayMinutes())))
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, {now - state.m_dayDead} minutes in {(isTraumaCenter ? "trauma center" : "observation room")}, maximum time is over, transferring to another hospital");

            NotificationManager.GetInstance().AddMessage(patient.m_entity, isTraumaCenter ? Notifications.Mod.AGC_NOTIF_TRAUMA_CENTER_TIME_OVER : Notifications.Mod.AGC_NOTIF_OBSERVATION_TIME_OVER, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

            // vanilla calls the ambulance
            patient.m_state.m_sentAway = true;
        }

        /// <summary>
        /// Gets the time in hours after which vanilla transfers the hospitalized patient without diagnosis, treatment or working ward to another hospital.
        /// In observation room it is replaced by the maximum time, see <see cref="UpdateStay"/>.
        /// </summary>
        public static float GetBlockedPatientLimitHours(HospitalizationComponent hospitalization)
        {
            // patient who did not arrive to bed in observation room has no arrival time, vanilla limit is needed
            return (hospitalization.m_state.m_hospitalizationTreatment.Entry == ObservationHelper.GetObservation())
                && (!hospitalization.m_state.m_dead)
                && (hospitalization.m_state.m_dayDead != 0)
                ? float.MaxValue : ObservationHelper.VanillaBlockedPatientLimitHours;
        }

        /// <summary>
        /// Vanilla expects that the patient is in these states only for a short time: there is no collapse, no new check of treatment
        /// and the time of hospitalization does not run. The patient is not returned to the state in bed,
        /// because each new blocking shows a popup which pauses the game.
        /// </summary>
        private static void UpdateBlockedPatient(HospitalizationComponent hospitalization, float deltaTime)
        {
            HospitalizationComponentPersistentData state = hospitalization.m_state;
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if ((!ObservationHelper.IsBlocked(state.m_hospitalizationState)) || patient.m_state.m_sentAway || patient.m_state.m_sentHome)
            {
                return;
            }

            if (patient.m_state.m_collapseSymptom != null)
            {
                patient.SetupCollapseProcedure(false);
            }
            if ((patient.m_state.m_collapseProcedure != null) && patient.CanCollapse() && hospitalization.TryToCollapseInBed())
            {
                return;
            }

            if (state.m_hospitalizationState == HospitalizationState.BlockedByNoTreatment)
            {
                float interval = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(ObservationHelper.TreatmentCheckIntervalHours);

                if ((int)(state.m_timeInState / interval) != (int)((state.m_timeInState + deltaTime) / interval))
                {
                    // vanilla returns the patient to the doctor when the treatment is available
                    hospitalization.m_entity.GetComponent<ProcedureComponent>().GetAllTreatmentsForMedicalCondition(patient.m_state.m_medicalCondition, TreatmentPlanningMode.SEQUENCE);
                }
            }
            else if ((state.m_hospitalizationState == HospitalizationState.NoHospitalization) && ObservationHelper.IsBeingCured(hospitalization))
            {
                // there is no ward, the patient is cured in observation room
                state.m_elapsedHospitalizationTime += deltaTime;

                if (hospitalization.IsHospitalizationOver())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, cured in observation room, no working ward");
                }
            }
        }

        private static bool IsBlocked(HospitalizationState state)
        {
            return (state == HospitalizationState.BlockedByAmbiguousResults)
                || (state == HospitalizationState.BlockedByNoTreatment)
                || (state == HospitalizationState.NoHospitalization);
        }

        /// <summary>
        /// Checks whether the treatment of the main symptom started or is finished.
        /// </summary>
        private static bool IsBeingCured(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if (hospitalization.m_state.m_hospitalizationState != HospitalizationState.NoHospitalization)
            {
                return patient.MainSymptomTreated();
            }

            // nothing more is done without ward, so the patient with other planned procedures or high hazard would stay forever
            ProcedureQueue procedureQueue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            return patient.HasBeenTreated()
                && (procedureQueue.m_plannedTreatmentStates.Count == 0)
                && (procedureQueue.m_plannedExaminationStates.Count == 0);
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
