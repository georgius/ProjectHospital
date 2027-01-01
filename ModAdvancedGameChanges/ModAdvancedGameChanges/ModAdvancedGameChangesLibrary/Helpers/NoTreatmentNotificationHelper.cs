using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Notification that the hospitalized patient controlled by the hospital can not be treated. The patient stays in bed and the player can decide:
    /// make the treatment available, or send the patient to another hospital (button in the character panel, opened by the button of the popup).
    /// Replaces the vanilla notification, which says that the patient is getting ready to leave and is shown more times for the same reason.
    /// </summary>
    public static class NoTreatmentNotificationHelper
    {
        /// <summary>
        /// Shows the notification for the treatment of the main symptom of the diagnosed patient, when it was not shown yet.
        /// </summary>
        public static void Notify(BehaviorPatient patient)
        {
            GameDBTreatment treatment = patient.m_state.m_medicalCondition?.m_diagnosedMedicalCondition.Entry?.GetMainSymptom()?.Treatments?.FirstOrDefault()?.Entry;

            if (treatment != null)
            {
                // changed by NotificationManagerPatch
                NotificationManager.GetInstance().AddMessage(
                    patient.m_entity, Notifications.Vanilla.NOTIF_NO_TREATMENT, StringTable.GetInstance().GetLocalizedText(treatment.DatabaseID.ToString(), new string[0]),
                    string.Empty, string.Empty, 0, 0, 0, 0, null, null);
            }
        }

        /// <summary>
        /// Checks whether the vanilla notification has to be replaced for the patient.
        /// </summary>
        public static bool IsReplaced(Entity patient)
        {
            BehaviorPatient behaviorPatient = patient?.GetComponent<BehaviorPatient>();

            return (behaviorPatient != null)
                && patient.GetComponent<HospitalizationComponent>().IsHospitalized()
                && (behaviorPatient.GetControlMode() == PatientControlMode.AI);
        }

        /// <summary>
        /// Checks whether the notification should be shown: once for each treatment, and again after the next collapse.
        /// </summary>
        public static bool ShouldShow(Entity patient, string treatment)
        {
            uint id = patient.GetEntityID();
            string text = $"{treatment}, {patient.GetComponent<BehaviorPatient>().m_state.m_collapseCount}";
            float hours = (DayTime.Instance.GetDay() * 24f) + DayTime.Instance.GetDayTimeHours();
            Shown shown;

            // time is lower after loading of a saved game
            if ((!NoTreatmentNotificationHelper.m_shown.TryGetValue(id, out shown)) || (shown.LastHours > hours))
            {
                shown = new Shown();
                NoTreatmentNotificationHelper.m_shown[id] = shown;
            }

            shown.LastHours = hours;

            if (shown.Texts.Contains(text))
            {
                return false;
            }

            shown.Texts.Add(text);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, treatment '{treatment}' is not available, collapse count {patient.GetComponent<BehaviorPatient>().m_state.m_collapseCount}");

            return true;
        }

        private sealed class Shown
        {
            public float LastHours;
            public readonly List<string> Texts = new List<string>();
        }

        // by entity ID, not saved
        private static readonly Dictionary<uint, Shown> m_shown = new Dictionary<uint, Shown>();
    }
}
