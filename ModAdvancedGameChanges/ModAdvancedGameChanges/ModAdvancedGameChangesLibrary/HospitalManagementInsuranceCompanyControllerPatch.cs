using HarmonyLib;
using ModAdvancedGameChanges.Constants;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ModAdvancedGameChanges
{
    [HarmonyPatch(typeof(HospitalManagementInsuranceCompanyController))]
    public static class HospitalManagementInsuranceCompanyControllerPatch
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HospitalManagementInsuranceCompanyController), nameof(HospitalManagementInsuranceCompanyController.Update))]
        public static IEnumerable<CodeInstruction> UpdateTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            // vanilla: company icon is IconIndex with contract and IconIndex + 1 without contract;
            // the icon after TraineeCare icon is not its version without contract, so TraineeCare shows always IconIndex
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(GameDBInsuranceCompany), nameof(GameDBInsuranceCompany.IconIndex))))
                .ThrowIfInvalid("HospitalManagementInsuranceCompanyController.Update: insurance company icon not found")
                .MatchStartForward(
                    new CodeMatch(OpCodes.Add),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(IconButtonController), nameof(IconButtonController.SetIcon), new[] { typeof(int) })))
                .ThrowIfInvalid("HospitalManagementInsuranceCompanyController.Update: setting of insurance company icon not found")
                .Advance(1)
                .Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(HospitalManagementInsuranceCompanyController), "m_gameDBInsuranceCompany")),
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HospitalManagementInsuranceCompanyControllerPatch), nameof(GetCompanyIcon))))
                .InstructionEnumeration();
        }

        // Gets vanilla icon index and insurance company, returns icon index to show.
        public static int GetCompanyIcon(int iconIndex, GameDBInsuranceCompany insuranceCompany)
        {
            if (ViewSettingsPatch.m_enabled && (insuranceCompany.DatabaseID.ToString() == InsuranceCompanies.Mod.TraineeCare))
            {
                return insuranceCompany.IconIndex;
            }

            return iconIndex;
        }
    }
}
