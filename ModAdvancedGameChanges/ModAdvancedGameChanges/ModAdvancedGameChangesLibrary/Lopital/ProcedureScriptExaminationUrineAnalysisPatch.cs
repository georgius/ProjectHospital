using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;

namespace ModAdvancedGameChanges.Lopital
{
    /// <summary>
    /// Urine and stool sampling of clinic patients: patient brings the sample from toilet back to the doctor,
    /// the doctor goes to the cabinet, to the biohazard bin, stores the sample in the cabinet and washes hands (same as other samplings).
    /// In vanilla the sample was created on the toilet and the doctor did nothing. Hospitalized patient gives the sample in bed as in vanilla,
    /// but it is not immediate and the doctor uses the biohazard bin.
    /// </summary>
    [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis))]
    public static class ProcedureScriptExaminationUrineAnalysisPatch
    {
        private const float PatientOnToiletSeconds = 5f;

        // script parameters (0 = vanilla, 3 is not used by vanilla script)
        private const int ParamProcedureFinished = 0;
        private const int ParamProcedureTime = 2;
        private const int ParamBiohazardBinUsed = 3;

        private const int EquipmentBed = 0;
        private const int EquipmentCabinet = 1;
        private const int EquipmentSink = 2;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), nameof(ProcedureScriptExaminationUrineAnalysis.Activate))]
        public static void ActivatePostfix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if (ViewSettingsPatch.m_enabled && ProcedureScriptExaminationUrineAnalysisPatch.IsHospitalized(__instance))
            {
                // used only in bed, vanilla does not set it
                __instance.SetParam(ProcedureScriptExaminationUrineAnalysisPatch.ParamProcedureTime, ProcedureScriptExaminationUrineAnalysisPatch.PatientOnToiletSeconds);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), "UpdatePatientOnToilet")]
        public static bool UpdatePatientOnToiletPrefix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_stateData.m_timeInState <= ProcedureScriptExaminationUrineAnalysisPatch.PatientOnToiletSeconds)
            {
                return false;
            }

            Entity patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity();
            Entity doctor = __instance.m_stateData.m_procedureScene.EmployeeCharacter;

            patient.GetComponent<BehaviorPatient>().ReceiveMessage(new Message(Messages.BLADDER_REDUCED, 100f));
            patient.GetComponent<BehaviorPatient>().ReceiveMessage(new Message(Messages.BOREDOM_REDUCED, 10f));
            __instance.SetParam(ProcedureScriptExaminationUrineAnalysisPatch.ParamProcedureFinished, 1f);

            // the patient always returns with the sample (vanilla: only when other examination is planned)
            // chairs in offices are placed on tiles with access for patients with procedure only
            Room office = doctor.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();
            WalkComponent doctorWalkComponent = doctor.GetComponent<WalkComponent>();
            TileObject chair = (office == null) ? null : MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                patient, null, doctorWalkComponent.GetCurrentTile(), office, Tags.Vanilla.Sitting, AccessRights.PATIENT_PROCEDURE, false, null, false);

            if (chair == null)
            {
                // no free chair, sit on examination bed
                TileObject examinationBed = __instance.GetEquipment(ProcedureScriptExaminationUrineAnalysisPatch.EquipmentBed);

                if ((examinationBed != null) && (examinationBed.User == null))
                {
                    chair = examinationBed;
                }
            }

            if (chair != null)
            {
                patient.GetComponent<WalkComponent>().GoSit(chair, MovementType.WALKING);
            }
            else
            {
                patient.GetComponent<WalkComponent>().SetDestination(doctor.GetComponent<Behavior>().GetInteractionPosition(), doctorWalkComponent.GetFloorIndex(), MovementType.WALKING);
            }

            __instance.SwitchState(ProcedureScriptExaminationUrineAnalysis.STATE_PATIENT_GOING_BACK_TO_DOCTOR);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, returning with sample to doctor {doctor.Name}");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), "UpdateStateGoingBackToDoctor")]
        public static bool UpdateStateGoingBackToDoctorPrefix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Entity patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity();
            WalkComponent patientWalkComponent = patient.GetComponent<WalkComponent>();

            if (!patientWalkComponent.IsBusy())
            {
                if (!patientWalkComponent.IsSitting())
                {
                    patient.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                }

                // doctor takes the sample to the cabinet
                MethodAccessHelper.CallMethod(__instance, "ReserveCabinet");
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), "UpdateStateEmployeeUsingCabinet")]
        public static bool UpdateStateEmployeeUsingCabinetPrefix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || (__instance.GetParam(ProcedureScriptExaminationUrineAnalysisPatch.ParamProcedureFinished) < 1f))
            {
                // allow original method to run (doctor preparing sampling)
                return true;
            }

            Entity doctor = __instance.m_stateData.m_procedureScene.EmployeeCharacter;

            if (doctor.GetComponent<UseComponent>().IsBusy())
            {
                return false;
            }

            __instance.SilenceCharacter(doctor);

            Entity patient = __instance.m_stateData.m_procedureScene.m_patient.GetEntity();
            WalkComponent doctorWalkComponent = doctor.GetComponent<WalkComponent>();

            if (__instance.m_stateData.GetProcedure().Biohazard
                && (__instance.GetParam(ProcedureScriptExaminationUrineAnalysisPatch.ParamBiohazardBinUsed) < 1f))
            {
                __instance.SetParam(ProcedureScriptExaminationUrineAnalysisPatch.ParamBiohazardBinUsed, 1f);

                TileObject biohazardBin = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                    patient, __instance, doctorWalkComponent.GetCurrentTile(), MapScriptInterface.Instance.GetRoomAt(doctorWalkComponent),
                    Tags.Vanilla.BiohazardTrash, AccessRights.STAFF, false, null, false);

                if (biohazardBin != null)
                {
                    __instance.SpeakCharacter(doctor, null, Speeches.Vanilla.Biohazard, -1f);
                    doctorWalkComponent.SetDestination(biohazardBin.GetDefaultUsePosition(), biohazardBin.GetFloorIndex(), MovementType.WALKING);
                    doctor.GetComponent<UseComponent>().ReserveObject(biohazardBin);

                    // the state uses any reserved object and returns here
                    __instance.SwitchState(ProcedureScriptExaminationUrineAnalysis.STATE_EMPLOYEE_GOING_TO_CABINET);
                    return false;
                }
            }

            GameDBExamination examination = __instance.m_stateData.m_examination.Entry;

            if (examination.LabTestingExaminationRef != null)
            {
                LabProcedure labProcedure = LabProcedureManager.Instance.AddLabProcedure(
                    patient, examination, __instance.GetEquipment(ProcedureScriptExaminationUrineAnalysisPatch.EquipmentCabinet));
                patient.GetComponent<BehaviorPatient>().AddLabProcedure(labProcedure);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, sample {examination.DatabaseID} stored in cabinet by doctor {doctor.Name}");
            }

            MethodAccessHelper.CallMethod(__instance,
                (__instance.GetEquipment(ProcedureScriptExaminationUrineAnalysisPatch.EquipmentSink) != null) ? "ReserveSink"
                    : (ProcedureScriptExaminationUrineAnalysisPatch.IsHospitalized(__instance) ? "FinishProcedureHospitalized" : "FinishProcedure"));

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), "UpdateStateUseSink")]
        public static bool UpdateStateUseSinkPrefix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || ProcedureScriptExaminationUrineAnalysisPatch.IsHospitalized(__instance))
            {
                // allow original method to run
                return true;
            }

            if (!__instance.m_stateData.m_procedureScene.EmployeeCharacter.GetComponent<UseComponent>().IsBusy())
            {
                MethodAccessHelper.CallMethod(__instance, "FinishProcedure");
            }

            return false;
        }

        private static bool IsHospitalized(ProcedureScript instance)
        {
            return instance.m_stateData.m_procedureScene.m_patient.GetEntity().GetComponent<HospitalizationComponent>().IsHospitalized();
        }

        /// <summary>
        /// The cabinet can be used by lab specialist collecting samples, see <see cref="CabinetHelper"/>.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), "ReserveCabinet")]
        public static bool ReserveCabinetPrefix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            return CabinetHelper.CanReserveCabinet(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ProcedureScriptExaminationUrineAnalysis), nameof(ProcedureScriptExaminationUrineAnalysis.ScriptUpdate))]
        public static void ScriptUpdatePostfix(ProcedureScriptExaminationUrineAnalysis __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            CabinetHelper.UpdateWaitingForCabinet(__instance);
        }
    }
}
