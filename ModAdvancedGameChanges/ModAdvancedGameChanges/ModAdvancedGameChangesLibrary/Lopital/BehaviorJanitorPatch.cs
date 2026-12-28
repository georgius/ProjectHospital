using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ModAdvancedGameChanges .Lopital
{
    [HarmonyPatch(typeof(BehaviorJanitor))]
    public static class BehaviorJanitorPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.CancelUsingComputer))]
        public static bool CancelUsingComputerPrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (WorkplaceHelper.IsInTrainingWorkspace(__instance.GetComponent<EmployeeComponent>())
                || WorkDeskComputerHelper.IsConsultantJanitor(__instance.m_entity))
            {
                // vanilla turns on the work desk computer (frame 1);
                // in trainee room the computer is on only while the employee studies on it,
                // in Consultant room it is controlled by UpdatePostfix
                __instance.m_state.m_usingComputer = false;
                return false;
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.Update))]
        public static void UpdatePostfix(BehaviorJanitor __instance)
        {
            if ((!ViewSettingsPatch.m_enabled) || (!WorkDeskComputerHelper.IsConsultantJanitor(__instance.m_entity)))
            {
                return;
            }

            BehaviorJanitorState state = __instance.m_state.m_janitorState;
            WorkDeskComputerHelper.Activity activity = WorkDeskComputerHelper.Activity.Working;

            if ((state == BehaviorJanitorState.AtHome) || (state == BehaviorJanitorState.GoingHome) || (state == BehaviorJanitorState.FiredAtHome))
            {
                activity = WorkDeskComputerHelper.Activity.Away;
            }
            else if ((state == BehaviorJanitorState.FulfillingNeeds) || (state == BehaviorJanitorState.FillingFreeTime) || (state == BehaviorJanitorState.Training))
            {
                activity = WorkDeskComputerHelper.Activity.OwnTime;
            }
            else if ((state == BehaviorJanitorState.AdminIdle) && (!ConsultantActivityHelper.IsActive(__instance.m_entity)))
            {
                activity = WorkDeskComputerHelper.Activity.Idle;
            }

            WorkDeskComputerHelper.Update(__instance.m_entity, activity, __instance.m_state.m_timeInState);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.AddToHospital))]
        public static bool AddToHospitalPrefix(BehaviorJanitor __instance)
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
                BehaviorJanitorPatch.GoHome(__instance);
                return false;
            }

            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);
            __instance.SwitchState(BehaviorJanitorState.Walking);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "CheckNeeds")]
        public static bool CheckNeedsPrefix(BehaviorJanitor __instance, ref bool __result)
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
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.GoToWorkPlace))]
        public static bool GoToWorkPlacePrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>(); ;
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            switch (WorkplaceHelper.GoToWorkplace(__instance.m_entity))
            {
                case WorkplaceWalkResult.StartedWalking:
                    __instance.m_state.m_usingComputer = false;
                    __instance.SwitchState(BehaviorJanitorState.GoingToWorkplace);
                    break;
                case WorkplaceWalkResult.AtWorkPlacePosition:
                case WorkplaceWalkResult.NoWorkplace:
                    {
                        // by default, go to common room
                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

                            __instance.m_state.m_usingComputer = false;
                            __instance.SwitchState(BehaviorJanitorState.GoingToWorkplace);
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
        [HarmonyPatch(typeof(BehaviorJanitor), "GoReturnCart")]
        public static bool GoReturnCartPrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

            if (__instance.m_state.m_cart != null && __instance.m_state.m_cart.GetEntity() != null && __instance.m_state.m_cart.GetEntity().m_state.m_position != Vector2i.ZERO_VECTOR)
            {
                __instance.GetComponent<WalkComponent>().SetDestination(__instance.m_state.m_cartHomeTile, __instance.m_state.m_cartHomeFloorIndex, MovementType.WALKING);
                __instance.SwitchState(BehaviorJanitorState.ReturningCart);
            }
            else
            {
                if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if (BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to workplace");

                        __instance.GoToWorkPlace();
                        __instance.SwitchState(BehaviorJanitorState.GoingToWorkplace);
                    }
                    else
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.ReceiveMessage))]
        public static bool ReceiveMessagePrefix(Message message, BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, message received: {message.m_messageID}");

            return BehaviorPatch.ReceiveMessage(message, __instance, false);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.SwitchState))]
        public static bool SwitchStatePrefix(BehaviorJanitorState state, BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_state.m_janitorState != state)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, switching state from {__instance.m_state.m_janitorState} to {state}");

                if (__instance.m_state.m_janitorState == BehaviorJanitorState.Cleaning)
                {
                    // interrupted cleaning must not leave the tile reserved, nobody would clean it
                    __instance.FreeTile();
                }

                // reading or printing in Consultant room
                ConsultantActivityHelper.Cancel(__instance.m_entity);

                bool wasIdle = __instance.m_state.m_janitorState == BehaviorJanitorState.AdminIdle;

                __instance.m_state.m_janitorState = state;
                __instance.m_state.m_timeInState = 0f;

                if (wasIdle && WorkDeskComputerHelper.IsConsultantJanitor(__instance.m_entity))
                {
                    // the same idle activities as other consultants, phone could be in hand
                    if (__instance.IsAtWorkplace(__instance.GetComponent<EmployeeComponent>()) && (!__instance.GetComponent<WalkComponent>().IsBusy()))
                    {
                        IdleAnimationHelper.Finish(__instance.m_entity, __instance.m_state.m_usingComputer);
                    }

                    IdleAnimationHelper.RemovePhone(__instance.m_entity);
                    __instance.m_state.m_usingComputer = false;
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "FreeRoom")]
        public static bool FreeRoomPrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Room room = __instance.m_state.m_room.GetEntity();

            // janitors do not reserve rooms, the reservation can belong to someone else (e.g. surgery, nurse)
            // only own reservation (made by vanilla game) is released
            if ((room != null) && (room.m_roomPersistentData.m_reservedByCharacter.GetEntity() == __instance.m_entity))
            {
                room.m_roomPersistentData.m_reservedByCharacter = null;
            }

            __instance.m_state.m_room = null;

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "FreeTile")]
        public static bool FreeTilePrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Vector2i reservedTile = __instance.m_state.m_reservedTile;

            if (reservedTile != Vector2i.ZERO_VECTOR)
            {
                // floor of reserved tile is not stored and vanilla uses the current floor of janitor, which can be another one
                // only own reservation is released
                foreach (Floor floor in Hospital.Instance.m_floors)
                {
                    if (floor.m_mapPersistentData.m_tiles[reservedTile.m_x, reservedTile.m_y].m_user.GetEntity() == __instance.m_entity)
                    {
                        floor.m_mapPersistentData.m_tiles[reservedTile.m_x, reservedTile.m_y].m_user = null;
                    }
                }

                __instance.m_state.m_reservedTile = Vector2i.ZERO_VECTOR;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "TryToSelectTileInARoom")]
        public static bool TryToSelectTileInARoomPrefix(BehaviorJanitor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            Vector3i dirtyTileFloor = BehaviorJanitorPatch.FindDirtyTileInDepartment(__instance);
            if (dirtyTileFloor.m_x == 0 && dirtyTileFloor.m_y == 0)
            {
                __result = false;
                return false;
            }

            Vector2i dirtyTile = new Vector2i(dirtyTileFloor.m_x, dirtyTileFloor.m_y);

            if (dirtyTile != Vector2i.ZERO_VECTOR)
            {
                BehaviorJanitor janitorManager = null;
                if (employeeComponent.m_state.m_supervisor != null)
                {
                    janitorManager = employeeComponent.m_state.m_supervisor.GetEntity()?.GetComponent<BehaviorJanitor>();
                }

                float skillPoints = (float)Tweakable.Vanilla.MainSkillPoints() * UnityEngine.Random.Range(0.25f, 0.75f);

                if ((dirtyTile != Vector2i.ZERO_VECTOR) && (janitorManager != null))
                {
                    float points = UnityEngine.Random.Range(0f, 1f) * skillPoints;

                    janitorManager.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER, (int)points, false);
                }

                // remember the room for searching in current room (see TryToSelectTileInCurrentRoomPrefix),
                // the room is not reserved (unlike vanilla), more janitors can clean the same room
                __instance.m_state.m_room = MapScriptInterface.Instance.GetRoomAt(dirtyTile, dirtyTileFloor.m_z);

                __instance.GetComponent<WalkComponent>().SetDestination(dirtyTile, dirtyTileFloor.m_z, MovementType.WALKING);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, dirty tile [{dirtyTile.m_x.ToString(CultureInfo.InvariantCulture)}, {dirtyTile.m_y.ToString(CultureInfo.InvariantCulture)}], current tile [{walkComponent.GetCurrentTile().m_x.ToString(CultureInfo.InvariantCulture)}, {walkComponent.GetCurrentTile().m_y.ToString(CultureInfo.InvariantCulture)}]");

                __result = true;
                return false;
            }

            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "TryToSelectTileInCurrentRoom")]
        public static bool TryToSelectTileInCurrentRoomPrefix(BehaviorJanitor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            if (__instance.m_state.m_forceTileSelection)
            {
                // assigned rooms were changed, search in all rooms
                __instance.m_state.m_forceTileSelection = false;
                __instance.FreeRoom();

                __result = false;
                return false;
            }

            if (__instance.m_state.m_room == null)
            {
                __result = false;
                return false;
            }

            if (__instance.m_state.m_room.GetEntity() == null)
            {
                __result = false;
                return false;
            }

            Entity reservedBy = __instance.m_state.m_room.GetEntity().m_roomPersistentData.m_reservedByCharacter.GetEntity();
            if ((reservedBy != null) && (reservedBy != __instance.m_entity))
            {
                // the room was meanwhile reserved by someone else (e.g. surgery), leave it
                __instance.FreeRoom();

                __result = false;
                return false;
            }

            BehaviorJanitor janitorManager = null;
            if (employeeComponent.m_state.m_supervisor != null)
            {
                janitorManager = employeeComponent.m_state.m_supervisor.GetEntity()?.GetComponent<BehaviorJanitor>();
            }

            float skillLevel = employeeComponent.GetSkillLevel(Skills.Vanilla.SKILL_JANITOR_QUALIF_EFFICIENCY);

            if (UnityEngine.Random.Range(Skills.SkillLevelMinimum, Skills.SkillLevelMaximum) < skillLevel)
            {
                Vector2i dirtyTile = Vector2i.ZERO_VECTOR;

                if (UnityEngine.Random.Range(Skills.SkillLevelMinimum, Skills.SkillLevelMaximum) < skillLevel)
                {
                    dirtyTile = MapScriptInterface.Instance.FindClosestDirtyTileInARoom(__instance.m_state.m_room.GetEntity(), walkComponent.GetCurrentTile());

                    if ((dirtyTile != Vector2i.ZERO_VECTOR) && (janitorManager != null))
                    {
                        float points = UnityEngine.Random.Range(0f, 1f) * (float)Tweakable.Vanilla.MainSkillPoints();

                        janitorManager.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER, (int)points, false);
                    }
                }
                else
                {
                    dirtyTile = MapScriptInterface.Instance.FindDirtiestTileInARoom(__instance.m_state.m_room.GetEntity(), false, BehaviorJanitorPatch.DirtinessThreshold);

                    if ((dirtyTile != Vector2i.ZERO_VECTOR) && (janitorManager != null))
                    {
                        float points = UnityEngine.Random.Range(0f, 0.5f) * (float)Tweakable.Vanilla.MainSkillPoints();

                        janitorManager.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.DLC_SKILL_JANITOR_SPEC_MANAGER, (int)points, false);
                    }
                }

                if (dirtyTile != Vector2i.ZERO_VECTOR)
                {
                    __instance.GetComponent<WalkComponent>().SetDestination(dirtyTile, __instance.m_state.m_room.GetEntity().GetFloorIndex(), MovementType.WALKING);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, dirty tile [{dirtyTile.m_x.ToString(CultureInfo.InvariantCulture)}, {dirtyTile.m_y.ToString(CultureInfo.InvariantCulture)}], current tile [{walkComponent.GetCurrentTile().m_x.ToString(CultureInfo.InvariantCulture)}, {walkComponent.GetCurrentTile().m_y.ToString(CultureInfo.InvariantCulture)}]");

                    __result = true;
                    return false;
                }
                else
                {
                    __result = false;
                    return false;
                }
            }

            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "TryToSelectIndoorTile")]
        public static bool TryToSelectIndoorTilePrefix(int threshold, BehaviorJanitor __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = __instance.GetComponent<WalkComponent>();

            Vector2i dirtyTile = MapScriptInterface.Instance.FindClosestDirtyIndoorsTile(walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(), threshold);
            if (dirtyTile == Vector2i.ZERO_VECTOR)
            {
                __result = false;
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, dirty tile [{dirtyTile.m_x.ToString(CultureInfo.InvariantCulture)}, {dirtyTile.m_y.ToString(CultureInfo.InvariantCulture)}], current tile [{walkComponent.GetCurrentTile().m_x.ToString(CultureInfo.InvariantCulture)}, {walkComponent.GetCurrentTile().m_y.ToString(CultureInfo.InvariantCulture)}]");

            walkComponent.SetDestination(dirtyTile, walkComponent.GetFloorIndex(), MovementType.WALKING);

            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateAdminIdle")]
        public static bool UpdateStateAdminIdlePrefix(float deltaTime, BehaviorJanitor __instance)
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

            EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();
            GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

            __instance.m_state.m_idleTime += deltaTime;

            if (ConsultantActivityHelper.IsActive(__instance.m_entity))
            {
                // consultant reading or printing, needs and going home cancel it (change of state)
                if (__instance.GetComponent<WalkComponent>().IsBusy() || (!BehaviorJanitorPatch.HandleGoHomeFulfillNeeds(__instance)))
                {
                    ConsultantActivityHelper.Update(__instance.m_entity);
                }

                return false;
            }

            if (ConsultantActivityHelper.ReturnToDesk(__instance.m_entity))
            {
                return false;
            }

            if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
            {
                employeeComponent.FindWorkplace();
                if (!__instance.IsAtWorkplace(employeeComponent))
                {
                    __instance.GoToWorkPlace();
                    return false;
                }

                if (WorkDeskComputerHelper.IsConsultantJanitor(__instance.m_entity))
                {
                    // janitor in Consultant room does not manage janitors, he/she has the same idle activities as other consultants
                    if (employeeComponent.GetWorkChair() != null)
                    {
                        __instance.m_state.m_usingComputer = IdleAnimationHelper.Update(__instance.m_entity, __instance.m_state.m_timeInState, deltaTime, __instance.m_state.m_usingComputer);
                    }

                    return false;
                }

                if (__instance.m_state.m_timeInState > 2f)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, managing janitors");

                    if (!__instance.m_state.m_usingComputer && employeeComponent.m_state.m_workDesk.GetEntity() != null)
                    {
                        employeeComponent.m_state.m_workDesk.GetEntity().GetComponent<AnimatedObjectComponent>().ForceFrame(1);
                    }

                    if (!__instance.m_state.m_usingComputer && employeeComponent.GetWorkChair() != null && __instance.IsAtWorkplace(employeeComponent))
                    {
                        __instance.GetComponent<AnimModelComponent>().QueueAnimation("sit_relax_pc_in", false, true);
                        __instance.GetComponent<AnimModelComponent>().QueueAnimation("sit_relax_pc_idle", true, false);
                        __instance.m_state.m_usingComputer = true;
                    }

                    __instance.m_state.m_timeInState = 0f;
                }
            }
            else
            {
                __instance.CancelUsingComputer();
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateAtHome")]
        public static bool UpdateStateAtHomePrefix(BehaviorJanitor __instance)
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

            // janitors don't have commuting state as doctors, nurses and lab specialists
            // we just keep them at home longer time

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
                __instance.SwitchState(BehaviorJanitorState.Walking);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateCleaning")]
        public static bool UpdateStateCleaningPrefix(float deltaTime, BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if ((!__instance.GetComponent<WalkComponent>().IsBusy())
                && (!__instance.GetComponent<ProcedureComponent>().IsBusy()))
            {
                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                // no cleaning is running, release the tile if the cleaning was not finished properly
                __instance.FreeTile();

                if (BehaviorJanitorPatch.IsNeededHandleGoHome(__instance) || BehaviorJanitorPatch.IsNeededHandleFullfillNeeds(__instance) || BehaviorJanitorPatch.IsNeededHandleTraining(__instance))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, needed to go home, to fulfill needs or to go to training");

                    __instance.FreeObject();
                    __instance.FreeRoom();
                    __instance.GoReturnCart();
                }
                else
                {
                    GameDBProcedure cleaning = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.JanitorCleaning);

                    __instance.GetComponent<ProcedureComponent>().StartProcedure(cleaning, __instance.m_entity, __instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.IGNORE);
                }

                __instance.m_state.m_workingTime += deltaTime;
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateGoingToWorkplace")]
        public static bool UpdateStateGoingToWorkplacePrefix(BehaviorJanitor __instance)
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

                employeeComponent.CheckChiefNodiagnoseDepartment(true);
                employeeComponent.CheckRoomSatisfactionBonuses();
                employeeComponent.CheckMoodModifiers(__instance.IsBookmarked());
                employeeComponent.CheckBossModifiers();
                employeeComponent.UpdateHomeRoom();

                if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do, filling free time");
                        __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);
                    }
                    else if ((homeRoomType != null)
                        && (homeRoomType.HasTag(Tags.Vanilla.JanitorAdminWorkplace) || homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace)))
                    {
                        // janitor admin manages janitors, janitor in consultant room only works at desk (same state, not janitor manager)
                        TileObject entity = employeeComponent.m_state.m_workDesk.GetEntity();
                        if (entity != null)
                        {
                            entity.SetLightEnabled(true);
                            entity.GetComponent<AnimatedObjectComponent>().ForceFrame(1);
                        }

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do, managing janitors");
                        __instance.SwitchState(BehaviorJanitorState.AdminIdle);
                    }
                    else
                    {
                        if (__instance.m_state.m_cart == null)
                        {
                            __instance.FindCart();
                        }

                        if (__instance.m_state.m_cart != null)
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to cart");

                            __instance.GetComponent<WalkComponent>().SetDestination(__instance.m_state.m_cart.GetEntity().GetDefaultUsePosition(), __instance.m_state.m_cart.GetEntity().GetFloorIndex(), MovementType.WALKING);
                            __instance.SwitchState(BehaviorJanitorState.WalkingToCart);
                        }
                        else
                        {
                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, no cart, cleaning");

                            __instance.m_state.m_cartAvailable = false;
                            __instance.SwitchState(BehaviorJanitorState.Cleaning);
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateFillingFreeTime")]
        public static bool UpdateStateFillingFreeTimePrefix(float deltaTime, BehaviorJanitor __instance)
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
                // currently janitor is not doing anything
                if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    if ((homeRoomType == null) 
                        || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace))
                        || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)) && (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))))
                    {
                        // janitor still don't have anything to do
                        // just stay in common room and fill free time
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        // the janitor don't have to be in common room !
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

                                __instance.m_state.m_hadBreak = true;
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
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateFulfillingNeeds")]
        public static bool UpdateStateFulfillingNeedsPrefix(BehaviorJanitor __instance)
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

                    if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeeds(__instance))
                    {
                        if ((homeRoomType == null)
                            || ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace) && (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance)))
                            || ((homeRoomType != null) && (!homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace)) && (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance)) && (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))))
                        {
                            // by default, go to common room
                            Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                            if (position != Vector3i.ZERO_VECTOR)
                            {
                                __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");

                                __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);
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
        [HarmonyPatch(typeof(BehaviorJanitor), nameof(BehaviorJanitor.UpdateTraining))]
        public static bool UpdateTrainingPrefix(BehaviorJanitor __instance)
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

            if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace))
            {
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);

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
                // janitor manager or regular janitor
                if (employeeComponent.UpdateTraining(__instance.GetComponent<ProcedureComponent>()))
                {
                    // training was finished

                    if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        // default case, training is not possible more
                        __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, filling free time");

                        Vector3i position = MapScriptInterfacePatch.GetRandomFreePlaceInRoomTypePreferDepartment(__instance, RoomTypes.Vanilla.CommonRoom, employeeComponent.m_state.m_department.GetEntity(), AccessRights.STAFF);

                        if (position != Vector3i.ZERO_VECTOR)
                        {
                            __instance.GetComponent<WalkComponent>().SetDestination(new Vector2i(position.m_x, position.m_y), position.m_z, MovementType.WALKING);

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, going to common room");
                        }

                        return false;
                    }

                    if (__instance.m_state.m_janitorState == BehaviorJanitorState.Training)
                    {
                        // employee is already at workplace (e.g. trainee exam rescheduled while waiting at own desk), so nobody changed the state,
                        // the finished training would be evaluated again in every update
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, training finished at workplace");

                        __instance.m_state.m_usingComputer = false;
                        __instance.SwitchState(BehaviorJanitorState.GoingToWorkplace);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateReturningCart")]
        public static bool UpdateStateReturningCartPrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, returned cart");

                __instance.m_state.m_cart.GetEntity().User = null;
                __instance.m_state.m_cart.GetEntity().SetAttachedToCharacter(false);
                __instance.m_state.m_cart.GetEntity().StopSounds();
                __instance.m_state.m_cartAvailable = false;

                if (MapScriptInterface.Instance.MoveObject(__instance.m_state.m_cart.GetEntity(), __instance.m_state.m_cartHomeTile))
                {
                    __instance.m_state.m_cart.GetEntity().Orientation = __instance.m_state.m_cartHomeOrientation;
                }
                else
                {
                    Hospital.Instance.m_floors[__instance.m_state.m_cart.GetEntity().GetFloorIndex()].m_movingObjects.Remove(__instance.m_state.m_cart.GetEntity());
                    __instance.m_state.m_cart.GetEntity().m_state.m_department.GetEntity().RemoveObject(__instance.m_state.m_cart.GetEntity());
                    __instance.m_state.m_cart.GetEntity().Destroy();
                }
                __instance.m_state.m_cart.GetEntity().StopSounds();
                __instance.m_state.m_cart = null;

                if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsTraining(__instance))
                {
                    if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, nothing to do");

                        __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);
                    }
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateWalking")]
        public static bool UpdateStateWalkingPrefix(float deltaTime, BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            // "Walking" state is only for arriving janitor to hospital (directly to common room)

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, arrived to hospital");

                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                employeeComponent.CheckChiefNodiagnoseDepartment(true);
                employeeComponent.CheckRoomSatisfactionBonuses();
                employeeComponent.CheckMoodModifiers(__instance.IsBookmarked());
                employeeComponent.CheckBossModifiers();
                employeeComponent.UpdateHomeRoom();
                __instance.GetComponent<AnimModelComponent>().RevertToDefaultClothes(false);

                __instance.m_state.m_hadBreak = false;
                __instance.m_state.m_hadLunch = false;
                __instance.m_state.m_usingComputer = false;
                __instance.m_state.m_idleTime = 0f;
                __instance.m_state.m_cleaningTime = 0f;

                if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeedsGoToWorkplace(__instance))
                {
                    // default case
                    __instance.SwitchState(BehaviorJanitorState.FillingFreeTime);
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BehaviorJanitor), "UpdateStateWalkingToCartToNextRoom")]
        public static bool UpdateStateWalkingToCartToNextRoomPrefix(BehaviorJanitor __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (!__instance.GetComponent<WalkComponent>().IsBusy())
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, arrived to cart");

                EmployeeComponent employeeComponent = __instance.GetComponent<EmployeeComponent>();

                if (__instance.m_state.m_cart != null)
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, picking up cart");

                    MapScriptInterface.Instance.PickUpObject(__instance.m_state.m_cart.GetEntity());
                    __instance.m_state.m_cart.GetEntity().SetAttachedToCharacter(true);
                    __instance.m_state.m_cartAvailable = true;
                }

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{__instance.m_entity.Name}, cleaning");

                __instance.SwitchState(BehaviorJanitorState.Cleaning);
            }

            return false;
        }

        public static bool IsNeededHandleGoHome(BehaviorJanitor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            return (employeeComponent.IsFired() || instance.GetDepartment().IsClosed()
                || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1)));
        }

        private static bool IsNeededHandleFullfillNeeds(BehaviorJanitor instance)
        {
            if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planned procedure {instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().m_stateData.m_scriptName}");
                return true;
            }

            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            Need hunger = instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.HungerStaff);
            Need rest = instance.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest);

            List<Need> needsSortedFromMostCritical = instance.GetComponent<MoodComponent>().GetNeedsSortedFromMostCritical();

            foreach (Need need in needsSortedFromMostCritical)
            {
                if ((need.m_currentValue > UnityEngine.Random.Range(Tweakable.Mod.FulfillNeedsThreshold(), Needs.NeedMaximum)) || (need.m_currentValue > Tweakable.Mod.FulfillNeedsThresholdCritical()))
                {
                    if ((need == rest)
                        && (need.m_currentValue <= Tweakable.Mod.FulfillNeedsThresholdCritical())
                        && instance.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.HardWorker))
                    {
                        // skip rest, hard worker does not take free time breaks
                        continue;
                    }
                    else if (NeedsHelper.IsWaitingForLunch(instance.m_entity, need))
                    {
                        // skip snack, wait for lunch
                        continue;
                    }
                    else if (need == hunger)
                    {
                        // check if janitor should go to lunch
                        if ((!instance.m_state.m_hadLunch)
                            && ((DayTime.Instance.IsScheduledActionTime(Schedules.Vanilla.SCHEDULE_STAFF_LUNCH, true) && (DayTime.Instance.GetShift() == Shift.DAY) && (employeeComponent.m_state.m_shift == Shift.DAY) && (DayTime.Instance.GetDayTimeHours() < shift.EndTime)) ||
                            (DayTime.Instance.IsScheduledActionTime(Schedules.Mod.SCHEDULE_STAFF_LUNCH_NIGHT, true) && (DayTime.Instance.GetShift() == Shift.NIGHT) && (employeeComponent.m_state.m_shift == Shift.NIGHT) && (DayTime.Instance.GetDayTimeHours() < shift.EndTime) && ViewSettingsPatch.m_staffLunchNight[SettingsManager.Instance.m_viewSettings].m_value))
                            && (!NeedsHelper.IsLunchLimitReached(instance.m_entity)))
                        {
                            GameDBProcedure staffLunchProcedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Vanilla.StaffLunch);

                            if (instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript == null)
                            {
                                if (instance.GetComponent<ProcedureComponent>().GetProcedureAvailabilty(staffLunchProcedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT) == ProcedureSceneAvailability.AVAILABLE)
                                {
                                    instance.GetComponent<ProcedureComponent>().StartProcedure(staffLunchProcedure, instance.m_entity, instance.GetDepartment(), AccessRights.STAFF_ONLY, EquipmentListRules.ONLY_FREE_SAME_FLOOR_PREFER_DPT);
                                    instance.GetComponent<ProcedureComponent>().m_state.m_currentProcedureScript.GetEntity().SwitchState(ProcedureScriptPatch.STATE_RESERVED);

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

                            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, planning fulfilling need {need.m_gameDBNeed.Entry.DatabaseID}, need value {need.m_currentValue.ToString(CultureInfo.InvariantCulture)}");
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsNeededHandleTraining(BehaviorJanitor instance)
        {
            return instance.GetComponent<EmployeeComponent>().ShouldGoToTraining();
        }

        public static bool HandleGoHomeFulfillNeeds(BehaviorJanitor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            // check if janitor needs to go home
            if (BehaviorJanitorPatch.GoHome(instance))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going home");
                return true;
            }

            // check if janitor needs to fulfill his/her needs
            if (BehaviorJanitorPatch.IsNeededHandleFullfillNeeds(instance))
            {
                instance.m_entity.GetComponent<SpeechComponent>().HideBubble();
                instance.SwitchState(BehaviorJanitorState.FulfillingNeeds);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, fulfilling needs");
                return true;
            }

            return false;
        }

        public static bool CanGoToWorkplace(BehaviorJanitor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
            WalkComponent walkComponent = instance.GetComponent<WalkComponent>();
            GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();
            Entity oppositeShiftEmployee = employeeComponent.GetOppositeShiftEmployee();

            // opposite shift employee can be of another type (trainee room desks are shared)
            bool canGoToWorkplace = WorkplaceHelper.IsOppositeShiftEmployeeAway(oppositeShiftEmployee);
            canGoToWorkplace &= !WorkplaceHelper.IsSomebodyStudyingAtWorkDesk(instance.m_entity);

            canGoToWorkplace &= ((employeeComponent.GetWorkChair() != null)
                || (instance.GetWorkDesk() != null)
                || ((employeeComponent.m_state.m_workPlacePosition != Vector2i.ZERO_VECTOR) && (employeeComponent.m_state.m_workPlacePosition != walkComponent.GetCurrentTile())));

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, opposite shift employee: {oppositeShiftEmployee?.Name ?? "NULL"}, state: {WorkplaceHelper.GetEmployeeStateText(oppositeShiftEmployee)}");

            return canGoToWorkplace;
        }

        public static bool HandleGoHomeFulfillNeedsGoToWorkplace(BehaviorJanitor instance)
        {
            if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
                WalkComponent walkComponent = instance.GetComponent<WalkComponent>();
                GameDBRoomType homeRoomType = employeeComponent.GetHomeRoomType();
                Entity oppositeShiftEmployee = employeeComponent.GetOppositeShiftEmployee();

                if (BehaviorJanitorPatch.CanGoToWorkplace(instance))
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, can go to workplace");

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to janitor training workplace");

                        instance.GoToWorkPlace();
                        return true;
                    }

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.ConsultantWorkspace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to consultant workplace");

                        instance.GoToWorkPlace();
                        return true;
                    }

                    if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Vanilla.JanitorAdminWorkplace))
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to janitor admin workplace");

                        instance.GoToWorkPlace();
                        return true;
                    }

                    // regular janitor
                    if (BehaviorJanitorPatch.FindAnyDirtyTile(instance) != Vector3i.ZERO_VECTOR)
                    {
                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, going to janitor workplace");

                        instance.GoToWorkPlace();
                        return true;
                    }
                }
                else
                {
                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, cannot go to workplace");
                }

                return false;
            }

            return true;
        }

        public static bool HandleGoHomeFulfillNeedsTraining(BehaviorJanitor instance)
        {
            if (!BehaviorJanitorPatch.HandleGoHomeFulfillNeeds(instance))
            {
                EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();
                GameDBRoomType homeRoomType = employeeComponent?.GetHomeRoomType();

                // employee outside training department with pending trainee exam goes to exam (in training state)
                if (EmployeeComponentPatch.StartTraineeExamAtWork(employeeComponent, instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(BehaviorJanitorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, trainee exam");
                    return true;
                }

                // consultant idle at workplace goes to one training session in trainee room
                if (ConsultantTrainingHelper.TryStartTraining(instance, instance.m_state.m_janitorState == BehaviorJanitorState.AdminIdle))
                {
                    instance.SwitchState(BehaviorJanitorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, consultant training");
                    return true;
                }

                if ((homeRoomType != null) && homeRoomType.HasTag(Tags.Mod.JanitorTrainingWorkspace))
                {
                    // it is janitor in training
                    // if possible, go to training, no trained skill has to be selected
                    // (points are divided when the session finishes, see EmployeeComponentPatch.AddTrainingPoints)
                    if ((employeeComponent.ShouldGoToTraining() || (BehaviorPatch.GetSkillsToTrain(employeeComponent).Count > 0)) && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                    {
                        instance.SwitchState(BehaviorJanitorState.Training);

                        Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                        return true;
                    }
                }

                if (employeeComponent.ShouldGoToTraining() && employeeComponent.GoToTraining(instance.GetComponent<ProcedureComponent>()))
                {
                    instance.SwitchState(BehaviorJanitorState.Training);

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, training");
                    return true;
                }

                return false;
            }

            return true;
        }

       

        private static bool GoHome(BehaviorJanitor instance)
        {
            EmployeeComponent employeeComponent = instance.GetComponent<EmployeeComponent>();

            GameDBSchedule shift = (employeeComponent.m_state.m_shift == Shift.DAY) ?
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF) :
                Database.Instance.GetEntry<GameDBSchedule>(Schedules.Vanilla.SCHEDULE_OPENING_HOURS_STAFF_NIGHT);

            if (employeeComponent.IsFired() || instance.GetDepartment().IsClosed() 
                || ((DayTime.Instance.GetShift() != employeeComponent.m_state.m_shift) && (Mathf.Abs(DayTime.Instance.GetDayTimeHours() - shift.StartTime) > 1)))
            {
                instance.GetComponent<WalkComponent>().SetDestination(MapScriptInterface.Instance.GetRandomSpawnPosition(), 0, MovementType.WALKING);
                instance.m_state.m_finished = true;
                instance.SwitchState(BehaviorJanitorState.GoingHome);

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

        /// <summary>
        /// Gets efficiency skill points for selected dirty tile, the janitor gets them when he/she starts cleaning the tile.
        /// Close tile is in 5x5 tiles around the janitor on the same floor.
        /// </summary>
        public static int GetSelectedTileSkillPoints(BehaviorJanitor instance, Vector2i dirtyTile, int floorIndex, int distantTilePoints)
        {
            WalkComponent walkComponent = instance.GetComponent<WalkComponent>();
            Vector2i currentTile = walkComponent.GetCurrentTile();

            bool closeTile = (walkComponent.GetFloorIndex() == floorIndex)
                && (Mathf.Abs(dirtyTile.m_x - currentTile.m_x) <= BehaviorJanitorPatch.CloseTileDistance)
                && (Mathf.Abs(dirtyTile.m_y - currentTile.m_y) <= BehaviorJanitorPatch.CloseTileDistance);

            int points = closeTile ? Tweakable.Mod.JanitorCloseTileSkillPoints() : distantTilePoints;

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, close tile: {closeTile}, points: {points.ToString(CultureInfo.InvariantCulture)}");

            return points;
        }

        /// <summary>
        /// Checks if tile is still worth cleaning by the janitor: it is dirty and not reserved by someone else (e.g. another janitor cleaning it).
        /// </summary>
        public static bool IsTileToClean(BehaviorJanitor instance, Vector2i position, int floorIndex)
        {
            Tile tile = Hospital.Instance.m_floors[floorIndex].m_mapPersistentData.m_tiles[position.m_x, position.m_y];

            if ((tile.m_user != null) && (tile.m_user.GetEntity() != instance.m_entity))
            {
                return false;
            }

            return (tile.m_dirtLevel > BehaviorJanitorPatch.CleanTileThreshold) || ((tile.m_dirtType == DirtType.BLOOD) && (tile.m_dirtLevel > 0f));
        }

        /// <summary>
        /// Finds dirty tile in rooms of janitor's department, rooms on janitor's current floor are preferred.
        /// Rooms assigned to the janitor by player are always first (on current floor, then on any floor).
        /// </summary>
        private static Vector3i FindDirtyTileInDepartment(BehaviorJanitor instance)
        {
            Department department = instance.GetDepartment();
            int currentFloor = instance.GetComponent<WalkComponent>().GetFloorIndex();
            int[] floors = new int[] { currentFloor, MapScriptInterfacePatch.AnyFloor };
            bool hasAssignedRooms = instance.m_state.m_assignedRooms.Count > 0;

            if (hasAssignedRooms)
            {
                foreach (int floorIndex in floors)
                {
                    Vector3i tile = MapScriptInterfacePatch.FindDirtiestTileInDepartmentRooms(
                        department, floorIndex, BehaviorJanitorPatch.DirtinessThreshold, room => instance.m_state.m_assignedRooms.Contains(room));

                    if (tile != Vector3i.ZERO_VECTOR)
                    {
                        return tile;
                    }
                }
            }

            foreach (int floorIndex in floors)
            {
                Vector3i tile = Vector3i.ZERO_VECTOR;

                if (!hasAssignedRooms)
                {
                    // janitor without assigned rooms prefers rooms without assigned janitors
                    tile = MapScriptInterfacePatch.FindDirtiestTileInDepartmentRooms(
                        department, floorIndex, BehaviorJanitorPatch.DirtinessThreshold, room => room.m_roomPersistentData.m_assignedJanitors.Count == 0);
                }

                if (tile == Vector3i.ZERO_VECTOR)
                {
                    tile = MapScriptInterfacePatch.FindDirtiestTileInDepartmentRooms(
                        department, floorIndex, BehaviorJanitorPatch.DirtinessThreshold, room => true);
                }

                if (tile != Vector3i.ZERO_VECTOR)
                {
                    return tile;
                }
            }

            return Vector3i.ZERO_VECTOR;
        }

        private static Vector3i FindAnyDirtyTile(BehaviorJanitor instance)
        {
            Vector3i departmentTile = BehaviorJanitorPatch.FindDirtyTileInDepartment(instance);

            if (departmentTile != Vector3i.ZERO_VECTOR)
            {
                return departmentTile;
            }

            Vector2i position = instance.GetComponent<WalkComponent>().GetCurrentTile();

            // the janitor goes to his/her workplace (and cart) first and searches for tiles from there,
            // so tiles outside of department rooms are checked on the floor with the workplace, not on the current floor
            Room homeRoom = instance.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();
            int floorIndex = (homeRoom != null) ? homeRoom.GetFloorIndex() : instance.GetComponent<WalkComponent>().GetFloorIndex();

            Vector2i tile = MapScriptInterface.Instance.FindClosestDirtyIndoorsTile(position, floorIndex, BehaviorJanitorPatch.DirtinessThreshold);

            if (tile == Vector2i.ZERO_VECTOR)
            {
                tile = MapScriptInterfacePatch.FindClosestDirtyOutdoorsTile(position, floorIndex, BehaviorJanitorPatch.DirtinessThreshold);
            }

            return (tile == Vector2i.ZERO_VECTOR) ? Vector3i.ZERO_VECTOR : new Vector3i(tile.m_x, tile.m_y, floorIndex);
        }

        /// <summary>
        /// Selects the closest dirty outdoor tile on janitor's current floor (e.g. pavement, bridge or balcony).
        /// </summary>
        public static bool TryToSelectOutdoorTile(BehaviorJanitor instance, int threshold)
        {
            WalkComponent walkComponent = instance.GetComponent<WalkComponent>();

            int floorIndex = walkComponent.GetFloorIndex();

            Vector2i dirtyTile = MapScriptInterfacePatch.FindClosestDirtyOutdoorsTile(walkComponent.GetCurrentTile(), floorIndex, threshold);
            if (dirtyTile == Vector2i.ZERO_VECTOR)
            {
                return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{instance.m_entity.Name}, dirty tile [{dirtyTile.m_x.ToString(CultureInfo.InvariantCulture)}, {dirtyTile.m_y.ToString(CultureInfo.InvariantCulture)}], current tile [{walkComponent.GetCurrentTile().m_x.ToString(CultureInfo.InvariantCulture)}, {walkComponent.GetCurrentTile().m_y.ToString(CultureInfo.InvariantCulture)}]");

            walkComponent.SetDestination(dirtyTile, floorIndex, MovementType.WALKING);

            return true;
        }

        public const int DirtinessThreshold = 20;

        // tile without blood is clean up to this dirt level (the lowest level used when selecting dirty tile)
        public const float CleanTileThreshold = 10f;

        // close tile is at most 2 tiles from janitor in both directions (5x5 tiles)
        public const int CloseTileDistance = 2;
    }

    public static class BehaviorJanitorExtensions
    {
        public static void FindCart(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "FindCart");
        }

        public static void FreeObject(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "FreeObject");
        }

        public static void FreeRoom(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "FreeRoom");
        }

        public static void FreeTile(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "FreeTile");
        }

        public static void GoReturnCart(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "GoReturnCart");
        }

        public static TileObject GetWorkDesk(this BehaviorJanitor instance)
        {
            return MethodAccessHelper.CallMethod<TileObject>(instance, "GetWorkDesk");
        }

        public static bool TryToSelectIndoorTile(this BehaviorJanitor instance, int threshold)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "TryToSelectIndoorTile", threshold);
        }

        public static bool TryToSelectTileInARoom(this BehaviorJanitor instance)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "TryToSelectTileInARoom");
        }

        public static bool TryToSelectTileInCurrentRoom(this BehaviorJanitor instance)
        {
            return MethodAccessHelper.CallMethod<bool>(instance, "TryToSelectTileInCurrentRoom");
        }

        public static void SelectNextAction(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "SelectNextAction");
        }

        public static void UpdateCleaningTime(this BehaviorJanitor instance)
        {
            MethodAccessHelper.CallMethod(instance, "UpdateCleaningTime");
        }
    }
}
