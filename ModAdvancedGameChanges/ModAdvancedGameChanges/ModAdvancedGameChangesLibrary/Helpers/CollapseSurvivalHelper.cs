using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Survival of a collapse of the hospitalized patient. It is decided at the end of the help (stabilization in trauma center, resuscitation in bed),
    /// so the employees who really helped and the time until the help matter. Vanilla decides it at the start of the collapse.
    /// </summary>
    /// <remarks>
    /// Base chance depends on the order of medium and high collapse of the patient, low collapse is always survived and is not counted (vanilla).
    /// </remarks>
    public static class CollapseSurvivalHelper
    {
        /// <summary>
        /// Replaces the vanilla table of the patient by tweakables. Used for clinic patients, their collapse is vanilla.
        /// </summary>
        public static void ApplyTweakables(BehaviorPatient patient)
        {
            for (int i = 0; i < patient.COLLAPSE_SURVIVAL.Length; i++)
            {
                patient.COLLAPSE_SURVIVAL[i] = Tweakable.Mod.CollapseSurvivalPercent(i + 1);
            }
        }

        /// <summary>
        /// Checks whether the collapse is counted and can kill the patient.
        /// </summary>
        public static bool IsCritical(GameDBProcedure collapseProcedure)
        {
            return (collapseProcedure == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseMedium))
                || (collapseProcedure == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh));
        }

        /// <summary>
        /// Ends the collapse and decides whether the patient survives. The caller changes the state of the patient,
        /// the dead one has to be in <see cref="HospitalizationState.CollapsingInBed"/> (see <see cref="Update"/>).
        /// </summary>
        /// <param name="employees">Employees who helped, <c>null</c> items are ignored.</param>
        /// <param name="decreasePercent">Percents lost by waiting for the help.</param>
        /// <returns><c>true</c> when the patient survives.</returns>
        public static bool EndCollapse(Entity patient, IEnumerable<Entity> employees, float decreasePercent)
        {
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            GameDBProcedure procedure = behaviorPatient.m_state.m_collapseProcedure.Entry;
            List<Entity> doctors = employees.Where(e => e?.GetComponent<BehaviorDoctor>() != null).ToList();
            bool survives = true;

            if (CollapseSurvivalHelper.IsCritical(procedure) && (!behaviorPatient.m_state.m_fromLevelImmortal))
            {
                // the current collapse is already counted
                int order = Mathf.Max(1, behaviorPatient.m_state.m_criticalCollapseCount);
                int basePercent = Tweakable.Mod.CollapseSurvivalPercent(order);
                int bonusPercent = doctors.Any(d => d.GetComponent<EmployeeComponent>().HasSkill(Skills.Vanilla.SKILL_DOC_SPEC_ANESTHESIOLOGY))
                    ? Tweakable.Vanilla.CollapseAnesthesiologistPercentBoost() : 0;

                // waiting lowers the chance also when the bonus is more than enough
                float percent = Mathf.Clamp(Mathf.Min(100f, basePercent + bonusPercent) - decreasePercent, 0f, 100f);
                float random = UnityEngine.Random.Range(0f, 100f);

                // random value can be exactly 100
                survives = (percent >= 100f) || (random < percent);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {procedure.DatabaseID}, critical collapse {order.ToString(CultureInfo.InvariantCulture)}, base {basePercent.ToString(CultureInfo.InvariantCulture)} %, anesthesiologist {bonusPercent.ToString(CultureInfo.InvariantCulture)} %, waiting -{decreasePercent.ToString("0.0", CultureInfo.InvariantCulture)} %, chance {percent.ToString("0.0", CultureInfo.InvariantCulture)} %, random {random.ToString("0.0", CultureInfo.InvariantCulture)}, survives {survives}");
            }
            else
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, {procedure.DatabaseID}, always survives");
            }

            behaviorPatient.m_state.m_collapseProcedure = null;
            behaviorPatient.m_state.m_willSurviveCollapse = survives;
            behaviorPatient.m_state.m_waitingForPlayer = false;

            if (survives)
            {
                foreach (Entity doctor in doctors)
                {
                    doctor.GetComponent<BehaviorDoctor>().m_state.m_todaysStatistics.m_savedCollapses++;
                }
            }
            else
            {
                behaviorPatient.TriggerDeath();
            }

            return survives;
        }

        /// <summary>
        /// The patient who did not survive the collapse dies. Vanilla does it in the state in bed, but there the patient could be released before.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            BehaviorPatient patient = hospitalization.m_entity.GetComponent<BehaviorPatient>();

            if ((!patient.m_state.m_deathTriggered)
                || hospitalization.m_state.m_dead
                || (hospitalization.m_state.m_hospitalizationState != HospitalizationState.CollapsingInBed)
                || (patient.m_state.m_collapseProcedure != null)
                // vanilla rescue running in a saved game
                || hospitalization.m_entity.GetComponent<ProcedureComponent>().IsBusy())
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, died after collapse in {hospitalization.m_state.m_hospitalizationTreatment.Entry?.DatabaseID.ToString() ?? "NULL"}");

            hospitalization.m_state.m_traumaStabilization = false;
            hospitalization.m_state.m_icuStabilization = false;

            // arrival time, see ObservationHelper.UpdateStay
            hospitalization.m_state.m_dayDead = 0;

            hospitalization.StopMonitoring();
            MethodAccessHelper.CallMethod(hospitalization, "CheckBedCabinet", true);
            hospitalization.m_entity.GetComponent<WalkComponent>().GetReadyToLeaveBed();
            hospitalization.Die();
        }
    }
}
