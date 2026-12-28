using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(ProcedureScriptControlNurseFreeTime))]
    public static class ProcedureScriptControlNurseFreeTimePatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptControlNurseFreeTime), nameof(ProcedureScriptControlNurseFreeTime.Activate))]
        public static bool ActivatePrefix(ProcedureScriptControlNurseFreeTime __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            Entity mainCharacter = __instance.m_stateData.m_procedureScene.MainCharacter;
            Need rest = mainCharacter.GetComponent<MoodComponent>().GetNeed(Needs.Vanilla.Rest);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, activating script {__instance.m_stateData.m_scriptName}, rest need: {rest.m_currentValue}");

            if (rest.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())
            {
                // rest because of critical need replaces a close planned break
                BreakHelper.SetBreakTaken(mainCharacter);
            }

            __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION, Tweakable.Mod.NeedRestOther());
            __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_EDUCATION_OBJECT_NOT_FOUND, 0f);
            __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_NEED, rest.m_currentValue);
            __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK, ProcedureScriptControlNurseFreeTimePatch.REST_PERK_NONE);
            __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_WAITING_FOR_WORKPLACE, ProcedureScriptControlNurseFreeTimePatch.IsWaitingForWorkplace(mainCharacter) ? 1f : 0f);

            if (mainCharacter.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.Scholar))
            {
                __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK, ProcedureScriptControlNurseFreeTimePatch.REST_PERK_SCHOLAR);
            }
            if (mainCharacter.GetComponent<PerkComponent>().m_perkSet.HasPerk(Perks.Vanilla.Gamer))
            {
                __instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK, ProcedureScriptControlNurseFreeTimePatch.REST_PERK_GAMER);
            }

            float action = UnityEngine.Random.Range(0f, ProcedureScriptControlNurseFreeTimePatch.ACTION_GAMER);

            if (rest.m_currentValue >= Tweakable.Mod.FulfillNeedsThreshold())
            {
                action = ProcedureScriptControlNurseFreeTimePatch.ACTION_NONE;

                if (__instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK) == ProcedureScriptControlNurseFreeTimePatch.REST_PERK_SCHOLAR)
                {
                    action = ProcedureScriptControlNurseFreeTimePatch.ACTION_SCHOLAR;
                }
                else if (__instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK) == ProcedureScriptControlNurseFreeTimePatch.REST_PERK_GAMER)
                {
                    action = ProcedureScriptControlNurseFreeTimePatch.ACTION_GAMER;
                }
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, perk: {__instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK)}, action: {action}");

            if (action <= ProcedureScriptControlNurseFreeTimePatch.ACTION_NONE)
            {
                ProcedureScriptControlNurseFreeTimePatch.RestChooseRoomAndEquipment(__instance);
            }
            else if (action <= ProcedureScriptControlNurseFreeTimePatch.ACTION_SCHOLAR)
            {
                ProcedureScriptControlNurseFreeTimePatch.ScholarChooseRoomAndEquipment(__instance);
            }
            else
            {
                ProcedureScriptControlNurseFreeTimePatch.GamerChooseRoomAndEquipment(__instance);
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ProcedureScriptControlNurseFreeTime), nameof(ProcedureScriptControlNurseFreeTime.ScriptUpdate))]
        public static bool ScriptUpdatePrefix(float deltaTime, ProcedureScriptControlNurseFreeTime __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            __instance.m_stateData.m_timeInState += deltaTime;

            if (ProcedureScriptControlNurseFreeTimePatch.TryToInterrupt(__instance))
            {
                return false;
            }

            switch (__instance.m_stateData.m_state)
            {
                // common rest
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_GOING_TO_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateRestGoingToObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_BLOCKED:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateRestBlocked(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_RESTING:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateRestResting(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_SIT_ON_REST_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateRestSitOnRestObject(__instance);
                    break;

                // scholar rest
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_EDUCATION_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarGoingToEducationObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_USING_EDUCATION_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarUsingEducationObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_REST_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarGoingToRestObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_SIT_ON_REST_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarSitOnRestObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_RESTING:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarResting(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateScholarBlocked(__instance);
                    break;

                // gamer rest
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_GOING_TO_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateGamerGoingToObject(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_BLOCKED:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateGamerBlocked(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_RESTING:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateGamerResting(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_SIT_ON_REST_OBJECT:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateGamerSitOnRestObject(__instance);
                    break;

                // generic
                case ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING_UP:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateStandingUp(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_INTERRUPTED:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateInterrupted(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_WANDERING:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateWandering(__instance);
                    break;
                case ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING:
                    ProcedureScriptControlNurseFreeTimePatch.UpdateStateStanding(__instance);
                    break;

                default:
                    break;
            }

            return false;
        }

        public static void GamerChooseRoomAndEquipment(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!ProcedureScriptHelper.ChooseRestObject(instance,
                ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT,
                ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_GOING_TO_OBJECT,
                ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_SIT_ON_REST_OBJECT,
                ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject,
                ProcedureScriptControlNurseFreeTimePatch.CanRestOn))
            {
                if (mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained))
                {
                    mainCharacter.GetComponent<MoodComponent>().RemoveSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained);
                }

                if (!mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Bored))
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Bored, 5f);
                    mainCharacter.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.Bored);
                }

                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_BLOCKED);
            }
        }

        public static void UpdateStateGamerBlocked(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            Department department = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            if (instance.m_stateData.m_timeInState < DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f))
            {
                ProcedureScriptControlNurseFreeTimePatch.GamerChooseRoomAndEquipment(instance);
            }
            else
            {
                // not rested, finish procedure script
                instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
            }
        }

        public static void UpdateStateGamerGoingToObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT).User == null)
                {
                    // object is not reserved
                    mainCharacter.GetComponent<UseComponent>().ReserveObject(instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    // sit on object
                    ProcedureScriptHelper.GoSitOrStay(mainCharacter, instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_SIT_ON_REST_OBJECT);
                }
                else
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, -1f);
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_BLOCKED);
                }
            }
        }

        public static void UpdateStateGamerResting(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f) < instance.m_stateData.m_timeInState)
            {
                mainCharacter.GetComponent<PropComponent>().m_state.m_prop = null;
                mainCharacter.GetComponent<SpeechComponent>().HideBubble();

                mainCharacter.GetComponent<WalkComponent>().StandUp();
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING_UP);
            }
        }

        public static void UpdateStateGamerSitOnRestObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK) == ProcedureScriptControlNurseFreeTimePatch.REST_PERK_GAMER)
                {
                    instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION, Tweakable.Mod.NeedRestPreferred());
                }

                mainCharacter.GetComponent<PropComponent>().m_state.m_prop = "phone";
                mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Game, -1f);

                mainCharacter.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitIdleHoldPhone, true);

                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_RESTING);
            }
        }

        public static void RestChooseRoomAndEquipment(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!ProcedureScriptHelper.ChooseRestObject(instance,
                    ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_REST_GOING_TO_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_REST_SIT_ON_REST_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject,
                    ProcedureScriptControlNurseFreeTimePatch.CanRestOn))
            {
                if (mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained))
                {
                    mainCharacter.GetComponent<MoodComponent>().RemoveSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained);
                }

                if (!mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Bored))
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Bored, 5f);
                    mainCharacter.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.Bored);
                }

                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_REST_BLOCKED);
            }
        }

        public static void UpdateStateRestBlocked(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            Department department = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            if (instance.m_stateData.m_timeInState < DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f))
            {
                ProcedureScriptControlNurseFreeTimePatch.RestChooseRoomAndEquipment(instance);
            }
            else
            {
                // not rested, finish procedure script
                instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
            }
        }

        public static void UpdateStateRestGoingToObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT).User == null)
                {
                    // object is not reserved
                    mainCharacter.GetComponent<UseComponent>().ReserveObject(instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    // sit on object
                    ProcedureScriptHelper.GoSitOrStay(mainCharacter, instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_REST_SIT_ON_REST_OBJECT);
                }
                else
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, -1f);
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_REST_BLOCKED);
                }
            }
        }

        public static void UpdateStateRestResting(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f) < instance.m_stateData.m_timeInState)
            {
                mainCharacter.GetComponent<WalkComponent>().StandUp();
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING_UP);
            }
        }

        public static void UpdateStateRestSitOnRestObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                // find TV
                TileObject television = ProcedureScriptControlNurseFreeTimePatch.FindTelevision(mainCharacter);

                if ((television != null) && (!television.m_state.m_lightEnabled))
                {
                    television.SetLightEnabled(true);
                    television.GetComponent<AnimatedObjectComponent>().ForceFrame(1);
                    television.PlayStartUseSound();
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Television, 3f);
                }
                else
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.FreeTime, 3f);
                }

                if (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK) == ProcedureScriptControlNurseFreeTimePatch.REST_PERK_NONE)
                {
                    instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION, Tweakable.Mod.NeedRestPreferred());
                }

                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_REST_RESTING);
            }
        }

        public static void ScholarChooseRoomAndEquipment(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            Department department = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            instance.m_stateData.m_procedureScene.m_equipment[EQUIPMENT_EDUCATION] = ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject(instance, Tags.Vanilla.Education);

            if (instance.m_stateData.m_procedureScene.m_equipment[EQUIPMENT_EDUCATION] != null)
            {
                instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_EDUCATION_OBJECT_NOT_FOUND, 0f);

                instance.MoveCharacter(mainCharacter, instance.GetEquipment(0).GetDefaultUsePosition(), instance.GetEquipment(0).GetFloorIndex());
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_EDUCATION_OBJECT);
            }
            else
            {
                if (mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained))
                {
                    mainCharacter.GetComponent<MoodComponent>().RemoveSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained);
                }

                if (!mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Bored))
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Bored, 5f);
                    mainCharacter.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.Bored);
                }

                // not found education object
                // just try to rest

                instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_EDUCATION_OBJECT_NOT_FOUND, 1f);

                if (!ProcedureScriptHelper.ChooseRestObject(instance,
                    ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_REST_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_SIT_ON_REST_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject,
                    ProcedureScriptControlNurseFreeTimePatch.CanRestOn))
                {
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED);
                }
            }
        }

        public static void UpdateStateScholarBlocked(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            Department department = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            if (instance.m_stateData.m_timeInState < DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f))
            {
                ProcedureScriptControlNurseFreeTimePatch.ScholarChooseRoomAndEquipment(instance);
            }
            else
            {
                // not rested, finish procedure script
                instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
            }
        }

        public static void UpdateStateScholarGoingToEducationObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_EDUCATION).User == null)
                {
                    // object is not reserved
                    mainCharacter.GetComponent<UseComponent>().ReserveObject(instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_EDUCATION));

                    mainCharacter.GetComponent<UseComponent>().Activate(UseComponentMode.SINGLE_USE);
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_USING_EDUCATION_OBJECT);
                }
                else
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, -1f);
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED);
                }
            }
        }

        public static void UpdateStateScholarGoingToRestObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT).User == null)
                {
                    // object is not reserved
                    mainCharacter.GetComponent<UseComponent>().ReserveObject(instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    // sit on object
                    ProcedureScriptHelper.GoSitOrStay(mainCharacter, instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));

                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_SIT_ON_REST_OBJECT);
                }
                else
                {
                    mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Question, -1f);
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED);
                }
            }
        }

        public static void UpdateStateScholarResting(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f) < instance.m_stateData.m_timeInState)
            {
                if (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_EDUCATION_OBJECT_NOT_FOUND) == 0f)
                {
                    if (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_REST_PERK) == ProcedureScriptControlNurseFreeTimePatch.REST_PERK_SCHOLAR)
                    {
                        instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION, Tweakable.Mod.NeedRestPreferred());
                    }

                    int points = (int)((float)Tweakable.Vanilla.RepeatActionFreeTimeSkillPoints() * UnityEngine.Random.Range(0f, 1f));

                    if (mainCharacter.GetComponent<BehaviorNurse>() != null)
                    {
                        mainCharacter.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE, points, true);
                    }
                    else if (mainCharacter.GetComponent<BehaviorDoctor>() != null)
                    {
                        mainCharacter.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_DOC_QUALIF_GENERAL_MEDICINE, points, true);
                    }
                    else if (mainCharacter.GetComponent<BehaviorLabSpecialist>() != null)
                    {
                        mainCharacter.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION, points, true);
                    }
                    else if (mainCharacter.GetComponent<BehaviorJanitor>() != null)
                    {
                        mainCharacter.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_JANITOR_QUALIF_EFFICIENCY, points, true);
                    }
                }

                mainCharacter.GetComponent<WalkComponent>().StandUp();
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING_UP);
            }
        }

        public static void UpdateStateScholarSitOnRestObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                if (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_EDUCATION_OBJECT_NOT_FOUND) == 0f)
                {
                    mainCharacter.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.SitReadIdle, true);
                }
                else
                {
                    // find TV
                    TileObject television = ProcedureScriptControlNurseFreeTimePatch.FindTelevision(mainCharacter);

                    if ((television != null) && (!television.m_state.m_lightEnabled))
                    {
                        television.SetLightEnabled(true);
                        television.GetComponent<AnimatedObjectComponent>().ForceFrame(1);
                        television.PlayStartUseSound();
                        mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Television, 3f);
                    }
                    else
                    {
                        mainCharacter.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.FreeTime, 3f);
                    }
                }

                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_RESTING);
            }
        }

        public static void UpdateStateScholarUsingEducationObject(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<UseComponent>().IsBusy())
            {
                // free reserved object
                instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT).User = null;

                if (!ProcedureScriptHelper.ChooseRestObject(instance,
                    ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_REST_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_SIT_ON_REST_OBJECT,
                    ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject,
                    ProcedureScriptControlNurseFreeTimePatch.CanRestOn))
                {
                    instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED);
                }
            }
        }

        public static void UpdateStateStandingUp(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                float needReduction = instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION);

                if (ProcedureScriptControlNurseFreeTimePatch.IsInWorkroom(mainCharacter))
                {
                    needReduction *= Tweakable.Mod.NeedRestWorkroomPercent() / 100f;

                    Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, rested in own workroom, need reduction {needReduction}");
                }

                mainCharacter.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.REST_REDUCED, needReduction));

                if (mainCharacter.GetComponent<MoodComponent>().HasSatisfactionModifier(SatisfationModifiers.Vanilla.Bored))
                {
                    mainCharacter.GetComponent<MoodComponent>().RemoveSatisfactionModifier(SatisfationModifiers.Vanilla.Bored);
                }
                mainCharacter.GetComponent<MoodComponent>().AddSatisfactionModifier(SatisfationModifiers.Vanilla.Entertained);

                if (mainCharacter.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.Spartan))
                {
                    mainCharacter.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.Spartan);
                }
                if (mainCharacter.GetComponent<PerkComponent>().m_perkSet.HasHiddenPerk(Perks.Vanilla.HardWorker))
                {
                    mainCharacter.GetComponent<PerkComponent>().m_perkSet.RevealPerk(Perks.Vanilla.HardWorker);
                }

                ProcedureScriptHelper.ReleaseObject(mainCharacter, instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));
                
                Room room = MapScriptInterface.Instance.GetRoomAt(mainCharacter.GetComponent<WalkComponent>().GetCurrentTile(), mainCharacter.GetComponent<WalkComponent>().GetFloorIndex());
                Vector2i position = MapScriptInterface.Instance.GetRandomFreePosition(room, AccessRights.STAFF_ONLY);

                if (position != Vector2i.ZERO_VECTOR)
                {
                    instance.MoveCharacter(mainCharacter, position, room.GetFloorIndex());
                }
                
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_WANDERING);
            }
        }

        public static void UpdateStateWandering(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                mainCharacter.GetComponent<AnimModelComponent>().PlayAnimation(Animations.Vanilla.StandIdle, true);
                instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING);
            }
        }

        public static void UpdateStateStanding(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            
            if (DayTime.Instance.IngameTimeHoursToRealTimeSeconds(1f / 60f) < instance.m_stateData.m_timeInState)
            {
                instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
            }
        }

        /// <summary>
        /// Ends the free time of the employee without work, when his/her shift is over (goes home) or when the employee of the opposite shift
        /// released the shared workplace (goes to work). Free time because of rest need is never interrupted.
        /// </summary>
        /// <returns><c>true</c> when the free time was interrupted in this update.</returns>
        private static bool TryToInterrupt(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if ((!EmployeeSatisfactionHelper.IsFillingFreeTime(mainCharacter))
                || ProcedureScriptControlNurseFreeTimePatch.IsFulfillingNeeds(mainCharacter)
                || (!ProcedureScriptControlNurseFreeTimePatch.IsInterruptNeeded(instance, mainCharacter)))
            {
                return false;
            }

            WalkComponent walkComponent = mainCharacter.GetComponent<WalkComponent>();

            switch (instance.m_stateData.m_state)
            {
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_GOING_TO_OBJECT:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_BLOCKED:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_EDUCATION_OBJECT:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_GOING_TO_REST_OBJECT:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_BLOCKED:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_GOING_TO_OBJECT:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_BLOCKED:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_WANDERING:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_STANDING:
                    // nothing is reserved in these states
                    if (walkComponent.IsWalking())
                    {
                        walkComponent.Stop();
                    }
                    else if (walkComponent.IsBusy())
                    {
                        // standing up, looking for path or changing floor, wait
                        return false;
                    }

                    mainCharacter.GetComponent<SpeechComponent>().HideBubble();
                    instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
                    break;

                case ProcedureScriptControlNurseFreeTimePatch.STATE_REST_RESTING:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_SCHOLAR_RESTING:
                case ProcedureScriptControlNurseFreeTimePatch.STATE_GAMER_RESTING:
                    {
                        // the rest need is reduced only by the finished part of the rest
                        float duration = DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedRestMinutes() / 60f);
                        float finishedPart = (duration > 0f) ? UnityEngine.Mathf.Clamp01(instance.m_stateData.m_timeInState / duration) : 1f;

                        instance.SetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION,
                            instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION) * finishedPart);

                        mainCharacter.GetComponent<PropComponent>().m_state.m_prop = null;
                        mainCharacter.GetComponent<SpeechComponent>().HideBubble();

                        if (walkComponent.IsSitting())
                        {
                            walkComponent.StandUp();
                        }
                        instance.SwitchState(ProcedureScriptControlNurseFreeTimePatch.STATE_INTERRUPTED);
                    }
                    break;

                default:
                    // short states (sitting down, standing up, using education object), wait for the next state
                    return false;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter.Name}, free time interrupted, shift over: {TraineeExamHelper.IsShiftOver(mainCharacter)}");

            return true;
        }

        private static bool IsInterruptNeeded(ProcedureScriptControlNurseFreeTime instance, Entity character)
        {
            if (TraineeExamHelper.IsShiftOver(character))
            {
                return true;
            }

            // only when the workplace was occupied at the start of the free time, otherwise the employee has free time for another reason
            // (e.g. janitor without work) and the free time would be started and interrupted again and again
            return (instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_WAITING_FOR_WORKPLACE) == 1f)
                && (!ProcedureScriptControlNurseFreeTimePatch.IsWaitingForWorkplace(character));
        }

        /// <summary>
        /// Checks if the workplace of the employee is still occupied by the employee of the opposite shift.
        /// </summary>
        private static bool IsWaitingForWorkplace(Entity character)
        {
            return !WorkplaceHelper.IsOppositeShiftEmployeeAway(character.GetComponent<EmployeeComponent>().GetOppositeShiftEmployee());
        }

        public static void UpdateStateInterrupted(ProcedureScriptControlNurseFreeTime instance)
        {
            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;

            if (!mainCharacter.GetComponent<WalkComponent>().IsBusy())
            {
                mainCharacter.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.REST_REDUCED, instance.GetParam(ProcedureScriptControlNurseFreeTimePatch.PARAM_NEED_REDUCTION)));

                ProcedureScriptHelper.ReleaseObject(mainCharacter, instance.GetEquipment(ProcedureScriptControlNurseFreeTimePatch.EQUIPMENT_SIT));
                instance.SwitchState(ProcedureScriptControlNurseFreeTime.STATE_IDLE);
            }
        }

        private static TileObject FindClosestFreeObject(ProcedureScript instance, string tag)
        {
            return ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObject(instance as ProcedureScriptControlNurseFreeTime, tag);
        }

        /// <summary>
        /// Finds the closest free object for free time: in common room of employee's department
        /// (or emergency when it is closer, see <see cref="NeedsHelper.GetOwnDepartments"/>), then (only when fulfilling needs)
        /// in employee's own workroom (resting only on a sofa), then in common room of any department.
        /// </summary>
        private static TileObject FindClosestFreeObject(ProcedureScriptControlNurseFreeTime instance, string tag)
        {
            if (instance == null)
            {
                return null;
            }

            Entity mainCharacter = instance.m_stateData.m_procedureScene.MainCharacter;
            Department department = mainCharacter.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, searching in common room in department '{department.m_departmentPersistentData.m_departmentType.Entry.DatabaseID}' for '{tag}'");

            TileObject result = ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObjectInCommonRooms(mainCharacter, NeedsHelper.GetOwnDepartments(mainCharacter, department), tag);

            if ((result == null) && ProcedureScriptControlNurseFreeTimePatch.IsFulfillingNeeds(mainCharacter))
            {
                result = ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObjectInWorkroom(mainCharacter, tag);
            }

            if (result == null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, searching in any common room for '{tag}'");

                result = ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObjectInCommonRooms(mainCharacter, Hospital.Instance.m_departments, tag);
            }

            if (result != null)
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{mainCharacter?.Name ?? "NULL"}, found '{tag}', {NeedsHelper.GetPlaceDescription(result)}");
            }

            return result;
        }

        private static TileObject FindClosestFreeObjectInCommonRooms(Entity character, IEnumerable<Department> departments, string tag)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();
            Vector3i currentPosition = new Vector3i(walkComponent.GetCurrentTile().m_x, walkComponent.GetCurrentTile().m_y, walkComponent.GetFloorIndex());
            TileObject result = null;
            float resultDistance = float.MaxValue;

            foreach (Department department in departments)
            {
                TileObject temp = ProcedureScriptControlNurseFreeTimePatch.FindClosestFreeObjectInCommonRoom(character, department, tag);

                if (temp != null)
                {
                    Vector3i tempPosition = new Vector3i(temp.GetDefaultUseTile().m_x, temp.GetDefaultUseTile().m_y, temp.GetFloorIndex());
                    float distance = (currentPosition - tempPosition).LengthSquaredWithPenalty();

                    if (distance <= resultDistance)
                    {
                        result = temp;
                        resultDistance = distance;
                    }
                }
            }

            return result;
        }

        private static TileObject FindClosestFreeObjectInCommonRoom(Entity character, Department department, string tag)
        {
            return MapScriptInterface.Instance.FindClosestFreeObjectWithTags(
                character.GetComponent<WalkComponent>().GetCurrentTile(), character.GetComponent<WalkComponent>().GetFloorIndex(),
                department, new string[] { tag }, AccessRights.STAFF_ONLY, Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.CommonRoom));
        }

        /// <summary>
        /// Finds the closest free object in own workroom. For resting only a sofa is accepted, not a chair (e.g. fancy chair in pharmacy).
        /// </summary>
        private static TileObject FindClosestFreeObjectInWorkroom(Entity character, string tag)
        {
            Room workroom = character.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            if (workroom == null)
            {
                return null;
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, searching in own workroom for '{tag}'");

            string[] tags = (tag == Tags.Vanilla.Rest) ? new string[] { tag, Tags.Vanilla.HospitalizedPatient } : new string[] { tag };

            TileObject result = MapScriptInterface.Instance.FindClosestFreeObjectWithTags(
                character, character, character.GetComponent<WalkComponent>().GetCurrentTile(), workroom,
                tags, AccessRights.STAFF_ONLY, false, null, false);

            // vanilla returns also an object already reserved by the character, the script accepts only free objects
            return (result?.User == null) ? result : null;
        }

        /// <summary>
        /// Checks if the employee can rest on the object, on which he/she already sits: in own workroom only on a sofa.
        /// </summary>
        private static bool CanRestOn(Entity character, TileObject restObject)
        {
            return restObject.HasTag(Tags.Vanilla.HospitalizedPatient)
                || (!ProcedureScriptControlNurseFreeTimePatch.IsInWorkroom(character));
        }

        /// <summary>
        /// Checks if the employee takes a break because of a need (not only filling free time without work).
        /// </summary>
        private static bool IsFulfillingNeeds(Entity character)
        {
            return (character.GetComponent<BehaviorDoctor>()?.m_state.m_doctorState == DoctorState.FulfilingNeeds)
                || (character.GetComponent<BehaviorNurse>()?.m_state.m_nurseState == NurseState.FulfillingNeeds)
                || (character.GetComponent<BehaviorLabSpecialist>()?.m_state.m_labSpecialistState == LabSpecialistState.FulfillingNeeds)
                || (ReportHelper.GetReport(character) != null)
                || PharmacyHelper.IsFulfillingNeedsBetweenDrugs(character)
                || (character.GetComponent<BehaviorJanitor>()?.m_state.m_janitorState == BehaviorJanitorState.FulfillingNeeds);
        }

        /// <summary>
        /// Checks if the employee is in own workroom, which is not a common room.
        /// </summary>
        private static bool IsInWorkroom(Entity character)
        {
            Room workroom = character.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            return (workroom != null)
                && (workroom.m_roomPersistentData.m_roomType.Entry != Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.CommonRoom))
                && (MapScriptInterface.Instance.GetRoomAt(character.GetComponent<WalkComponent>()) == workroom);
        }

        /// <summary>
        /// Finds TV for the resting employee. In own workroom only TV in the same room is used, not TV in the distant common room.
        /// In common room of emergency used as own (see <see cref="NeedsHelper.GetOwnDepartments"/>) TV of emergency is used.
        /// </summary>
        private static TileObject FindTelevision(Entity character)
        {
            WalkComponent walkComponent = character.GetComponent<WalkComponent>();
            Department department = character.GetComponent<EmployeeComponent>().m_state.m_department.GetEntity();
            Department roomDepartment = MapScriptInterface.Instance.GetRoomAt(walkComponent)?.m_roomPersistentData.m_department.GetEntity();

            if ((roomDepartment != null) && NeedsHelper.GetOwnDepartments(character, department).Contains(roomDepartment))
            {
                department = roomDepartment;
            }

            TileObject television = MapScriptInterface.Instance.FindClosestObjectWithTag(
                walkComponent.GetCurrentTile(), walkComponent.GetFloorIndex(),
                department,
                Tags.Vanilla.Television, AccessRights.STAFF, null, false, true, false, false);

            if ((television != null)
                && ProcedureScriptControlNurseFreeTimePatch.IsInWorkroom(character)
                && (MapScriptInterface.Instance.GetRoomAt(television.m_state.m_position, television.GetFloorIndex()) != MapScriptInterface.Instance.GetRoomAt(walkComponent)))
            {
                return null;
            }

            return television;
        }

        public const string STATE_GAMER_GOING_TO_OBJECT = "STATE_GAMER_GOING_TO_OBJECT";
        public const string STATE_GAMER_BLOCKED = "STATE_GAMER_BLOCKED";
        public const string STATE_GAMER_RESTING = "STATE_GAMER_RESTING";
        public const string STATE_GAMER_SIT_ON_REST_OBJECT = "STATE_GAMER_SIT_ON_REST_OBJECT";

        public const string STATE_REST_GOING_TO_OBJECT = "STATE_REST_GOING_TO_OBJECT";
        public const string STATE_REST_BLOCKED = "STATE_REST_BLOCKED";
        public const string STATE_REST_RESTING = "STATE_REST_RESTING";
        public const string STATE_REST_SIT_ON_REST_OBJECT = "STATE_REST_SIT_ON_REST_OBJECT";

        public const string STATE_SCHOLAR_GOING_TO_EDUCATION_OBJECT = "STATE_SCHOLAR_GOING_TO_EDUCATION_OBJECT";
        public const string STATE_SCHOLAR_USING_EDUCATION_OBJECT = "STATE_SCHOLAR_USING_EDUCATION_OBJECT";
        public const string STATE_SCHOLAR_GOING_TO_REST_OBJECT = "STATE_SCHOLAR_GOING_TO_REST_OBJECT";
        public const string STATE_SCHOLAR_SIT_ON_REST_OBJECT = "STATE_SCHOLAR_SIT_ON_REST_OBJECT";
        public const string STATE_SCHOLAR_BLOCKED = "STATE_SCHOLAR_BLOCKED";
        public const string STATE_SCHOLAR_RESTING = "STATE_SCHOLAR_RESTING";

        public const string STATE_STANDING_UP = "STATE_STANDING_UP";
        public const string STATE_INTERRUPTED = "STATE_INTERRUPTED";
        public const string STATE_WANDERING = "STATE_WANDERING";
        public const string STATE_STANDING = "STATE_STANDING";

        public const int PARAM_NEED_REDUCTION = 0;
        public const int PARAM_EDUCATION_OBJECT_NOT_FOUND = 1;
        public const int PARAM_REST_NEED = 2;
        public const int PARAM_REST_PERK = 3;
        public const int PARAM_WAITING_FOR_WORKPLACE = 4;

        public const float REST_PERK_NONE = 0f;
        public const float REST_PERK_SCHOLAR = 1f;
        public const float REST_PERK_GAMER = 2f;

        public const int EQUIPMENT_SIT = 0;
        public const int EQUIPMENT_EDUCATION = 0;

        public const float ACTION_NONE = 33f;
        public const float ACTION_SCHOLAR = 66f;
        public const float ACTION_GAMER = 99f;
    }
}
