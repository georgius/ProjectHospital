using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureComponent))]
    public static class ProcedureComponentPatch
    {
        /// <summary>
        /// Gets examinations which can be planned for the medical condition (available or with busy staff or equipment).
        /// Availability has to be updated before (<see cref="ProcedureComponent.UpdateAllExaminationsForMedicalCondition"/>).
        /// Only examinations of possible diagnoses of the department are used, clinic patient is sent to other department
        /// when there are none (<see cref="NextDepartmentHelper"/>). Hospitalized patient stays, so all possible diagnoses are used then.
        /// </summary>
        public static List<GameDBExamination> GetSelectableExaminations(ProcedureComponent procedureComponent, MedicalCondition medicalCondition, Department department)
        {
            bool hospitalized = procedureComponent.m_entity.GetComponent<HospitalizationComponent>().IsHospitalized();
            ProcedureQueue procedureQueue = procedureComponent.m_state.m_procedureQueue;
            Entity doctor = procedureComponent.m_entity.GetComponent<BehaviorPatient>().m_state.m_doctor.GetEntity();

            var possibleExaminations = medicalCondition.m_possibleDiagnoses
                .Where(pd => pd.m_diagnosis.Entry.DepartmentRef.Entry == department.GetDepartmentType())
                .SelectMany(pd => pd.m_diagnosis.Entry.Examinations.Select(ex => ex.Entry))
                .ToList();

            List<GameDBExamination> selectableExaminations = procedureComponent.m_examinationAvailability.m_keys
                // clinic patients can have examinations done by lab specialists only in radiology
                .Where(e => hospitalized || (!RadiologyHelper.IsLabSpecialistExamination(e)) || RadiologyHelper.IsRadiologyExamination(e))
                // clinic patients are examined only in the office of their doctor, vanilla checks equipment of the whole department
                .Where(e => hospitalized || RadiologyHelper.IsRadiologyExamination(e) || (!NextDepartmentHelper.IsEquipmentMissing(e, doctor)))
                // check alternative examinations
                // like USG and FAST
                .Where(e => ((e.AlternativeExaminationRef == null)
                    || (!procedureQueue.HasPlannedExamination(e.AlternativeExaminationRef.Entry)
                        && (!procedureQueue.HasFinishedExamination(e.AlternativeExaminationRef.Entry) || procedureQueue.HadSurgery()))))
                // check availability
                .Where(e => ((procedureComponent.m_examinationAvailability[e] == ProcedureSceneAvailability.AVAILABLE)
                    || (procedureComponent.m_examinationAvailability[e] == ProcedureSceneAvailability.STAFF_BUSY)
                    || (procedureComponent.m_examinationAvailability[e] == ProcedureSceneAvailability.EQUIPMENT_BUSY)))
                .ToList();

            List<GameDBExamination> departmentExaminations = selectableExaminations.Where(e => possibleExaminations.Contains(e)).ToList();

            return (hospitalized && (departmentExaminations.Count == 0)) ? selectableExaminations : departmentExaminations;
        }

        /// <summary>
        /// Vanilla looks for lab specialists working in the examination room, but they work in the radiology on-call room.
        /// Availability of radiology examinations of clinic patients is replaced with <see cref="RadiologyHelper.CanPerformExamination(GameDBExamination)"/>.
        /// Availability of examinations with lab test (clinic and hospitalized patients) depends on medical laboratories, see <see cref="UpdateLabTestsAvailability"/>.
        /// Differential diagnosis is not available for clinic patients when the level of clinic employees is limited.
        /// Hospitalized patients controlled by the player can have examinations of another doctor, see <see cref="HospitalizedPatientExaminationHelper.UpdateAvailability"/>.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.UpdateAllExaminationsForMedicalCondition))]
        public static void UpdateAllExaminationsForMedicalConditionPostfix(ProcedureComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            BehaviorPatient patient = __instance.m_entity.GetComponent<BehaviorPatient>();
            HospitalizationComponent hospitalizationComponent = __instance.m_entity.GetComponent<HospitalizationComponent>();

            if ((patient == null) || hospitalizationComponent.m_state.m_dead)
            {
                return;
            }

            ProcedureComponentPatch.UpdateLabTestsAvailability(__instance, patient);

            if (hospitalizationComponent.IsHospitalized())
            {
                HospitalizedPatientExaminationHelper.UpdateAvailability(__instance);
                return;
            }

            GameDBExamination differentialDiagnosis = Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.DifferentialDiagnosis);

            if (ViewSettingsPatch.m_limitClinicEmployeesLevel[SettingsManager.Instance.m_viewSettings].m_value
                && __instance.m_examinationAvailability.m_keys.Contains(differentialDiagnosis))
            {
                __instance.m_examinationAvailability.Put(differentialDiagnosis, ProcedureSceneAvailability.NOT_AVAILABLE_DEPARTMENT);
            }

            foreach (GameDBExamination examination in __instance.m_examinationAvailability.m_keys.Where(RadiologyHelper.IsRadiologyExamination).ToList())
            {
                // vanilla reasons not related to radiology are kept
                if ((__instance.m_examinationAvailability[examination] != ProcedureSceneAvailability.NOT_AVAILABLE_DEPARTMENT)
                    && (__instance.m_examinationAvailability[examination] != ProcedureSceneAvailability.PATIENT_CAN_NOT_TALK)
                    && RadiologyHelper.CanDoctorPrescribe(patient, examination))
                {
                    __instance.m_examinationAvailability.Put(examination,
                        RadiologyHelper.CanPerformExamination(examination) ? ProcedureSceneAvailability.AVAILABLE : ProcedureSceneAvailability.NO_ROOM);
                }
            }
        }

        /// <summary>
        /// Vanilla refuses examinations with lab test when the department of the patient can not have its own laboratory.
        /// All lab tests are done in medical laboratories: the examination is available when they can do the test and the sample can be taken.
        /// </summary>
        private static void UpdateLabTestsAvailability(ProcedureComponent procedureComponent, BehaviorPatient patient)
        {
            Department department = patient.m_state.m_department.GetEntity();

            if (department == null)
            {
                return;
            }

            // other vanilla reasons (closed department, doctor can not prescribe, patient can not talk) are kept
            foreach (GameDBExamination examination in procedureComponent.m_examinationAvailability.m_keys
                .Where(e => (procedureComponent.m_examinationAvailability[e] == ProcedureSceneAvailability.NOT_AVAILABLE_DEPARTMENT)
                    && (e.Procedure.DetachedDepartmentRef == null)
                    && (LaboratoryHelper.GetLabTest(e) != null)
                    && department.GetDepartmentType().CanHaveAnyRoom(e.Procedure.RequiredRoomTags))
                .ToList())
            {
                procedureComponent.m_examinationAvailability.Put(examination, LaboratoryHelper.CanPerformLabTest(LaboratoryHelper.GetLabTest(examination))
                    ? procedureComponent.GetProcedureAvailabilty(examination.Procedure, procedureComponent.m_entity, department, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ANY)
                    : ProcedureSceneAvailability.NO_ROOM);
            }
        }

        /// <summary>
        /// Clinic patient waiting for radiology can be hospitalized (e.g. after collapse). Hospitalized patients use vanilla search of lab specialists,
        /// planned examinations which can not be started would block their diagnosis.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.CancelImpossibleProcedures))]
        public static void CancelImpossibleProceduresPostfix(HospitalizationLevel hospitalizationLevel, ProcedureComponent __instance)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || ((hospitalizationLevel == HospitalizationLevel.NONE) && (!__instance.m_entity.GetComponent<HospitalizationComponent>().IsHospitalized())))
            {
                return;
            }

            ProcedureQueue procedureQueue = __instance.m_state.m_procedureQueue;
            Department radiology = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));

            foreach (GameDBExamination examination in procedureQueue.m_plannedExaminationStates
                .Select(pes => pes.m_examination.Entry)
                .Where(RadiologyHelper.IsRadiologyExamination)
                .ToList())
            {
                if ((radiology == null) || (!ProcedureScene.IsProcedureAvailable(__instance.GetProcedureAvailabilty(
                    examination.Procedure, __instance.m_entity, radiology, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.IGNORE))))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, hospitalized, cancelled examination {examination.DatabaseID}");

                    procedureQueue.RemovePlannedExamination(examination);
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.Update))]
        public static bool UpdatePrefix(ProcedureComponent __instance, out RadiologyReportHelper.FinishedExamination __state)
        {
            // finished examination is removed in Update
            __state = ViewSettingsPatch.m_enabled ? RadiologyReportHelper.GetFinishedExamination(__instance) : null;

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.Update))]
        public static void UpdatePostfix(ProcedureComponent __instance, RadiologyReportHelper.FinishedExamination __state)
        {
            // hospitalized patient is taken back to the waiting room before the report
            if ((__state != null) && (!HospitalizedPatientRadiologyCallHelper.KeepLabSpecialist(__instance.m_entity, __state)))
            {
                RadiologyReportHelper.StartReport(__instance.m_entity, __state);
            }
        }

        // vanilla plans treatments of hospitalized patients at any time, wherever the doctor is

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.PlanAllTreatments))]
        public static bool PlanAllTreatmentsPrefix(ProcedureComponent __instance, out List<PlannedTreatmentState> __state)
        {
            __state = null;

            if (ViewSettingsPatch.m_enabled && HospitalizedPatientTreatmentHelper.IsPlanningBlocked(__instance.m_entity.GetComponent<BehaviorPatient>()))
            {
                __state = new List<PlannedTreatmentState>(__instance.m_state.m_procedureQueue.m_plannedTreatmentStates);
            }

            // allow original method to run, callers need its result
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.PlanAllTreatments))]
        public static void PlanAllTreatmentsPostfix(ProcedureComponent __instance, List<PlannedTreatmentState> __state)
        {
            if (__state != null)
            {
                // the doctor is not with the patient
                HospitalizedPatientTreatmentHelper.RestorePlanned(__instance.m_state.m_procedureQueue.m_plannedTreatmentStates, __state);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.SelectExaminationForMedicalCondition))]
        public static bool SelectExaminationForMedicalConditionPrefix(MedicalCondition medicalCondition, Department department, Room room, bool byPriority, ProcedureComponent __instance, ref GameDBExamination __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = null;

            // vanilla updates only a few examinations at once, the others could have availability from other department
            __instance.UpdateAllExaminationsForMedicalCondition(medicalCondition, int.MaxValue, false);
            if (medicalCondition.m_possibleDiagnoses.Count == 0)
            {
                if (medicalCondition.GetNumberOfUncoveredSymptoms() > 0)
                {
                    __instance.m_entity.LogWarning("Invalid symptoms, they don't match any diagnosis!");
                }

                return false;
            }

            List<GameDBExamination> examinations = ProcedureComponentPatch.GetSelectableExaminations(__instance, medicalCondition, department);

            __result = (byPriority ? examinations.OrderByDescending(e => e.Procedure.Priority).ToList() : examinations)
                // order by availability
                .OrderBy(e => __instance.m_examinationAvailability[e])
                // take first
                .FirstOrDefault();

            // if __result is still null, then no examination is available

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity?.Name ?? "NULL"}, select examination for medical condition {medicalCondition?.m_gameDBMedicalCondition.Entry.DatabaseID.ToString() ?? "NULL"}, by priority {byPriority}, selected {__result?.DatabaseID.ToString() ?? "NULL"}");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.StartProcedure))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Department), typeof(AccessRights), typeof(EquipmentListRules) })]
        public static bool StartProcedurePrefix1(GameDBProcedure procedure, Entity mainCharacter, Department department, AccessRights accessRights, EquipmentListRules equipmentListRules, ProcedureComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, starting procedure {procedure.DatabaseID}, script {procedure.ProcedureScript}");

            ProcedureScript procedureScript = LopitalEntityFactory.InstantiateProcedureScript(procedure);
            procedureScript.Init(200U);

            ProcedureScene procedureScene = ProcedureSceneFactory.CreateProcedureScene(procedure, mainCharacter, department, null, accessRights, ProcedureSceneType.INSTANTIATION, equipmentListRules, StaffSelectionRules.IGNORE);
            procedureScript.m_stateData.m_procedureScene = procedureScene;
            __instance.m_state.m_currentProcedureScript = procedureScript;
            __instance.m_state.m_currentProcedureScript.GetEntity().m_stateData.m_procedure = procedure;
            procedureScript.Activate();

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.StartProcedure))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Department), typeof(Room), typeof(AccessRights), typeof(EquipmentListRules) })]
        public static bool StartProcedurePrefix2(GameDBProcedure procedure, Entity patient, Department department, Room room, AccessRights accessRights, EquipmentListRules equipmentListRules, ProcedureComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient?.Name ?? "NULL"}, starting procedure {procedure.DatabaseID}, script {procedure.ProcedureScript}");

            ProcedureScript procedureScript = LopitalEntityFactory.InstantiateProcedureScript(procedure);
            procedureScript.Init(200U);

            ProcedureScene procedureScene = ProcedureSceneFactory.CreateProcedureScene(procedure, patient, department, room, accessRights, ProcedureSceneType.INSTANTIATION, equipmentListRules, StaffSelectionRules.IGNORE);
            procedureScript.m_stateData.m_procedureScene = procedureScene;
            __instance.m_state.m_currentProcedureScript = procedureScript;
            __instance.m_state.m_currentProcedureScript.GetEntity().m_stateData.m_procedure = procedure;
            procedureScript.Activate();

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureComponent), nameof(ProcedureComponent.StartProcedure))]
        [HarmonyPatch(new Type[] { typeof(GameDBProcedure), typeof(Entity), typeof(Entity), typeof(Entity), typeof(Entity), typeof(AccessRights), typeof(EquipmentListRules) })]
        public static bool StartProcedurePrefix3(GameDBProcedure procedure, Entity patient, Entity doctor, Entity nurse, Entity labSpecialist, AccessRights accessRights, EquipmentListRules equipmentListRules, ProcedureComponent __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient?.Name ?? "NULL"}, starting procedure {procedure.DatabaseID}, script {procedure.ProcedureScript}");

            ProcedureScript procedureScript = LopitalEntityFactory.InstantiateProcedureScript(procedure);
            procedureScript.Init(200U);

            ProcedureScene procedureScene = ProcedureSceneFactory.CreateProcedureScene(procedure, patient, doctor, nurse, labSpecialist, accessRights, null, ProcedureSceneType.INSTANTIATION, equipmentListRules);
            procedureScript.m_stateData.m_procedureScene = procedureScene;
            __instance.m_state.m_currentProcedureScript = procedureScript;
            __instance.m_state.m_currentProcedureScript.GetEntity().m_stateData.m_procedure = procedure;
            procedureScript.Activate();

            return false;
        }
    }
}
