using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptTreatmentReceipt))]
    public static class ProcedureScriptTreatmentReceiptPatch
    {
        /// <summary>
        /// Doctor from on-call room writes the prescription of hospitalized patient at the closer free computer: mobile workstation in the patient's room or own desk.
        /// Vanilla uses the mobile workstation whenever the doctor is not at own desk.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptTreatmentReceipt), nameof(ProcedureScriptTreatmentReceipt.Activate))]
        public static bool ActivatePrefix(ProcedureScriptTreatmentReceipt __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Entity doctor = __instance.m_stateData.m_procedureScene.Doctor.GetEntity();
            Entity patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity();

            if ((doctor == null)
                || (!patient.GetComponent<HospitalizationComponent>().IsHospitalized())
                || (!OnCallRoomHelper.IsDoctorInOnCallRoom(doctor.GetComponent<EmployeeComponent>())))
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = doctor.GetComponent<EmployeeComponent>();
            bool isDeskFree = HospitalizedPatientTreatmentHelper.IsOwnDeskFree(doctor);
            bool isAtWorkplace = isDeskFree && doctor.GetComponent<BehaviorDoctor>().IsAtWorkplace(employeeComponent);

            TileObject desk = employeeComponent.m_state.m_workDesk.GetEntity();
            TileObject computer = isAtWorkplace
                ? desk
                : WorkstationHelper.SelectCloser(
                    doctor, MapScriptInterface.Instance.GetRoomAt(patient.GetComponent<WalkComponent>()), isDeskFree ? desk : null);

            __instance.SendMessage(doctor, new Message(Messages.OVERRIDE_BY_PROCEDURE_SCRIPT));

            if ((computer != null) && (computer != desk))
            {
                __instance.m_stateData.m_procedureScene.m_equipment[ProcedureScriptTreatmentReceiptPatch.EQUIPMENT_MOBILE_WORKSTATION] = computer;
                __instance.SetParam(ProcedureScriptTreatmentReceiptPatch.PARAM_MOBILE_WORKSTATION, 1f);

                doctor.GetComponent<WalkComponent>().SetDestination(computer.GetDefaultUsePosition(), computer.GetFloorIndex(), MovementType.WALKING);
                doctor.GetComponent<UseComponent>().ReserveObject(computer);
            }
            else if (!isAtWorkplace)
            {
                MethodAccessHelper.CallMethod(__instance, "GoToWorkPlace");
            }

            __instance.SwitchState(ProcedureScriptTreatmentReceipt.STATE_DOCTOR_GOING_TO_DESK);
            return false;
        }

        // private constants of the vanilla script
        private const int EQUIPMENT_MOBILE_WORKSTATION = 1;
        private const int PARAM_MOBILE_WORKSTATION = 2;
    }
}
