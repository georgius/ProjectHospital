using GLib;
using Lopital;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Kind of work for which the hospitalized patient waits.
    /// </summary>
    public enum PatientWork
    {
        NurseAdmission,
        // diagnosis, treatment and release by the assigned doctor, the patient waits only for one of them
        DoctorVisit,
        // from trauma center to another place, from ICU to HDU, from HDU to ward
        TransportToLowerCare,
        CollapseIdentification,
        CollapseResuscitation,
        CollapseBed,
        CollapseTransport,
        TraumaStabilization,
        // to radiology and back to bed
        ExaminationTransport
    }

    /// <summary>
    /// Order in which doctors and nurses serve hospitalized patients: by priority (code blue is the highest one), then by time in hospital, then random.
    /// </summary>
    /// <remarks>
    /// Each patient looks for employees in own update, so the order of updates would decide. Therefore every patient who waits for somebody makes a request
    /// in each attempt, and an employee is not taken by the patient when he/she can serve the request of another patient who is before him/her.
    /// Request expires when it is not repeated. Request which can not be satisfied for another reason (e.g. no equipment) does not block the others.
    /// Requests are not saved, they are made again in a while.
    /// </remarks>
    public static class PatientOrderHelper
    {
        // real time seconds (1 second = 0.4 game minute); the longest time between attempts of one patient is 2 seconds
        private const double ExpirationSeconds = 3d;

        // all patients in beds make an attempt in this time
        private const double ReadySeconds = 1d;

        private const double BlockedSeconds = 5d;

        private static readonly List<Request> m_requests = new List<Request>();

        /// <summary>
        /// The patient waits for an employee (or place). Called in every attempt, also when nobody is free.
        /// </summary>
        /// <param name="canServe">Checks whether the entity can be taken for the patient now. It is called for any employee or place.</param>
        public static void Add(Entity patient, PatientWork work, Func<Entity, bool> canServe)
        {
            double now = PatientOrderHelper.GetNow();

            m_requests.RemoveAll(r => PatientOrderHelper.IsExpired(r, now));

            Request request = PatientOrderHelper.Find(patient, work);

            if (request == null)
            {
                request = new Request() { Patient = patient, Work = work, Created = now };
                m_requests.Add(request);
            }

            request.Repeated = now;
            request.CanServe = canServe;
        }

        /// <summary>
        /// Checks whether the request is old enough, so other patients had time to make their requests too. Not used for collapsed patients, they can not wait.
        /// </summary>
        public static bool IsReady(Entity patient, PatientWork work)
        {
            Request request = PatientOrderHelper.Find(patient, work);

            return (request != null) && ((PatientOrderHelper.GetNow() - request.Created) >= ReadySeconds);
        }

        /// <summary>
        /// Checks whether the employee (or place) is needed by another patient who is before this one.
        /// </summary>
        /// <param name="patient"><c>null</c> for work less important than all requests.</param>
        public static bool IsNeededByOther(Entity patient, Entity employee)
        {
            double now = PatientOrderHelper.GetNow();

            return m_requests.Any(r => (r.Patient != patient)
                && (!PatientOrderHelper.IsExpired(r, now))
                && (r.BlockedUntil <= now)
                && ((patient == null) || (PatientOrderHelper.Compare(r.Patient, patient) < 0))
                && r.CanServe(employee));
        }

        /// <summary>
        /// The attempt failed. When it was not because of missing employees, the request does not block other patients for a while.
        /// </summary>
        /// <param name="candidates">Employees who can be taken, <c>null</c> when the employee was free.</param>
        public static void SetFailed(Entity patient, PatientWork work, IEnumerable<Entity> candidates = null)
        {
            Request request = PatientOrderHelper.Find(patient, work);

            if ((request != null)
                && ((candidates == null)
                    || candidates.Any(c => (c != null) && request.CanServe(c) && (!PatientOrderHelper.IsNeededByOther(patient, c)))))
            {
                request.BlockedUntil = PatientOrderHelper.GetNow() + BlockedSeconds;
            }
        }

        /// <summary>
        /// The employee is coming, the patient does not wait anymore.
        /// </summary>
        public static void Remove(Entity patient, PatientWork work)
        {
            m_requests.RemoveAll(r => (r.Patient == patient) && (r.Work == work));
        }

        /// <summary>
        /// Remembers the time of arrival to the hospital, called in every update of the patient who already came.
        /// </summary>
        /// <remarks>
        /// <see cref="BehaviorPatientStateData.m_fVisitTime"/> is the planned hour of the visit (less than 24), the game uses it only before the arrival
        /// and sets it again for returning patient. After the arrival it keeps hours since the start of the game, which are always more than 24.
        /// </remarks>
        public static void UpdateArrival(BehaviorPatient patient)
        {
            switch (patient.m_state.m_patientState)
            {
                case PatientState.Spawned:
                case PatientState.SpawnedFromDisabledInsurance:
                case PatientState.ReservingAmbulance:
                case PatientState.Left:
                    return;
            }

            if (patient.m_state.m_fVisitTime >= 24f)
            {
                return;
            }

            float hour = DayTime.Instance.GetDayTimeHours();
            float today = (DayTime.Instance.GetDay() + 1) * 24f;
            float arrival = today + patient.m_state.m_fVisitTime - ((patient.m_state.m_fVisitTime > hour) ? 24f : 0f);

            // patient in a saved game can be in the hospital for more days, the whole time is not known
            float hospitalized = today + hour - DayTime.Instance.RealTimeSecondsToIngameTimeHours(patient.GetComponent<HospitalizationComponent>().m_state.m_elapsedHospitalizationTime);

            patient.m_state.m_fVisitTime = Math.Max(24f, patient.GetComponent<HospitalizationComponent>().IsHospitalized() ? Math.Min(arrival, hospitalized) : arrival);
        }

        /// <summary>
        /// Gets description for the log.
        /// </summary>
        public static string Describe(Entity patient)
        {
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            float hours = ((DayTime.Instance.GetDay() + 1) * 24f) + DayTime.Instance.GetDayTimeHours() - behaviorPatient.m_state.m_fVisitTime;
            int priority = PatientOrderHelper.GetPriority(behaviorPatient);

            return $"priority {((priority == int.MaxValue) ? "code blue" : ((SymptomHazard)priority).ToString())}, {hours.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} hours in hospital";
        }

        /// <summary>
        /// Negative when the first patient is served before the second one.
        /// </summary>
        private static int Compare(Entity patient1, Entity patient2)
        {
            BehaviorPatient behaviorPatient1 = patient1.GetComponent<BehaviorPatient>();
            BehaviorPatient behaviorPatient2 = patient2.GetComponent<BehaviorPatient>();

            int result = PatientOrderHelper.GetPriority(behaviorPatient2).CompareTo(PatientOrderHelper.GetPriority(behaviorPatient1));

            if (result == 0)
            {
                result = behaviorPatient1.m_state.m_fVisitTime.CompareTo(behaviorPatient2.m_state.m_fVisitTime);
            }

            if (result == 0)
            {
                // must be the same in every comparison, otherwise both patients could wait for each other
                result = PatientOrderHelper.GetRandom(patient1).CompareTo(PatientOrderHelper.GetRandom(patient2));
            }

            return (result == 0) ? patient1.GetEntityID().CompareTo(patient2.GetEntityID()) : result;
        }

        /// <summary>
        /// The higher one of the set priority and the most dangerous known symptom. The set priority is not updated in hospital
        /// and patients brought by ambulance have none.
        /// </summary>
        public static int GetPriority(BehaviorPatient patient)
        {
            if (patient.GetComponent<HospitalizationComponent>().m_state.m_dead)
            {
                // transport to morgue, living patients are first
                return int.MinValue;
            }

            if (patient.m_state.m_codeBlue)
            {
                return int.MaxValue;
            }

            // unknown priority is the same as low priority
            return Math.Max((int)SymptomHazard.Low, Math.Max((int)patient.m_state.m_priority, (int)patient.GetWorstKnownHazard()));
        }

        private static uint GetRandom(Entity patient)
        {
            unchecked
            {
                uint value = (patient.GetEntityID() ^ (uint)DayTime.Instance.GetDay()) * 2654435761u;
                value ^= value >> 15;
                value *= 2246822519u;
                return value ^ (value >> 13);
            }
        }

        private static Request Find(Entity patient, PatientWork work)
        {
            return m_requests.Find(r => (r.Patient == patient) && (r.Work == work));
        }

        private static bool IsExpired(Request request, double now)
        {
            // time is lower after loading of another game
            return (request.Repeated > now) || ((now - request.Repeated) > ExpirationSeconds);
        }

        private static double GetNow()
        {
            return (DayTime.Instance.GetDay() * 24d + DayTime.Instance.GetDayTimeHours()) * DayTime.Instance.IngameTimeHoursToRealTimeSeconds(1f);
        }

        private sealed class Request
        {
            public Entity Patient;
            public PatientWork Work;
            public Func<Entity, bool> CanServe;
            public double Created;
            public double Repeated;
            public double BlockedUntil;
        }
    }
}
