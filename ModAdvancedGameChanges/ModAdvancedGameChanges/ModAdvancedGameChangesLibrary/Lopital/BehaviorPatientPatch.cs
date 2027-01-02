using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(BehaviorPatient))]
    public static class BehaviorPatientPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "CheckNeeds")]
        public static bool CheckNeedsPrefix(AccessRights accessRights, BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, this method should not be called!");

            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.CanCollapse))]
        public static bool CanCollapsePrefix(ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // same as vanilla, but the shift change can be over midnight (vanilla IsScheduledActionTime does not support it)
            __result = (!DayTime.Instance.IsScheduleActive(Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_SHIFT_CHANGE_MORNING)))
                && (!DayTime.Instance.IsScheduleActive(Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_SHIFT_CHANGE_EVENING)));

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.SetupCollapseProcedure))]
        public static bool SetupCollapseProcedurePrefix(bool needsPlaceToCollapse, BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (needsPlaceToCollapse)
            {
                CollapseSurvivalHelper.ApplyTweakables(__instance);

                // allow original method to run (clinic patient)
                return true;
            }

            __result = CollapseHelper.SetupCollapseInBed(__instance);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "CheckReception")]
        public static bool CheckReceptionPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, this method should not be called!");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.Diagnose))]
        public static bool DiagnosePrefix(int thresholdOfCertainty, bool planCriticalTreatmentsAndPreemptiveExaminations, BehaviorPatient __instance, ref DiagnosisResult __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = DiagnosisResult.NONE;

            Entity doctor = __instance.m_state.m_doctor.GetEntity();
            BehaviorDoctor behaviorDoctor = doctor.GetComponent<BehaviorDoctor>();

            // select next diagnostic approach
            // it should be DiagnosticApproach.RANDOM or DiagnosticApproach.WAIT_TO_BE_CERTAIN
            behaviorDoctor.SelectNextDiagnosticApproach((float)thresholdOfCertainty);
            
            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            ProcedureQueue procedureQueue = procedureComponent.m_state.m_procedureQueue;
            int minimumExaminations = 3 + (int)doctor.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS);

            // hospitalized patients are never complicated (as in vanilla)
            if ((!__instance.GetComponent<HospitalizationComponent>().IsHospitalized())
                && (__instance.m_state.m_medicalCondition.GetNumberOfHiddenSymptoms() > 0)
                && (procedureQueue.m_finishedExaminations.Count >= minimumExaminations)
                && (__instance.m_state.m_medicalCondition.m_possibleDiagnoses.Count > 1)
                && (behaviorDoctor.m_state.m_nextDiagnosticApproach == DiagnosticApproach.RANDOM)
                && (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                && (procedureQueue.m_labProcedures.Count == 0)
                && (procedureComponent.GetAvailableExaminationCount() > 1)
                && (procedureQueue.m_plannedExaminationStates.Count == 0)
                // pending radiology examinations were cancelled because the diagnosis is clear
                && (!RadiologyHelper.IsDiagnosisFoundInRadiology(__instance)))
            {
                __result = DiagnosisResult.COMPLICATED;
                return false;
            }

            // not complicated diagnosis or doctor is very skilled

            if (__instance.m_state.m_medicalCondition.IsClear() 
                && (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null) 
                && (__instance.m_state.m_medicalCondition.Diagnose(behaviorDoctor.m_state.m_nextDiagnosticApproach, (float)thresholdOfCertainty, __instance.m_entity, false) == DiagnosisResult.DIAGNOSED))
            {
                // diagnosed

                if (__instance.HasBeenIncorrectlyDiagnosed())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, diagnosed with {__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry.DatabaseID} incorrectly");

                    behaviorDoctor.m_state.m_todaysStatistics.m_misdiagnosed++;
                }
                else
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, diagnosed with {__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry.DatabaseID} correctly");

                    behaviorDoctor.m_state.m_todaysStatistics.m_correctlyDiagnosed++;
                }

                int points;
                if (doctor.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.PracticalDiagnoses))
                {
                    if (doctor.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.PracticalDiagnoses))
                    {
                        if (doctor.GetComponent<BehaviorDoctor>().m_state.m_bookmarked)
                        {
                            doctor.GetComponent<PerkComponent>().RevealPerk(Perks.Vanilla.PracticalDiagnoses, true);
                        }
                        else
                        {
                            doctor.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.PracticalDiagnoses);
                        }
                    }

                    points = (!__instance.m_state.m_medicalCondition.m_correctlyDiagnosed) 
                        ? Tweakable.Vanilla.IncorrectDiagnosePerkSkillPoints() 
                        : Tweakable.Vanilla.CorrectDiagnosePerkSkillPoints();
                }
                else
                {
                    points = (!__instance.m_state.m_medicalCondition.m_correctlyDiagnosed) 
                        ? Tweakable.Vanilla.IncorrectDiagnoseSkillPoints() 
                        : Tweakable.Vanilla.CorrectDiagnoseSkillPoints();
                }

                doctor.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS, points, false);

                if (__instance.m_state.m_bookmarked)
                {
                    NotificationManager.GetInstance().AddMessage(
                        __instance.m_entity, Notifications.Vanilla.NOTIF_FAVORITE_PATIENT_DIAGNOSED, 
                        StringTable.GetInstance().GetLocalizedText(__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry.DatabaseID.ToString(), new string[0]), 
                        string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                }

                Room currentRoom = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>());
                if (planCriticalTreatmentsAndPreemptiveExaminations)
                {
                    procedureComponent.PlanAllTreatments(__instance.m_state.m_medicalCondition, true, true);
                    procedureComponent.PlanPreemptiveExaminationsForMedicalCondition(__instance.m_state.m_medicalCondition, __instance.m_state.m_department.GetEntity(), currentRoom, false);

                    var plannedTreatments = procedureComponent.m_state.m_procedureQueue?.m_plannedTreatmentStates?.Select(pts => pts.m_treatment.Entry?.DatabaseID.ToString() ?? string.Empty).ToArray() ?? new string[] { };
                    var plannedExaminations = procedureComponent.m_state.m_procedureQueue?.m_plannedExaminationStates?.Select(pes => pes.m_examination.Entry?.DatabaseID.ToString() ?? string.Empty).ToArray() ?? new string[] { };

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}"
                        + $", planned treatments '{string.Join(", ", plannedTreatments)}'"
                        + $", planned examinations '{string.Join(", ", plannedExaminations)}'");
                }

                __result = DiagnosisResult.DIAGNOSED;
            }
                
            return false;
        }

        // vanilla: patient brought by ambulance with clear symptoms is diagnosed at once, without any doctor

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.SetupDeliveredByAmbulance))]
        public static IEnumerable<CodeInstruction> SetupDeliveredByAmbulanceTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(i => i.Calls(AccessTools.Method(typeof(MedicalCondition), nameof(MedicalCondition.Diagnose)))))
                .ThrowIfInvalid("BehaviorPatient.SetupDeliveredByAmbulance: call of Diagnose not found")
                .SetInstruction(new CodeInstruction(System.Reflection.Emit.OpCodes.Call, AccessTools.Method(typeof(BehaviorPatientPatch), nameof(DiagnoseByAmbulance))))
                .InstructionEnumeration();
        }

        // Replaces the call of MedicalCondition.Diagnose.
        public static DiagnosisResult DiagnoseByAmbulance(MedicalCondition medicalCondition, DiagnosticApproach diagnosticApproach, float thresholdOfCertainty, Entity patient, bool forceCorrect)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return medicalCondition.Diagnose(diagnosticApproach, thresholdOfCertainty, patient, forceCorrect);
            }

            medicalCondition.UpdatePossibleDiagnoses(patient, true);
            return DiagnosisResult.NONE;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "EnsureWaitingRoom")]
        public static bool EnsureWaitingRoomPrefix(BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_department == null)
            {
                __result = false;
                return false;
            }

            if (__instance.m_state.m_waitingRoom != null)
            {
                __result = true;
                return false;
            }

            GameDBRoomType waitingRoomType = Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.WaitingRoom);
            Room room = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>());

            if (RadiologyHelper.IsRadiologyNext(__instance))
            {
                // patient waits for radiology examination in radiology
                // if no radiology is working, examinations are cancelled in waiting room of patient's department
                Room radiologyWaitingRoom = RadiologyHelper.IsInSuitableWaitingRoom(__instance) ? room : RadiologyHelper.FindClosestWaitingRoom(__instance);

                if (radiologyWaitingRoom != null)
                {
                    __instance.m_state.m_waitingRoom = radiologyWaitingRoom;

                    __result = true;
                    return false;
                }
            }

            Department department = __instance.m_state.m_department.GetEntity();
            Department waitingDepartment = SpecializedClinicHelper.GetWaitingDepartment(__instance);

            // patient stays in current waiting room only if it belongs to his/her department (or to emergency for specialized departments)
            // (it does not after radiology examination or when the patient was transferred while fulfilling needs in waiting room)
            if ((room == null) || (room.m_roomPersistentData.m_roomType.Entry != waitingRoomType)
                || (room.m_roomPersistentData.m_department.GetEntity() != waitingDepartment))
            {
                room = (waitingDepartment == department)
                    ? MapScriptInterface.Instance.FindLeastFullRoomAroundOutpatientOffice(waitingRoomType, department)
                    : SpecializedClinicHelper.FindWaitingRoom(__instance);
            }

            if (room != null)
            {
                __instance.m_state.m_waitingRoom = room;

                __result = true;
                return false;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.FreeWaitingRoom))]
        public static bool FreeWaitingRoomPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_waitingRoom != null)
            {
                // the room does not exist when it was removed in build mode
                __instance.m_state.m_waitingRoom.GetEntity()?.DequeueCharacter(__instance.m_entity);
                __instance.m_state.m_waitingRoom = null;
            }

            if (__instance.m_state.m_reservedWaitingRoomTile != Vector2i.ZERO_VECTOR)
            {
                MapScriptInterface.Instance.FreeTile(__instance.m_state.m_reservedWaitingRoomTile, __instance.GetComponent<WalkComponent>().GetFloorIndex());
                __instance.m_state.m_reservedWaitingRoomTile = Vector2i.ZERO_VECTOR;
            }

            __instance.m_state.m_chair = null;

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "GetCalled")]
        public static bool GetCalledPrefix(Entity doctorEntity, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Department doctorsDepartment = doctorEntity.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            if (doctorsDepartment.m_departmentPersistentData.m_waitingTimesDoctors.Count > 10)
            {
                doctorsDepartment.m_departmentPersistentData.m_waitingTimesDoctors.RemoveAt(0);
            }
            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, waited {DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_state.m_continuousWaitingTime)} hours");
            doctorsDepartment.m_departmentPersistentData.m_waitingTimesDoctors.Add(__instance.m_state.m_continuousWaitingTime);
            __instance.m_state.m_continuousWaitingTime = 0f;

            // patient released by doctor with critical need is called again, the marker is not needed anymore
            MoodComponent moodComponent = __instance.GetComponent<MoodComponent>();
            if ((moodComponent != null) && moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased))
            {
                moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased);
            }

            __instance.m_state.m_continuousWaitingTime = 0f;
            int queueMachineCount = __instance.m_state.m_waitingRoom.GetEntity().GetObjectCountWithTag(Tags.Vanilla.Queue, __instance.GetComponent<WalkComponent>().Floor, true);
            int queueMonitorCount = __instance.m_state.m_waitingRoom.GetEntity().GetObjectCountWithTag(Tags.Vanilla.QueueMonitor, __instance.GetComponent<WalkComponent>().Floor, true);

            if ((queueMachineCount > 0) && (queueMonitorCount > 0))
            {
                GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CallPatientWithQueueMonitor);
                ProcedureSceneAvailability procedureAvailabilty = __instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                    procedure, __instance.m_entity, doctorEntity, AccessRights.PATIENT_PROCEDURE,
                    doctorEntity.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity(), EquipmentListRules.ONLY_FREE);

                if (procedureAvailabilty == ProcedureSceneAvailability.AVAILABLE)
                {
                    BehaviorDoctor component = doctorEntity.GetComponent<BehaviorDoctor>();
                    component.CurrentPatient = __instance.m_entity;

                    __instance.GetComponent<ProcedureComponent>().StartProcedure(procedure, __instance.m_entity, doctorEntity, null, null, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ONLY_FREE);

                    // set doctor, because doctor is not set in start procedure
                    __instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_procedureScene.Doctor = doctorEntity;
                    __instance.m_state.m_doctor.GetEntity().GetComponent<EmployeeComponent>().SetReserved(Procedures.Vanilla.CallPatientWithQueueMonitor, __instance.m_entity);

                    __instance.SwitchState(PatientState.WaitingBeingCalled);
                }
                else if (procedureAvailabilty == ProcedureSceneAvailability.STAFF_UNAVAILABLE)
                {
                    __instance.FreeWaitingRoom();
                    __instance.SendHome();
                    __instance.Leave(false, false, false);
                }
            }
            else
            {
                GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.CallPatientWithoutQueueMonitor);
                ProcedureSceneAvailability procedureAvailabilty = __instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                    procedure, __instance.m_entity, doctorEntity, AccessRights.PATIENT_PROCEDURE, 
                    doctorEntity.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity(), EquipmentListRules.ONLY_FREE);

                if (procedureAvailabilty == ProcedureSceneAvailability.AVAILABLE)
                {
                    BehaviorDoctor component = doctorEntity.GetComponent<BehaviorDoctor>();
                    component.CurrentPatient = __instance.m_entity;

                    __instance.GetComponent<ProcedureComponent>().StartProcedure(procedure, __instance.m_entity, doctorEntity, null, null, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ONLY_FREE);
                    __instance.m_state.m_doctor.GetEntity().GetComponent<EmployeeComponent>().SetReserved(Procedures.Vanilla.CallPatientWithoutQueueMonitor, __instance.m_entity);

                    __instance.SwitchState(PatientState.WaitingBeingCalled);
                }
                else if (procedureAvailabilty == ProcedureSceneAvailability.STAFF_UNAVAILABLE)
                {
                    __instance.FreeWaitingRoom();
                    __instance.SendHome();
                    __instance.Leave(false, false, false);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "GoToOffice")]
        public static bool GoToOfficePrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.FreeWaitingRoom();

            Entity doctor = __instance.m_state.m_doctor.GetEntity();
            EntityIDPointer<Room> homeRoom = doctor.GetComponent<EmployeeComponent>().m_state.m_homeRoom;
            Vector2i currentTile = doctor.GetComponent<WalkComponent>().GetCurrentTile();
            TileObject tileObject = null;

            if (homeRoom != null)
            {
                tileObject = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(__instance.m_entity, null, currentTile, homeRoom.GetEntity(), Tags.Vanilla.Sitting, AccessRights.PATIENT_PROCEDURE, false, null, false);
            }

            if (tileObject != null)
            {
                __instance.GetComponent<WalkComponent>().GoSit(tileObject, MovementType.WALKING);
            }
            else
            {
                __instance.GetComponent<WalkComponent>().SetDestination(doctor.GetComponent<Behavior>().GetInteractionPosition(), doctor.GetComponent<WalkComponent>().GetFloorIndex(), MovementType.WALKING);
            }

            __instance.FreeWaitingRoom();
            __instance.SwitchState(PatientState.GoingToDoctor);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.GoToWaitingRoom))]
        public static bool GoToWaitingRoomPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.EnsureWaitingRoom())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no waiting room, leaving");

                __instance.ReportMissingWaitingRoom();
                __instance.SendHome();
                __instance.Leave(true, false, false);

                return false;
            }

            // in __instance.m_state.m_waitingRoom is waiting room
            // choose some place, start walking and reset waiting room

            Room room = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>());

            if ((room != null) && (room == __instance.m_state.m_waitingRoom.GetEntity()))
            {
                // nothing to do, we are in waiting room
                // patient did not leave waiting room (e.g. used phone) or just used queue machine
                __instance.m_state.m_usedQueueMachine = true;
                __instance.SwitchState(PatientState.GoingToWaitingRoom);
            }
            else
            {
                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(__instance.m_state.m_waitingRoom.GetEntity(), AccessRights.PATIENT);

                if (position != Vector2i.ZERO_VECTOR)
                {
                    __instance.GetComponent<WalkComponent>().SetDestination(position, __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex(), MovementType.WALKING);
                    __instance.SwitchState(PatientState.GoingToWaitingRoom);

                    __instance.FreeWaitingRoom();
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.Leave))]
        public static bool LeavePrefix(bool pay, bool leaveAfterHours, bool leavingHospitalizationPatient, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            foreach (EntityIDPointer<Entity> entityIDPointer in __instance.m_state.m_pastDoctors)
            {
                entityIDPointer.GetEntity()?.GetComponent<BehaviorDoctor>().AddPatientScore(
                    Math.Min(100, __instance.GetComponent<MoodComponent>().GetTotalSatisfaction()), 
                    Math.Min(100, __instance.GetComponent<MoodComponent>().GetTotalDiscomfort()), 
                    __instance.m_state.m_collapseCount, 
                    (__instance.m_state.m_medicalCondition.m_wrongDiagnoses != null) ? __instance.m_state.m_medicalCondition.m_wrongDiagnoses.Count : 0, 
                    false);
            }

            __instance.FreeWaitingRoom();

            if (__instance.m_state.m_department != null)
            {
                __instance.m_state.m_department.GetEntity().RemovePatient(__instance.m_entity);
            }

            if (__instance.m_state.m_sentHome)
            {
                __instance.SendHome();
            }
            else if (!leaveAfterHours)
            {
                // very strange original code
                int num = System.Math.Min(4, __instance.m_entity.GetComponent<MoodComponent>().GetTotalSatisfaction() / 20);
                __instance.m_entity.GetComponent<SpeechComponent>().SetBubble(20 - num, 10f);
            }
            else
            {
                __instance.m_entity.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Unhappy, 10f);
            }
            
            __instance.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.GetRandomSpawnPosition(), 0, MovementType.WALKING);

            if (__instance.HasBeenTreated() && pay && (!leaveAfterHours))
            {
                if (__instance.ShouldPatientPay())
                {
                    __instance.m_state.m_department.GetEntity().Pay(__instance.GetInsurancePayment(true), PaymentCategory.INSURANCE_CLINIC, __instance.m_entity);
                    __instance.GetComponent<SoundSourceComponent>().PlaySoundEvent(Sounds.Vanilla.PatientPays, SoundEventCategory.SFX, 1f, 0f, true, false);

                    if (SettingsManager.Instance.m_gameSettings.m_showPaymentsInGame.m_value)
                    {
                        NotificationManager.GetInstance().AddFloatingIngameNotification(__instance.m_entity, "$" + __instance.GetInsurancePayment(false), new Color(0.5f, 1f, 0.5f));
                    }
                }
                PlayerStatistics.Instance.IncrementStatistic(Statistics.Vanilla.Treated, 1);
            }

            InsuranceManager.Instance.UpdateInsuranceCompanyRequirementsAndObjectives(InsuranceCheckMode.IMMEDIATE);

            __instance.m_state.m_bookmarked = false;
            BookmarkedCharacterManager.Instance.RemoveCharacter(__instance.m_entity);

            __instance.UnreserveEmployees(true, true, true, true, true, true);

            GameDBProcedure entry = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.Pharmacy);

            Department administrativeDepartment = MapScriptInterface.Instance.GetDepartmentOfType(Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.AdministrativeDepartment));
            // hospitalized patient already paid for the treatment in HospitalizationComponent.SendHome, pay is false
            if (__instance.HasBeenTreated()
                && (pay || (leavingHospitalizationPatient && PharmacyHelper.NeedsDrugs(__instance)))
                && PharmacyHelper.IsPharmacyOpen(__instance.m_entity, administrativeDepartment, entry))
            {
                __instance.GetComponent<ProcedureComponent>().StartProcedure(entry, __instance.m_entity, administrativeDepartment, AccessRights.PATIENT, EquipmentListRules.ONLY_FREE);
                __instance.SwitchState(PatientState.GoingToPharmacy);
            }
            else
            {
                __instance.SwitchState(PatientState.Leaving);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "LeaveAfterClosingHours")]
        public static bool LeaveAfterClosingHoursPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.FreeWaitingRoom();
            __instance.SendHome();
            __instance.Leave(false, true, false);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.ReceiveMessage))]
        public static bool ReceiveMessagePrefix(Message message, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, message received: {message.m_messageID}");

            return BehaviorPatch.ReceiveMessage(message, __instance, true);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "ReportMissingWaitingRoom")]
        private static bool ReportMissingWaitingRoomPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            string department = StringTable.GetInstance().GetLocalizedText((SpecializedClinicHelper.GetWaitingDepartment(__instance) ?? __instance.m_state.m_department.GetEntity()).m_departmentPersistentData.m_departmentType.Entry);
            NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_NO_WAITING_ROOM, department, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.SendHome))]
        public static bool SendHomePrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.m_entity.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Home, 5f);
            __instance.m_state.m_sentHome = true;
            __instance.GetComponent<ProcedureComponent>().ClearPlannedProcedures();

            if (__instance.HasBeenTreated())
            {
                if (!__instance.m_state.m_treatedCounted)
                {
                    __instance.CountTreatedPatient();
                }
            }
            else if (!__instance.m_state.m_untreated)
            {
                __instance.m_state.m_department.GetEntity().m_departmentPersistentData.m_todaysStatistics.m_untreatedPatients++;
                __instance.m_state.m_department.GetEntity().m_departmentPersistentData.m_todaysStatistics.m_clinicUntreated++;

                if (__instance.m_state.m_doctor.GetEntity() != null)
                {
                    BehaviorDoctor doctor = __instance.m_state.m_doctor.GetEntity().GetComponent<BehaviorDoctor>();

                    doctor.m_state.m_todaysStatistics.m_untreated++;
                    doctor.m_state.m_allTimeStatisics.m_untreated++;
                }
                __instance.m_state.m_untreated = true;
            }

            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.GetStateDescription))]
        public static void GetStateDescriptionPostfix(BehaviorPatient __instance, ref string __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || __instance.m_state.m_sentHome)
            {
                return;
            }

            // patient called by lab specialist uses the state of patient going to doctor,
            // patient waiting for registration uses the state of patient examined at reception
            // progress of lab tests is shown only in the patient list of medical laboratories
            __result = LaboratoryVisitorsHelper.GetStatusText(__instance)
                ?? RadiologyCallHelper.GetStatusText(__instance) ?? RadiologyVisitorsHelper.GetStatusText(__instance)
                ?? ReceptionRegistrationHelper.GetStatusText(__instance) ?? LabResultsHelper.GetStatusText(__instance)
                ?? NurseAdmissionHelper.GetStatusText(__instance) ?? __result;
        }

        // vanilla: when the department of the diagnosis does not exist, also a hospitalized patient is blocked as a patient of clinic:
        // loses the bed, stands up and goes home after 0.5 hour

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.TryToScheduleTreatments))]
        public static void TryToScheduleTreatmentsPostfix(BehaviorPatient __instance)
        {
            if (ViewSettingsPatch.m_enabled
                && (__instance.m_state.m_patientState == PatientState.BlockedByNoTreatment)
                && __instance.GetComponent<HospitalizationComponent>().IsHospitalized())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no treatment available, hospitalized patient stays in bed");

                // hospitalization solves it, see HospitalizationComponent.DoctorPlannedTreatment
                __instance.SwitchState(PatientState.OverriddenByHospitalization);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.SwitchState))]
        public static bool SwitchStatePrefix(PatientState state, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_patientState != state)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching state from {__instance.m_state.m_patientState} to {state}");

                if (!RadiologyCallHelper.IsCalledState(state))
                {
                    // patient called to radiology examination changed plans
                    RadiologyCallHelper.Release(__instance);
                }

                __instance.m_state.m_patientState = state;
                __instance.m_state.m_timeInState = 0f;
                __instance.m_state.m_playerControlwaitingTime = 0f;

                BehaviorPatientPatch.m_radiologySelectionMinutes.Remove(__instance.m_entity.GetEntityID());

                if ((state != PatientState.WaitingStandingIdle) && (state != PatientState.WaitingGoingToChair)
                    && (state != PatientState.GoingToWaitingRoom) && (state != PatientState.FulfillingNeeds))
                {
                    // patient does not wait for results of lab tests anymore
                    LabResultsHelper.Forget(__instance);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "TryToSit")]
        public static bool TryToSitPrefix(TileObject chairObject, bool pharmacyChair, BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = (chairObject == null) ? false : __instance.GetComponent<WalkComponent>().IsSittingOn(chairObject);
            __result |= __instance.GetComponent<WalkComponent>().IsSitting();

            if (!__result)
            {
                chairObject = (chairObject == null) ? MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                    __instance.m_entity, null, __instance.GetComponent<WalkComponent>().GetCurrentTile(),
                    __instance.m_state.m_waitingRoom.GetEntity(), Tags.Vanilla.Sitting, AccessRights.PATIENT, false, null, false) : chairObject;

                if (chairObject != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, found place to sit");

                    __instance.GetComponent<WalkComponent>().GoSit(chairObject, MovementType.WALKING);

                    if (__instance.m_state.m_reservedWaitingRoomTile != Vector2i.ZERO_VECTOR)
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, freeing reserved tile");

                        MapScriptInterface.Instance.FreeTile(__instance.m_state.m_reservedWaitingRoomTile, __instance.GetComponent<WalkComponent>().GetFloorIndex());
                        __instance.m_state.m_reservedWaitingRoomTile = Vector2i.ZERO_VECTOR;
                    }

                    __result = true;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "TryToStand")]
        public static bool TryToStandPrefix(bool tryAreasAround, bool onlyInFront, BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = (__instance.m_state.m_reservedWaitingRoomTile != Vector2i.ZERO_VECTOR);

            if (!__result)
            {
                if (__instance.m_state.m_waitingRoom != null)
                {
                    Vector2i position = (onlyInFront) 
                        ? MapScriptInterface.Instance.GetRandomFreeFrontPosition(__instance.m_state.m_waitingRoom.GetEntity(), __instance.GetAccessRights())
                        : MapScriptInterface.Instance.GetRandomFreePosition(__instance.m_state.m_waitingRoom.GetEntity(), __instance.GetAccessRights());

                    if (position != Vector2i.ZERO_VECTOR)
                    {
                        MapScriptInterface.Instance.ReserveTile(position, __instance.m_entity, __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex());
                        __instance.m_state.m_reservedWaitingRoomTile = position;
                        __instance.GetComponent<WalkComponent>().SetDestination(position, __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex(), MovementType.WALKING);

                        __result = true;
                    }
                    else if (tryAreasAround)
                    {
                        position = MapScriptInterface.Instance.FindClosestTileWithFree3x3Area(__instance.m_state.m_waitingRoom.GetEntity().GetCenter().ToVector2i(false), __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex());

                        if (position != Vector2i.ZERO_VECTOR)
                        {
                            MapScriptInterface.Instance.ReserveTile(position, __instance.m_entity, __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex());
                            __instance.m_state.m_reservedWaitingRoomTile = position;
                            __instance.GetComponent<WalkComponent>().SetDestination(position, __instance.m_state.m_waitingRoom.GetEntity().GetFloorIndex(), MovementType.WALKING);

                            __result = true;
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.TryToStartScheduledExamination))]
        public static bool TryToStartScheduledExaminationPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();

            // radiology examinations are done in radiology, not by doctor (see UpdateStateBeingExamined)
            PlannedExaminationState plannedExamination = procedureComponent?.m_state.m_procedureQueue.m_plannedExaminationStates
                .FirstOrDefault(pes => !RadiologyHelper.IsRadiologyExamination(pes.m_examination.Entry));
            GameDBExamination examination = plannedExamination?.m_examination.Entry;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, try to start scheduled examination {examination?.DatabaseID.ToString() ?? "NULL"}");

            if (examination != null)
            {
                ProcedureSceneAvailability procedureAvailabilty = procedureComponent.GetProcedureAvailabilty(
                    examination.Procedure, __instance.m_entity, __instance.m_state.m_doctor.GetEntity(), null, null, AccessRights.PATIENT_PROCEDURE, null, EquipmentListRules.ONLY_FREE);

                if (procedureAvailabilty == ProcedureSceneAvailability.AVAILABLE)
                {
                    __instance.m_entity.GetComponent<SpeechComponent>().HideBubble();

                    procedureComponent.StartExamination(examination, __instance.m_entity, __instance.m_state.m_doctor.GetEntity(), null, null, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ONLY_FREE);

                    __instance.m_state.m_doctor.GetEntity().GetComponent<EmployeeComponent>().SetReserved(examination.DatabaseID.ToString(), __instance.m_entity);
                    __instance.m_state.m_doctor.GetEntity().GetComponent<BehaviorDoctor>().CurrentPatient = __instance.m_entity;

                    if (!__instance.GetComponent<WalkComponent>().IsSitting())
                    {
                        __instance.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                    }

                    procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Remove(plannedExamination);

                    __instance.m_state.m_waitingForPlayer = false;
                }
                else if ((procedureAvailabilty & ProcedureSceneAvailability.DOCTOR_CAN_NOT_PRESCRIBE) > (ProcedureSceneAvailability)0)
                {
                    procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Remove(plannedExamination);
                }
                else if ((!__instance.GetComponent<HospitalizationComponent>().IsHospitalized())
                    && NextDepartmentHelper.IsEquipmentMissing(examination, __instance.m_state.m_doctor.GetEntity()))
                {
                    // would be tried again in every update and block the doctor
                    NextDepartmentHelper.SolveMissingEquipment(__instance, examination);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.TryToScheduleExamination))]
        public static bool TryToScheduleExaminationPrefix(bool automaticallyChangeDepartment, BehaviorPatient __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = false;

            bool hospitalized = __instance.GetComponent<HospitalizationComponent>().IsHospitalized();

            if (hospitalized && HospitalizedPatientExaminationHelper.IsNothingToSelect(__instance))
            {
                // e.g. the patient waits for results of lab tests
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, try to schedule examination, change department {automaticallyChangeDepartment}");

            Entity doctor = __instance.m_state.m_doctor.GetEntity();

            if (hospitalized && HospitalizedPatientDiagnosisHelper.IsNeeded(__instance.GetComponent<HospitalizationComponent>()))
            {
                // symptoms are clear, the patient waits for the doctor, not for another examination
                return false;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            GameDBExamination examination = procedureComponent.SelectExaminationForMedicalCondition(__instance.m_state.m_medicalCondition, __instance.m_state.m_department.GetEntity(), null, true);

            if (examination != null)
            {
                if (RadiologyHelper.IsRadiologyExamination(examination) && (!hospitalized))
                {
                    // selected only when some radiology department can do it
                    RadiologyHelper.PlanExaminations(__instance, examination);

                    __result = true;
                    return false;
                }

                if (examination.Procedure.RequiredDoctorQualifications != null)
                {
                    Room examinationRoom = __instance.GetExaminationRoom(examination);
                    ProcedureSceneAvailability procedureAvailabilty = procedureComponent.GetProcedureAvailabilty(
                        examination.Procedure, __instance.m_entity, doctor, null, null, AccessRights.PATIENT_PROCEDURE, examinationRoom, EquipmentListRules.ANY);

                    if (ProcedureScene.IsProcedureAvailable(procedureAvailabilty))
                    {
                        procedureComponent.PlanExamination(examination);

                        __result = true;
                        return false;
                    }
                }
                
                // not implemented yet
            }
            else if (hospitalized)
            {
                // hospitalized patient stays in bed (as in vanilla)
                HospitalizedPatientExaminationHelper.SetNothingToSelect(__instance);
            }
            else
            {
                if (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                {
                    if (LabResultsHelper.HasUnfinishedTest(__instance))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing else to examine, going to wait for results of lab tests");

                        __instance.GoToWaitingRoom();
                        __instance.UnreserveEmployees(true, false, false, true, false, false);

                        __result = true;
                        return false;
                    }

                    if (NextDepartmentHelper.TryToChangeDepartment(__instance)
                        || NextDepartmentHelper.TryToHospitalizeInObservationRoom(__instance))
                    {
                        __result = true;
                        return false;
                    }

                    __instance.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Unhappy, 5f);
                    __instance.m_state.m_medicalCondition.m_ambiguous = true;

                    NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_AMBIGUOUS_DIAGNOSIS, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                    // doctor have to fill report
                    var doctorEmployeeComponent = doctor.GetComponent<EmployeeComponent>();
                    var doctorProcedureComponent = doctor.GetComponent<ProcedureComponent>();
                    var fillingReportProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.DoctorFillingReports);

                    if (doctorProcedureComponent.GetProcedureAvailabilty(fillingReportProcedure, doctor, doctorEmployeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                    {
                        doctorProcedureComponent.StartProcedure(fillingReportProcedure, doctor, doctorEmployeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                    }

                    __instance.GoToWaitingRoom();
                    __instance.UnreserveEmployees(true, false, false, true, false, false);

                    __instance.SwitchState(PatientState.BlockedByAmbiguousResults);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.Update))]
        public static bool UpdatePrefix(float deltaTime, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (deltaTime <= 0f)
            {
                return false;
            }

            PatientOrderHelper.UpdateArrival(__instance);

            if (__instance.m_state.m_fromLevelNoCollapse)
            {
                __instance.m_state.m_medicalCondition.ResetCollapseTimes(__instance);
                __instance.m_state.m_collapseProcedure = null;
                __instance.m_state.m_collapseSymptom = null;
            }

            if (((__instance.m_state.m_collapseSymptom != null) || (__instance.m_state.m_collapseProcedure != null)) && (!__instance.m_state.m_medicalCondition.HasActiveHazardSymptom()))
            {
                __instance.m_state.m_collapseProcedure = null;
                __instance.m_state.m_collapseSymptom = null;

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, error: reset a collapse still triggered with no critical symptoms left");
            }

            if ((__instance.m_state.m_patientState != PatientState.Spawned) && (__instance.m_state.m_patientState != PatientState.ReservingAmbulance))
            {
                MedicalConditionChange medicalConditionChange = __instance.m_state.m_medicalCondition.Update(deltaTime, __instance.m_entity);
                if ((medicalConditionChange == MedicalConditionChange.SymptomActivated) && __instance.GetComponent<HospitalizationComponent>().IsHospitalized())
                {
                    __instance.GetComponent<HospitalizationComponent>().ActivatedSymptomCheck(deltaTime);
                }
            }

            if (__instance.m_state.m_patientState == PatientState.OverriddenByHospitalization)
            {
                // patient hospitalized before coming to reception or waiting room
                CollapseHelper.StartTimers(__instance);
            }

            __instance.m_state.m_timeInState += deltaTime;

            // check patient waiting time
            switch (__instance.m_state.m_patientState)
            {
                case PatientState.Spawned:
                case PatientState.SpawnedFromDisabledInsurance:
                case PatientState.GoingToDoctor:
                case PatientState.BeingExamined:
                case PatientState.GoingToTreatment:
                case PatientState.BeingTreated:
                case PatientState.BlockedByNoTreatment:
                case PatientState.GoingToPharmacy:
                case PatientState.GoingToPharmacyChair:
                case PatientState.WaitingSittingInPharmacy:
                case PatientState.WaitingStandingInPharmacy:
                case PatientState.BuyingMedicine:
                case PatientState.Leaving:
                case PatientState.Left:
                case PatientState.OverriddenByHospitalization:
                case PatientState.ReservingAmbulance:
                case PatientState.WaitingForAmbulance:
                case PatientState.DeliveredByAmbulance:
                case PatientState.GoingToCollapse:
                case PatientState.Collapsing:
                case PatientState.Dead:
                    // do not check patient waititng time
                    break;

                case PatientState.Idle:
                case PatientState.GoingToReception:
                case PatientState.GoingToReceptionist:
                case PatientState.ExaminedAtReception:
                case PatientState.FindQueueMachine:
                case PatientState.GoToQueueMachine:
                case PatientState.UseQueueMachine:
                case PatientState.Wandering:
                case PatientState.GoingToWaitingRoom:
                case PatientState.WaitingGoingToChair:
                case PatientState.WaitingSitting:
                case PatientState.WaitingStandingIdle:
                case PatientState.WaitingBeingCalled:
                case PatientState.FulfillingNeeds:
                case PatientState.BlockedByAmbiguousResults:
                case PatientState.BlockedByComplicatedDiagnosis:
                case PatientState.GoingToStatLab:
                default:
                    {
                        // check patient waiting time
                        float secondsToLeave = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Vanilla.PatientLeaveTimeHours() - Tweakable.Vanilla.PatientLeaveWarningHours());

                        if ((__instance.m_state.m_fVisitDuration < secondsToLeave) && ((__instance.m_state.m_fVisitDuration + deltaTime) >= secondsToLeave))
                        {
                            NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_PATIENT_LONG_VISIT, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                        }

                        __instance.m_state.m_fVisitDuration += deltaTime;
                    }
                    break;
            }

            // waiting time has to be counted here: with scattered update the state is updated only every second frame,
            // but deltaTime is the time of one frame (vanilla counts only half of the waiting time)
            if ((__instance.m_state.m_patientState == PatientState.WaitingSitting)
                || (__instance.m_state.m_patientState == PatientState.WaitingStandingIdle))
            {
                BehaviorPatientPatch.UpdateWaitingTime(__instance, deltaTime);
            }
            else if (__instance.m_state.m_patientState == PatientState.BeingExamined)
            {
                BehaviorPatientPatch.UpdatePlayerControlWaitingTime(__instance, deltaTime);
            }

            var oddFrameHelper = new PrivateFieldAccessHelper<BehaviorPatient, bool>("m_oddFrame", __instance);

            oddFrameHelper.Field = !oddFrameHelper.Field;

            //if ((__instance.m_state.m_patientState == PatientState.WaitingSittingInPharmacy) 
            //    || (__instance.m_state.m_patientState == PatientState.WaitingStandingInPharmacy) 
            //    || (__instance.m_state.m_patientState == PatientState.BuyingMedicine))
            //{
            //    Hospital.Instance.m_currentHospitalStatus.m_patientsWaitingForPharmacy++;
            //}

            if ((!oddFrameHelper.Field) && SettingsManager.Instance.m_gameSettings.m_scatteredUpdate)
            {
                return false;
            }

            if (__instance.m_examinationsDirty)
            {
                __instance.GetComponent<ProcedureComponent>().UpdateAllExaminationsForMedicalCondition(__instance.m_state.m_medicalCondition, -1, false);
                __instance.m_examinationsDirty = false;
            }

            bool activePatient = true;

            switch (__instance.m_state.m_patientState)
            {
                case PatientState.Spawned:
                    {
                        __instance.UpdateStateSpawned();
                        activePatient = false;
                    }
                    break;
                case PatientState.SpawnedFromDisabledInsurance:
                    {
                        activePatient = false;
                        __instance.m_state.m_hidden = true;
                    }
                    break;
                case PatientState.Idle:
                    __instance.UpdateStateIdle();
                    break;
                case PatientState.GoingToReception:
                    __instance.UpdateStateGoingToReception();
                    break;
                case PatientState.GoingToReceptionist:
                    __instance.UpdateStateGoingToReceptionist();
                    break;
                case PatientState.ExaminedAtReception:
                    __instance.UpdateStateExaminedAtReception();
                    break;
                case PatientState.FindQueueMachine:
                    __instance.UpdateStateFindQueueMachine();
                    break;
                case PatientState.GoToQueueMachine:
                    __instance.UpdateStateGoingToQueueMachine();
                    break;
                case PatientState.UseQueueMachine:
                    __instance.UpdateStateUsingQueueMachine();
                    break;
                case PatientState.Wandering:
                    break;
                case PatientState.GoingToWaitingRoom:
                    __instance.UpdateStateGoingToWaitingRoom();
                    break;
                case PatientState.WaitingGoingToChair:
                    __instance.UpdateStateGoingToChair();
                    break;
                case PatientState.WaitingSitting:
                    __instance.UpdateStateWaitingStandingIdle(deltaTime);
                    break;
                case PatientState.WaitingStandingIdle:
                    __instance.UpdateStateWaitingStandingIdle(deltaTime);
                    break;
                case PatientState.WaitingBeingCalled:
                    __instance.UpdateStateBeingCalled();
                    break;
                case PatientState.FulfillingNeeds:
                    __instance.UpdateStateFulfillingNeeds();
                    break;
                case PatientState.GoingToDoctor:
                    __instance.UpdateStateGoingToDoctor(deltaTime);
                    break;
                case PatientState.BeingExamined:
                    __instance.UpdateStateBeingExamined();
                    break;
                case PatientState.GoingToTreatment:
                    __instance.UpdateStateGoingToTreatment();
                    break;
                case PatientState.BeingTreated:
                    __instance.UpdateStateBeingTreated();
                    break;
                case PatientState.BlockedByAmbiguousResults:
                    __instance.UpdateStateBlockedByAmbiguousResults();
                    break;
                case PatientState.BlockedByComplicatedDiagnosis:
                    __instance.UpdateStateBlockedByComplicatedDiagnosis();
                    break;
                case PatientState.BlockedByNoTreatment:
                    if (ObservationHelper.IsWaitingForBed(__instance))
                    {
                        // vanilla would send the patient directly to ward
                        ObservationHelper.TryToLeaveClinic(__instance);
                    }
                    else
                    {
                        __instance.UpdateStateBlockedByNoTreatment();
                    }
                    break;
                case PatientState.GoingToPharmacy:
                    break;
                case PatientState.GoingToPharmacyChair:
                    break;
                case PatientState.WaitingSittingInPharmacy:
                    break;
                case PatientState.WaitingStandingInPharmacy:
                    break;
                case PatientState.BuyingMedicine:
                    break;
                case PatientState.Leaving:
                    __instance.UpdateStateLeaving();
                    break;
                case PatientState.Left:
                    {
                        __instance.UpdateStateLeft();
                        activePatient = false;
                    }
                    break;
                case PatientState.OverriddenByHospitalization:
                    break;
                case PatientState.GoingToStatLab:
                    break;
                case PatientState.ReservingAmbulance:
                    break;
                case PatientState.WaitingForAmbulance:
                    break;
                case PatientState.DeliveredByAmbulance:
                    break;
                case PatientState.GoingToCollapse:
                    __instance.UpdateStateGoingToCollapse();
                    break;
                case PatientState.Collapsing:
                    __instance.UpdateStateCollapsing();
                    break;
                case PatientState.Dead:
                    break;
                default:
                    activePatient = false;
                    break;
            }

            if (activePatient)
            {
                Hospital.Instance.m_currentHospitalStatus.m_hadAnyActiveCharactersThisFrame = true;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateBeingCalled")]
        public static bool UpdateStateBeingCalledPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // patient called by doctor has running procedure of the call
            if ((!__instance.GetComponent<ProcedureComponent>().IsBusy()) && RadiologyCallHelper.IsCalledByLabSpecialist(__instance))
            {
                RadiologyCallHelper.UpdateBeingCalled(__instance);
                return false;
            }

            // allow original method to run
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.UncoverSymptomsFromLastExamination))]
        public static bool UncoverSymptomsFromLastExaminationPrefix(ProcedureScript procedureScript, BehaviorPatient __instance, ref int __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!RadiologyReportHelper.AreResultsDelayed(procedureScript)))
            {
                // allow original method to run
                return true;
            }

            // results are known when the lab specialist finishes the report, see RadiologyReportHelper.ApplyResults
            __result = __instance.GetComponent<HospitalizationComponent>().IsHospitalized() ? RadiologyReportHelper.UnknownResults : 0;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateBeingExamined")]
        public static bool UpdateStateBeingExamined(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if ((!procedureComponent.IsBusy()) && (!walkComponent.IsBusy()))
            {
                if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                {
                    LabResultsHelper.GiveResults(__instance);
                    RadiologyHelper.CancelUselessExaminations(__instance);

                    if ((__instance.m_state.m_doctor.GetEntity() == null) || RadiologyHelper.IsInRadiology(__instance))
                    {
                        // doctor is released when patient goes to radiology (doctor assigned by player is kept, but is not there)
                        // patient waits for next radiology examination or returns to his/her department
                        __instance.GoToWaitingRoom();
                        return false;
                    }

                    if (RadiologyHelper.IsRadiologyNext(__instance))
                    {
                        RadiologyHelper.GoToWaitingRoom(__instance);
                        return false;
                    }

                    if (ObservationHelper.TryToLeaveClinic(__instance))
                    {
                        // patient goes to observation room, waits for a bed in waiting room or goes home
                        return false;
                    }

                    if (BehaviorPatientPatch.IsDoctorNeeded(__instance) && BehaviorPatientPatch.ReleaseDoctorWithCriticalNeed(__instance))
                    {
                        // doctor has to fulfill critical need, patient goes to waiting room
                        return false;
                    }

                    if (__instance.GetControlMode() == PatientControlMode.AI)
                    {
                        if (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count > 0)
                        {
                            __instance.TryToStartScheduledTreatment(EquipmentListRules.ONLY_FREE, 0);
                        }
                        else if (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                        {
                            __instance.TryToStartScheduledExamination();
                        }
                        else if (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                        {
                            var diagnosisResult = __instance.Diagnose(__instance.m_state.m_department.GetEntity().m_departmentPersistentData.m_thresholdOfCertainty, true);

                            switch (diagnosisResult)
                            {
                                case DiagnosisResult.DIAGNOSED:
                                    return false;
                                case DiagnosisResult.COMPLICATED:
                                    {
                                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_COMPLICATED_DIAGNOSIS, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                                        __instance.SwitchState(PatientState.BlockedByComplicatedDiagnosis);

                                        return false;
                                    }
                                default:
                                    {
                                        // no planned treatments, no planned examinations, no diagnose
                                        // try to schedule some examination

                                        __instance.TryToScheduleExamination();
                                    }
                                    break;
                            }
                        }
                        else if (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition != null)
                        {
                            // patient is diagnosed

                            if (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count == 0)
                            {
                                if (__instance.HasBeenCorrectlyTreated())
                                {
                                    __instance.SendHome();
                                    InsuranceManager.Instance.UpdateInsuranceCompanyRequirementsAndObjectives(InsuranceCheckMode.IMMEDIATE);
                                    __instance.Leave(true, false, false);
                                }
                                else
                                {
                                    __instance.TryToScheduleTreatments(false);
                                }
                            }
                            else
                            {
                                __instance.TryToStartScheduledTreatment(EquipmentListRules.ONLY_FREE, 0);
                            }
                        }
                    }
                    else
                    {
                        // patient is controlled by player

                        if (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count > 0)
                        {
                            __instance.TryToStartScheduledTreatment(EquipmentListRules.ONLY_FREE, 0);
                            __instance.m_state.m_waitingForPlayer = false;
                        }
                        else if (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                        {
                            __instance.TryToStartScheduledExamination();
                            __instance.m_state.m_waitingForPlayer = false;
                        }
                        else if (BehaviorPatientPatch.IsTreatmentFinished(__instance))
                        {
                            // player selected the diagnosis after the treatment
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, controlled by player, diagnosed and already treated");

                            __instance.m_state.m_waitingForPlayer = false;
                            BehaviorPatientPatch.FinishTreatment(__instance);
                        }
                        else if (__instance.m_state.m_waitingForPlayer)
                        {
                            __instance.CheckPlayerControlTimes(__instance.m_state.m_playerControlwaitingTime);
                        }
                        else
                        {
                            if (__instance.GetComponent<ProcedureComponent>().m_state.m_lastProcedureID != null)
                            {
                                if (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                                {
                                    NotificationManager.GetInstance().AddMessage(
                                        __instance.m_entity, Notifications.Vanilla.NOTIF_WAITING_FOR_PLAYER_DIAGNOSIS,
                                        StringTable.GetInstance().GetLocalizedText(__instance.GetComponent<ProcedureComponent>().m_state.m_lastProcedureID, new string[0]),
                                        string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                                }
                                else
                                {
                                    NotificationManager.GetInstance().AddMessage(
                                        __instance.m_entity, Notifications.Vanilla.NOTIF_WAITING_FOR_PLAYER_TREATMENT,
                                        StringTable.GetInstance().GetLocalizedText(__instance.GetComponent<ProcedureComponent>().m_state.m_lastProcedureID, new string[0]),
                                        string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                                }

                                __instance.m_entity.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Waiting, -1f);
                                __instance.m_state.m_waitingForPlayer = true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateBeingTreated")]
        public static bool UpdateStateBeingTreatedPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if ((!procedureComponent.IsBusy()) && (!walkComponent.IsBusy()))
            {
                if (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count == 0)
                {
                    if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                    {
                        if (BehaviorPatientPatch.IsTreatmentFinished(__instance))
                        {
                            BehaviorPatientPatch.FinishTreatment(__instance);
                        }
                        else if (__instance.GetControlMode() != PatientControlMode.AI)
                        {
                            // patient is controlled by player, player decides about the next step
                            BehaviorPatientPatch.ReturnToDoctor(__instance);
                        }
                        else if (BehaviorPatientPatch.TryToPlanMissingTreatment(__instance))
                        {
                            // main symptom is not treated yet, treatment was planned or patient goes elsewhere
                            return false;
                        }
                        else
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, something wrong with patient, cannot treat?");

                            __instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                            __instance.m_state.m_waitingForPlayer = false;

                            __instance.SendHome();
                            __instance.Leave(false, false, false);
                        }
                    }
                }
                else
                {
                    if (ObservationHelper.TryToLeaveClinic(__instance))
                    {
                        // patient goes to observation room, waits for a bed in waiting room or goes home
                        return false;
                    }

                    if (BehaviorPatientPatch.ReleaseDoctorWithCriticalNeed(__instance))
                    {
                        // doctor has to fulfill critical need, patient goes to waiting room
                        return false;
                    }

                    if (!BehaviorPatientPatch.IsWithDoctor(__instance))
                    {
                        // previous treatment was in another room and the doctor was released, he/she can have another patient
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, next treatment planned, patient is not with doctor, going to waiting room");

                        __instance.GoToWaitingRoom();
                        return false;
                    }

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, planned treatments {string.Join(", ", procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Select(pts => pts.m_treatment.Entry.DatabaseID.ToString()).ToArray())}");

                    for (int i = 0; i < procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count; i++)
                    {
                        var plannedTreatment = procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates[i];

                        if (__instance.TryToStartScheduledTreatment(EquipmentListRules.ONLY_FREE, i))
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, selected treatment {plannedTreatment.m_treatment.Entry.DatabaseID}");

                            break;
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateBlockedByAmbiguousResults")]
        public static bool UpdateStateBlockedByAmbiguousResultsPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if ((!procedureComponent.IsBusy()) && (!walkComponent.IsBusy()))
            {
                if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                {
                    if ((procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count > 0)
                        || (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                        || (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition != null))
                    {
                        // we are in waiting room, but we are not waiting
                        __instance.SwitchState(PatientState.GoingToWaitingRoom);
                    }
                    else if (__instance.m_state.m_timeInState > DayTime.Instance.IngameTimeHoursToRealTimeSeconds((float)Tweakable.Mod.AmbiguousLeaveMinutes() / 60f))
                    {
                        __instance.SendHome();
                        __instance.Leave(false, false, false);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateBlockedByComplicatedDiagnosis")]
        public static bool UpdateStateBlockedByComplicatedDiagnosisPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if ((!procedureComponent.IsBusy()) && (!walkComponent.IsBusy()))
            {
                if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                {
                    if (__instance.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                    {
                        __instance.SwitchState(PatientState.BeingExamined);
                    }
                    else if (__instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition != null)
                    {
                        __instance.SwitchState(PatientState.BeingExamined);
                    }
                    else if (__instance.GetControlMode() == PatientControlMode.AI)
                    {
                        if (__instance.m_state.m_timeInState > DayTime.Instance.IngameTimeHoursToRealTimeSeconds((float)Tweakable.Mod.ComplicatedDecisionMinutes() / 60f))
                        {
                            bool scheduled = __instance.TryToScheduleExamination(false);

                            if (__instance.m_state.m_patientState != PatientState.BlockedByComplicatedDiagnosis)
                            {
                                // patient waits for results of lab tests, was sent to other department or observation room, or has ambiguous results
                                return false;
                            }

                            if (scheduled)
                            {
                                __instance.SwitchState(PatientState.BeingExamined);
                            }
                            else
                            {
                                __instance.SendHome();
                                __instance.Leave(false, false, false);
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateExaminedAtReception")]
        public static bool UpdateStateExaminedAtReceptionPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
            {
                if (ReceptionRegistrationHelper.IsWaitingForRegistration(__instance))
                {
                    if (__instance.m_state.m_nurse != null)
                    {
                        // receptionist is held only by the registration
                        __instance.UnreserveEmployees(false, true, false, false, true, false);
                        __instance.m_state.m_nurse = null;
                    }

                    if (BehaviorPatientPatch.HandleDiedSentHome(__instance))
                    {
                        __instance.FreeWaitingRoom();
                    }
                    else
                    {
                        ReceptionRegistrationHelper.UpdateWaiting(__instance);
                    }

                    return false;
                }

                __instance.FreeWaitingRoom();
                __instance.EnsureDepartment();

                if (__instance.m_state.m_nurse != null)
                {
                    __instance.UnreserveEmployees(false, true, false, false, true, false);
                }

                __instance.m_state.m_nurse = null;
                __instance.m_state.m_finishedAtReception = true;
                
                if (__instance.m_state.m_department.GetEntity().m_departmentPersistentData.m_allPatientsControlled)
                {
                    __instance.SetPlayerControl();
                }

                __instance.SwitchState(PatientState.Idle);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), nameof(BehaviorPatient.UpdateStateFindQueueMachine))]
        public static bool UpdateStateFindQueueMachinePrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
            {
                if (MapScriptInterfacePatch.IsInDestinationRoom(__instance.m_entity))
                {
                    Room currentRoom = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>().GetDestinationTile(), __instance.GetComponent<WalkComponent>().GetFloorIndex());
                    TileObject queueMachine = MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                        __instance.m_entity, null, __instance.GetComponent<GridComponent>().GetGridPosition(),
                        currentRoom, Tags.Vanilla.Queue, AccessRights.PATIENT, false, null, false);

                    if (queueMachine != null)
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, found free queue machine");

                        __instance.m_entity.GetComponent<WalkComponent>().SetDestination(queueMachine.GetDefaultUsePosition(), queueMachine.GetFloorIndex(), MovementType.WALKING);
                        __instance.m_entity.GetComponent<UseComponent>().ReserveObject(queueMachine);

                        __instance.SwitchState(PatientState.GoToQueueMachine);

                        return false;
                    }
                }

                if (!__instance.GetComponent<WalkComponent>().IsBusy())
                {
                    // no free queue machine
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no free queue machine, going to waiting room");

                    __instance.m_state.m_usedQueueMachine = true;
                    __instance.SwitchState(PatientState.GoingToWaitingRoom);

                    return false;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateFulfillingNeeds")]
        public static bool UpdateStateFulfillingNeedsPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // need to fulfill some needs
            // check if not fulfilling

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                if ((__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript != null)
                    && (__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_state == ProcedureScriptPatch.STATE_RESERVED))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, planned procedure {__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_scriptName}, activating");

                    __instance.FreeWaitingRoom();
                    __instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().Activate();

                    return false;
                }

                if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, fulfilling need finished or not started yet");

                    if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, fulfilling need finished");

                        if (!BehaviorPatientPatch.HandleDiedSentHomeFulfillNeeds(__instance))
                        {
                            if (!__instance.m_state.m_finishedAtReception)
                            {
                                // nothing to do
                                __instance.SwitchState(PatientState.Idle);
                            }
                            else
                            {
                                BehaviorPatientPatch.UpdateWaitingTime(__instance, __instance.m_state.m_timeInState);

                                // go to waiting room
                                __instance.GoToWaitingRoom();
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateGoingToChair")]
        public static bool UpdateStateGoingToChairPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, this method should not be called!");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateGoingToDoctor")]
        public static bool UpdateStateGoingToDoctorPrefix(BehaviorPatient __instance, float deltaTime)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (RadiologyCallHelper.IsCalledByLabSpecialist(__instance))
            {
                RadiologyCallHelper.UpdateGoingToRoom(__instance);
                return false;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                __instance.CheckRoomSatisfactionBonuses();

                if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                {
                    if (!__instance.CheckDoctorValid(false))
                    {
                        __instance.UnreserveEmployees(true, false, false, true, false, false);
                        __instance.GoToWaitingRoom();

                        return false;
                    }

                    BehaviorDoctor component = __instance.m_state.m_doctor.GetEntity().GetComponent<BehaviorDoctor>();
                    if (!__instance.GetComponent<WalkComponent>().IsSitting())
                    {
                        __instance.GetComponent<AnimModelComponent>().SetDirection(component.GetInteractionOrientation(__instance.m_entity));
                    }

                    __instance.UpdateWaitingTimeModifiers();
                    __instance.SwitchState(PatientState.BeingExamined);
                    __instance.m_state.m_waitingForPlayer = false;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateGoingToReception")]
        public static bool UpdateStateGoingToReceptionPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if ((!__instance.GetComponent<WalkComponent>().IsBusy()) || MapScriptInterfacePatch.IsInDestinationRoom(__instance.m_entity))
            {
                __instance.GetComponent<WalkComponent>().Stop();
                __instance.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                __instance.SwitchState(PatientState.Idle);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateGoingToReceptionist")]
        public static bool UpdateStateGoingToReceptionistPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                if ((__instance.m_state.m_nurse == null) || (__instance.m_state.m_nurse.GetEntity() == null))
                {
                    __instance.SwitchState(PatientState.Idle);
                }
                else if (__instance.m_state.m_nurse.GetEntity().GetComponent<BehaviorNurse>().m_state.m_nurseState == NurseState.Idle)
                {
                    // nurse is "idle"
                    GameDBExamination examination = Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.Reception);

                    __instance.GetComponent<ProcedureComponent>().StartExamination(examination, __instance.m_entity, null, __instance.m_state.m_nurse.GetEntity(), null, AccessRights.PATIENT_PROCEDURE, EquipmentListRules.ONLY_FREE);
                    __instance.m_state.m_nurse.GetEntity().GetComponent<EmployeeComponent>().SetReserved(Examinations.Vanilla.Reception, __instance.m_entity);
                    __instance.SwitchState(PatientState.ExaminedAtReception);
                }
                else if (__instance.m_state.m_nurse.GetEntity().GetComponent<BehaviorNurse>().m_state.m_nurseState == NurseState.GoingToWorkplace)
                {
                    // nurse is going to workplace
                    // just wait
                }
                else
                {
                    // nurse is doing something else
                    // release nurse and return to queue

                    __instance.UnreserveEmployees(false, true, false, false, true, false);
                    __instance.SwitchState(PatientState.Idle);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateGoingToWaitingRoom")]
        public static bool UpdateStateGoingToWaitingRoomPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
            {
                if (MapScriptInterfacePatch.IsInDestinationRoom(__instance.m_entity))
                {
                    CollapseHelper.StartTimers(__instance);

                    if (__instance.m_state.m_usedQueueMachine)
                    {
                        // patient goes to queue machine always when he/she comes to waiting room
                        __instance.m_state.m_usedQueueMachine = false;

                        Room currentRoom = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>());

                        __instance.m_state.m_waitingRoom = currentRoom;
                        __instance.m_state.m_waitingRoom.GetEntity().EnqueueCharacter(__instance.m_entity, true);
                        __instance.CheckRoomSatisfactionBonuses();

                        __instance.SwitchState(PatientState.WaitingStandingIdle);
                    }
                    else
                    {
                        __instance.SwitchState(PatientState.FindQueueMachine);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateIdle")]
        private static bool UpdateStateIdlePrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // "Idle" state can be:
            // - after spawning patient
            // - after coming to reception
            // - waiting in reception

            if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
            {
                if (!__instance.GetComponent<WalkComponent>().IsBusy())
                {
                    if (!__instance.m_state.m_finishedAtReception)
                    {
                        // patient is standing somewhere
                        // it can be after spawning or in reception

                        Room currentRoom = MapScriptInterface.Instance.GetRoomAt(__instance.GetComponent<WalkComponent>());

                        if ((currentRoom == null)
                            || (currentRoom.m_roomPersistentData.m_roomType != Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.Reception)))
                        {
                            // we are spawned
                            // go to reception or waiting room

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, department {__instance.GetDepartment().m_departmentPersistentData.m_departmentType.m_id}");

                            Room room = SpecializedClinicHelper.FindReception(__instance);

                            if (room != null)
                            {
                                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, __instance.GetAccessRights());

                                if (position != Vector2i.ZERO_VECTOR)
                                {
                                    __instance.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);

                                    __instance.SwitchState(PatientState.GoingToReception);
                                }
                            }
                            else
                            {
                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no reception");

                                room = SpecializedClinicHelper.FindWaitingRoom(__instance);

                                if (room != null)
                                {
                                    Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, __instance.GetAccessRights());

                                    if (position != Vector2i.ZERO_VECTOR)
                                    {
                                        // no reception examination, doctor has to start with interview
                                        __instance.ScheduleExamination(Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.Interview));
                                        __instance.m_state.m_finishedAtReception = true;
                                        BehaviorPatientPatch.SetPriorityWithoutReception(__instance);

                                        __instance.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);

                                        __instance.SwitchState(PatientState.GoingToWaitingRoom);
                                    }
                                }
                                else
                                {
                                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no waiting room");

                                    __instance.SendHome();
                                    __instance.Leave(false, false, false);
                                }
                            }

                            return false;
                        }
                        else
                        {
                            // patient is waiting in reception
                            if (CollapseHelper.TryToCollapse(__instance))
                            {
                                return false;
                            }

                            if ((!BehaviorPatientPatch.HandleDiedSentHomeFulfillNeeds(__instance))
                                && (!__instance.GetComponent<WalkComponent>().IsBusy()))
                            {
                                // we are on reception
                                // check if there is receptionist

                                List<Entity> receptionists =
                                    MapScriptInterfacePatch.FindNursesAssignedToRoom(
                                        currentRoom, false,
                                        __instance.m_state.m_department.GetEntity(),
                                        Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.Receptionist),
                                        Database.Instance.GetEntry<GameDBSkill>(Skills.Vanilla.SKILL_NURSE_SPEC_RECEPTIONIST));

                                if (receptionists.Count != 0)
                                {
                                    if ((__instance.m_state.m_waitingRoom == null) || (__instance.m_state.m_waitingRoom.GetEntity() == null))
                                    {
                                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no reception set");

                                        __instance.m_state.m_waitingRoom = currentRoom;
                                        __instance.m_state.m_waitingRoom.GetEntity().EnqueueCharacter(__instance.m_entity, true);
                                    }

                                    if (__instance.m_state.m_waitingRoom.GetEntity().IsCharactersTurn(__instance.m_entity))
                                    {
                                        Entity receptionist = receptionists
                                            .Where(r => r.GetComponent<BehaviorNurse>().IsFree())
                                            .OrderBy(r =>
                                            {
                                                Vector2i receptionistPosition = r.GetComponent<BehaviorNurse>().GetInteractionPosition();
                                                Vector2i entityPosition = __instance.GetComponent<WalkComponent>().GetCurrentTile();

                                                return (receptionistPosition - entityPosition).LengthSquared();
                                            }).
                                            FirstOrDefault();

                                        if (receptionist != null)
                                        {
                                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, on turn, going to receptionist {receptionist.Name}");

                                            Vector2i interactionPosition = receptionist.GetComponent<BehaviorNurse>().GetInteractionPosition();

                                            __instance.GetComponent<WalkComponent>().SetDestination(interactionPosition, receptionist.GetComponent<WalkComponent>().GetFloorIndex(), MovementType.WALKING);

                                            __instance.FreeWaitingRoom();

                                            __instance.m_state.m_nurse = receptionist;

                                            // reserve nurse by patient
                                            receptionist.GetComponent<BehaviorNurse>().CurrentPatient = __instance.m_entity;

                                            __instance.SwitchState(PatientState.GoingToReceptionist);
                                            return false;
                                        }
                                    }

                                    if (!__instance.TryToSit(null, false))
                                    {
                                        __instance.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.CouldNotSit);

                                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no chair");

                                        if (!__instance.TryToStand(false, false))
                                        {
                                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no place to stand, search for waiting room");

                                            if (__instance.m_state.m_waitingRoom != null)
                                            {
                                                __instance.m_state.m_waitingRoom.GetEntity().DequeueCharacter(__instance.m_entity);
                                            }

                                            Room room = SpecializedClinicHelper.FindWaitingRoom(__instance);

                                            if (room != null)
                                            {
                                                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, __instance.GetAccessRights());

                                                if (position != Vector2i.ZERO_VECTOR)
                                                {
                                                    __instance.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);

                                                    __instance.SwitchState(PatientState.GoingToWaitingRoom);
                                                }
                                            }
                                            else
                                            {
                                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no waiting room");

                                                __instance.SendHome();
                                                __instance.Leave(false, false, false);
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no receptionist, search for waiting room");

                                    Room room = SpecializedClinicHelper.FindWaitingRoom(__instance);

                                    if (room != null)
                                    {
                                        Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, __instance.GetAccessRights());

                                        if (position != Vector2i.ZERO_VECTOR)
                                        {
                                            __instance.GetComponent<BehaviorPatient>().ScheduleExamination(Database.Instance.GetEntry<GameDBExamination>(Examinations.Vanilla.Interview));
                                            __instance.GetComponent<BehaviorPatient>().m_state.m_finishedAtReception = true;
                                            BehaviorPatientPatch.SetPriorityWithoutReception(__instance);

                                            __instance.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);

                                            __instance.SwitchState(PatientState.GoingToWaitingRoom);
                                        }
                                    }
                                    else
                                    {
                                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no waiting room");

                                        __instance.SendHome();
                                        __instance.Leave(false, false, false);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        // we are done on reception
                        // send patient to waiting room

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, done on reception, search for waiting room");

                        // tile reserved while waiting for registration (e.g. patient sent to other department meanwhile)
                        __instance.FreeWaitingRoom();

                        Room room = SpecializedClinicHelper.FindWaitingRoom(__instance);

                        if (room != null)
                        {
                            Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, __instance.GetAccessRights());

                            if (position != Vector2i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(position, room.GetFloorIndex(), MovementType.WALKING);

                                __instance.SwitchState(PatientState.GoingToWaitingRoom);
                            }
                        }
                        else
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no waiting room");

                            __instance.SendHome();
                            __instance.Leave(false, false, false);
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateLeaving")]
        public static bool UpdateStateLeavingPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                __instance.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                __instance.GetComponent<SpeechComponent>().HideBubble();
                __instance.m_state.m_hidden = true;

                // only patients of events are finished, other patients can return (unfinished lab tests, wrong diagnosis)
                if (__instance.m_state.m_eventState == PatientEventState.ACTIVE)
                {
                    __instance.m_state.m_eventState = PatientEventState.HOSPITAL_FINISHED;
                }

                __instance.SwitchState(PatientState.Left);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateSpawned")]
        public static bool UpdateStateSpawnedPrefix(BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.m_state.m_hidden = true;

            if ((DayTime.Instance.GetDayTimeHours() > __instance.m_state.m_fVisitTime) && (DayTime.Instance.GetDayTimeHours() < (__instance.m_state.m_fVisitTime + 0.1f)))
            {
                // returning patient was sent home on previous visit
                __instance.m_state.m_sentHome = false;

                if (!BehaviorPatientPatch.HandleDiedSentHome(__instance))
                {
                    InsuranceCompany insuranceCompany = InsuranceManager.Instance.GetInsuranceCompany(__instance.GetComponent<CharacterPersonalInfoComponent>().m_personalInfo.m_insuranceCompany.Entry);
                    if ((!__instance.m_state.m_fromLevel) && (!insuranceCompany.m_isContracted))
                    {
                        __instance.SwitchState(PatientState.SpawnedFromDisabledInsurance);
                        return false;
                    }

                    __instance.m_state.m_hidden = false;
                    __instance.m_state.m_fVisitDuration = 0f;

                    __instance.GetComponent<WalkComponent>().Floor = Hospital.Instance.GetGroundFloor();
                    Vector2i randomSpawnPosition = MapScriptInterface.Instance.GetRandomSpawnPosition();
                    __instance.GetComponent<WalkComponent>().ForceWorldPosition((float)randomSpawnPosition.m_x, (float)randomSpawnPosition.m_y);
                    __instance.GetComponent<MoodComponent>().m_state.m_needs = NeedsFactory.CreatePatientNeeds();
                    __instance.GetComponent<MoodComponent>().ResetSatisfaction();
                    __instance.GetComponent<MoodComponent>().UpdateSymptomDiscomfortModifiers();
                    __instance.GetComponent<MoodComponent>().UpdateTotalSatisfaction();

                    if ((__instance.m_state.m_medicalCondition.m_wrongDiagnoses != null) && (__instance.m_state.m_medicalCondition.m_wrongDiagnoses.Count > 0))
                    {
                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_WRONG_DIAGNOSIS_RETURNS, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
                    }

                    __instance.m_state.m_reservedWaitingRoomTile = Vector2i.ZERO_VECTOR;
                    __instance.m_state.m_medicalCondition.ResetCollapseTimes(__instance);

                    if (__instance.m_state.m_medicalCondition.HasImmobileSymptom())
                    {
                        if ((!__instance.m_state.m_fromLevel) && ((!insuranceCompany.m_isContracted) || (insuranceCompany.m_immobileSpawnedToday == 0)))
                        {
                            __instance.m_state.m_sentAway = true;

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, is immobile, sending home");

                            __instance.SwitchState(PatientState.SpawnedFromDisabledInsurance);
                            __instance.GetComponent<AnimModelComponent>().FadeOut(0f);

                            return false;
                        }

                        __instance.m_state.m_sentAway = false;
                        __instance.GetComponent<AnimModelComponent>().FadeIn(1f);
                        insuranceCompany.OnPatientSpawned(__instance.m_entity);
                        __instance.SwitchState(PatientState.ReservingAmbulance);
                    }
                    else
                    {
                        bool returning = BehaviorPatientPatch.IsReturningPatient(__instance);

                        Department departmentOfType = MapScriptInterface.Instance.GetDepartmentOfType(__instance.m_entity.GetComponent<BehaviorPatient>().BelongsToDepartment());

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, department {departmentOfType.m_departmentPersistentData.m_departmentType.m_id}, referal {__instance.m_state.m_fromReferral}");

                        if ((!returning) && __instance.m_state.m_fromReferral && (departmentOfType != null) && (departmentOfType.GetDepartmentType() != Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency)))
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, changing to department {departmentOfType.m_departmentPersistentData.m_departmentType.m_id}");

                            __instance.ChangeDepartment(departmentOfType, false, false, HospitalizationLevel.NONE);
                        }

                        __instance.m_state.m_sentAway = false;
                        __instance.m_state.m_waitingRoom = null;
                        __instance.m_state.m_finishedAtReception = returning;
                        __instance.m_state.m_usedQueueMachine = false;

                        // time to collapse starts in reception or waiting room
                        CollapseHelper.StopTimers(__instance);

                        if (returning)
                        {
                            BehaviorPatientPatch.PrepareReturningPatient(__instance);
                        }

                        __instance.GetComponent<AnimModelComponent>().FadeIn(1f);
                        insuranceCompany.OnPatientSpawned(__instance.m_entity);
                        __instance.SwitchState(PatientState.Idle);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateWaitingSitting")]
        public static bool UpdateStateWaitingSittingPrefix(float deltaTime, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, this method should not be called!");

            __instance.SendHome();
            __instance.Leave(false, false, false);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorPatient), "UpdateStateWaitingStandingIdle")]
        public static bool UpdateStateWaitingStandingIdlePrefix(float deltaTime, BehaviorPatient __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // before sending home after closing hours and fulfilling needs, as in vanilla
            if (CollapseHelper.TryToCollapse(__instance))
            {
                return false;
            }

            // waiting time is updated in UpdatePrefix
            if (!BehaviorPatientPatch.HandleDiedSentHomeFulfillNeeds(__instance))
            {
                if (!__instance.GetComponent<WalkComponent>().IsBusy())
                {
                    if (BehaviorPatientPatch.LeaveRemovedWaitingRoom(__instance))
                    {
                        return false;
                    }

                    LabResultsHelper.GiveResults(__instance);
                    RadiologyHelper.CancelUselessExaminations(__instance);

                    bool radiologyNext = RadiologyHelper.IsRadiologyNext(__instance);
                    if (radiologyNext)
                    {
                        // if there is no free place in radiology, patient stays here and tries it again
                        if ((!RadiologyHelper.IsInSuitableWaitingRoom(__instance)) && RadiologyHelper.GoToWaitingRoom(__instance))
                        {
                            return false;
                        }
                    }
                    else if (RadiologyHelper.IsInRadiology(__instance))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, finished in radiology, returning to department");

                        __instance.FreeWaitingRoom();
                        __instance.GoToWaitingRoom();
                        return false;
                    }

                    if (!__instance.TryToSit(null, false))
                    {
                        __instance.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.CouldNotSit);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no chair");

                        if (!__instance.TryToStand(false, false))
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no place to stand");

                            __instance.SendHome();
                            __instance.Leave(false, false, false);
                            return false;
                        }
                    }

                    if (__instance.GetComponent<AnimModelComponent>().IsIdle())
                    {
                        if (__instance.GetComponent<WalkComponent>().IsSitting())
                        {
                            __instance.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitIdle, true);
                        }
                        else
                        {
                            __instance.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                        }
                    }

                    float maxWaitingTime = Tweakable.Vanilla.PatientMaxWaitTimeHours();
                    switch (__instance.m_state.m_priority)
                    {
                        case SymptomHazard.Unknown:
                        case SymptomHazard.None:
                        case SymptomHazard.Low:
                            maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursLowPriorityMultiplier();
                            break;
                        case SymptomHazard.Medium:
                            maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursMediumPriorityMultiplier();
                            break;
                        case SymptomHazard.High:
                        case SymptomHazard.Positive:
                            maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursHighPriorityMultiplier();
                            break;
                        default:
                            maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursLowPriorityMultiplier();
                            break;
                    }

                    if (__instance.m_state.m_continuousWaitingTime > DayTime.Instance.IngameTimeHoursToRealTimeSeconds(maxWaitingTime))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, leaving after long wait, waited {DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_state.m_continuousWaitingTime)} hours, maximum {maxWaitingTime} hours");

                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_PATIENT_LEFT_AFTER_LONG_WAIT, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                        __instance.m_state.m_sentHome = true;
                        __instance.Leave(false, false, false);
                        return false;
                    }

                    // patient who already has results of all lab tests waits for doctor, only the maximum waiting time applies
                    if ((__instance.m_state.m_fVisitDuration > DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Vanilla.PatientLeaveTimeHours()))
                        && (!LabResultsHelper.IsWaitingForDoctorWithResults(__instance)))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, leaving after long visit, visit {DayTime.Instance.RealTimeSecondsToIngameTimeHours(__instance.m_state.m_fVisitDuration)} hours, maximum {Tweakable.Vanilla.PatientLeaveTimeHours()} hours");

                        NotificationManager.GetInstance().AddMessage(__instance.m_entity, Notifications.Vanilla.NOTIF_PATIENT_LEFT_AFTER_LONG_VISIT, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                        __instance.SendHome();
                        __instance.Leave(false, false, false);
                        return false;
                    }

                    if (ObservationHelper.IsWaitingForBed(__instance))
                    {
                        // no doctor calls the patient, he/she goes to observation room as soon as a bed is free
                        ObservationHelper.UpdateWaitingForBed(__instance);
                        return false;
                    }

                    if ((!radiologyNext) && RadiologyReportHelper.IsWaitingForReport(__instance))
                    {
                        // no doctor calls the patient until the results are known,
                        // next radiology examination can be done by another lab specialist
                        return false;
                    }

                    if ((!radiologyNext) && LabResultsHelper.UpdateWaiting(__instance))
                    {
                        // nothing else to examine, no doctor calls the patient until results of some lab test are ready
                        return false;
                    }

                    if (radiologyNext)
                    {
                        BehaviorPatientPatch.SelectRadiologyLabSpecialist(__instance);
                    }

                    // patient waiting for radiology examination does not need doctor
                    if ((!radiologyNext) && SpecializedClinicHelper.IsOnTurn(__instance))
                    {
                        // assigned doctor with critical need is cleared, another free doctor can be assigned
                        BehaviorPatientPatch.ClearDoctorWithCriticalNeed(__instance);

                        // check if assigned doctor is free
                        if (__instance.m_state.m_doctor != null)
                        {
                            if (__instance.m_state.m_doctor.GetEntity().GetComponent<BehaviorDoctor>().IsFree(__instance.m_entity)
                                && BehaviorPatientPatch.IsOnTurnAfterSorting(__instance))
                            {
                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, assigned doctor {__instance.m_state.m_doctor.GetEntity().Name} is free");

                                // doctor is free
                                // patient is on turn

                                __instance.GetCalled(__instance.m_state.m_doctor.GetEntity());
                            }
                        }
                        else
                        {
                            // try to choose random free doctor

                            Entity doctor = SpecializedClinicHelper.FindFreeDoctor(__instance);

                            if ((doctor != null) && BehaviorPatientPatch.IsOnTurnAfterSorting(__instance))
                            {
                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, found free doctor {doctor.Name}");

                                // doctor is free
                                // patient is on turn
                                // assign doctor and start

                                __instance.SetDoctor(doctor);
                                __instance.GetCalled(doctor);
                            }
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Sends the patient to waiting room again when his/her waiting room was removed or rebuilt in build mode.
        /// The patient goes home when there is no waiting room or no free place in it.
        /// </summary>
        /// <returns><c>true</c> when the waiting room does not exist and the patient was sent to another one or home.</returns>
        private static bool LeaveRemovedWaitingRoom(BehaviorPatient instance)
        {
            if (instance.m_state.m_waitingRoom.GetEntity() != null)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, waiting room was removed, search for waiting room");

            instance.FreeWaitingRoom();
            instance.GoToWaitingRoom();

            if (instance.m_state.m_patientState == PatientState.WaitingStandingIdle)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, no free place in waiting room");

                instance.SendHome();
                instance.Leave(false, false, false);
            }

            return true;
        }

        /// <summary>
        /// Sorts the queue of waiting room again and checks if the patient is still on turn. The queue is sorted only when a patient comes
        /// or the priority is changed, but the order can change also while waiting (e.g. diagnosis after results from laboratory).
        /// </summary>
        private static bool IsOnTurnAfterSorting(BehaviorPatient instance)
        {
            Room waitingRoom = instance.m_state.m_waitingRoom.GetEntity();

            waitingRoom.SortQueue(waitingRoom.m_roomPersistentData.m_characterQueue);

            return SpecializedClinicHelper.IsOnTurn(instance);
        }

        /// <summary>
        /// Checks if the patient between procedures in doctor's office needs the doctor for the next step
        /// (planned examination or treatment, diagnosis, scheduling of examinations or treatments), not when the patient only leaves.
        /// </summary>
        private static bool IsDoctorNeeded(BehaviorPatient instance)
        {
            ProcedureComponent procedureComponent = instance.GetComponent<ProcedureComponent>();

            return (procedureComponent.m_state.m_procedureQueue.m_plannedTreatmentStates.Count > 0)
                || (procedureComponent.m_state.m_procedureQueue.m_plannedExaminationStates.Count > 0)
                || (instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                || (!instance.HasBeenCorrectlyTreated());
        }

        /// <summary>
        /// Checks whether the main symptom of the diagnosis is treated and nothing necessary is planned.
        /// </summary>
        private static bool IsTreatmentFinished(BehaviorPatient instance)
        {
            ProcedureQueue procedureQueue = instance.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            return (procedureQueue.m_plannedTreatmentStates.Count == 0)
                && instance.HasBeenTreated()
                && ((procedureQueue.m_plannedExaminationStates.Count == 0)
                    || (!instance.m_state.m_medicalCondition.HasCriticalHiddenSymptom()));
        }

        /// <summary>
        /// Checks whether the patient is in the office of his/her doctor and the doctor has no other patient.
        /// It is not true after a treatment in another room, the doctor is released when such treatment starts.
        /// </summary>
        private static bool IsWithDoctor(BehaviorPatient instance)
        {
            Entity doctor = (instance.m_state.m_doctor != null) ? instance.m_state.m_doctor.GetEntity() : null;
            Room homeRoom = doctor?.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            if ((homeRoom == null) || (MapScriptInterface.Instance.GetRoomAt(instance.GetComponent<WalkComponent>()) != homeRoom))
            {
                return false;
            }

            Entity currentPatient = doctor.GetComponent<BehaviorDoctor>().CurrentPatient;

            return (currentPatient == null) || (currentPatient == instance.m_entity);
        }

        /// <summary>
        /// The doctor writes a report (only when the patient is with him/her) and the treated patient leaves.
        /// </summary>
        private static void FinishTreatment(BehaviorPatient instance)
        {
            if (BehaviorPatientPatch.IsWithDoctor(instance))
            {
                // doctor have to fill report
                var doctor = instance.m_state.m_doctor.GetEntity();
                var doctorEmployeeComponent = doctor.GetComponent<EmployeeComponent>();
                var doctorProcedureComponent = doctor.GetComponent<ProcedureComponent>();
                var fillingReportProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.DoctorFillingReports);

                if (doctorProcedureComponent.GetProcedureAvailabilty(fillingReportProcedure, doctor, doctorEmployeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                {
                    doctorProcedureComponent.StartProcedure(fillingReportProcedure, doctor, doctorEmployeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                }
            }

            instance.SendHome();

            if (instance.m_state.m_bookmarked)
            {
                NotificationManager.GetInstance().AddMessage(instance.m_entity, Notifications.Vanilla.NOTIF_FAVORITE_PATIENT_TREATED, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
            }

            InsuranceManager.Instance.UpdateInsuranceCompanyRequirementsAndObjectives(InsuranceCheckMode.IMMEDIATE);
            instance.Leave(true, false, false);
        }

        /// <summary>
        /// Returns the patient to his/her doctor after the treatment as in the vanilla game. When the doctor is not available
        /// or the patient is in another room, the patient goes to waiting room.
        /// </summary>
        private static void ReturnToDoctor(BehaviorPatient instance)
        {
            Entity doctor = (instance.m_state.m_doctor != null) ? instance.m_state.m_doctor.GetEntity() : null;
            Room homeRoom = doctor?.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
            instance.m_state.m_waitingForPlayer = false;

            string diagnosis = (instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition != null)
                ? instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition.Entry.DatabaseID.ToString() : "NULL";

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, controlled by player, treatment not finished, diagnosis {diagnosis}, returning to doctor {doctor?.Name ?? "NULL"}");

            if ((homeRoom == null) || (MapScriptInterface.Instance.GetRoomAt(instance.GetComponent<WalkComponent>()) != homeRoom))
            {
                instance.GoToWaitingRoom();
            }
            else
            {
                instance.SwitchState(PatientState.GoingToDoctor);
            }
        }

        /// <summary>
        /// Plans treatments again when all planned treatments are done, but the main symptom is not treated. The doctor who transfers
        /// the diagnosed patient to another department plans treatments which he/she is able to prescribe, the doctor
        /// in the other department then starts with them and the treatment of the main symptom is not planned.
        /// </summary>
        /// <returns><c>true</c> when the visit continues, <c>false</c> when there is nothing more to do for the patient.</returns>
        private static bool TryToPlanMissingTreatment(BehaviorPatient instance)
        {
            if ((instance.m_state.m_medicalCondition.m_diagnosedMedicalCondition == null)
                || instance.MainSymptomTreated())
            {
                return false;
            }

            if ((instance.m_state.m_doctor == null) || (instance.m_state.m_doctor.GetEntity() == null))
            {
                // treatments are planned by the next doctor
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, main symptom not treated, no doctor, going to waiting room");

                instance.GoToWaitingRoom();
                return true;
            }

            // can change department or block the patient when the treatment is not possible
            instance.TryToScheduleTreatments(false);

            var plannedTreatments = instance.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_plannedTreatmentStates;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, main symptom not treated"
                + $", planned treatments '{string.Join(", ", plannedTreatments.Select(pts => pts.m_treatment.Entry.DatabaseID.ToString()).ToArray())}'"
                + $", department {instance.GetDepartment().GetDepartmentType().DatabaseID}, state {instance.m_state.m_patientState}");

            return (plannedTreatments.Count > 0) || (instance.m_state.m_patientState != PatientState.BeingTreated);
        }

        /// <summary>
        /// Releases the doctor of the patient between procedures in doctor's office, when the doctor has a critical need:
        /// the doctor is cleared (also doctor assigned by player) and the patient goes to waiting room,
        /// where another free doctor can be assigned (see <see cref="UpdateStateWaitingStandingIdlePrefix"/>).
        /// Otherwise the patient would take the doctor for the next procedure at once and the doctor could not fulfill needs
        /// until the patient is finished (efficiency falls with needs, procedures take longer and longer).
        /// Hospitalized patients are not affected.
        /// </summary>
        /// <returns><c>true</c> when the doctor was released and the patient goes to waiting room.</returns>
        private static bool ReleaseDoctorWithCriticalNeed(BehaviorPatient instance)
        {
            Entity doctor = (instance.m_state.m_doctor != null) ? instance.m_state.m_doctor.GetEntity() : null;

            if ((doctor == null)
                || instance.GetComponent<HospitalizationComponent>().IsHospitalized()
                || (!NeedsHelper.HasCriticalNeed(doctor)))
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, doctor {doctor.Name} has critical need, releasing doctor, going to waiting room");

            instance.FreeDoctor();
            instance.SetDoctor(null);
            instance.m_state.m_doctorAssignedByPlayer = false;

            // the waiting time was reset when the patient was called, the patient would be last in queue,
            // the marker puts him/her before new patients in his/her priority group (see RoomPatch.SortQueuePrefix)
            MoodComponent moodComponent = instance.GetComponent<MoodComponent>();
            if ((moodComponent != null) && (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased)))
            {
                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased);
            }

            instance.GoToWaitingRoom();

            return true;
        }

        /// <summary>
        /// Clears the assigned doctor of the patient in waiting room, when the doctor has a critical need
        /// (and the patient is not his/her current patient), so another free doctor can be assigned.
        /// </summary>
        private static void ClearDoctorWithCriticalNeed(BehaviorPatient instance)
        {
            Entity doctor = (instance.m_state.m_doctor != null) ? instance.m_state.m_doctor.GetEntity() : null;

            if ((doctor == null)
                || (doctor.GetComponent<BehaviorDoctor>().CurrentPatient == instance.m_entity)
                || (!NeedsHelper.HasCriticalNeed(doctor)))
            {
                return;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, assigned doctor {doctor.Name} has critical need, doctor cleared");

            instance.SetDoctor(null);
            instance.m_state.m_doctorAssignedByPlayer = false;
        }

        public static bool HandleDied(BehaviorPatient instance)
        {
            if (instance.m_state.m_deathTriggered)
            {
                instance.Die();

                return true;
            }

            return false;
        }

        public static bool HandleSentHome(BehaviorPatient instance)
        {
            if (instance.m_state.m_sentHome)
            {
                instance.Leave(instance.HasBeenTreated(), false, false);

                return true;
            }

            if ((!DayTime.Instance.IsOpenForPatients()) || (instance.GetDepartment() == null) || instance.GetDepartment().IsClosed())
            {
                instance.LeaveAfterClosingHours();

                return true;
            }

            if ((instance.m_state.m_department != null)  && (!instance.m_state.m_department.CheckEntity()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, is assigned to a deleted department");

                instance.m_state.m_department = null;

                if (!instance.EnsureDepartment())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, no working emergency, sending patient home");

                    instance.Leave(false, false, false);

                    return true;
                }
            }

            if (instance.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Default))
            {
                if (Application.isEditor)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, is assigned to a {Departments.Vanilla.Default} department");
                }

                instance.m_state.m_department.GetEntity().RemovePatient(instance.m_entity);
                instance.m_state.m_department = null;

                if (!instance.EnsureDepartment())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, no working emergency, sending patient home");

                    instance.Leave(false, false, false);

                    return true;
                }
            }

            if ((instance.m_state.m_department != null)
                && (instance.m_state.m_department.GetEntity().GetDepartmentType() == Database.Instance.GetEntry<GameDBDepartment>(Departments.Vanilla.Emergency))
                && (!instance.EnsureDepartment()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, no working emergency, sending patient home");

                instance.Leave(false, false, false);

                return true;
            }

            if ((instance.m_state.m_department == null) || (!instance.m_state.m_department.GetEntity().AcceptsOutpatients()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, department {instance.m_state.m_department.GetEntity()?.Name ?? "NULL"} no working, sending patient home");

                NotificationManager.GetInstance().AddMessage(instance.m_entity, Notifications.Vanilla.NOTIF_DEPARTMENT_NOT_WORKING, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);

                instance.Leave(false, false, false);
                return true;
            }

            return false;
        }

        public static bool HandleDiedSentHome(BehaviorPatient instance)
        {
            if (!BehaviorPatientPatch.HandleDied(instance))
            {
                if (!BehaviorPatientPatch.HandleSentHome(instance))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool HandleDiedSentHomeFulfillNeeds(BehaviorPatient instance)
        {
            // check if patient died or needs to go home
            if (BehaviorPatientPatch.HandleDiedSentHome(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, died or sent home");

                return true;
            }

            // check if patient needs to fulfill his/her needs
            if (BehaviorPatientPatch.IsNeededHandleFullfillNeeds(instance))
            {
                instance.FreeWaitingRoom();

                instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                instance.SwitchState(PatientState.FulfillingNeeds);

                return true;
            }

            return false;
        }

        private static bool IsNeededHandleFullfillNeeds(BehaviorPatient instance)
        {
            if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planned procedure {instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_scriptName}");
                return true;
            }

            List<Need> needsSortedFromMostCritical = instance.GetComponent<MoodComponent>().GetNeedsSortedFromMostCritical();
            foreach (Need need in needsSortedFromMostCritical)
            {
                if ((need.m_currentValue > UnityEngine.Random.Range(Tweakable.Mod.FulfillNeedsThreshold(), Needs.NeedMaximum)) || (need.m_currentValue > Tweakable.Mod.FulfillNeedsThresholdCritical()))
                {
                    if (instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(need.m_gameDBNeed.Entry.Procedure, instance.m_entity, instance.GetDepartment(), AccessRights.PATIENT, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                    {
                        if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript == null)
                        {
                            instance.GetComponent<ProcedureComponent>().StartProcedure(need.m_gameDBNeed.Entry.Procedure, instance.m_entity, instance.GetDepartment(), AccessRights.PATIENT, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                            instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().SwitchState(ProcedureScriptPatch.STATE_RESERVED);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planning fulfilling need {need.m_gameDBNeed.Entry.DatabaseID}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public static void UnreserveEmployees(this BehaviorPatient instance, bool doctor, bool nurse, bool labSpecialist, bool clearDoctor, bool clearNurse, bool clearLabSpecialist)
        {
            if (doctor)
            {
                if (instance.m_state.m_doctor.GetEntity()?.GetComponent<BehaviorDoctor>().CurrentPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved doctor {instance.m_state.m_doctor.GetEntity().Name}");

                    // unreserve doctor
                    instance.m_state.m_doctor.GetEntity().GetComponent<BehaviorDoctor>().CurrentPatient = null;
                }
                if (instance.m_state.m_doctor.GetEntity()?.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved doctor {instance.m_state.m_doctor.GetEntity().Name}");

                    // unreserve doctor
                    instance.m_state.m_doctor.GetEntity().GetComponent<EmployeeComponent>().m_state.m_reservedByPatient = null;
                }
            }

            if (nurse)
            {
                if (instance.m_state.m_nurse.GetEntity()?.GetComponent<BehaviorNurse>().CurrentPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved nurse {instance.m_state.m_nurse.GetEntity().Name}");

                    // unreserve nurse
                    instance.m_state.m_nurse.GetEntity().GetComponent<BehaviorNurse>().CurrentPatient = null;
                }
                if (instance.m_state.m_nurse.GetEntity()?.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved nurse {instance.m_state.m_nurse.GetEntity().Name}");

                    // unreserve nurse
                    instance.m_state.m_nurse.GetEntity().GetComponent<EmployeeComponent>().m_state.m_reservedByPatient = null;
                }
            }

            if (labSpecialist)
            {
                RadiologyCallHelper.Release(instance);

                if (instance.m_state.m_labSpecialist.GetEntity()?.GetComponent<BehaviorLabSpecialist>().CurrentPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved lab specialist {instance.m_state.m_labSpecialist.GetEntity().Name}");

                    // unreserve lab specialist
                    instance.m_state.m_labSpecialist.GetEntity().GetComponent<BehaviorLabSpecialist>().CurrentPatient = null;
                }
                if (instance.m_state.m_labSpecialist.GetEntity()?.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == instance.m_entity)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, unreserved lab specialist {instance.m_state.m_labSpecialist.GetEntity().Name}");

                    // unreserve lab specialist
                    instance.m_state.m_labSpecialist.GetEntity().GetComponent<EmployeeComponent>().m_state.m_reservedByPatient = null;
                }
            }

            instance.m_state.m_doctor = (clearDoctor) ? null : instance.m_state.m_doctor;
            instance.m_state.m_nurse = (clearNurse) ? null : instance.m_state.m_nurse;
            instance.m_state.m_labSpecialist = (clearLabSpecialist) ? null : instance.m_state.m_labSpecialist;
        }

        // game minute of the last radiology selection by patient (entity ID), removed when the patient switches state
        // can not be common for all patients: the game updates each patient only every second frame (m_scatteredUpdate)
        private static readonly Dictionary<uint, int> m_radiologySelectionMinutes = new Dictionary<uint, int>();

        /// <summary>
        /// Selects lab specialist and examination room for the patient in radiology waiting room,
        /// when the patient starts waiting and then every game minute. Selected lab specialist calls the patient.
        /// </summary>
        private static void SelectRadiologyLabSpecialist(BehaviorPatient instance)
        {
            uint patientID = instance.m_entity.GetEntityID();
            int minute = (int)(DayTime.Instance.GetDayTimeHours() * 60f);
            int lastMinute;

            if ((BehaviorPatientPatch.m_radiologySelectionMinutes.TryGetValue(patientID, out lastMinute) && (lastMinute == minute))
                || (!RadiologyHelper.IsInSuitableWaitingRoom(instance)))
            {
                return;
            }

            BehaviorPatientPatch.m_radiologySelectionMinutes[patientID] = minute;

            GameDBExamination examination;
            Entity labSpecialist;
            Room room;

            if (RadiologyHelper.SelectLabSpecialistAndRoom(instance, out examination, out labSpecialist, out room))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, selected lab specialist {labSpecialist.Name}, examination {examination.DatabaseID}, room {room.m_roomPersistentData.m_roomType.Entry.DatabaseID} {room.GetEntityID()}");
                RadiologyCallHelper.CallPatient(instance, examination, labSpecialist, room);
            }
            else
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, no free lab specialist and examination room");
            }
        }

        /// <summary>
        /// Counts the time when the patient controlled by player waits for player's decision (not the time of examinations).
        /// After one hour the patient feels neglected, see <see cref="BehaviorPatient.CheckPlayerControlTimes"/>.
        /// </summary>
        private static void UpdatePlayerControlWaitingTime(BehaviorPatient instance, float deltaTime)
        {
            if ((!instance.m_state.m_waitingForPlayer)
                || (instance.GetControlMode() != PatientControlMode.PlayerControl)
                || instance.GetComponent<ProcedureComponent>().IsBusy()
                || instance.GetComponent<WalkComponent>().IsBusy())
            {
                return;
            }

            float neglectedTime = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(1f);

            if (instance.m_state.m_playerControlwaitingTime == 0f)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, started waiting for player");
            }
            else if ((instance.m_state.m_playerControlwaitingTime <= neglectedTime) && ((instance.m_state.m_playerControlwaitingTime + deltaTime) > neglectedTime))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, waiting for player one hour, neglected");
            }

            instance.m_state.m_playerControlwaitingTime += deltaTime;
        }

        /// <summary>
        /// Checks whether the patient already visited the hospital and returns (unfinished lab tests, wrong diagnosis).
        /// Symptoms of such patient are known, so reception is skipped.
        /// </summary>
        private static bool IsReturningPatient(BehaviorPatient instance)
        {
            MedicalCondition medicalCondition = instance.m_state.m_medicalCondition;
            ProcedureQueue procedureQueue = instance.GetComponent<ProcedureComponent>().m_state.m_procedureQueue;

            bool visited = instance.m_state.m_finishedAtReception
                || ((medicalCondition.m_wrongDiagnoses != null) && (medicalCondition.m_wrongDiagnoses.Count > 0))
                || (procedureQueue.m_labProcedures.Count > 0);

            return visited && (medicalCondition.GetNumberOfHiddenSymptoms() < medicalCondition.GetSpawnedSymptomCount());
        }

        /// <summary>
        /// Clears data of previous visit. Staff of previous visit can be off shift or fired, any free doctor can call the patient.
        /// </summary>
        private static void PrepareReturningPatient(BehaviorPatient instance)
        {
            instance.m_state.m_doctorAssignedByPlayer = false;
            instance.SetDoctor(null);
            instance.m_state.m_nurse = null;
            instance.m_state.m_labSpecialist = null;
            instance.m_state.m_waitingTime = 0f;
            instance.m_state.m_continuousWaitingTime = 0f;
            instance.m_state.m_medicalCondition.m_ambiguous = false;

            instance.m_state.m_priority = instance.GetWorstKnownHazard();
            BehaviorPatientPatch.SetPriorityWithoutReception(instance);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, returning patient, skipping reception, priority {instance.m_state.m_priority}, unfinished lab tests {instance.GetComponent<ProcedureComponent>().m_state.m_procedureQueue.m_labProcedures.Count}, wrong diagnoses {instance.m_state.m_medicalCondition.m_wrongDiagnoses?.Count ?? 0}");
        }

        /// <summary>
        /// Patient who skipped reception has low priority (as in vanilla), unknown priority would be always last in queue.
        /// The priority is raised after interview (see <see cref="ProcedureScriptExaminationDoctorsInterviewPatch"/>).
        /// </summary>
        private static void SetPriorityWithoutReception(BehaviorPatient instance)
        {
            if (instance.m_state.m_priority == SymptomHazard.Unknown)
            {
                instance.m_state.m_priority = SymptomHazard.Low;
            }
        }

        private static void UpdateWaitingTime(BehaviorPatient instance, float deltaTime)
        {
            instance.m_state.m_waitingTime += deltaTime;

            float maxWaitingTime = Tweakable.Vanilla.PatientMaxWaitTimeHours();
            switch (instance.m_state.m_priority)
            {
                case SymptomHazard.Unknown:
                case SymptomHazard.None:
                case SymptomHazard.Low:
                    maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursLowPriorityMultiplier();
                    break;
                case SymptomHazard.Medium:
                    maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursMediumPriorityMultiplier();
                    break;
                case SymptomHazard.High:
                case SymptomHazard.Positive:
                    maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursHighPriorityMultiplier();
                    break;
                default:
                    maxWaitingTime *= Tweakable.Mod.PatientMaxWaitTimeHoursLowPriorityMultiplier();
                    break;
            }

            maxWaitingTime = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(maxWaitingTime - 1f);

            if ((instance.m_state.m_continuousWaitingTime < maxWaitingTime) && ((instance.m_state.m_continuousWaitingTime + deltaTime) >= maxWaitingTime))
            {
                NotificationManager.GetInstance().AddMessage(instance.m_entity, Notifications.Vanilla.NOTIF_PATIENT_LONG_WAIT, string.Empty, string.Empty, string.Empty, 0, 0, 0, 0, null, null);
            }

            instance.m_state.m_continuousWaitingTime += deltaTime;
        }
    }

    public static class BehaviorPatientExtensions
    {
        public static bool CheckDoctorValid(this BehaviorPatient instance, bool leavingHospitalizationPatient)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "CheckDoctorValid", leavingHospitalizationPatient);
        }

        public static void CheckRoomSatisfactionBonuses(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "CheckRoomSatisfactionBonuses");
        }

        public static bool EnsureDepartment(this BehaviorPatient instance)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "EnsureDepartment");
        }

        public static bool EnsureWaitingRoom(this BehaviorPatient instance)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "EnsureWaitingRoom");
        }

        public static void GetCalled(this BehaviorPatient instance, Entity doctorEntity)
        {
            MethodAccessHelper.CallMethod(instance, "GetCalled", doctorEntity);
        }

        public static void GoToEmergency(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "GoToEmergency");
        }

        public static Room GetExaminationRoom(this BehaviorPatient instance, GameDBExamination examination)
        {
            return MethodAccessHelper.CallMethod<Room>(instance, "GetExaminationRoom", examination);
        }

        public static void LeaveAfterClosingHours(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "LeaveAfterClosingHours");
        }

        public static void ReportMissingWaitingRoom(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "ReportMissingWaitingRoom");
        }

        public static bool TryToSit(this BehaviorPatient instance, TileObject chairObject, bool pharmacyChair)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "TryToSit", chairObject, pharmacyChair);
        }

        public static bool TryToStand(this BehaviorPatient instance, bool tryAreasAround, bool onlyInFront)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "TryToStand", tryAreasAround, onlyInFront);
        }

        public static void UpdateStateBeingCalled(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBeingCalled");
        }

        public static void UpdateStateBeingExamined(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBeingExamined");
        }

        public static void UpdateStateBeingTreated(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBeingTreated");
        }

        public static void UpdateStateBlockedByAmbiguousResults(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBlockedByAmbiguousResults");
        }

        public static void UpdateStateBlockedByComplicatedDiagnosis(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBlockedByComplicatedDiagnosis");
        }

        public static void UpdateStateBlockedByNoTreatment(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateBlockedByNoTreatment");
        }

        public static void UpdateStateExaminedAtReception(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateExaminedAtReception");
        }

        public static void UpdateStateFulfillingNeeds(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateFulfillingNeeds");
        }

        public static void UpdateStateGoingToChair(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToChair");
        }

        public static void UpdateStateGoingToDoctor(this BehaviorPatient instance, float deltaTime)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToDoctor", deltaTime);
        }

        public static void UpdateStateGoingToQueueMachine(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToQueueMachine");
        }

        public static void UpdateStateGoingToReception(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToReception");
        }

        public static void UpdateStateGoingToReceptionist(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToReceptionist");
        }

        public static void UpdateStateGoingToTreatment(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToTreatment");
        }

        public static void UpdateStateGoingToWaitingRoom(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToWaitingRoom");
        }

        public static void UpdateStateCollapsing(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateCollapsing");
        }

        public static void UpdateStateGoingToCollapse(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToCollapse");
        }

        public static void UpdateStateIdle(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateIdle");
        }

        public static void UpdateStateLeaving(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateLeaving");
        }

        public static void UpdateStateLeft(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateLeft");
        }

        public static void UpdateStateWaitingSitting(this BehaviorPatient instance, float deltaTime)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateWaitingSitting", deltaTime);
        }

        public static void UpdateStateWaitingStandingIdle(this BehaviorPatient instance, float deltaTime)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateWaitingStandingIdle", deltaTime);
        }

        public static void UpdateStateSpawned(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateSpawned");
        }

        public static void UpdateStateUsingQueueMachine(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateUsingQueueMachine");
        }

        public static void UpdateWaitingTimeModifiers(this BehaviorPatient instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateWaitingTimeModifiers");
        }
    }
}
