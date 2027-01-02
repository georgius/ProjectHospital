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
    [HarmonyPatch(typeof(BehaviorNurse))]
    public static class BehaviorNursePatch
    {
        // nurse with a meal tray walks as a janitor with the cart, vanilla nurse can push only stretchers and wheelchairs

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.GetSpecificAnimation))]
        public static void GetSpecificAnimationPostfix(string animationID, BehaviorNurse __instance, ref string __result)
        {
            if (ViewSettingsPatch.m_enabled && (animationID == Animations.Vanilla.Walk) && MealTrayHelper.IsPushingTray(__instance))
            {
                __result = Animations.Vanilla.WalkPushCart;
            }

            // the vehicle with the patient stays in the waiting room, the nurse is still in the state for its pushing
            if (ViewSettingsPatch.m_enabled && (__result != animationID) && (animationID == Animations.Vanilla.Walk) && RadiologyQueueHelper.IsGoingToQueueMachine(__instance.m_entity))
            {
                __result = animationID;
            }
        }

        // the stretcher is returned; every nurse can transport a collapsed patient, but idle receptionist does not return alone
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateOverridenReturningStretcher")]
        public static void UpdateOverridenReturningStretcherPostfix(BehaviorNurse __instance)
        {
            if (ViewSettingsPatch.m_enabled && (__instance.m_state.m_nurseState == NurseState.Idle))
            {
                WorkplaceHelper.ReturnToWorkplace(__instance.m_entity);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.GetDoorOpeningDistance))]
        public static void GetDoorOpeningDistancePostfix(BehaviorNurse __instance, ref int __result)
        {
            if (ViewSettingsPatch.m_enabled && (__result < 2) && MealTrayHelper.IsPushingTray(__instance))
            {
                __result = 2;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.GetLookAheadDistance))]
        public static void GetLookAheadDistancePostfix(BehaviorNurse __instance, ref int __result)
        {
            if (ViewSettingsPatch.m_enabled && (__result < 2) && MealTrayHelper.IsPushingTray(__instance))
            {
                __result = 2;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.CancelBrowsing))]
        public static bool CancelBrowsingPrefix(BehaviorNurse __instance)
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
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.Update))]
        public static void UpdatePostfix(BehaviorNurse __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            NurseState state = __instance.m_state.m_nurseState;
            WorkDeskComputerHelper.Activity activity = WorkDeskComputerHelper.Activity.Working;

            if ((state == NurseState.AtHome) || (state == NurseState.GoingHome) || (state == NurseState.FiredAtHome))
            {
                activity = WorkDeskComputerHelper.Activity.Away;
            }
            else if ((state == NurseState.FulfillingNeeds) || (state == NurseState.FillingFreeTime) || (state == NurseState.Training))
            {
                activity = WorkDeskComputerHelper.Activity.OwnTime;
            }
            else if (state == NurseState.Idle)
            {
                activity = ConsultantActivityHelper.GetComputerActivity(__instance.m_entity);
            }

            WorkDeskComputerHelper.Update(__instance.m_entity, activity, __instance.m_state.m_timeInState);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.AddToHospital))]
        public static bool AddToHospitalPrefix(BehaviorNurse __instance)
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
                BehaviorNursePatch.GoHome(__instance);
                return false;
            }

            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);
            __instance.SwitchState(NurseState.Commuting);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), "CheckNeeds")]
        public static bool CheckNeedsPrefix(AccessRights accessRights, bool surgeryScheduled, BehaviorNurse __instance, ref bool __result)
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
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.GetReserved))]
        public static bool GetReservedPrefix(BehaviorNurse __instance, ref bool __result)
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
            __result |= (__instance.m_state.m_nurseState == NurseState.OverridenReservedForProcedure);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.GoToWorkplace))]
        public static bool GoToWorkplacePrefix(BehaviorNurse __instance)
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
                    __instance.SwitchState(NurseState.GoingToWorkplace);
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

                            __instance.SwitchState(NurseState.FillingFreeTime);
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
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.IsFree))]
        public static bool IsFree(BehaviorNurse __instance, ref bool __result)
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

            // nurse is possibly free when:
            // - is idle

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            // not doing any procedure
            __result = !procedureComponent.IsBusy();

            // not walking
            __result &= !walkComponent.IsBusy();

            // check needs (no critical need)
            bool hasCriticalNeed = NeedsHelper.HasCriticalNeedOrBreak(__instance.m_entity);
            __result &= !hasCriticalNeed;

            switch (__instance.m_state.m_nurseState)
            {
                case NurseState.Idle:
                    {
                        // idle nurse is free regardless of procedure and walking (e.g. receptionist),
                        // but not with critical need, the nurse fulfills it first
                        __result = !hasCriticalNeed;

                        // check if nurse have no patient
                        __result &= (__instance.CurrentPatient == null);

                        // check if nurse is not reserved by patient
                        __result &= (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == null);

                        // check if nurse is not reserved by procedure
                        __result &= String.IsNullOrEmpty(__instance.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID);

                        return false;
                    }
                default:
                    break;
            }

            // default case
            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.IsHidden))]
        public static bool IsHiddenPrefix(BehaviorNurse __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = (__instance.m_state.m_nurseState == NurseState.AtHome) || (__instance.m_state.m_nurseState == NurseState.FiredAtHome);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.SwitchState))]
        public static bool SwitchStatePrefix(NurseState state, BehaviorNurse __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_nurseState != state)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching state from {__instance.m_state.m_nurseState} to {state}");

                // reading, printing or resting in Consultant room or nurse station
                ConsultantActivityHelper.Cancel(__instance.m_entity);

                bool wasIdle = __instance.m_state.m_nurseState == NurseState.Idle;

                __instance.m_state.m_nurseState = state;
                __instance.m_state.m_timeInState = 0f;

                if ((wasIdle || __instance.m_state.m_isBrowsing) && __instance.IsAtWorkplace(__instance.GetComponent<EmployeeComponent>()))
                {
                    IdleAnimationHelper.Finish(__instance.m_entity, __instance.m_state.m_isBrowsing);
                }
                __instance.CancelBrowsing();
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.ReceiveMessage))]
        public static bool ReceiveMessagePrefix(Message message, BehaviorNurse __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, message received: {message.m_messageID}");

            if (message.m_messageID == Messages.OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(NurseState.OverridenByProcedureScript);
                return false;
            }

            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(NurseState.Idle);
                return false;
            }

            if (message.m_messageID == Messages.OVERRIDE_BY_GOING_TO_STRETCHER)
            {
                __instance.SwitchState(NurseState.OverridenGoingToStretcher);
                return false;
            }

            if (message.m_messageID == Messages.OVERRIDE_BY_MOVING_STRETCHER)
            {
                __instance.SwitchState(NurseState.OverridenMovingStretcher);
                return false;
            }
            
            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_MOVING_STRETCHER)
            {
                __instance.SwitchState(NurseState.Idle);
                return false;
            }

            return BehaviorPatch.ReceiveMessage(message, __instance, false);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateAtHome")]
        public static bool UpdateStateAtHomePrefix(BehaviorNurse __instance)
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
                __instance.SwitchState(NurseState.Commuting);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateCommuting")]
        public static bool UpdateStateCommutingPrefix(BehaviorNurse __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // "Commuting" state is only for arriving nurse to hospital (directly to common room)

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
                __instance.m_state.m_wheelchair = false;

                if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    // default case
                    __instance.SwitchState(NurseState.FillingFreeTime);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateFillingFreeTime")]
        public static bool UpdateStateFillingFreeTimePrefix(float deltaTime, BehaviorNurse __instance)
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
                // currently nurse is not doing anything
                if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    if ((homeRoomType == null)
                        || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace))
                        || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)) && (!BehaviorNursePatch.HandleGoHomeFulfillNeedsTraining(__instance))))
                    {
                        // nurse still don't have anything to do
                        // just stay in common room and fill free time
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        // the nurse don't have to be in common room !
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
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateFulfillingNeeds")]
        public static bool UpdateStateFulfillingNeedsPrefix(BehaviorNurse __instance)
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

                    if (!BehaviorNursePatch.HandleGoHomeFulfillNeeds(__instance))
                    {
                        if ((homeRoomType == null)
                            || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace) && (!BehaviorNursePatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance)))
                            || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace)) && (!BehaviorNursePatch.HandleGoHomeFulfillNeedsTraining(__instance)) && (!BehaviorNursePatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))))
                        {
                            // by default, go to common room
                            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                            if (position != Vector3i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

                                __instance.SwitchState(NurseState.FillingFreeTime);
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
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateGoingToWorkplace")]
        public static bool UpdateStateGoingToWorkplacePrefix(BehaviorNurse __instance)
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
                __instance.SwitchState(NurseState.Idle);

                if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do, filling free time");
                        __instance.SwitchState(NurseState.FillingFreeTime);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), "UpdateStateIdle")]
        public static bool UpdateStateIdlePrefix(float deltaTime, BehaviorNurse __instance)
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

            if (ConsultantActivityHelper.IsActive(__instance.m_entity))
            {
                // consultant or nurse in nurse station reading, printing or resting, needs and going home cancel it (change of state)
                if (__instance.GetComponent<WalkComponent>().IsBusy() || (!BehaviorNursePatch.HandleGoHomeFulfillNeeds(__instance)))
                {
                    ConsultantActivityHelper.Update(__instance.m_entity);
                }

                return false;
            }

            if (ConsultantActivityHelper.ReturnToDesk(__instance.m_entity))
            {
                return false;
            }

            if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsTraining(__instance))
            {
                // nurse has nothing to do
                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                if ((employeeComponent.GetWorkChair() != null) && __instance.IsAtWorkplace(employeeComponent))
                {
                    __instance.m_state.m_isBrowsing = IdleAnimationHelper.Update(__instance.m_entity, __instance.m_state.m_timeInState, deltaTime, __instance.m_state.m_isBrowsing);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorNurse), nameof(BehaviorNurse.UpdateTraining))]
        public static bool UpdateTrainingPrefix(BehaviorNurse __instance)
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

            if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace))
            {
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsTraining(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(NurseState.FillingFreeTime);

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
                // regular nurse
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorNursePatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(NurseState.FillingFreeTime);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, filling free time");

                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                        }

                        return false;
                    }

                    if (__instance.m_state.m_nurseState == NurseState.Training)
                    {
                        // employee is already at workplace (e.g. trainee exam rescheduled while waiting at own desk), so nobody changed the state,
                        // the finished training would be evaluated again in every update
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, training finished at workplace");

                        __instance.SwitchState(NurseState.GoingToWorkplace);
                    }
                }
            }

            return false;
        }

        private static bool GoHome(BehaviorNurse instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            if (employeeComponent.IsFired() || instance.GetDepartment().IsClosed()
                || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1)))
            {
                instance.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.GetRandomSpawnPosition(), 0, MovementType.WALKING);
                instance.SwitchState(NurseState.GoingHome);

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

        public static bool IsNeededHandleGoHome(BehaviorNurse instance)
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

        private static bool IsNeededHandleFullfillNeeds(BehaviorNurse instance)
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
                    else if (NurseFoodDeliveryHelper.ShouldPostponeNeed(instance.m_entity, need))
                    {
                        // patients wait for food, only critical needs are fulfilled
                        continue;
                    }
                    else if (NeedsHelper.IsWaitingForColleagues(instance.m_entity, need))
                    {
                        // too many colleagues are away, continue in work until they return
                        continue;
                    }
                    else if ((need == hunger) || ((need == rest) && NeedsHelper.ShouldGoToLunchInsteadOfRest(instance.m_entity)))
                    {
                        // check if nurse should go to lunch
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

        private static bool IsNeededHandleTraining(BehaviorNurse instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            return instance.GetComponent<EmployeeComponent>().ShouldGoToTraining();
        }

        public static bool HandleGoHomeFulfillNeeds(BehaviorNurse instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            if (instance.GetReserved())
            {
                return true;
            }

            // check if nurse needs to go home
            if (BehaviorNursePatch.GoHome(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going home");
                return true;
            }

            // check if nurse needs to fulfill his/her needs
            if (BehaviorNursePatch.IsNeededHandleFullfillNeeds(instance))
            {
                instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                instance.SwitchState(NurseState.FulfillingNeeds);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, fulfilling needs");
                return true;
            }

            return false;
        }

        public static bool HandleGoHomeFulfillNeedsGoToWorkplace(BehaviorNurse instance)
        {
            if (!BehaviorNursePatch.HandleGoHomeFulfillNeeds(instance))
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

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to nurse training workplace");

                        instance.GoToWorkplace();
                        return true;
                    }

                    // regular nurse
                    instance.GoToWorkplace();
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

        public static bool HandleGoHomeFulfillNeedsTraining(BehaviorNurse instance)
        {
            if (!BehaviorNursePatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                // employee outside training department with pending trainee exam goes to exam (in training state)
                if (EmployeeComponentPatch.StartTraineeExamAtWork(employeeComponent, instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(NurseState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam");
                    return true;
                }

                // consultant idle at workplace goes to one training session in trainee room
                if (ConsultantTrainingHelper.TryStartTraining(instance, (instance.m_state.m_nurseState == NurseState.Idle) && ((instance.m_state.m_currentPatient == null) || (instance.m_state.m_currentPatient.GetEntity() == null))))
                {
                    instance.SwitchState(NurseState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant training");
                    return true;
                }

                if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.NurseTrainingWorkspace))
                {
                    // it is nurse in training
                    // if possible, go to training, no trained skill has to be selected
                    // (points are divided when the session finishes, see EmployeeComponentPatch.AddTrainingPoints)
                    if ((employeeComponent.ShouldGoToTraining() || (BehaviorPatch.GetSkillsToTrain(employeeComponent).Count > 0)) && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                    {
                        instance.SwitchState(NurseState.Training);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                        return true;
                    }
                }

                if (employeeComponent.ShouldGoToTraining() && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(NurseState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                    return true;
                }

                return false;
            }

            return true;
        }

        
    }

    public static class BehaviorNurseExtensions
    {
        public static TileObject GetWorkDesk(this BehaviorNurse instance)
        {
            return MethodAccessHelper.CallMethod<TileObject>(instance, "GetWorkDesk");
        }
    }
}
