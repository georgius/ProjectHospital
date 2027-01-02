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
    [HarmonyPatch(typeof(BehaviorLabSpecialist))]
    public static class BehaviorLabSpecialistPatch
    {
        // seconds, a little more than one game minute
        private const float NextPatientWaitingTime = 3f;

        // seconds, lab specialist gives up storing of the sample (e.g. fridge is broken or still used)
        private const float StoringSampleMaximumTime = 60f;

        // seconds, how often idle lab specialist looks for samples
        private const float SelectSampleInterval = 0.5f;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.CancelBrowsing))]
        public static bool CancelBrowsingPrefix(BehaviorLabSpecialist __instance)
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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.Update))]
        public static void UpdatePostfix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                return;
            }

            LabSpecialistState state = __instance.m_state.m_labSpecialistState;
            WorkDeskComputerHelper.Activity activity = WorkDeskComputerHelper.Activity.Working;

            if ((state == LabSpecialistState.AtHome) || (state == LabSpecialistState.GoingHome) || (state == LabSpecialistState.FiredAtHome))
            {
                activity = WorkDeskComputerHelper.Activity.Away;
            }
            else if ((state == LabSpecialistState.FulfillingNeeds) || (state == LabSpecialistState.FillingFreeTime) || (state == LabSpecialistState.Training))
            {
                activity = WorkDeskComputerHelper.Activity.OwnTime;
            }
            else if (state == LabSpecialistState.Idle)
            {
                activity = ConsultantActivityHelper.GetComputerActivity(__instance.m_entity);
            }

            WorkDeskComputerHelper.Update(__instance.m_entity, activity, __instance.m_state.m_timeInState);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.AddToHospital))]
        public static bool AddToHospitalPrefix(BehaviorLabSpecialist __instance)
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
                BehaviorLabSpecialistPatch.GoHome(__instance);
                return false;
            }

            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);
            __instance.SwitchState(LabSpecialistState.Commuting);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "CheckNeeds")]
        public static bool CheckNeedsPrefix(AccessRights accessRights, BehaviorLabSpecialist __instance, ref bool __result)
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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.GetReserved))]
        public static bool GetReservedPrefix(BehaviorLabSpecialist __instance, ref bool __result)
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
            __result |= (__instance.m_state.m_labSpecialistState == LabSpecialistState.OverridenReservedForProcedure);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.GoToWorkplace))]
        public static bool GoToWorkplacePrefix(BehaviorLabSpecialist __instance)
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
                    __instance.SwitchState(LabSpecialistState.GoingToWorkplace);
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

                            __instance.SwitchState(LabSpecialistState.FillingFreeTime);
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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.IsFree))]
        [HarmonyPatch(new Type[] { })]
        public static bool IsFreePrefix1(BehaviorLabSpecialist __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            ProcedureComponent procedureComponent = __instance.GetComponent<ProcedureComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            // not doing any procedure
            __result = !procedureComponent.IsBusy();

            // not walking
            __result &= !walkComponent.IsBusy();

            // check needs (no critical need)
            __result &= !NeedsHelper.HasCriticalNeedOrBreak(__instance.m_entity);

            switch (__instance.m_state.m_labSpecialistState)
            {
                case LabSpecialistState.Idle:
                    {
                        // check if lab specialist is sitting
                        __result &= walkComponent.IsSitting();

                        // check if lab specialist have no patient
                        __result &= (__instance.CurrentPatient == null);

                        // check if lab specialist is not reserved by patient
                        __result &= (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == null);

                        // check if lab specialist is not reserved by procedure
                        __result &= String.IsNullOrEmpty(__instance.GetComponent<EmployeeComponent>().m_state.m_reservedForProcedureLocID);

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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.IsFree))]
        [HarmonyPatch(new Type[] { typeof(Entity) })]
        public static bool IsFreePrefix2(Entity patient, BehaviorLabSpecialist __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = false;

            // check if lab specialist have patient as current patient
            __result |= (__instance.CurrentPatient == patient);

            // check if lab specialist is reserved by patient
            __result |= (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient == patient);

            if (__result)
            {
                return false;
            }

            return BehaviorLabSpecialistPatch.IsFreePrefix1(__instance, ref __result);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.IsHidden))]
        public static bool IsHiddenPrefix(BehaviorLabSpecialist __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __result = (__instance.m_state.m_labSpecialistState == LabSpecialistState.AtHome) || (__instance.m_state.m_labSpecialistState == LabSpecialistState.FiredAtHome);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.SwitchState))]
        public static bool SwitchStatePrefix(LabSpecialistState state, BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_labSpecialistState != state)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching state from {__instance.m_state.m_labSpecialistState} to {state}");

                // reading, printing or resting in Consultant room or on-call room
                ConsultantActivityHelper.Cancel(__instance.m_entity);

                bool wasIdle = __instance.m_state.m_labSpecialistState == LabSpecialistState.Idle;

                __instance.m_state.m_labSpecialistState = state;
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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.ReceiveMessage))]
        public static bool ReceiveMessagePrefix(Message message, BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, message received: {message.m_messageID}");

            if (message.m_messageID == Messages.OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(LabSpecialistState.OverridenByProcedureScript);
                return false;
            }

            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_PROCEDURE_SCRIPT)
            {
                __instance.SwitchState(LabSpecialistState.Idle);
                return false;
            }

            if ((message.m_messageID == Messages.OVERRIDE_BY_GOING_TO_STRETCHER) || (message.m_messageID == Messages.OVERRIDE_BY_MOVING_STRETCHER))
            {
                // transport of a patient, lab specialist is reserved for the patient the whole time
                return false;
            }

            if (message.m_messageID == Messages.CANCEL_OVERRIDE_BY_MOVING_STRETCHER)
            {
                __instance.SetReserved(false, string.Empty, null);
                return false;
            }

            return BehaviorPatch.ReceiveMessage(message, __instance, false);
        }

        // vanilla knows walking with a stretcher or wheelchair only for nurses and paramedics, see also BehaviorPatch
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.GetSpecificAnimation))]
        public static void GetSpecificAnimationPostfix(string animationID, BehaviorLabSpecialist __instance, ref string __result)
        {
            if (ViewSettingsPatch.m_enabled)
            {
                __result = RadiologyTransferHelper.GetAnimation(__instance, animationID) ?? __result;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.SetReserved))]
        public static bool SetReservedPrefix(bool reserved, string procedureLocID, Entity patient, BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, procedure {procedureLocID ?? "NULL"}, patient {patient?.Name ?? "NULL"}, reserved {reserved} ");

            __instance.SwitchState(reserved ? LabSpecialistState.OverridenReservedForProcedure : LabSpecialistState.Idle);
            __instance.GetComponent<EmployeeComponent>().SetReserved(procedureLocID, patient);

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.Update))]
        public static bool UpdatePrefix(float deltaTime, BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.m_state.m_timeInState += deltaTime;

            if ((__instance.m_state.m_currentPatient != null) 
                && (__instance.m_state.m_currentPatient.GetEntity() == null))
            {
                Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, cleaned up deleted patient {__instance.m_state.m_currentPatient.m_entityID}");
                __instance.m_state.m_currentPatient = null;
            }

            if ((__instance.m_state.m_currentPatient != null) 
                && (__instance.m_state.m_currentPatient.GetEntity() != null))
            {
                BehaviorPatient patient = __instance.m_state.m_currentPatient.GetEntity().GetComponent<BehaviorPatient>();

                if ((patient != null)
                    && patient.m_state.m_patientState == PatientState.Left)
                {
                    Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, cleaned up deleted patient {__instance.m_state.m_currentPatient.m_entityID}");
                    __instance.m_state.m_currentPatient = null;
                }
            }

            bool activeCharacter = true;

            switch (__instance.m_state.m_labSpecialistState)
            {
                case LabSpecialistState.Idle:
                    __instance.UpdateStateIdle(deltaTime);
                    break;
                case LabSpecialistState.GoingToWorkplace:
                    __instance.UpdateStateGoingToWorkplace();
                    break;
                case LabSpecialistState.FulfillingNeeds:
                    __instance.UpdateStateFulfillingNeeds();
                    break;
                case LabSpecialistState.FillingFreeTime:
                    __instance.UpdateStateFillingFreeTime(deltaTime);
                    break;
                case LabSpecialistState.OverridenByProcedureScript:
                    // vanilla releases fired lab specialist outside of home room, but radiology examinations
                    // and their reports are done in other room and have to be finished, pharmacist returns to the customer after needs
                    if ((!RadiologyExaminationHelper.IsExaminationRunning(__instance))
                        && (ReportHelper.GetReport(__instance.m_entity) == null)
                        && (VehicleReturnHelper.GetScript(__instance.m_entity) == null)
                        && (!CollapseIdentificationHelper.IsHelping(__instance.m_entity))
                        && (!PharmacyHelper.IsFulfillingNeedsBetweenDrugs(__instance.m_entity)))
                    {
                        __instance.UpdeteSafetyReleaseCheck();
                    }
                    break;
                case LabSpecialistState.GoingHome:
                    __instance.UpdateStateGoingHome();
                    break;
                case LabSpecialistState.AtHome:
                    {
                        __instance.UpdateStateAtHome();
                        activeCharacter = false;
                    }
                    break;
                case LabSpecialistState.Commuting:
                    __instance.UpdateStateCommuting();
                    break;
                case LabSpecialistState.FiredAtHome:
                    activeCharacter = false;
                    break;
                case LabSpecialistState.OverridenReservedForProcedure:
                    {
                        if ((__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient != null) 
                            && (__instance.GetComponent<EmployeeComponent>().m_state.m_reservedByPatient.GetEntity() == null))
                        {
                            Debug.Log(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, reserved by a patient who left, cleared!");
                            __instance.SwitchState(LabSpecialistState.Idle);
                        }
                    }
                    break;
                case LabSpecialistState.GoingForSample:
                    __instance.UpdateStateGoingForSample();
                    break;
                case LabSpecialistState.GoingForSampleFromHospitalizedPatient:
                    __instance.UpdateStateGoingForSampleFromHospitalizedPatient();
                    break;
                case LabSpecialistState.TakingSample:
                    __instance.UpdateStateTakingSample();
                    break;
                case LabSpecialistState.ProcessingSampleFromPatient:
                    __instance.UpdateStateProcessingSampleFromPatient();
                    break;
                case LabSpecialistState.GoingToStoreSampleFromPatient:
                    __instance.UpdateStateGoingToStoreSampleFromPatient();
                    break;
                case LabSpecialistState.StoringSampleFromPatient:
                    __instance.UpdateStateStoringSampleFromPatient();
                    break;
                case LabSpecialistState.SampleFromPatientStored:
                    __instance.UpdateStateSampleFromPatientStored();
                    break;
                case LabSpecialistState.ReturningWithSample:
                    __instance.UpdateStateReturningWithSample();
                    break;
                case LabSpecialistState.StartWritingNotes:
                    __instance.UpdateStateWritingNotes();
                    break;
                case LabSpecialistState.StopWritingNotes:
                    __instance.UpdateStopWritingNotes();
                    break;
                case LabSpecialistState.GoingToEquipment:
                    __instance.UpdateStateGoingToEquipment();
                    break;
                case LabSpecialistState.UsingEquipment:
                    __instance.UpdateStateUsingEquipment();
                    break;
                case LabSpecialistState.StoppedUsingEquipment:
                    __instance.UpdateStateStoppedUsingEquipment();
                    break;
                case LabSpecialistState.FinishedProcedure:
                    __instance.UpdateFinishedProcedure();
                    break;
                case LabSpecialistState.Training:
                    __instance.UpdateTraining();
                    break;
                default:
                    break;
            }

            if (activeCharacter)
            {
                Hospital.Instance.m_currentHospitalStatus.m_hadAnyActiveCharactersThisFrame = true;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateAtHome")]
        public static bool UpdateStateAtHomePrefix(BehaviorLabSpecialist __instance)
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
                __instance.SwitchState(LabSpecialistState.Commuting);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateCommuting")]
        public static bool UpdateStateCommutingPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // "Commuting" state is only for arriving lab specialist to hospital (directly to common room)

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
                __instance.m_state.m_idleTime = 0f;
                __instance.m_state.m_isBrowsing = false;
                __instance.m_state.m_equipmentUseTime = 0f;

                if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    // default case
                    __instance.SwitchState(LabSpecialistState.FillingFreeTime);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateFillingFreeTime")]
        public static bool UpdateStateFillingFreeTimePrefix(float deltaTime, BehaviorLabSpecialist __instance)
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
                // currently lab specialist is not doing anything
                if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    if ((homeRoomType == null)
                        || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace))
                        || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)) && (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(__instance))))
                    {
                        // lab specialist still don't have anything to do
                        // just stay in common room and fill free time
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        // the lab specialist don't have to be in common room !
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

                                __instance.m_state.m_idleTime = 0f;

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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateFulfillingNeeds")]
        public static bool UpdateStateFulfillingNeedsPrefix(BehaviorLabSpecialist __instance)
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

                    if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeeds(__instance))
                    {
                        if ((homeRoomType == null)
                            || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace) && (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance)))
                            || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace)) && (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(__instance)) && (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))))
                        {
                            // by default, go to common room
                            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                            if (position != Vector3i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

                                __instance.SwitchState(LabSpecialistState.FillingFreeTime);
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
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateGoingToWorkplace")]
        public static bool UpdateStateGoingToWorkplacePrefix(BehaviorLabSpecialist __instance)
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
                __instance.SwitchState(LabSpecialistState.Idle);

                if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do, filling free time");
                        __instance.SwitchState(LabSpecialistState.FillingFreeTime);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateIdle")]
        public static bool UpdateStateIdlePrefix(float deltaTime, BehaviorLabSpecialist __instance)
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
                // reading, printing or resting; needs, going home and laboratory work cancel it (change of state)
                if (__instance.GetComponent<WalkComponent>().IsBusy()
                    || ((!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeeds(__instance))
                        && (!(ConsultantActivityHelper.CanBeInterrupted(__instance.m_entity)
                            && LaboratoryHelper.IsLaboratorySpecialist(__instance)
                            && BehaviorLabSpecialistPatch.IsTimeToSelectSample(__instance, deltaTime)
                            && BehaviorLabSpecialistPatch.TryGoForLaboratoryWork(__instance)))))
                {
                    ConsultantActivityHelper.Update(__instance.m_entity);
                }

                return false;
            }

            if (ConsultantActivityHelper.ReturnToDesk(__instance.m_entity))
            {
                return false;
            }
            __instance.m_state.m_idleTime += deltaTime;

            if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(__instance))
            {
                // lab specialist has nothing to do
                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                if (RadiologyHelper.IsRadiologyDepartment(__instance.GetDepartment())
                    && (!__instance.GetComponent<WalkComponent>().IsBusy())
                    && (!__instance.IsAtWorkplace(employeeComponent)))
                {
                    // after examination in other room, waiting patients have time to select this lab specialist
                    // (every patient does it once in a game minute)
                    if (__instance.m_state.m_timeInState > BehaviorLabSpecialistPatch.NextPatientWaitingTime)
                    {
                        __instance.GoToWorkplace();
                    }

                    return false;
                }

                if (LaboratoryHelper.IsLaboratorySpecialist(__instance) && (!__instance.GetComponent<WalkComponent>().IsBusy())
                    && BehaviorLabSpecialistPatch.IsTimeToSelectSample(__instance, deltaTime))
                {
                    if (BehaviorLabSpecialistPatch.TryGoForLaboratoryWork(__instance))
                    {
                        return false;
                    }

                    if (!__instance.IsAtWorkplace(employeeComponent))
                    {
                        // no other sample, return to on-call room
                        __instance.GoToWorkplace();
                        return false;
                    }
                }

                if ((employeeComponent.GetWorkChair() != null) && __instance.IsAtWorkplace(employeeComponent))
                {
                    __instance.m_state.m_isBrowsing = IdleAnimationHelper.Update(__instance.m_entity, __instance.m_state.m_timeInState, deltaTime, __instance.m_state.m_isBrowsing);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateGoingForSample")]
        public static bool UpdateStateGoingForSamplePrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            LabTestingHelper.UpdateGoingForSample(__instance);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateTakingSample")]
        public static bool UpdateStateTakingSamplePrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            LabTestingHelper.UpdateTakingSample(__instance);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateGoingToEquipment")]
        public static bool UpdateStateGoingToEquipmentPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            return LabTestingHelper.CheckGoingToEquipment(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateStoppedUsingEquipment")]
        public static bool UpdateStateStoppedUsingEquipmentPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            LabTestingHelper.UpdateStoppedUsingEquipment(__instance);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateGoingForSampleFromHospitalizedPatient")]
        public static bool UpdateStateGoingForSampleFromHospitalizedPatientPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // used for samples of all patients

            LabProcedure labProcedure = BehaviorLabSpecialistPatch.GetDeliveredSample(__instance);
            TileObject cabinet = labProcedure?.m_state.m_usedEquipment.GetEntity();

            if (cabinet == null)
            {
                BehaviorLabSpecialistPatch.CancelDelivery(__instance, "sample or cabinet does not exist");
                return false;
            }

            // the cabinet is reserved only while the lab specialist goes to it in the room and uses it
            if (CabinetHelper.UpdateGoingToCabinet(__instance, cabinet))
            {
                __instance.GetComponent<UseComponent>().Activate(UseComponentMode.SINGLE_USE);

                LaboratoryHelper.TakeSamplesInRoom(__instance, labProcedure);
                __instance.SwitchState(LabSpecialistState.GoingToStoreSampleFromPatient);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateGoingToStoreSampleFromPatient")]
        public static bool UpdateStateGoingToStoreSampleFromPatientPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<UseComponent>().IsBusy())
            {
                BehaviorLabSpecialistPatch.AssignLaboratories(__instance);

                LabProcedure labProcedure = BehaviorLabSpecialistPatch.GetDeliveredSample(__instance);

                if (labProcedure == null)
                {
                    BehaviorLabSpecialistPatch.CancelDelivery(__instance, "no sample to deliver");
                    return false;
                }

                __instance.m_state.m_currentLabProcedure = labProcedure;
                Room laboratory = labProcedure.m_state.m_statLab.GetEntity();

                TileObject fridge = LabTestingHelper.FindFridge(__instance, laboratory);

                if (fridge != null)
                {
                    __instance.GetComponent<UseComponent>().ReserveObject(fridge);
                    __instance.GetComponent<WalkComponent>().SetDestination(fridge.GetDefaultUsePosition(), fridge.GetFloorIndex(), MovementType.WALKING);
                    __instance.SwitchState(LabSpecialistState.StoringSampleFromPatient);
                }
                else if (__instance.m_state.m_timeInState > BehaviorLabSpecialistPatch.StoringSampleMaximumTime)
                {
                    BehaviorLabSpecialistPatch.CancelDelivery(__instance, "no free fridge");
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), "UpdateStateSampleFromPatientStored")]
        public static bool UpdateStateSampleFromPatientStoredPrefix(BehaviorLabSpecialist __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<UseComponent>().IsBusy())
            {
                // the sample can be already finished (the patient is gone), but other samples can be stored in the same laboratory
                LabProcedure currentSample = __instance.m_state.m_currentLabProcedure.GetEntity();
                Room laboratory = currentSample?.m_state.m_statLab.GetEntity();

                List<LabProcedure> storedSamples = new List<LabProcedure>();

                if (laboratory != null)
                {
                    foreach (LabProcedure labProcedure in LaboratoryHelper.GetCarriedSamples(currentSample).Where(lp => lp.m_state.m_statLab.GetEntity() == laboratory))
                    {
                        labProcedure.SwitchState(LabProcedureState.DeliveredToStatLab);
                        storedSamples.Add(labProcedure);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, sample {labProcedure.m_state.m_examination.Entry.DatabaseID} of patient {labProcedure.m_state.m_patient.GetEntity()?.Name ?? "NULL"} stored in fridge");
                    }

                    if (storedSamples.Count > 0)
                    {
                        __instance.GetComponent<EmployeeComponent>().AddSkillPoints(
                            Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION, storedSamples.Count * Tweakable.Mod.LabSpecialistCollectSampleSkillPoints(), true);
                    }
                }

                LabProcedure nextSample = BehaviorLabSpecialistPatch.GetDeliveredSample(__instance);

                // samples carried together are found by the cabinet, so the fridge is set after search for the next sample;
                // the lab specialist still stands at the fridge, it is the closest one
                TileObject fridge = (storedSamples.Count > 0) ? LabTestingHelper.FindFridge(__instance, laboratory) : null;

                if (fridge != null)
                {
                    storedSamples.ForEach(lp => lp.m_state.m_usedEquipment = fridge);
                }

                if (nextSample != null)
                {
                    // samples for other laboratory
                    __instance.m_state.m_currentLabProcedure = nextSample;
                    __instance.SwitchState(LabSpecialistState.GoingToStoreSampleFromPatient);
                    return false;
                }

                // other sample or return to on-call room is selected in idle state
                __instance.m_state.m_currentLabProcedure = null;
                __instance.SwitchState(LabSpecialistState.Idle);
            }

            return false;
        }

        /// <summary>
        /// Checks whether idle lab specialist should look for samples: immediately after becoming idle and then twice in a second.
        /// </summary>
        private static bool IsTimeToSelectSample(BehaviorLabSpecialist instance, float deltaTime)
        {
            float previousTime = instance.m_state.m_timeInState - deltaTime;

            return (previousTime <= 0f)
                || (Mathf.FloorToInt(previousTime / BehaviorLabSpecialistPatch.SelectSampleInterval) != Mathf.FloorToInt(instance.m_state.m_timeInState / BehaviorLabSpecialistPatch.SelectSampleInterval));
        }

        /// <summary>
        /// Sends the lab specialist to a test or for a sample. Tests have priority, samples are collected when no test can be started or continued now.
        /// </summary>
        private static bool TryGoForLaboratoryWork(BehaviorLabSpecialist instance)
        {
            return LabTestingHelper.TryGoForTest(instance) || BehaviorLabSpecialistPatch.TryGoForSample(instance);
        }

        /// <summary>
        /// Sends the lab specialist for the first waiting sample (by priority, then by time), its laboratory is selected when the sample is taken from the cabinet.
        /// </summary>
        private static bool TryGoForSample(BehaviorLabSpecialist instance)
        {
            LabProcedure labProcedure = LaboratoryHelper.FindWaitingSample(instance);

            if (labProcedure == null)
            {
                return false;
            }

            TileObject cabinet = labProcedure.m_state.m_usedEquipment.GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going for sample {labProcedure.m_state.m_examination.Entry.DatabaseID} of patient {labProcedure.m_state.m_patient.GetEntity().Name} (priority {LaboratoryHelper.GetPriorityText(labProcedure)})");

            labProcedure.m_state.m_statLab = null;
            labProcedure.SwitchState(LabProcedureState.SampleBeingDelivered);

            instance.m_state.m_currentLabProcedure = labProcedure;
            instance.SwitchState(LabSpecialistState.GoingForSampleFromHospitalizedPatient);

            LaboratoryHelper.ShowTestBubble(instance, labProcedure);

            instance.GetComponent<WalkComponent>().SetDestination(cabinet.GetDefaultUsePosition(), cabinet.GetFloorIndex(), MovementType.WALKING);

            return true;
        }

        /// <summary>
        /// Selects laboratories of carried samples: samples just taken from the cabinet and samples with laboratory which is not valid anymore.
        /// Sample without any laboratory is returned to the cabinet.
        /// </summary>
        private static void AssignLaboratories(BehaviorLabSpecialist instance)
        {
            LabProcedure currentSample = instance.m_state.m_currentLabProcedure.GetEntity();

            if (currentSample == null)
            {
                return;
            }

            foreach (LabProcedure labProcedure in LaboratoryHelper.GetCarriedSamples(currentSample))
            {
                GameDBProcedure labTest = LaboratoryHelper.GetLabTest(labProcedure.m_state.m_examination.Entry);

                if (LaboratoryHelper.IsLaboratoryForTest(labProcedure.m_state.m_statLab.GetEntity(), labTest))
                {
                    continue;
                }

                labProcedure.m_state.m_statLab = null;

                Room laboratory = LaboratoryHelper.SelectLaboratory(labTest, instance.GetDepartment(), labProcedure.m_state.m_usedEquipment.GetEntity());

                if (laboratory == null)
                {
                    labProcedure.SwitchState(LabProcedureState.SamplingFinished);
                    continue;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, sample {labProcedure.m_state.m_examination.Entry.DatabaseID} of patient {labProcedure.m_state.m_patient.GetEntity()?.Name ?? "NULL"}, selected laboratory {laboratory.m_roomPersistentData.m_roomType.Entry.DatabaseID}, unfinished samples {LaboratoryHelper.GetUnfinishedSamplesCount(laboratory)}");

                labProcedure.m_state.m_statLab = laboratory;
            }
        }

        /// <summary>
        /// Gets the sample which the lab specialist carries or goes for, <c>null</c> when there is none (e.g. the patient is gone).
        /// </summary>
        private static LabProcedure GetDeliveredSample(BehaviorLabSpecialist instance)
        {
            LabProcedure currentSample = instance.m_state.m_currentLabProcedure.GetEntity();

            if (currentSample == null)
            {
                return null;
            }

            List<LabProcedure> carriedSamples = LaboratoryHelper.GetCarriedSamples(currentSample);

            return carriedSamples.Contains(currentSample) ? currentSample : carriedSamples.FirstOrDefault();
        }

        /// <summary>
        /// Cancels delivery, existing samples wait in the cabinet again.
        /// </summary>
        private static void CancelDelivery(BehaviorLabSpecialist instance, string reason)
        {
            LabProcedure currentSample = instance.m_state.m_currentLabProcedure.GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, delivery of samples cancelled, {reason}");

            if (instance.GetComponent<UseComponent>().m_state.m_reservedObject != null)
            {
                // release reserved cabinet
                instance.GetComponent<UseComponent>().Interrupt();
            }

            if (currentSample != null)
            {
                foreach (LabProcedure labProcedure in LaboratoryHelper.GetCarriedSamples(currentSample))
                {
                    labProcedure.m_state.m_statLab = null;
                    labProcedure.SwitchState(LabProcedureState.SamplingFinished);
                }
            }

            instance.m_state.m_currentLabProcedure = null;
            instance.SwitchState(LabSpecialistState.Idle);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorLabSpecialist), nameof(BehaviorLabSpecialist.UpdateTraining))]
        public static bool UpdateTrainingPrefix(BehaviorLabSpecialist __instance)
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

            if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace))
            {
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(LabSpecialistState.FillingFreeTime);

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
                // regular lab specialist
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(LabSpecialistState.FillingFreeTime);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, filling free time");

                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                        }

                        return false;
                    }

                    if (__instance.m_state.m_labSpecialistState == LabSpecialistState.Training)
                    {
                        // employee is already at workplace (e.g. trainee exam rescheduled while waiting at own desk), so nobody changed the state,
                        // the finished training would be evaluated again in every update
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, training finished at workplace");

                        __instance.SwitchState(LabSpecialistState.GoingToWorkplace);
                    }
                }
            }

            return false;
        }

        private static bool GoHome(BehaviorLabSpecialist instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            if (employeeComponent.IsFired() || instance.GetDepartment().IsClosed() || BehaviorLabSpecialistPatch.IsShiftOver(employeeComponent))
            {
                instance.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.GetRandomSpawnPosition(), 0, MovementType.WALKING);
                instance.SwitchState(LabSpecialistState.GoingHome);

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

        public static bool IsNeededHandleGoHome(BehaviorLabSpecialist instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            return (employeeComponent.IsFired() || instance.GetDepartment().IsClosed() || BehaviorLabSpecialistPatch.IsShiftOver(employeeComponent));
        }

        /// <summary>
        /// Checks whether the shift of the employee is over. The employee who came earlier (at most an hour before own shift) is not after the shift.
        /// </summary>
        public static bool IsShiftOver(EmployeeComponent employeeComponent)
        {
            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            return ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1));
        }

        private static bool IsNeededHandleFullfillNeeds(BehaviorLabSpecialist instance)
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
                        // check if lab specialist should go to lunch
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

        private static bool IsNeededHandleTraining(BehaviorLabSpecialist instance)
        {
            if (instance.GetReserved())
            {
                return false;
            }

            return instance.GetComponent<EmployeeComponent>().ShouldGoToTraining();
        }

        public static bool HandleGoHomeFulfillNeeds(BehaviorLabSpecialist instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            if (instance.GetReserved())
            {
                return true;
            }

            // check if lab specialist needs to go home
            if (BehaviorLabSpecialistPatch.GoHome(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going home");
                return true;
            }

            // check if lab specialist needs to fulfill his/her needs
            if (BehaviorLabSpecialistPatch.IsNeededHandleFullfillNeeds(instance))
            {
                instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                instance.SwitchState(LabSpecialistState.FulfillingNeeds);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, fulfilling needs");
                return true;
            }

            return false;
        }

        public static bool HandleGoHomeFulfillNeedsGoToWorkplace(BehaviorLabSpecialist instance)
        {
            if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeeds(instance))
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

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to lab specialist training workplace");

                        instance.GoToWorkplace();
                        return true;
                    }

                    // regular lab specialist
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

        public static bool HandleGoHomeFulfillNeedsTraining(BehaviorLabSpecialist instance)
        {
            if (!BehaviorLabSpecialistPatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                // employee outside training department with pending trainee exam goes to exam (in training state)
                if (EmployeeComponentPatch.StartTraineeExamAtWork(employeeComponent, instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(LabSpecialistState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam");
                    return true;
                }

                // consultant idle at workplace goes to one training session in trainee room
                if (ConsultantTrainingHelper.TryStartTraining(instance, (instance.m_state.m_labSpecialistState == LabSpecialistState.Idle) && ((instance.m_state.m_currentPatient == null) || (instance.m_state.m_currentPatient.GetEntity() == null))))
                {
                    instance.SwitchState(LabSpecialistState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant training");
                    return true;
                }

                if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.LabSpecialistTrainingWorkspace))
                {
                    // it is lab specialist in training
                    // if possible, go to training, no trained skill has to be selected
                    // (points are divided when the session finishes, see EmployeeComponentPatch.AddTrainingPoints)
                    if ((employeeComponent.ShouldGoToTraining() || (BehaviorPatch.GetSkillsToTrain(employeeComponent).Count > 0)) && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                    {
                        instance.SwitchState(LabSpecialistState.Training);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                        return true;
                    }
                }

                if (employeeComponent.ShouldGoToTraining() && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(LabSpecialistState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                    return true;
                }

                return false;
            }

            return true;
        }


    }

    public static class BehaviorLabSpecialistExtensions
    {
        public static TileObject GetWorkDesk(this BehaviorLabSpecialist instance)
        {
            return MethodAccessHelper.CallMethod<TileObject>(instance, "GetWorkDesk");
        }

        public static void UpdeteSafetyReleaseCheck(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdeteSafetyReleaseCheck");
        }

        public static void UpdateStateAtHome(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateAtHome");
        }

        public static void UpdateStateCommuting(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateCommuting");
        }

        public static void UpdateFinishedProcedure(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateFinishedProcedure");
        }

        public static void UpdateStateFillingFreeTime(this BehaviorLabSpecialist instance, float deltaTime)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateFillingFreeTime", deltaTime);
        }

        public static void UpdateStateFulfillingNeeds(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateFulfillingNeeds");
        }

        public static void UpdateStateGoingForSample(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingForSample");
        }

        public static void UpdateStateGoingForSampleFromHospitalizedPatient(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingForSampleFromHospitalizedPatient");
        }

        public static void UpdateStateGoingHome(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingHome");
        }

        public static void UpdateStateGoingToEquipment(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToEquipment");
        }

        public static void UpdateStateGoingToStoreSampleFromPatient(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToStoreSampleFromPatient");
        }

        public static void UpdateStateGoingToWorkplace(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateGoingToWorkplace");
        }

        public static void UpdateStateIdle(this BehaviorLabSpecialist instance, float deltaTime)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateIdle", deltaTime);
        }

        public static void UpdateTraining(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateTraining");
        }

        public static void UpdateStateProcessingSampleFromPatient(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateProcessingSampleFromPatient");
        }

        public static void UpdateStateReturningWithSample(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateReturningWithSample");
        }

        public static void UpdateStateSampleFromPatientStored(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateSampleFromPatientStored");
        }

        public static void UpdateStateStoppedUsingEquipment(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateStoppedUsingEquipment");
        }

        public static void UpdateStopWritingNotes(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStopWritingNotes");
        }

        public static void UpdateStateStoringSampleFromPatient(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateStoringSampleFromPatient");
        }

        public static void UpdateStateTakingSample(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateTakingSample");
        }

        public static void UpdateStateUsingEquipment(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateUsingEquipment");
        }

        public static void UpdateStateWritingNotes(this BehaviorLabSpecialist instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateStateWritingNotes");
        }
    }
}
