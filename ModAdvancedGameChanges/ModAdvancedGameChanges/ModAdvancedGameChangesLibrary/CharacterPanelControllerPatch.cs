using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using ModAdvancedGameChanges.Lopital;
using UnityEngine.UI;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(CharacterPanelController))]
    public static class CharacterPanelControllerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelController), nameof(CharacterPanelController.OnDepartmentSelected))]
        public static bool OnDepartmentSelectedPrefix(int index, CharacterPanelController __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Department department = Hospital.Instance.m_departments[index];

            var characterHelper = new PrivateFieldAccessHelper<CharacterPanelController, EntityIDPointer<Entity>>("m_character", __instance);

            Entity entity = (characterHelper.Field != null) ? characterHelper.Field.GetEntity() : null;
            EmployeeComponent employeeComponent = entity?.GetComponent<EmployeeComponent>();
            BehaviorDoctor doctor = entity?.GetComponent<BehaviorDoctor>();
            BehaviorNurse nurse = entity?.GetComponent<BehaviorNurse>();
            BehaviorLabSpecialist labSpecialist = entity?.GetComponent<BehaviorLabSpecialist>();
            BehaviorJanitor janitor = entity?.GetComponent<BehaviorJanitor>();

            if (employeeComponent != null)
            {
                bool allowedSwitchDepartment = false;

                if (doctor != null)
                {
                    allowedSwitchDepartment |= (doctor.m_state.m_doctorState == DoctorState.AtHome);

                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.AdministrativeDepartment));
                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));
                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories));
                }
                else if (nurse != null)
                {
                    allowedSwitchDepartment |= (nurse.m_state.m_nurseState == NurseState.AtHome);

                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.AdministrativeDepartment));
                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Radiology));
                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.MedicalLaboratories));
                }
                else if (labSpecialist != null)
                {
                    allowedSwitchDepartment |= (labSpecialist.m_state.m_labSpecialistState == LabSpecialistState.AtHome);

                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Pathology));
                    allowedSwitchDepartment &= (department.m_departmentPersistentData.m_departmentType != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.IntensiveCareUnit));
                }
                else if (janitor != null)
                {
                    allowedSwitchDepartment |= (janitor.m_state.m_janitorState == BehaviorJanitorState.AtHome);
                }

                if (!allowedSwitchDepartment)
                {
                    // employee is doing something, we can't swith department

                    UISoundManager.sm_instance.PlaySoundEvent(Sounds.Vanilla.Forbidden, 1f);

                    __result = false;
                    return false;
                }
                else
                {
                    UISoundManager.sm_instance.PlaySoundEvent(Sounds.Vanilla.Beep, 1f);
                    employeeComponent.SwitchDepartment(department);
                    employeeComponent.m_state.m_homeRoom = null;

                    __result = true;
                    return false;
                }
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharacterPanelController), nameof(CharacterPanelController.Update))]
        public static void UpdatePostfix(CharacterPanelController __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            // the status of employee is given by behavior state (e.g. Training),
            // trainee exam runs in training state, so show it instead of training

            var characterHelper = new PrivateFieldAccessHelper<CharacterPanelController, EntityIDPointer<Entity>>("m_character", __instance);

            Entity entity = (characterHelper.Field != null) ? characterHelper.Field.GetEntity() : null;
            ProcedureComponent procedureComponent = entity?.GetComponent<ProcedureComponent>();
            ProcedureScriptTraineeExam traineeExam = (entity?.GetComponent<EmployeeComponent>() != null) ? TraineeExamHelper.GetActiveExam(entity) : null;
            ProcedureScriptTraineeConsultation consultation = (entity?.GetComponent<EmployeeComponent>() != null) ? TraineeConsultationHelper.GetConsultantConsultation(entity) : null;

            if (traineeExam != null)
            {
                // trainee in exam, also while fulfilling needs in exam break (need procedure takes trainee's procedure slot)
                __instance.m_status.GetComponent<Text>().text = traineeExam.GetStatusText();
            }
            else if (consultation != null)
            {
                // consultant controlled by consultation script (any staff type)
                __instance.m_status.GetComponent<Text>().text = consultation.GetConsultantStatusText();
            }
            else if ((entity?.GetComponent<EmployeeComponent>() != null) && (ReportHelper.GetReport(entity) != null))
            {
                // lab specialist or receptionist with report (radiology, pharmacy, registration), also while fulfilling critical needs before it (need procedure takes the procedure slot)
                __instance.m_status.GetComponent<Text>().text = ReportHelper.GetReport(entity).GetStatusText();
            }
            else if ((entity?.GetComponent<BehaviorLabSpecialist>() != null) && PharmacyHelper.IsFulfillingNeedsBetweenDrugs(entity))
            {
                // the served customer waits at the counter
                __instance.m_status.GetComponent<Text>().text = StringTable.GetInstance().GetLocalizedText(
                    Localizations.Mod.Scripts.PharmacyReport.AGC_EMPLOYEE_STATE_PHARMACY_NEEDS_BETWEEN_DRUGS, new string[0]);
            }
            else if ((entity?.GetComponent<EmployeeComponent>() != null)
                && (procedureComponent != null)
                && procedureComponent.IsBusy()
                && (procedureComponent.m_state.m_currentProcedureScript.GetEntity() is ProcedureScriptMod))
            {
                ProcedureScriptMod scriptMod = procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptMod;

                __instance.m_status.GetComponent<Text>().text = scriptMod.GetStatusText();
            }
            else if ((entity?.GetComponent<EmployeeComponent>() != null) && (CollapseResuscitationHelper.GetSecondEmployeeScript(entity) != null))
            {
                // employee controlled by the script of another one
                __instance.m_status.GetComponent<Text>().text = CollapseResuscitationHelper.GetSecondEmployeeScript(entity).GetStatusText(entity);
            }
            else if ((entity?.GetComponent<BehaviorNurse>() != null) && (TraumaStabilizationHelper.GetNurseScript(entity) != null))
            {
                // nurse controlled by the script of the doctor
                __instance.m_status.GetComponent<Text>().text = TraumaStabilizationHelper.GetNurseScript(entity).GetStatusText(entity);
            }
            else if ((entity?.GetComponent<BehaviorDoctor>() != null)
                && (TraineeExamHelper.IsChiefHeld(entity)
                    || ((entity.GetComponent<BehaviorDoctor>().m_state.m_doctorState == DoctorState.Training) && TraineeExamHelper.IsChiefWaitingForExam(entity))))
            {
                // chief held for exam committee (game shows performing procedure without name)
                Entity trainee = TraineeExamHelper.GetTraineeNeedingChief(entity);

                __instance.m_status.GetComponent<Text>().text = (trainee != null)
                    ? StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_RESERVED, new string[] { trainee.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName() })
                    : StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_WAITING, new string[0]);
            }
            else if ((entity?.GetComponent<EmployeeComponent>() != null)
                && (TraineeExamHelper.GetCommitteeExam(entity) != null))
            {
                // committee employee (chairman chief, consultant of any staff type) controlled by exam script
                __instance.m_status.GetComponent<Text>().text = TraineeExamHelper.GetCommitteeExam(entity).GetCommitteeStatusText(entity);
            }
            else if ((entity?.GetComponent<EmployeeComponent>() != null)
                && ConsultantTrainingHelper.IsConsultant(entity.GetComponent<EmployeeComponent>())
                && TraineeConsultationHelper.IsIdle(entity)
                && TraineeExamHelper.IsCommitteeScheduled(entity))
            {
                // committee consultant waiting at desk for scheduled exam (does not start own training nor consultation)
                Entity trainee = TraineeExamHelper.GetTraineeNeedingChief(entity);
                if (trainee != null)
                {
                    __instance.m_status.GetComponent<Text>().text = StringTable.GetInstance().GetLocalizedText(Localizations.Mod.Scripts.TraineeExam.AGC_EMPLOYEE_STATE_EXAM_COMMITTEE_RESERVED, new string[] { trainee.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.GetFullName() });
                }
            }
            else if (RadiologyTransferHelper.GetStatusText(entity) != null)
            {
                // lab specialist transporting a patient (game shows only the reservation)
                __instance.m_status.GetComponent<Text>().text = RadiologyTransferHelper.GetStatusText(entity);
            }
            else if (ConsultantActivityHelper.GetStatusText(entity) != null)
            {
                // consultant or employee in on-call room reading, printing or resting (idle state)
                __instance.m_status.GetComponent<Text>().text = ConsultantActivityHelper.GetStatusText(entity);
            }
            else if ((entity?.GetComponent<BehaviorJanitor>() != null)
                && (entity.GetComponent<BehaviorJanitor>().m_state.m_janitorState == BehaviorJanitorState.AdminIdle)
                && WorkplaceHelper.IsSupervisedByTrainingChief(entity.GetComponent<EmployeeComponent>()))
            {
                // janitor idle at desk in Consultant room or trainee room uses admin idle state,
                // vanilla shows it as managing janitors, show idle the same as other employees there
                __instance.m_status.GetComponent<Text>().text = StringTable.GetInstance().GetLocalizedText(Localizations.Vanilla.DOCTOR_STATE_Idle, new string[0]);
            }
        }
    }
}
