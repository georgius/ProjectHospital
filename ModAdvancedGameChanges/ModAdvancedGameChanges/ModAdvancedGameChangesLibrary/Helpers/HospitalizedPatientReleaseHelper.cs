using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// End of hospitalization of treated patients controlled by the hospital: some time after the treatment of the main symptom the assigned doctor
    /// comes to the bed, talks with the patient and writes the decision at a computer (<see cref="ProcedureScriptDoctorRelease"/>).
    /// The patient from observation and ward is released, the patient from HDU is moved to ward and the patient from ICU to HDU.
    /// </summary>
    /// <remarks>
    /// Replaces the vanilla release after the time prescribed by the type of hospitalization. Nobody is released from trauma center, see <see cref="TraumaCenterHelper"/>.
    /// The time of the treatment is saved in <see cref="TreatmentState.m_durationHours"/>, which the game never reads:
    /// negative value = game minutes since the start of the game.
    /// </remarks>
    public static class HospitalizedPatientReleaseHelper
    {
        /// <summary>
        /// Remembers when the main symptom was treated.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            if ((!hospitalization.IsHospitalized()) || hospitalization.m_state.m_dead)
            {
                return;
            }

            if ((hospitalization.m_state.m_hospitalizationState == HospitalizationState.WaitingForBed)
                && HospitalizedPatientReleaseHelper.IsMovingToLowerCare(hospitalization))
            {
                // the time in the new place starts after the transport
                hospitalization.m_state.m_elapsedHospitalizationTime = 0f;
            }

            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();

            if (procedureComponent.IsBusy() || (hospitalization.m_state.m_hospitalizationState == HospitalizationState.BeingTreated))
            {
                // the treatment is active from its start
                return;
            }

            TreatmentState treatment = HospitalizedPatientReleaseHelper.GetMainSymptomTreatment(hospitalization);

            if ((treatment != null) && (treatment.m_durationHours >= 0f))
            {
                treatment.m_durationHours = -HospitalizedPatientReleaseHelper.GetCurrentMinutes();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, main symptom treated by {treatment.m_treatment.Entry.DatabaseID}, doctor checks the patient after {Tweakable.Mod.HospitalizationCheckMinutes()} minutes");
            }

            if ((hospitalization.m_state.m_hospitalizationState == HospitalizationState.NoHospitalization)
                && HospitalizedPatientReleaseHelper.IsReleasedByDoctor(hospitalization))
            {
                // saved game: the patient waits for a ward which is not needed
                hospitalization.SwitchState(HospitalizationState.InBed);
            }
        }

        /// <summary>
        /// Checks whether the patient is treated, nothing more is planned and the doctor decides about the end of hospitalization.
        /// Vanilla release and search for another department are not used for such patient.
        /// </summary>
        public static bool IsReleasedByDoctor(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = hospitalization.m_entity.GetComponent<ProcedureComponent>();
            GameDBTreatment place = hospitalization.m_state.m_hospitalizationTreatment.Entry;

            if ((place == null)
                || hospitalization.m_state.m_dead
                || (patient.GetControlMode() != PatientControlMode.AI)
                || NurseAdmissionHelper.IsLeaving(patient)
                // main symptom is treated and there is no known symptom with high hazard
                || (!patient.HasBeenTreated())
                || (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                // place of hospitalization planned for a treatment which is already done does not matter
                || procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Any(p => p.m_treatment.Entry.TreatmentType != TreatmentType.HOSPITALIZATION))
            {
                return false;
            }

            if (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationObservation))
            {
                // vanilla: patient after surgery goes to ward
                return !procedureComponent.DidPatientHaveSurgery();
            }

            if (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationIntensiveCare))
            {
                // vanilla transfers the patient to another hospital when the department does not work
                return HospitalizedPatientReleaseHelper.GetDepartmentAfterIntensiveCare(patient) != null;
            }

            return (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationNormal))
                || (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationHighPriority));
        }

        /// <summary>
        /// Selects the step of the patient who needs no diagnosis and no new treatment.
        /// </summary>
        /// <returns>Step constants of <see cref="HospitalizedPatientDiagnosisHelper"/>.</returns>
        public static int SelectStep(HospitalizationComponent hospitalization)
        {
            if (TraumaCenterHelper.IsManaged(hospitalization))
            {
                return TraumaCenterHelper.SelectStep(hospitalization);
            }

            if (hospitalization.m_state.m_oustideRoom || (!HospitalizedPatientReleaseHelper.IsReleasedByDoctor(hospitalization)))
            {
                return HospitalizedPatientDiagnosisHelper.StepContinue;
            }

            // the rest of vanilla method is skipped, visitors come to treated patients
            MethodAccessHelper.CallMethod(hospitalization, "CheckVisitor");

            return ((!NurseAdmissionHelper.IsNeeded(hospitalization))
                    && HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization)
                    && HospitalizedPatientReleaseHelper.IsTimeOver(hospitalization)
                    && HospitalizedPatientReleaseHelper.HasFreePlace(hospitalization)
                    && HospitalizedPatientReleaseHelper.TryToStart(hospitalization))
                ? HospitalizedPatientDiagnosisHelper.StepStarted
                : HospitalizedPatientDiagnosisHelper.StepWait;
        }

        /// <summary>
        /// Checks whether any doctor is with the patient (or going there), or writes the decision.
        /// </summary>
        public static bool IsRunning(Entity patient)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptDoctorRelease>()
                .Any(r => (!r.IsIdle()) && (r.GetPatient() == patient));
        }

        /// <summary>
        /// The doctor finished the check. The patient can go to pharmacy, which starts a procedure, so it is solved after the update
        /// of procedure scripts in the same frame by <see cref="CompletePlanned"/> (not saved).
        /// </summary>
        public static void PlanCompletion(Entity patient)
        {
            HospitalizedPatientReleaseHelper.m_checkedPatients.Add(patient);
        }

        /// <summary>
        /// Releases or moves checked patients, called after procedure manager updated all procedure scripts.
        /// </summary>
        public static void CompletePlanned()
        {
            if (HospitalizedPatientReleaseHelper.m_checkedPatients.Count == 0)
            {
                return;
            }

            List<Entity> patients = new List<Entity>(HospitalizedPatientReleaseHelper.m_checkedPatients);
            HospitalizedPatientReleaseHelper.m_checkedPatients.Clear();

            foreach (Entity patient in patients)
            {
                HospitalizedPatientReleaseHelper.Complete(patient.GetComponent<HospitalizationComponent>());
            }
        }

        /// <summary>
        /// Checks whether the patient lying in ICU waits for HDU (observation for diagnoses of emergency), or the patient lying in HDU waits for ward.
        /// </summary>
        public static bool IsMovingToLowerCare(HospitalizationComponent hospitalization)
        {
            GameDBTreatment place = hospitalization.m_state.m_hospitalizationTreatment.Entry;
            GameDBTreatment highPriority = HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationHighPriority);
            GameDBTreatment previousPlace = null;

            if ((place != null)
                && ((place == highPriority) || (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationObservation))))
            {
                previousPlace = HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationIntensiveCare);
            }
            else if ((place != null) && (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationNormal)))
            {
                previousPlace = highPriority;
            }

            GameDBRoomType roomType = MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>())?.m_roomPersistentData.m_roomType.Entry;

            // trauma center has the same tag as HDU
            return (previousPlace != null) && (roomType != null)
                && (!HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationTrauma).Procedure.RequiredRoomTags.Any(t => roomType.HasTag(t)))
                && previousPlace.Procedure.RequiredRoomTags.Any(t => roomType.HasTag(t));
        }

        /// <summary>
        /// Finds a nurse for the transport of the patient from ICU to HDU or from HDU to ward, or of the dead patient in pathology, <c>null</c> when nobody is available
        /// or the patient is transported for another reason. Vanilla does not find nurses in nurse stations (see <see cref="OnCallRoomHelper"/>).
        /// </summary>
        public static Entity FindTransportNurse(Entity patient)
        {
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();
            Department department = patient.GetComponent<BehaviorPatient>()?.GetDepartment();

            if ((hospitalization == null) || (department == null)
                || ((!hospitalization.m_state.m_dead) && (!HospitalizedPatientReleaseHelper.IsMovingToLowerCare(hospitalization))))
            {
                return null;
            }

            PatientOrderHelper.Add(patient, PatientWork.TransportToLowerCare,
                n => NurseAdmissionHelper.IsFromDepartment(n, department) && NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers));

            if (!PatientOrderHelper.IsReady(patient, PatientWork.TransportToLowerCare))
            {
                return null;
            }

            return department.m_departmentPersistentData.m_nurses
                .Select(n => n.GetEntity())
                .FirstOrDefault(n => NurseAdmissionHelper.IsAvailable(n, EmployeeRoles.Vanilla.PatientTransfers) && (!PatientOrderHelper.IsNeededByOther(patient, n)));
        }

        private static void Complete(HospitalizationComponent hospitalization)
        {
            if (hospitalization.m_state.m_oustideRoom
                || (!HospitalizedPatientDiagnosisHelper.CanBeVisited(hospitalization))
                || (!HospitalizedPatientReleaseHelper.IsReleasedByDoctor(hospitalization)))
            {
                // something changed in the last moment, the patient is checked again when it is still possible
                return;
            }

            Entity patient = hospitalization.m_entity;
            GameDBTreatment nextPlace = HospitalizedPatientReleaseHelper.GetNextPlace(hospitalization);

            patient.GetComponent<SpeechComponent>().HideBubble();
            patient.GetComponent<ProcedureComponent>().CancelPlannedHospitalizations();

            if (nextPlace == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, released from {hospitalization.m_state.m_hospitalizationTreatment.Entry.DatabaseID}");

                // the same as in vanilla IsHospitalizationOver
                MethodAccessHelper.CallMethod(hospitalization, "SendHome");
                hospitalization.StopMonitoring();
                hospitalization.SwitchState(HospitalizationState.Leaving);
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, moving from {hospitalization.m_state.m_hospitalizationTreatment.Entry.DatabaseID} to {nextPlace.DatabaseID}");

            // the same as in vanilla CheckHospitalizationPlace, which would select the place by hazard
            patient.GetComponent<BehaviorPatient>().ChangeDepartment(HospitalizedPatientReleaseHelper.GetNextDepartment(hospitalization), false);
            hospitalization.StopMonitoring();
            hospitalization.SetHospitalized(nextPlace, null);
            hospitalization.m_state.m_elapsedHospitalizationTime = 0f;
            hospitalization.m_state.m_prescribedHospitalizationTime = nextPlace.DurationHours;

            hospitalization.SwitchState(
                (MethodAccessHelper.CallMethod<CheckForBedResult>(hospitalization, "CheckForBed") == CheckForBedResult.TRANSPORTED_TO_BED)
                    ? HospitalizationState.BeingTransportedBackToRoom
                    : HospitalizationState.WaitingForBed);
        }

        private static bool TryToStart(HospitalizationComponent hospitalization)
        {
            Entity doctor = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity();

            if ((doctor == null)
                || ((!HospitalizedPatientTreatmentHelper.IsOwnDeskFree(doctor))
                    && (WorkstationHelper.FindFreeMobileWorkstation(doctor, MapScriptInterface.Instance.GetRoomAt(hospitalization.m_entity.GetComponent<WalkComponent>())) == null)))
            {
                return false;
            }

            ProcedureScriptDoctorRelease script = HospitalizedPatientDiagnosisHelper.StartVisit(hospitalization, Procedures.Mod.DoctorRelease) as ProcedureScriptDoctorRelease;

            if (script == null)
            {
                return false;
            }

            script.Reserve(hospitalization.m_entity);
            return true;
        }

        /// <summary>
        /// Checks the time since the treatment and the time in the current place, so the patient from ICU does not go through HDU and ward at once.
        /// </summary>
        private static bool IsTimeOver(HospitalizationComponent hospitalization)
        {
            TreatmentState treatment = HospitalizedPatientReleaseHelper.GetMainSymptomTreatment(hospitalization);
            int minutes = Tweakable.Mod.HospitalizationCheckMinutes();

            return (treatment != null)
                && (treatment.m_durationHours < 0f)
                && ((HospitalizedPatientReleaseHelper.GetCurrentMinutes() + treatment.m_durationHours) >= minutes)
                && ((DayTime.Instance.RealTimeSecondsToIngameTimeHours(hospitalization.m_state.m_elapsedHospitalizationTime) * 60f) >= minutes);
        }

        /// <summary>
        /// Checks whether the patient can go home (from ward only in day shift, patients sleep at night; from observation any time) or a bed is free in the next place (any time).
        /// The patient stays in bed until then.
        /// </summary>
        private static bool HasFreePlace(HospitalizationComponent hospitalization)
        {
            GameDBTreatment nextPlace = HospitalizedPatientReleaseHelper.GetNextPlace(hospitalization);

            if (nextPlace == null)
            {
                return (DayTime.Instance.GetShift() == Shift.DAY)
                    || (hospitalization.m_state.m_hospitalizationTreatment.Entry == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationObservation));
            }

            WalkComponent walkComponent = hospitalization.m_entity.GetComponent<WalkComponent>();

            return MapScriptInterface.Instance.FindClosestFreeObjectWithTagsAndRoomTags(
                walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), HospitalizedPatientReleaseHelper.GetNextDepartment(hospitalization),
                new string[] { Tags.Vanilla.Hospitalization }, AccessRights.STAFF, nextPlace.Procedure.RequiredRoomTags) != null;
        }

        /// <summary>
        /// Gets the next place of the treated patient, <c>null</c> when he/she goes home.
        /// </summary>
        private static GameDBTreatment GetNextPlace(HospitalizationComponent hospitalization)
        {
            GameDBTreatment place = hospitalization.m_state.m_hospitalizationTreatment.Entry;
            GameDBTreatment highPriority = HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationHighPriority);

            if (place == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationIntensiveCare))
            {
                // emergency has no HDU, vanilla uses observation too
                return (HospitalizedPatientReleaseHelper.GetNextDepartment(hospitalization).GetDepartmentType().GetWardForTags(highPriority.Procedure.RequiredRoomTags) != null)
                    ? highPriority
                    : HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationObservation);
            }

            return (place == highPriority) ? HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationNormal) : null;
        }

        private static Department GetNextDepartment(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            return (hospitalization.m_state.m_hospitalizationTreatment.Entry == HospitalizedPatientReleaseHelper.GetTreatment(Treatments.Vanilla.HospitalizationIntensiveCare))
                ? HospitalizedPatientReleaseHelper.GetDepartmentAfterIntensiveCare(patient)
                : patient.GetDepartment();
        }

        private static Department GetDepartmentAfterIntensiveCare(BehaviorPatient patient)
        {
            Department department = MapScriptInterface.Instance.GetLeastBusyDepartmentOfType(patient.BelongsToDepartment());

            return ((department != null) && (!department.IsClosed()) && department.HasWorkingHospitalization()) ? department : null;
        }

        private static TreatmentState GetMainSymptomTreatment(HospitalizationComponent hospitalization)
        {
            GameDBSymptom mainSymptom = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_medicalCondition?.m_diagnosedMedicalCondition.Entry?.GetMainSymptom();

            if (mainSymptom?.Treatments == null)
            {
                return null;
            }

            ProcedureQueue queue = hospitalization.m_entity.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            return queue.m_activeTreatmentStates.Concat(queue.m_finishedTreatmentStates)
                .FirstOrDefault(ts => mainSymptom.Treatments.Any(t => t.Entry == ts.m_treatment.Entry));
        }

        // never 0
        private static float GetCurrentMinutes()
        {
            return (DayTime.Instance.GetDay() * 24 * 60) + (int)(DayTime.Instance.GetDayTimeHours() * 60f) + 1;
        }

        private static GameDBTreatment GetTreatment(string id)
        {
            return Database.Instance.GetEntry<GameDBTreatment>(id);
        }

        private static readonly List<Entity> m_checkedPatients = new List<Entity>();
    }
}
