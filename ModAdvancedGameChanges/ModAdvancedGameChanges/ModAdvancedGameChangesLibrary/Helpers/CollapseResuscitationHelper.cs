using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Resuscitation of the hospitalized patient after high collapse (heart failure) in the bed where he/she lies (<see cref="ProcedureScriptCollapseResuscitation"/>).
    /// It is done by free medical employees of the whole hospital: as the first one doctors are preferred, then nurses, then lab specialists, then the closest one.
    /// The first one starts alone, the second one is called too, when somebody is free. The second one is the closest one, the profession does not matter.
    /// </summary>
    /// <remarks>
    /// The time since the collapse is <see cref="HospitalizationComponentPersistentData.m_timeInState"/>: the patient is in the same state until the end of the resuscitation.
    /// </remarks>
    public static class CollapseResuscitationHelper
    {
        public static void Update(HospitalizationComponent hospitalization, float deltaTime)
        {
            float time = hospitalization.m_state.m_timeInState;
            Entity patient = hospitalization.m_entity;
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();

            // search of the way is slow, once in a second is enough
            if (((int)time == (int)(time + deltaTime))
                || (!CollapseResuscitationHelper.IsNeeded(hospitalization))
                || NurseAdmissionHelper.IsLeaving(behaviorPatient)
                || (CollapseIdentificationHelper.GetHiddenReason(patient) != null))
            {
                return;
            }

            ProcedureScriptCollapseResuscitation script = CollapseResuscitationHelper.GetRunningScripts().FirstOrDefault(s => s.GetPatient() == patient);

            if ((script != null) && (!script.IsSecondEmployeeNeeded()))
            {
                PatientOrderHelper.Remove(patient, PatientWork.CollapseResuscitation);
                return;
            }

            if (CollapseResuscitationHelper.TryToCall(hospitalization, script) || (script != null))
            {
                return;
            }

            if (time >= DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.CollapseTransportMaximumWaitMinutes() / 60f))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, no resuscitation in {Tweakable.Mod.CollapseTransportMaximumWaitMinutes().ToString(CultureInfo.InvariantCulture)} minutes, free defibrillator {CollapseResuscitationHelper.FindDefibrillator(patient, null) != null}");

                CollapseTransportHelper.TakeToAnotherHospital(hospitalization);
            }
        }

        /// <summary>
        /// The reason of the collapse was just identified. Employees are called in the next second, until then the employee who identified the reason
        /// must not be taken by a patient who is after this one.
        /// </summary>
        public static void Prepare(HospitalizationComponent hospitalization)
        {
            if (CollapseResuscitationHelper.IsNeeded(hospitalization))
            {
                PatientOrderHelper.Add(hospitalization.m_entity, PatientWork.CollapseResuscitation, e => CollapseResuscitationHelper.IsAvailable(e));
            }
        }

        /// <summary>
        /// Checks whether the patient lies collapsed in bed because of heart failure.
        /// </summary>
        public static bool IsNeeded(HospitalizationComponent hospitalization)
        {
            return CollapseHelper.IsCollapsedWithoutHelp(hospitalization)
                && CollapseResuscitationHelper.IsHighCollapse(hospitalization.m_entity.GetComponent<BehaviorPatient>())
                && (hospitalization.m_state.m_bed.GetEntity() != null);
        }

        public static bool IsHighCollapse(BehaviorPatient patient)
        {
            return (patient.m_state.m_collapseProcedure != null)
                && (patient.m_state.m_collapseProcedure.Entry == Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CollapseHigh));
        }

        /// <summary>
        /// Finds the closest free defibrillator in the room of the patient.
        /// </summary>
        /// <param name="owner">Script which can already own it, can be <c>null</c>.</param>
        public static TileObject FindDefibrillator(Entity patient, Entity owner)
        {
            WalkComponent walkComponent = patient.GetComponent<WalkComponent>();
            Room room = MapScriptInterface.Instance.GetRoomAt(walkComponent);

            return (room == null)
                ? null
                : MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                    patient, owner, walkComponent.GetCurrentTile(), room, Tags.Vanilla.Defibrillator, AccessRights.STAFF, false, null, false);
        }

        /// <summary>
        /// Gets the resuscitation in which the employee helps as the second one, otherwise <c>null</c>.
        /// </summary>
        public static ProcedureScriptCollapseResuscitation GetSecondEmployeeScript(Entity employee)
        {
            return CollapseResuscitationHelper.GetRunningScripts().FirstOrDefault(s => s.GetSecondEmployee() == employee);
        }

        /// <summary>
        /// The defibrillation is the treatment of heart failure, recorded as finished in the same way as after the vanilla script.
        /// </summary>
        public static void FinishTreatment(Entity patient)
        {
            BehaviorPatient behaviorPatient = patient.GetComponent<BehaviorPatient>();
            ProcedureComponent procedureComponent = patient.GetComponent<ProcedureComponent>();
            ProcedureQueue queue = procedureComponent.m_state.m_procedureQueue;
            GameDBTreatment treatment = Database.Instance.GetEntry<GameDBTreatment>(Treatments.Vanilla.Defibrillation);

            // suppresses the symptom
            queue.InsertPlannedTreatmentToFront(treatment);
            procedureComponent.SwitchToNextTreatment(0);

            TreatmentState treatmentState = queue.m_activeTreatmentStates.LastOrDefault(t => t.m_treatment.Entry == treatment);

            if (treatmentState != null)
            {
                queue.m_activeTreatmentStates.Remove(treatmentState);
                queue.m_finishedTreatmentStates.Add(treatmentState);
            }

            Department department = behaviorPatient.GetDepartment();

            if (department != null)
            {
                department.m_departmentPersistentData.m_todaysStatistics.m_treatments++;
            }
        }

        private static bool TryToCall(HospitalizationComponent hospitalization, ProcedureScriptCollapseResuscitation script)
        {
            Entity patient = hospitalization.m_entity;
            Department department = patient.GetComponent<BehaviorPatient>().GetDepartment();
            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.CollapseResuscitation);

            if ((department == null) || (procedure == null))
            {
                return false;
            }

            if (CollapseOutsideBedHelper.IsOutsideBed(hospitalization))
            {
                // not supported yet, ambulance comes after the maximum time
                PatientOrderHelper.Remove(patient, PatientWork.CollapseResuscitation);
                return false;
            }

            PatientOrderHelper.Add(patient, PatientWork.CollapseResuscitation, e => CollapseResuscitationHelper.IsAvailable(e));

            TileObject defibrillator = (script == null) ? CollapseResuscitationHelper.FindDefibrillator(patient, null) : null;

            if ((script == null) && (defibrillator == null))
            {
                // employees can help other patients
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseResuscitation);
                return false;
            }

            // the second one has to come in time, so only the distance matters
            Func<Entity, int> getOrder = null;

            if (script == null)
            {
                getOrder = e => CollapseResuscitationHelper.GetOrder(e);
            }

            Entity employee = CollapseIdentificationHelper.FindClosestEmployee(
                patient, hospitalization.m_state.m_bed.GetEntity(), e => CollapseResuscitationHelper.IsAvailable(e), getOrder);

            if (employee == null)
            {
                PatientOrderHelper.SetFailed(patient, PatientWork.CollapseResuscitation, Hospital.Instance.m_characters);
                return false;
            }

            if (script != null)
            {
                script.AddSecondEmployee(employee);
                PatientOrderHelper.Remove(patient, PatientWork.CollapseResuscitation);
                return true;
            }

            ProcedureComponent procedureComponent = employee.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, employee, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            ProcedureScriptCollapseResuscitation newScript = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptCollapseResuscitation;

            if (newScript == null)
            {
                return false;
            }

            newScript.Reserve(patient, defibrillator);

            // the second one is called at once too
            CollapseResuscitationHelper.TryToCall(hospitalization, newScript);

            return true;
        }

        /// <summary>
        /// Same employees as for the identification of the reason, also a lab specialist who is returning from it.
        /// </summary>
        private static bool IsAvailable(Entity employee)
        {
            return CollapseIdentificationHelper.IsAvailable(employee, true);
        }

        private static int GetOrder(Entity employee)
        {
            return (employee.GetComponent<BehaviorDoctor>() != null) ? 0 : ((employee.GetComponent<BehaviorNurse>() != null) ? 1 : 2);
        }

        private static IEnumerable<ProcedureScriptCollapseResuscitation> GetRunningScripts()
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptCollapseResuscitation>()
                .Where(s => !s.IsIdle());
        }
    }
}
