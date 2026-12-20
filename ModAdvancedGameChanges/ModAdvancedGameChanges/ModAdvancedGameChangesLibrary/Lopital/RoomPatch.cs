using GLib;
using HarmonyLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Helpers;
using System.Collections.Generic;
using System.Globalization;

namespace ModAdvancedGameChanges.Lopital
{
    [HarmonyPatch(typeof(Room))]
    public static class RoomPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Room), nameof(Room.IsCharactersTurn))]
        public static bool IsCharactersTurn(Entity character, Room __instance, ref bool __result)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if ((__instance.m_roomPersistentData.m_characterQueue.Count == 0) 
                && (__instance.m_roomPersistentData.m_characterQueueLab.Count == 0) 
                && (__instance.m_roomPersistentData.m_characterQueueUnits.Count == 0))
            {
                // all queues are empty
                // character can continue

                __result = true;
                return false;
            }

            // check if character is on top of queue
            if ((__instance.m_roomPersistentData.m_characterQueue.Count > 0) 
                && (__instance.m_roomPersistentData.m_characterQueue[0] == character))
            {
                __result = true;
                return false;
            }

            if ((__instance.m_roomPersistentData.m_characterQueueLab.Count > 0) 
                && (__instance.m_roomPersistentData.m_characterQueueLab[0] == character))
            {
                __result = true;
                return false;
            }

            if ((__instance.m_roomPersistentData.m_characterQueueUnits.Count > 0) 
                && (__instance.m_roomPersistentData.m_characterQueueUnits[0] == character))
            {
                __result = true;
                return false;
            }

            // default case
            // character cannot continue

            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Room), nameof(Room.SortQueue))]
        public static bool SortQueuePrefix(List<EntityIDPointer<Entity>> characterQueue, Room __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            characterQueue.Sort(delegate (EntityIDPointer<Entity> character1, EntityIDPointer<Entity> character2)
            {
                BehaviorPatient patient1 = character1.GetEntity().GetComponent<BehaviorPatient>();
                BehaviorPatient patient2 = character2.GetEntity().GetComponent<BehaviorPatient>();

                if ((patient1 == null) && (patient2 == null))
                {
                    return 0;
                }

                if (patient1 == null)
                {
                    return 1;
                }

                if (patient2 == null)
                {
                    return -1;
                }

                if (patient1.m_state.m_codeBlue != patient2.m_state.m_codeBlue)
                {
                    return (patient1.m_state.m_codeBlue) ? -1 : 1;
                }

                // unknown priority is the same as low priority
                SymptomHazard priority1 = (patient1.m_state.m_priority == SymptomHazard.Unknown) ? SymptomHazard.Low : patient1.m_state.m_priority;
                SymptomHazard priority2 = (patient2.m_state.m_priority == SymptomHazard.Unknown) ? SymptomHazard.Low : patient2.m_state.m_priority;

                if (priority1 > priority2)
                {
                    return -1;
                }

                if (priority1 < priority2)
                {
                    return 1;
                }

                // patient released by doctor with critical need is first in his/her priority group
                // (his/her waiting time was reset when he/she was called)
                bool released1 = patient1.GetComponent<MoodComponent>()?.HasSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased) ?? false;
                bool released2 = patient2.GetComponent<MoodComponent>()?.HasSatisfactionModifier(SatisfationModifiers.Mod.PatientDoctorReleased) ?? false;
                if (released1 != released2)
                {
                    return released1 ? -1 : 1;
                }

                if (patient1.m_state.m_continuousWaitingTime > patient2.m_state.m_continuousWaitingTime)
                {
                    return -1;
                }

                if (patient1.m_state.m_continuousWaitingTime < patient2.m_state.m_continuousWaitingTime)
                {
                    return 1;
                }

                return 0;
            });

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Room), "UpdateProcedureStatistics")]
        public static bool UpdateProcedureStatistics(float deltaTime, Room __instance)
        {
            if (!ViewSettingsPatch.m_enabled)
            {
                // allow original method to run
                return true;
            }

            if (__instance.m_roomPersistentData.m_roomType.Entry == Database.Instance.GetEntry<GameDBRoomType>(RoomTypes.Vanilla.Pharmacy))
            {
                Hospital.Instance.m_currentHospitalStatus.m_patientsWaitingForPharmacy = __instance.m_roomPersistentData.m_characterQueue.Count;
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Room), nameof(Room.ShowsWorkloadStatistics))]
        public static void ShowsWorkloadStatisticsPostfix(Room __instance, ref bool __result)
        {
            if ((!ViewSettingsPatch.m_enabled) || __result)
            {
                return;
            }

            // exam room (trainee exams and consultations reserve the room, see UpdateProcedureStatistics) is a staff room,
            // vanilla measures its usage, but shows workload only for patient procedure and some special rooms:
            // show it in room info (usage day / night) and in department statistics (workload of rooms)
            GameDBRoomType roomType = __instance.m_roomPersistentData.m_roomType.Entry;
            __result = (roomType != null) && roomType.HasTag(Tags.Mod.ExamWorkspace);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Room), nameof(Room.GetValidationText))]
        public static void GetValidationTextPostfix(Room __instance, ref string __result)
        {
            if ((!ViewSettingsPatch.m_enabled)
                || ((__instance.m_roomPersistentData.m_valid & RoomValidity.OUTDOORS) != 0)
                || (!(__instance.m_roomPersistentData.m_roomType.Entry?.HasTag(Tags.Mod.ExamWorkspace) ?? false)))
            {
                return;
            }

            // exam room shows how many exams and consultations were missed, because no exam room was free
            // (the same numbers in all exam rooms)
            int exams = TraineeExamHelper.GetNoExamRoomCount(SatisfationModifiers.Mod.TraineeExamNoExamRoom);
            int consultations = TraineeExamHelper.GetNoExamRoomCount(SatisfationModifiers.Mod.TraineeConsultationNoExamRoom);

            if ((exams > 0) || (consultations > 0))
            {
                __result += StringTable.GetInstance().GetLocalizedText(
                    Localizations.Mod.AGC_ROOM_NO_FREE_EXAM_ROOM,
                    exams.ToString(CultureInfo.InvariantCulture),
                    consultations.ToString(CultureInfo.InvariantCulture)) + "\n";
            }
        }
    }
}
