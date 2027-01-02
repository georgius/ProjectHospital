using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(BehaviorDoctor))]
    public static class BehaviorDoctorPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.CancelBrowsing))]
        public static bool CancelBrowsingPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_isBrowsing)
            {
                IdleAnimationHelper.RemovePhone(__instance.m_entity);
            }

            if (WorkplaceHelper.IsInTrainingWorkspace(__instance.GetComponent<EmployeeComponent>())
                || WorkDeskComputerHelper.IsControlled(__instance.m_entity))
            {
                // vanilla turns on the work desk computer (frame 1) on every state switch;
                // in trainee room the computer is on only while the employee studies on it
                // and at other work desks it is controlled by UpdatePostfix
                __instance.m_state.m_isBrowsing = false;
                return false;
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.Update))]
        public static void UpdatePostfix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            DoctorState state = __instance.m_state.m_doctorState;
            WorkDeskComputerHelper.Activity activity = WorkDeskComputerHelper.Activity.Working;

            if ((state == DoctorState.AtHome) || (state == DoctorState.GoingHome) || (state == DoctorState.FiredAtHome))
            {
                activity = WorkDeskComputerHelper.Activity.Away;
            }
            else if ((state == DoctorState.FulfilingNeeds) || (state == DoctorState.FillingFreeTime) || (state == DoctorState.Training))
            {
                activity = WorkDeskComputerHelper.Activity.OwnTime;
            }
            else if ((state == DoctorState.Idle) && (__instance.CurrentPatient == null) && (!__instance.GetComponent<ProcedureComponent>().IsBusy()))
            {
                // doctor can be in idle state also between examinations of the patient
                activity = ConsultantActivityHelper.GetComputerActivity(__instance.m_entity);
            }

            WorkDeskComputerHelper.Update(__instance.m_entity, activity, __instance.m_state.m_timeInState);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.AddToHospital))]
        public static bool AddToHospitalPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, added to hospital, trying to find common room");

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

            employeeComponent.m_state.m_department = MapScriptInterface.Instance.GetActiveDepartment();
            employeeComponent.m_state.m_startDay = DayTime.Instance.GetDay();

            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

            if (position == Vector3i.ZERO_VECTOR)
            {
                // not found common room, stay at home
                BehaviorDoctorPatch.GoHome(__instance);
                return false;
            }

            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);
            __instance.SwitchState(DoctorState.Commuting);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "CheckPatientReservation")]
        public static bool CheckPatientReservationPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!TraineeExamHelper.IsChiefHeld(__instance.m_entity))
            {
                // allow original method to run
                return true;
            }

            // chief held for exam committee, release when not needed anymore or shift is over
            if ((!TraineeExamHelper.IsChiefNeededForExam(__instance.m_entity)) || TraineeExamHelper.IsShiftOver(__instance.m_entity))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, chief released from exam committee");

                TraineeExamHelper.StopChiefWaitingForExam(__instance.m_entity);
                __instance.SetReserved(false, string.Empty, null);
                return false;
            }

            // held chief waits at workplace
            TraineeExamHelper.GoToWorkplaceWhileWaiting(__instance.m_entity);

            // needs are checked periodically: the hold is released and behavior decides about needs (like for idle doctor),
            // when no need has to be fulfilled, the chief is held again at once (no chance to take a patient)
            if (TraineeExamHelper.IsChiefNeedsCheckTime(__instance.m_entity))
            {
                __instance.SetReserved(false, string.Empty, null);

                if (BehaviorDoctorPatch.HandleGoHomeFulfillNeeds(__instance))
                {
                    // held again by trainee when free after fulfilling needs (see TraineeExamHelper.HoldAvailableChiefs)
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, chief released from exam committee, fulfilling needs");

                    TraineeExamHelper.StopChiefWaitingForExam(__instance.m_entity);
                }
                else
                {
                    __instance.SetReserved(true, TraineeExamHelper.CommitteeReservation, null);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "CheckNeeds")]
        public static bool CheckNeedsPrefix(AccessRights accessRights, BehaviorDoctor __instance, ref bool __result)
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
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.GetReserved))]
        public static bool GetReservedPrefix(BehaviorDoctor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = false;
            __result |= __instance.CurrentPatient != null;
            __result |= __instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient != null;
            __result |= !String.IsNullOrEmpty(__instance.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID);
            __result |= (__instance.m_state.m_doctorState == DoctorState.OverridenReservedForProcedure);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.GoToWorkPlace))]
        public static bool GoToWorkplacePrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>(); ;
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            __instance.CancelBrowsing();

            switch (WorkplaceHelper.GoToWorkplace(__instance.m_entity))
            {
                case WorkplaceWalkResult.StartedWalking:
                    __instance.SwitchState(DoctorState.GoingToWorkPlace);
                    break;
                case WorkplaceWalkResult.AtWorkPlacePosition:
                case WorkplaceWalkResult.NoWorkplace:
                    {
                        // by default, go to common room
                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no workplace, going to common room, filling free time");

                            __instance.SwitchState(DoctorState.FillingFreeTime);
                        }
                    }
                    break;
                default:
                    // already at workplace or walking to it
                    break;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.IsFree))]
        [HarmonyPatch(new Type[] { })]
        public static bool IsFreePrefix1(BehaviorDoctor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // doctors in on-call rooms and nurses in nurse stations do not work for now
            if (OnCallRoomHelper.IsWithoutWork(__instance.m_entity))
            {
                __result = false;
                return false;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            // not doing any procedure
            __result = !procedureComponent.IsBusy();

            // not walking
            __result &= !walkComponent.IsBusy();

            // check needs (no critical need)
            __result &= !NeedsHelper.HasCriticalNeedOrBreak(__instance.m_entity);

            switch (__instance.m_state.m_doctorState)
            {
                case DoctorState.Idle:
                case DoctorState.FilingReports:
                    {
                        // check if doctor is sitting
                        __result &= walkComponent.IsSitting();

                        // check if doctor have no patient
                        __result &= (__instance.CurrentPatient == null);

                        // check if doctor is not reserved by patient
                        __result &= (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == null);

                        // check if doctor is not reserved by procedure
                        __result &= String.IsNullOrEmpty(__instance.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID);

                        // chief needed in committee of scheduled exam is held for the exam (in ProcedureManager.Update),
                        // he/she does not take new patients before the hold (e.g. a patient calls the chief arriving to workplace)
                        __result = __result && (!TraineeExamHelper.IsChiefToHoldForExam(__instance.m_entity));

                        return false;
                    }
                default:
                    // default case
                    __result = false;
                    break;
            }
            
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.IsFree))]
        [HarmonyPatch(new Type[] { typeof(Entity) })]
        public static bool IsFreePrefix2(Entity patient, BehaviorDoctor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = false;

            // check if doctor have patient as current patient
            __result |= (__instance.CurrentPatient == patient);

            // check if doctor is reserved by patient
            __result |= (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == patient);

            if (__result)
            {
                return false;
            }

            return BehaviorDoctorPatch.IsFreePrefix1(__instance, ref __result);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.IsHidden))]
        public static bool IsHiddenPrefix(BehaviorDoctor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = (__instance.m_state.m_doctorState == DoctorState.AtHome) || (__instance.m_state.m_doctorState == DoctorState.FiredAtHome);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.SelectNextDiagnosticApproach))]
        public static bool SelectNextDiagnosticApproachPrefix(float certainty, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // the diagnostic approach will be based only on skills and perks of doctor

            // the threshold have to be between 0f and 100f
            float threshold = (__instance.GetComponent<EmployeeComponent>().GetSkillLevel(Skills.Vanilla.SKILL_DOC_QUALIF_DIAGNOSIS) - Skills.SkillLevelMinimum) * 25f;

            // if doctor has perk Perks.Vanilla.DiagnosticGenius, add random value between 12f and 25f
            threshold += __instance.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.DiagnosticGenius) ? UnityEngine.Random.Range(12f, 25f) : 0f;

            // normalize threshold to interval 0f and 100f
            threshold = Mathf.Max(0f, Mathf.Min(100f, threshold));

            if (UnityEngine.Random.Range(0f, 100f) <= threshold)
            {
                __instance.m_state.m_nextDiagnosticApproach = DiagnosticApproach.WAIT_TO_BE_CERTAIN;
            }
            else
            {
                __instance.m_state.m_nextDiagnosticApproach = DiagnosticApproach.RANDOM;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.SwitchState))]
        public static bool SwitchStatePrefix(DoctorState state, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_doctorState != state)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching state from {__instance.m_state.m_doctorState} to {state}");

                // reading, printing or resting in Consultant room or on-call room
                ConsultantActivityHelper.Cancel(__instance.m_entity);

                bool wasIdle = __instance.m_state.m_doctorState == DoctorState.Idle;

                __instance.m_state.m_doctorState = state;
                __instance.m_state.m_timeInState = 0f;
                __instance.m_state.m_timeCounter = 0f;

                if ((wasIdle || __instance.m_state.m_isBrowsing) && __instance.IsAtWorkplace(__instance.GetComponent<EmployeeComponent>()))
                {
                    IdleAnimationHelper.Finish(__instance.m_entity, __instance.m_state.m_isBrowsing);
                }
                __instance.CancelBrowsing();
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.ReceiveMessage))]
        public static bool ReceiveMessagePrefix(Message message, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, message received: {message.m_messageID}");

            if (message.m_messageID == Messages.OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(DoctorState.OverridenByProcedureScript);
                return false;
            }

            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(DoctorState.Idle);
                return false;
            }

            if (message.m_messageID == Messages.PATIENT_RELEASED)
            {
                return false;
            }

            if (message.m_messageID == Messages.DOCTOR_FINISHED_PROCEDURE)
            {
                __instance.SetReserved(false, string.Empty, null);
                return false;
            }

            if ((message.m_messageID == Messages.OVERRIDE_BY_GOING_TO_STRETCHER) || (message.m_messageID == Messages.OVERRIDE_BY_MOVING_STRETCHER))
            {
                // transport of a collapsed patient, doctor is reserved for the patient the whole time
                return false;
            }

            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_MOVING_STRETCHER)
            {
                __instance.SetReserved(false, string.Empty, null);
                return false;
            }

            return BehaviorPatch.ReceiveMessage(message, __instance, false);
        }

        // vanilla knows walking with a stretcher only for nurses and paramedics, see also BehaviorPatch
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.GetSpecificAnimation))]
        public static void GetSpecificAnimationPostfix(string animationID, BehaviorDoctor __instance, ref string __result)
        {
            if (ViewSettingsPatch.m_enabled)
            {
                __result = RadiologyTransferHelper.GetAnimation(__instance, animationID) ?? __result;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.SetReserved))]
        public static bool SetReservedPrefix(bool reserved, string procedureLocID, Entity patient, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.SwitchState(reserved ? DoctorState.OverridenReservedForProcedure : DoctorState.Idle);
            __instance.GetComponent<EmployeeComponent>().SetReserved(procedureLocID, patient);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateAtHome")]
        public static bool UpdateStateAtHomePrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            employeeComponent.CheckNoWorkplaceAtHome();

            if (__instance.m_state.m_timeInState > 30f)
            {
                __instance.GetComponent<MoodComponent>().Reset(10f);
                __instance.m_state.m_timeInState = 0f;
            }

            if (employeeComponent.ShouldStartCommuting() && (!__instance.GetDepartment().IsClosed()))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, trying to find common room");

                Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                if (position == Vector3i.ZERO_VECTOR)
                {
                    // not found common room, stay at home
                    return false;
                }

                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);
                __instance.SwitchState(DoctorState.Commuting);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateCommuting")]
        public static bool UpdateStateCommutingPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // "Commuting" state is only for arriving doctor to hospital (directly to common room)

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, arrived to hospital");

                employeeComponent.CheckChiefNodiagnoseDepartment(false);
                employeeComponent.CheckRoomSatisfactionBonuses();
                employeeComponent.CheckMoodModifiers(__instance.IsBookmarked());
                employeeComponent.CheckBossModifiers();
                employeeComponent.UpdateHomeRoom();
                __instance.GetComponent<AnimModelComponent>().RevertToDefaultClothes(false);

                __instance.m_state.m_hadLunch = false;
                __instance.m_state.m_isBrowsing = false;
                __instance.m_state.m_currentPatient = null;

                if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    // default case
                    __instance.SwitchState(DoctorState.FillingFreeTime);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateFillingFreeTime")]
        public static bool UpdateStateFillingFreeTimePrefix(float deltaTime, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            if ((!__instance.GetComponent<ProcedureComponent>().IsBusy()) && (!__instance.GetComponent<WalkComponent>().IsBusy()))
            {
                // currently doctor is not doing anything
                if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    if ((homeRoomType == null)
                        || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace))
                        || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)) && (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsTraining(__instance))))
                    {
                        // doctor still don't have anything to do
                        // just stay in common room and fill free time
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        // the doctor don't have to be in common room !
                        Room room = MapScriptInterface.Instance.GetRoomAt(__instance.m_entity.GetComponent<WalkComponent>());

                        if ((room != null) && (room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Vanilla.CommonRoom)))
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, in common room, resting");

                            // did not find anything to do, just rest
                            GameDBProcedure staffFreeTimeProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffFreeTime);
                            if (__instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(
                                staffFreeTimeProcedure, __instance.m_entity,
                                room.m_roomPersistentData.m_department.GetEntity(),
                                AccessRights.STAFF, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                            {
                                __instance.GetComponent<ProcedureComponent>().StartProcedure(
                                    staffFreeTimeProcedure,
                                    __instance.m_entity,
                                    room.m_roomPersistentData.m_department.GetEntity(),
                                    AccessRights.STAFF,
                                    EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);

                                return false;
                            }
                        }
                        else
                        {
                            // find and go to common room
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, not in common room");

                            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                            if (position != Vector3i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateFulfilingNeeds")]
        public static bool UpdateFulfilingNeedsNeedsPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // need to fulfill some needs
            // check if not fulfilling

            if ((__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript != null)
                && (__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_state == ProcedureScriptPatch.STATE_RESERVED))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, planned procedure {__instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_scriptName}, activating");

                __instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().Activate();

                return false;
            }

            if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, fulfilling need finished or not started yet");

                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, fulfilling need finished");

                    if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeeds(__instance))
                    {
                        if ((homeRoomType == null)
                            || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace) && (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance)))
                            || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace)) && (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsTraining(__instance)) && (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))))
                        {
                            // by default, go to common room
                            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                            if (position != Vector3i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

                                __instance.SwitchState(DoctorState.FillingFreeTime);
                            }
                            else
                            {
                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, common room not found");
                            }
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateGoingToWorkplace")]
        public static bool UpdateStateGoingToWorkplacePrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, arrived to workplace");

                employeeComponent.CheckChiefNodiagnoseDepartment(false);
                employeeComponent.CheckRoomSatisfactionBonuses();
                employeeComponent.CheckMoodModifiers(__instance.IsBookmarked());
                employeeComponent.CheckBossModifiers();
                employeeComponent.UpdateHomeRoom();
                __instance.CancelBrowsing();

                if (!__instance.GetComponent<WalkComponent>().IsOnBiohazard())
                {
                    __instance.GetComponent<AnimModelComponent>().RevertToDefaultClothes(false);
                }
                __instance.SwitchState(DoctorState.Idle);

                if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do, filling free time");
                        __instance.SwitchState(DoctorState.FillingFreeTime);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateIdle")]
        public static bool UpdateStateIdlePrefix(float deltaTime, BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (deltaTime <= 0f)
            {
                // loaded game is paused, the status shows the activity already before the time runs
                ConsultantActivityHelper.RestoreAfterLoading(__instance.m_entity);
                return false;
            }

            if (DoctorsRoundsHelper.TryToStart(__instance))
            {
                return false;
            }

            if (ConsultantActivityHelper.IsActive(__instance.m_entity))
            {
                // consultant or doctor in on-call room reading, printing or resting, needs and going home cancel it (change of state)
                if (__instance.GetComponent<WalkComponent>().IsBusy() || (!BehaviorDoctorPatch.HandleGoHomeFulfillNeeds(__instance)))
                {
                    ConsultantActivityHelper.Update(__instance.m_entity);
                }

                return false;
            }

            if (ConsultantActivityHelper.ReturnToDesk(__instance.m_entity))
            {
                return false;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if ((!procedureComponent.IsBusy()) && (!walkComponent.IsBusy()))
            {
                if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    // doctor has nothing to do
                    EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                    if ((employeeComponent.m_state.m_homeRoom != null)
                        && (employeeComponent.m_state.m_homeRoom.GetEntity() != null))
                    {
                        if (__instance.IsAtWorkplace(employeeComponent))
                        {
                            // doctor at workplace (sitting)

                            if (SpecialistHelper.TryToTakeEmergencyPatient(__instance))
                            {
                                return false;
                            }

                            if (employeeComponent.GetWorkChair() != null)
                            {
                                __instance.m_state.m_isBrowsing = IdleAnimationHelper.Update(__instance.m_entity, __instance.m_state.m_timeInState, deltaTime, __instance.m_state.m_isBrowsing);
                            }
                        }
                        else
                        {
                            // doctor somewhere in home room, but not at workplace
                            __instance.GoToWorkPlace();
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), "UpdateStateDoctorsRounds")]
        public static bool UpdateStateDoctorsRoundsPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<ProcedureComponent>().IsBusy())
            {
                // idle doctor returns to the workplace, GoToWorkPlace does not change the state when the doctor is already there
                __instance.SwitchState(DoctorState.Idle);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorDoctor), nameof(BehaviorDoctor.UpdateTraining))]
        public static bool UpdateTrainingPrefix(BehaviorDoctor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            employeeComponent.CheckRoomSatisfactionBonuses();
            employeeComponent.CheckMoodModifiers(__instance.IsBookmarked());

            if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace))
            {
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(DoctorState.FillingFreeTime);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, filling free time");

                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                        }

                        return false;
                    }
                }

                return false;
            }
            else
            {
                // regular doctor
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(DoctorState.FillingFreeTime);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, filling free time");

                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                        }

                        return false;
                    }

                    if (__instance.m_state.m_doctorState == DoctorState.Training)
                    {
                        // employee is already at workplace (e.g. trainee exam rescheduled while waiting at own desk), so nobody changed the state,
                        // the finished training would be evaluated again in every update
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, training finished at workplace");

                        __instance.SwitchState(DoctorState.GoingToWorkPlace);
                    }
                }
            }

            return false;
        }

        private static bool GoHome(BehaviorDoctor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            if (employeeComponent.IsFired() || instance.GetDepartment().IsClosed()
                || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1)))
            {
                instance.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.GetRandomSpawnPosition(), 0, MovementType.WALKING);
                instance.SwitchState(DoctorState.GoingHome);

                NeedsHelper.CancelPlannedNeed(instance.m_entity);
                WorkplaceHelper.TurnOffWorkDesk(employeeComponent);

                instance.m_state.m_hadLunch = false;

                if (employeeComponent.IsFired())
                {
                    employeeComponent.ResetWorkspace(false);
                }
                employeeComponent.ResetNoWorkSpaceFlags();

                return true;
            }

            return false;
        }

        public static bool IsNeededHandleGoHome(BehaviorDoctor instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            return (employeeComponent.IsFired() || instance.GetDepartment().IsClosed()
                    || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1)));
        }

        private static bool IsNeededHandleFullfillNeeds(BehaviorDoctor instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planned procedure {instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_scriptName}");
                return true;
            }

            Need hunger = instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.HungerStaff);
            Need rest = instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest);

            List<Need> needsInOrder = NeedsHelper.GetNeedsInOrder(instance.m_entity);

            foreach (Need need in needsInOrder)
            {
                if (NeedsHelper.ShouldFulfillNeed(instance.m_entity, need))
                {
                    if ((need == rest)
                        && (need.m_currentValue <= Tweakable.Mod.FulfillNeedsThresholdCritical()))
                    {
                        // skip rest, employees rest in planned breaks (hard worker does not have them)
                        continue;
                    }
                    else if (NeedsHelper.IsWaitingForColleagues(instance.m_entity, need))
                    {
                        // too many colleagues are away, continue in work until they return
                        continue;
                    }
                    else if ((need == hunger) || ((need == rest) && NeedsHelper.ShouldGoToLunchInsteadOfRest(instance.m_entity)))
                    {
                        // check if doctor should go to lunch
                        if (NeedsHelper.ShouldGoToLunch(instance.m_entity))
                        {
                            GameDBProcedure staffLunchProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffLunch);

                            if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript == null)
                            {
                                if (instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(staffLunchProcedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                                {
                                    instance.GetComponent<ProcedureComponent>().StartProcedure(staffLunchProcedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                                    instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().SwitchState(ProcedureScriptPatch.STATE_RESERVED);

                                    NeedsHelper.SetNeedPlanned(instance.m_entity, hunger);

                                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planning lunch");
                                    return true;
                                }
                            }
                        }
                    }

                    if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript == null)
                    {
                        if (instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(need.m_gameDBNeed.Entry.Procedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                        {
                            instance.GetComponent<ProcedureComponent>().StartProcedure(need.m_gameDBNeed.Entry.Procedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                            instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().SwitchState(ProcedureScriptPatch.STATE_RESERVED);

                            NeedsHelper.SetNeedPlanned(instance.m_entity, need);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planning fulfilling need {need.m_gameDBNeed.Entry.DatabaseID}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
                            return true;
                        }
                    }
                }
            }

            return BreakHelper.TryToPlanBreak(instance.m_entity);
        }

        private static bool IsNeededHandleTraining(BehaviorDoctor instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            return instance.GetComponent<EmployeeComponent>().ShouldGoToTraining();
        }

        public static bool HandleGoHomeFulfillNeeds(BehaviorDoctor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            if (instance.GetReserved())
            {
                return true;
            }

            // check if doctor needs to go home
            if (BehaviorDoctorPatch.GoHome(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going home");
                return true;
            }

            // check if doctor needs to fulfill his/her needs
            if (BehaviorDoctorPatch.IsNeededHandleFullfillNeeds(instance))
            {
                instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                instance.SwitchState(DoctorState.FulfilingNeeds);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, fulfilling needs");
                return true;
            }

            return false;
        }

        public static bool HandleGoHomeFulfillNeedsGoToWorkplace(BehaviorDoctor instance)
        {
            if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

                GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();
                WalkComponent walkComponent = instance.GetComponent<WalkComponent>();
                Entity oppositeShiftEmployee = employeeComponent.GetOppositeShiftEmployee();

                // opposite shift employee can be of another type (trainee room desks are shared)
                bool canGoToWorkplace = WorkplaceHelper.IsOppositeShiftEmployeeAway(oppositeShiftEmployee);
                canGoToWorkplace &= !WorkplaceHelper.IsSomebodyStudyingAtWorkDesk(instance.m_entity);

                canGoToWorkplace &= ((employeeComponent.GetWorkChair() != null)
                    || (instance.GetWorkDesk() != null)
                    || ((employeeComponent.m_state.m_workPlacePosition != Vector2i.ZERO_VECTOR) && (employeeComponent.m_state.m_workPlacePosition != walkComponent.GetCurrentTile())));

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, opposite shift employee: {oppositeShiftEmployee?.Name ?? "NULL"}, state: {WorkplaceHelper.GetEmployeeStateText(oppositeShiftEmployee)}");

                if (canGoToWorkplace)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, can go to workplace");

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to doctor training workplace");

                        instance.GoToWorkPlace();
                        return true;
                    }

                    // regular doctor
                    instance.GoToWorkPlace();
                    return true;
                }
                else
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, cannot go to workplace");
                }

                return false;
            }

            return true;
        }

        public static bool HandleGoHomeFulfillNeedsTraining(BehaviorDoctor instance)
        {
            if (!BehaviorDoctorPatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                // employee outside training department with pending trainee exam goes to exam (in training state)
                if (EmployeeComponentPatch.StartTraineeExamAtWork(employeeComponent, instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(DoctorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam");
                    return true;
                }

                // consultant idle at workplace goes to one training session in trainee room
                if (ConsultantTrainingHelper.TryStartTraining(instance, (instance.m_state.m_doctorState == DoctorState.Idle) && ((instance.m_state.m_currentPatient == null) || (instance.m_state.m_currentPatient.GetEntity() == null))))
                {
                    instance.SwitchState(DoctorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant training");
                    return true;
                }

                if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.DoctorTrainingWorkspace))
                {
                    // it is doctor in training
                    // if possible, go to training, no trained skill has to be selected
                    // (points are divided when the session finishes, see EmployeeComponentPatch.AddTrainingPoints)
                    if ((employeeComponent.ShouldGoToTraining() || (BehaviorPatch.GetSkillsToTrain(employeeComponent).Count > 0)) && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                    {
                        instance.SwitchState(DoctorState.Training);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                        return true;
                    }
                }

                if (employeeComponent.ShouldGoToTraining() && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(DoctorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                    return true;
                }

                return false;
            }

            return true;
        }
    }

    public static class BehaviorDoctorExtensions
    {
        public static TileObject GetWorkDesk(this BehaviorDoctor instance)
        {
            return MethodAccessHelper.CallMethod<TileObject>(instance, "GetWorkDesk");
        }
    }
}
