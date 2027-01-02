using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Collapse of patients. Hospitalized patient collapses in bed at once, without staff (see <see cref="CollapseInBed"/>).
    /// Clinic patients: the time to collapse starts when the patient comes to reception or waiting room (whatever is first),
    /// vanilla starts it when the patient is spawned at the edge of the map. The collapse itself (free place, staff, bed) is vanilla.
    /// </summary>
    public static class CollapseHelper
    {
        /// <summary>
        /// Value of <see cref="Symptom.m_collapseTriggerTimeHours"/> of a symptom, which can lead to collapse, but its time is not running
        /// (same value as in vanilla <see cref="MedicalCondition.DisableCollapseTimers"/>). It is saved with the symptom.
        /// </summary>
        private const float NotRunning = -1f;

        /// <summary>
        /// Stops the time to collapse until the patient comes to reception or waiting room.
        /// Collapse prepared before (e.g. while the patient was at home) is cancelled.
        /// </summary>
        public static void StopTimers(BehaviorPatient patient)
        {
            patient.m_state.m_medicalCondition.DisableCollapseTimers();
            patient.m_state.m_collapseSymptom = null;
            patient.m_state.m_collapseProcedure = null;
        }

        /// <summary>
        /// Starts the time to collapse, when it is not running yet.
        /// </summary>
        public static void StartTimers(BehaviorPatient patient)
        {
            MedicalCondition medicalCondition = patient.m_state.m_medicalCondition;

            foreach (Symptom symptom in medicalCondition.m_symptoms)
            {
                GameDBSymptom entry = symptom.m_symptom.Entry;

                if ((entry.RiskOfCollapseEndHours <= 0f) || (symptom.m_collapseTriggerTimeHours != CollapseHelper.NotRunning))
                {
                    continue;
                }

                // the time is counted from the appearance of the symptom, symptom which did not appear yet starts from zero
                float symptomHours = Mathf.Max(0f, (medicalCondition.m_ageDays - symptom.m_spawnTimeDays) * 24f);
                float hoursToCollapse = UnityEngine.Random.Range(entry.RiskOfCollapseStartHours, entry.RiskOfCollapseEndHours) * Tweakable.Vanilla.CollapseTimePercent() / 100f;

                symptom.m_collapseTriggerTimeHours = symptomHours + hoursToCollapse;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, symptom {entry.DatabaseID}, spawned {symptom.m_spawned}, active {symptom.m_active}, collapse in {hoursToCollapse} hours");
            }
        }

        /// <summary>
        /// Starts collapse of the patient waiting in reception or waiting room, when the time is over and there is free place and staff.
        /// Otherwise it is tried again in next update.
        /// </summary>
        /// <returns><c>true</c> when the patient collapses.</returns>
        public static bool TryToCollapse(BehaviorPatient patient)
        {
            CollapseHelper.StartTimers(patient);

            if (((patient.m_state.m_collapseSymptom == null) && (patient.m_state.m_collapseProcedure == null))
                || patient.m_state.m_deathTriggered
                || patient.m_state.m_sentHome
                || (patient.GetDepartment() == null)
                || patient.GetComponent<WalkComponent>().IsBusy()
                || patient.GetComponent<ProcedureComponent>().IsBusy()
                || (!patient.CanCollapse()))
            {
                return false;
            }

            // same order as in vanilla: SetupCollapseProcedure prepares the procedure for the symptom, TryToCollapse reserves staff and place
            if ((patient.m_state.m_collapseProcedure == null) && (!patient.SetupCollapseProcedure(true)))
            {
                return false;
            }

            if (!patient.TryToCollapse())
            {
                return false;
            }

            // the patient does not wait anymore, other patients in the queue can be called
            patient.FreeWaitingRoom();
            CollapseHelper.StartCodeBlue(patient);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, collapsing, collapse count {patient.m_state.m_collapseCount}, survives {patient.m_state.m_willSurviveCollapse}");

            return true;
        }

        /// <summary>
        /// Prepares collapse of the hospitalized patient by the marked symptom. Same as vanilla <see cref="BehaviorPatient.SetupCollapseProcedure"/>
        /// without place to collapse, but nobody has to be free for the rescue.
        /// </summary>
        /// <returns><c>true</c> when the collapse is prepared.</returns>
        public static bool SetupCollapseInBed(BehaviorPatient patient)
        {
            if (patient.m_state.m_fromLevelNoCollapse || (patient.m_state.m_collapseSymptom == null))
            {
                return false;
            }

            GameDBSymptom markedSymptom = patient.m_state.m_collapseSymptom.Entry;
            GameDBSymptom symptom = patient.m_state.m_medicalCondition.GetTopCollapseSymptom(markedSymptom);

            if (symptom.CollapseProcedureRef == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, error: symptom {symptom.DatabaseID} has no collapse procedure");
                return false;
            }

            // vanilla checks the marked symptom, but the real collapse can be caused by a worse one
            if (CollapseSurvivalHelper.IsCritical(symptom.CollapseProcedureRef.Entry))
            {
                patient.m_state.m_criticalCollapseCount++;
            }

            // decided at the end of the help, see CollapseSurvivalHelper.EndCollapse
            patient.m_state.m_willSurviveCollapse = true;
            patient.m_state.m_watchingNurse = null;
            MethodAccessHelper.CallMethod(patient, "ActivateOrAddCollapseSymptom", symptom);

            // vanilla shows the reason of the collapse at once, here somebody has to identify it (see CollapseIdentificationHelper)
            Symptom reason = patient.m_state.m_medicalCondition.m_symptoms.LastOrDefault(s => s.m_fromCollapse && (s.m_symptom.Entry == symptom));

            if ((reason != null)
                && (symptom.CollapseProcedureRef.Entry == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh)))
            {
                // the game does not activate a symptom which was already treated, so repeated heart failure would end at once
                reason.m_active = true;
            }

            if ((reason != null) && reason.m_active)
            {
                reason.m_hidden = true;
            }

            patient.m_state.m_collapseProcedure = symptom.CollapseProcedureRef.Entry;
            patient.m_state.m_medicalCondition.UpdatePossibleDiagnoses(patient.m_entity, true);
            patient.m_state.m_collapseSymptom = null;

            return true;
        }

        /// <summary>
        /// Starts the collapse of the hospitalized patient before the next step (examination, treatment, visit of the doctor) is selected.
        /// Vanilla checks the collapse only after 15 seconds in bed, but the next planned step starts sooner, so the collapse would wait
        /// until all planned examinations and treatments are finished. The running one is finished first.
        /// </summary>
        /// <param name="isStarted"><c>false</c> when the patient outside of the room has to return to bed first.</param>
        /// <returns><c>true</c> when the next step must not be selected.</returns>
        public static bool TryToCollapseBeforeNextStep(HospitalizationComponent hospitalization, out bool isStarted)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            isStarted = false;

            if (((patient.m_state.m_collapseSymptom == null) && (patient.m_state.m_collapseProcedure == null))
                || patient.m_state.m_fromLevelNoCollapse
                || patient.m_state.m_deathTriggered
                || patient.m_state.m_sentAway
                || patient.m_state.m_sentHome
                || hospitalization.m_state.m_dead
                || (!patient.CanCollapse()))
            {
                return false;
            }

            if (hospitalization.m_state.m_oustideRoom)
            {
                return true;
            }

            if ((hospitalization.m_state.m_hospitalizationState != HospitalizationState.InBed) || (!hospitalization.IsInOwnBed()))
            {
                return false;
            }

            if (patient.GetComponent<WalkComponent>().IsBusy() || patient.GetComponent<ProcedureComponent>().IsBusy())
            {
                // tried again in the next update
                isStarted = true;
                return true;
            }

            if (patient.m_state.m_collapseSymptom != null)
            {
                patient.SetupCollapseProcedure(false);
            }

            if (patient.m_state.m_collapseProcedure == null)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, collapse goes before the next step, planned examinations {patient.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates.Count}");

            isStarted = hospitalization.TryToCollapseInBed();
            return isStarted;
        }

        /// <summary>
        /// The hospitalized patient collapses in bed. Same as vanilla <see cref="HospitalizationComponent.TryToCollapseInBed"/>, but no staff is reserved
        /// and the rescue (<see cref="ProcedureScriptCollapse"/>) is not started, only the reason is identified (<see cref="CollapseIdentificationHelper"/>)
        /// and the patient is transported after low and medium collapse (<see cref="CollapseTransportHelper"/>) or resuscitated in bed after high collapse
        /// (<see cref="CollapseResuscitationHelper"/>). Until then the patient stays collapsed, see <see cref="IsCollapsedWithoutHelp"/>.
        /// </summary>
        public static void CollapseInBed(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();
            GameDBTreatment treatment = hospitalization.m_state.m_hospitalizationTreatment.Entry;

            // examination or treatment waiting for its start
            hospitalization.m_entity.GetComponent<ProcedureComponent>().CancelReservation();
            hospitalization.m_state.m_procedureReservationStatus = ProcedureReservationStatus.NONE;

            hospitalization.m_entity.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Collapse, 5f);

            string notification = Notifications.Vanilla.NOTIF_PATIENT_COLLAPSING;

            if (patient.m_state.m_bookmarked)
            {
                notification = Notifications.Vanilla.NOTIF_FAVORITE_PATIENT_COLLAPSING;
            }
            else if ((treatment == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationHighPriority))
                || (treatment == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationIntensiveCare))
                || (treatment == Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationTrauma)))
            {
                notification = Notifications.Vanilla.NOTIF_MONITORED_PATIENT_COLLAPSING;
            }

            NotificationManager.GetInstance().AddMessage(hospitalization.m_entity, notification, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

            if (treatment != Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.HospitalizationNormal))
            {
                hospitalization.m_entity.GetComponent<SoundSourceComponent>().PlaySoundEvent(Sounds.Vanilla.CollapsingPatient, SoundEventCategory.SFX, 1f, 0f, true, false);
            }

            Department department = patient.GetDepartment();

            if (department != null)
            {
                department.m_departmentPersistentData.m_todaysStatistics.m_hospitalizationCollapsed++;
            }

            patient.m_state.m_collapseCount++;
            CollapseHelper.StartCodeBlue(patient);
            hospitalization.SwitchState(HospitalizationState.CollapsingInBed);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, collapsed in bed, {patient.m_state.m_collapseProcedure.Entry.DatabaseID}, collapse count {patient.m_state.m_collapseCount}, critical collapse count {patient.m_state.m_criticalCollapseCount}");
        }

        /// <summary>
        /// Collapsed patient gets code blue (also when controlled by the player), the highest priority everywhere where patients are ordered.
        /// </summary>
        /// <remarks>
        /// The button of the player sets priority <see cref="SymptomHazard.Positive"/> together with code blue. Here it is <see cref="SymptomHazard.High"/>,
        /// so <see cref="UpdateCodeBlue"/> does not end code blue set by the player. Code blue is always compared before the priority.
        /// </remarks>
        private static void StartCodeBlue(BehaviorPatient patient)
        {
            if (patient.m_state.m_codeBlue)
            {
                return;
            }

            patient.m_state.m_codeBlue = true;
            patient.m_state.m_priority = SymptomHazard.High;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, collapsed, code blue started");
        }

        /// <summary>
        /// Ends code blue of the collapsed patient, when the collapse is over, the main symptom is treated and no known symptom has high hazard.
        /// Code blue means high hazard for the game, the patient would stay in places for patients in danger.
        /// </summary>
        public static void UpdateCodeBlue(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if ((!patient.m_state.m_codeBlue)
                || (patient.m_state.m_priority != SymptomHazard.High)
                || (patient.m_state.m_collapseCount == 0)
                || (patient.m_state.m_collapseProcedure != null)
                || (!hospitalization.IsHospitalized())
                // vanilla ignores code blue here
                || (!patient.HasBeenTreated()))
            {
                return;
            }

            patient.m_state.m_codeBlue = false;

            SymptomHazard hazard = patient.GetWorstKnownHazard();
            patient.m_state.m_priority = (hazard == SymptomHazard.Unknown) ? SymptomHazard.Low : hazard;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, treated after collapse, code blue ended, priority {patient.m_state.m_priority}");
        }

        /// <summary>
        /// Checks whether the patient lies collapsed in bed and nobody rescues him/her. The collapse procedure is kept (and saved) as the mark,
        /// vanilla script clears it at its end. The game clears it also when no symptom of high hazard is active, then the patient recovers.
        /// </summary>
        public static bool IsCollapsedWithoutHelp(HospitalizationComponent hospitalization)
        {
            return (hospitalization.m_state.m_hospitalizationState == HospitalizationState.CollapsingInBed)
                && (hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_collapseProcedure != null)
                // rescue already running in a saved game
                && (!hospitalization.m_entity.GetComponent<ProcedureComponent>().IsBusy());
        }
    }
}
