using GLib;
using Lopital;
using ModAdvancedGameChanges.Lopital;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Collapse of clinic patients. The time to collapse starts when the patient comes to reception or waiting room (whatever is first),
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

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.m_entity.Name}, collapsing, collapse count {patient.m_state.m_collapseCount}, survives {patient.m_state.m_willSurviveCollapse}");

            return true;
        }
    }
}
