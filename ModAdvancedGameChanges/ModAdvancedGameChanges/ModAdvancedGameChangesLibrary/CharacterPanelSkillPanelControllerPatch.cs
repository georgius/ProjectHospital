using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(CharacterPanelSkillPanelController))]
    public static class CharacterPanelSkillPanelControllerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingEnabled")]
        public static bool IsTrainingEnabledPrefix(CharacterPanelSkillPanelController __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingRoomAvailable")]
        public static bool IsTrainingRoomAvailablePrefix(CharacterPanelSkillPanelController __instance, EntityIDPointer<Entity> ___m_character, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(___m_character.GetEntity()))
            {
                // player only selects trained skills, trainee studies in trainee room when there is a free place
                __result = true;
                return false;
            }

            __result = CharacterPanelSkillPanelControllerPatch.GetStudyDepartments(___m_character.GetEntity())
                .Any(department => MapScriptInterface.Instance.FindValidRoomWithTags(new string[] { Tags.Vanilla.Classroom }, department) != null);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "IsTrainingRoomFree")]
        public static bool IsTrainingRoomFreePrefix(Entity employee, CharacterPanelSkillPanelController __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(employee))
            {
                // player only selects trained skills, no free place is needed
                __result = true;
                return false;
            }

            GameDBProcedure staffTraining = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffTraining);
            // same rooms as in IsTrainingRoomAvailablePrefix
            __result = CharacterPanelSkillPanelControllerPatch.GetStudyDepartments(employee)
                .Any(department => employee.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(staffTraining, employee, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE) == ProcedureSceneAvailability.AVAILABLE);

            return false;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), nameof(CharacterPanelSkillPanelController.UpdateSkills))]
        public static IEnumerable<CodeInstruction> UpdateSkillsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            // no funds flag: m_currentBalance < 0
            IEnumerable<CodeInstruction> result = new CodeMatcher(instructions)
                .MatchEndForward(
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Budget), nameof(Budget.m_currentBalance))),
                    new CodeMatch(OpCodes.Ldc_I4_0),
                    new CodeMatch(OpCodes.Clt))
                .ThrowIfInvalid("CharacterPanelSkillPanelController.UpdateSkills: balance check not found")
                .Advance(1)
                .Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CharacterPanelSkillPanelControllerPatch), nameof(IsTrainingWithoutFunds))))
                .InstructionEnumeration();

            return CharacterPanelSkillPanelControllerPatch.ReplaceTooltips(result, "UpdateSkills");
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(CharacterPanelSkillPanelController), "UpdateSpecializationTooltip")]
        public static IEnumerable<CodeInstruction> UpdateSpecializationTooltipTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return CharacterPanelSkillPanelControllerPatch.ReplaceTooltips(instructions, "UpdateSpecializationTooltip");
        }

        private static IEnumerable<CodeInstruction> ReplaceTooltips(IEnumerable<CodeInstruction> instructions, string methodName)
        {
            CodeMatcher matcher = new CodeMatcher(instructions);

            foreach (string tooltip in new string[] { Tooltips.Vanilla.DLC_TOOLTIP_SEND_TO_TRAINING, Tooltips.Vanilla.DLC_TOOLTIP_TRAINING_SCHEDULED })
            {
                matcher
                    .Start()
                    .MatchStartForward(new CodeMatch(OpCodes.Ldstr, tooltip))
                    .ThrowIfInvalid($"CharacterPanelSkillPanelController.{methodName}: {tooltip} not found")
                    .Advance(1)
                    .Insert(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CharacterPanelSkillPanelControllerPatch), nameof(GetTrainingTooltip))));
            }

            return matcher.InstructionEnumeration();
        }

        // Training of trainee and consultant is free, negative balance does not matter.
        public static bool IsTrainingWithoutFunds(bool noFunds, CharacterPanelSkillPanelController instance)
        {
            Entity employee = CharacterPanelSkillPanelControllerPatch.GetDisplayedEmployee(instance);

            return noFunds
                && (!CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(employee))
                && (!CharacterPanelSkillPanelControllerPatch.IsInConsultantRoom(employee));
        }

        // Vanilla tooltip shows training cost and hours, trainee only has the trained skill selected
        // and consultant goes to one free training session.
        public static string GetTrainingTooltip(string tooltip, CharacterPanelSkillPanelController instance)
        {
            Entity employee = CharacterPanelSkillPanelControllerPatch.GetDisplayedEmployee(instance);

            if (CharacterPanelSkillPanelControllerPatch.IsInTrainingWorkplace(employee))
            {
                return (tooltip == Tooltips.Vanilla.DLC_TOOLTIP_TRAINING_SCHEDULED)
                    ? Tooltips.Mod.AGC_TOOLTIP_TRAINEE_SKILL_SELECTED
                    : Tooltips.Mod.AGC_TOOLTIP_TRAINEE_SELECT_SKILL;
            }

            if ((tooltip == Tooltips.Vanilla.DLC_TOOLTIP_SEND_TO_TRAINING) && CharacterPanelSkillPanelControllerPatch.IsInConsultantRoom(employee))
            {
                return Tooltips.Mod.AGC_TOOLTIP_CONSULTANT_SEND_TO_TRAINING;
            }

            return tooltip;
        }

        /// <summary>
        /// Gets the employee displayed in the panel, <c>null</c> when mod changes are disabled (vanilla behavior).
        /// </summary>
        private static Entity GetDisplayedEmployee(CharacterPanelSkillPanelController instance)
        {
            return ViewSettingsPatch.m_enabled
                ? new PrivateFieldAccessHelper<CharacterPanelSkillPanelController, EntityIDPointer<Entity>>("m_character", instance).Field.GetEntity()
                : null;
        }

        /// <summary>
        /// Gets the departments, where the employee outside training workspace can study: consultant only in trainee room of Training department,
        /// other employees in classroom of Administrative department or in trainee room (the same as in EmployeeComponentPatch.GoToTrainingPrefix).
        /// </summary>
        private static IEnumerable<Department> GetStudyDepartments(Entity employee)
        {
            string[] departments = CharacterPanelSkillPanelControllerPatch.IsInConsultantRoom(employee)
                ? new string[] { Departments.Mod.TrainingDepartment }
                : new string[] { Departments.Vanilla.AdministrativeDepartment, Departments.Mod.TrainingDepartment };

            return departments
                .Select(department => MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(department)))
                .Where(department => department != null);
        }

        private static bool IsInConsultantRoom(Entity employee)
        {
            // home room is not set until the employee arrives to workplace
            GameDBRoomType homeRoomType = WorkplaceHelper.GetWorkplaceRoomType(employee?.GetComponent<EmployeeComponent>());

            return (homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace);
        }

        private static bool IsInTrainingWorkplace(Entity employee)
        {
            // home room is not set until the employee arrives to workplace
            GameDBRoomType homeRoomType = WorkplaceHelper.GetWorkplaceRoomType(employee?.GetComponent<EmployeeComponent>());

            return (homeRoomType != null)
                && (homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)
                    || homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace));
        }
    }
}
