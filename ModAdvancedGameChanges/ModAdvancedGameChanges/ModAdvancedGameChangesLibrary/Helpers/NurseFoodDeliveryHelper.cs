using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Food for patients in observation, ward and HDU: free nurses from nurse stations with a meal tray bring breakfast, lunch and dinner to beds
    /// (<see cref="ProcedureScriptNurseFoodDelivery"/>). Each nurse uses one tray of own nurse station for the whole round.
    /// </summary>
    /// <remarks>
    /// Delivered and eaten food is saved in vanilla fields m_lunchReady and m_lunchEaten (used for all three meals), vanilla patient eats alone.
    /// </remarks>
    public static class NurseFoodDeliveryHelper
    {
        private static readonly string[] MealSchedules = new string[]
        {
            Schedules.Vanilla.SCHEDULE_HOSPITALIZED_PATIENTS_BREAKFAST,
            Schedules.Vanilla.SCHEDULE_HOSPITALIZED_PATIENTS_LUNCH,
            Schedules.Vanilla.SCHEDULE_HOSPITALIZED_PATIENTS_DINNER
        };

        // the previous meal is taken away in this time before the next one
        private const float ClearingHours = 5f / 60f;

        // nurses can have a break or work elsewhere for the whole time of the meal, the food is delivered later in this time
        private const float LateDeliveryHours = 2f;

        // nurses stay available in this time before the meal
        private const float PreparationHours = 0.5f;

        // seconds, about 2 game minutes
        public const float VanillaEatingTime = 5f;

        // time of eating of blocked patients in seconds by entity ID, not saved (the patient starts again)
        private static readonly Dictionary<uint, float> m_eatingTimes = new Dictionary<uint, float>();

        /// <summary>
        /// Starts the delivery when the patient has no food and a nurse with a tray is free, takes away the previous meal before the next one.
        /// </summary>
        public static void Update(HospitalizationComponent hospitalization)
        {
            NurseFoodDeliveryHelper.ClearPreviousMeal(hospitalization);

            if ((!NurseFoodDeliveryHelper.IsHungry(hospitalization)) || NurseFoodDeliveryHelper.IsClaimed(hospitalization.m_entity, null))
            {
                return;
            }

            Department department = hospitalization.m_entity.GetComponent<BehaviorPatient>().GetDepartment();

            // admission of new patients is more important
            if ((department == null) || NurseAdmissionHelper.IsAnyPatientWaiting(department))
            {
                return;
            }

            GameDBProcedure procedure = Database.Instance.GetEntry<GameDBProcedure>(Procedures.Mod.NurseFoodDelivery);

            if (procedure == null)
            {
                return;
            }

            Entity nurse = NurseAdmissionHelper.FindNurse(department, n => NurseFoodDeliveryHelper.FindTray(n),
                n => (NurseFoodDeliveryHelper.FindTray(n) != null) && (!PatientOrderHelper.IsNeededByOther(null, n)));

            if (nurse == null)
            {
                return;
            }

            ProcedureComponent procedureComponent = nurse.GetComponent<ProcedureComponent>();
            procedureComponent.StartProcedure(procedure, nurse, department, AccessRights.STAFF, EquipmentListRules.ONLY_FREE);

            (procedureComponent.m_state.m_currentProcedureScript.GetEntity() as ProcedureScriptNurseFoodDelivery)
                .Reserve(NurseFoodDeliveryHelper.FindTray(nurse), hospitalization.m_entity);
        }

        /// <summary>
        /// Patient without diagnosis, available treatment or working ward eats the delivered food too. Vanilla expects that such state is short and does not check needs there.
        /// The state is not changed to eating, because the patient would be blocked again after it, with another popup and new time limit.
        /// </summary>
        public static void UpdateBlockedPatient(HospitalizationComponent hospitalization, float deltaTime)
        {
            uint id = hospitalization.m_entity.GetEntityID();

            switch (hospitalization.m_state.m_hospitalizationState)
            {
                case HospitalizationState.BlockedByAmbiguousResults:
                case HospitalizationState.BlockedByNoTreatment:
                case HospitalizationState.NoHospitalization:
                case HospitalizationState.UnclearDiagnose:
                    break;
                default:
                    NurseFoodDeliveryHelper.m_eatingTimes.Remove(id);
                    return;
            }

            if ((!hospitalization.m_state.m_lunchReady)
                || hospitalization.m_state.m_lunchEaten
                || hospitalization.m_state.m_dead
                || (hospitalization.m_state.m_bed.GetEntity() == null)
                || (!hospitalization.IsInOwnBed())
                || NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>()))
            {
                NurseFoodDeliveryHelper.m_eatingTimes.Remove(id);
                return;
            }

            float time;

            if (!NurseFoodDeliveryHelper.m_eatingTimes.TryGetValue(id, out time))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, eating, state {hospitalization.m_state.m_hospitalizationState}");

                hospitalization.m_entity.GetComponent<SpeechComponent>().SetBubble(Speeches.Vanilla.Food, -1f);
            }

            time += deltaTime;
            NurseFoodDeliveryHelper.m_eatingTimes[id] = time;

            if (time <= NurseFoodDeliveryHelper.GetEatingTime())
            {
                return;
            }

            NurseFoodDeliveryHelper.m_eatingTimes.Remove(id);

            // the same as in vanilla UpdateStateEating
            hospitalization.m_state.m_lunchEaten = true;
            hospitalization.m_entity.GetComponent<SpeechComponent>().HideBubble();
            hospitalization.m_entity.GetComponent<Behavior>().ReceiveMessage(new Message(Messages.HUNGER_REDUCED, 100f));
            NurseFoodDeliveryHelper.UpdateCabinet(hospitalization);

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, food eaten, state {hospitalization.m_state.m_hospitalizationState}");
        }

        /// <summary>
        /// Checks whether it is time of a meal and the hospitalized patient did not get it yet. Patient outside of the room (radiology) gets it after the return.
        /// </summary>
        public static bool IsHungry(HospitalizationComponent hospitalization)
        {
            return (!hospitalization.m_state.m_lunchReady)
                && (!hospitalization.m_state.m_oustideRoom)
                && NurseFoodDeliveryHelper.IsMealTime()
                && NurseFoodDeliveryHelper.CanGetFood(hospitalization);
        }

        /// <summary>
        /// Finds the closest patient without food in the department, for whom no other nurse is going. <c>null</c> when there is nobody.
        /// </summary>
        public static Entity FindNextPatient(ProcedureScriptNurseFoodDelivery delivery, Entity nurse, Department department)
        {
            return department.m_departmentPersistentData.m_patients
                .Select(p => p.GetEntity())
                .Where(p => (p != null)
                    && NurseFoodDeliveryHelper.IsHungry(p.GetComponent<HospitalizationComponent>())
                    && (!NurseFoodDeliveryHelper.IsClaimed(p, delivery)))
                .OrderBy(p => NurseFoodDeliveryHelper.GetDistance(nurse, NurseFoodDeliveryHelper.GetPlace(p)))
                .FirstOrDefault();
        }

        /// <summary>
        /// Checks whether the nurse can continue to the next patient.
        /// </summary>
        public static bool CanContinue(Entity nurse, TileObject tray)
        {
            EmployeeComponent employeeComponent = nurse.GetComponent<EmployeeComponent>();
            Department department = employeeComponent.m_state.m_department.GetEntity();

            return MealTrayHelper.Exists(tray)
                && (department != null)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!employeeComponent.IsFired())
                && (!employeeComponent.ShouldGoToTraining())
                && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.PatientCare))
                && (!NeedsHelper.HasCriticalNeed(nurse))
                && ((!NurseAdmissionHelper.IsAnyPatientWaiting(department)) || NurseAdmissionHelper.IsAnyNurseAvailable(department));
        }

        /// <summary>
        /// Checks whether the nurse should fulfill only critical needs, because patients of the department wait for food and the nurse can bring it.
        /// It starts a while before the meal, otherwise nurses would be away for the whole meal time.
        /// </summary>
        /// <param name="need">The need to be fulfilled, <c>null</c> for a planned break.</param>
        public static bool ShouldPostponeNeed(Entity employee, Need need)
        {
            EmployeeComponent employeeComponent = employee.GetComponent<EmployeeComponent>();

            if ((employee.GetComponent<BehaviorNurse>() == null)
                || ((need != null) && (need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())))
            {
                return false;
            }

            bool mealTime = NurseFoodDeliveryHelper.IsMealTime();

            // toilet is close, it is better to go there before the meal
            if ((!mealTime)
                && ((!NurseFoodDeliveryHelper.IsBeforeMeal(NurseFoodDeliveryHelper.PreparationHours))
                    || ((need != null) && (need.m_gameDBNeed.Entry.DatabaseID.ToString() == Needs.Vanilla.Bladder))))
            {
                return false;
            }

            Department department = employeeComponent.m_state.m_department.GetEntity();

            return (department != null)
                && (employeeComponent.m_state.m_shift == DayTime.Instance.GetShift())
                && (!employeeComponent.IsFired())
                && OnCallRoomHelper.IsNurseInNursesStation(employeeComponent)
                && employeeComponent.HasRole(Database.Instance.GetEntry<GameDBEmployeeRole>(EmployeeRoles.Vanilla.PatientCare))
                && department.m_departmentPersistentData.m_patients
                    .Select(p => p.GetEntity()?.GetComponent<HospitalizationComponent>())
                    .Any(h => (h != null) && (mealTime ? NurseFoodDeliveryHelper.IsHungry(h) : NurseFoodDeliveryHelper.CanGetFood(h)))
                && (NurseFoodDeliveryHelper.FindTray(employee) != null);
        }

        /// <summary>
        /// Gives the food to the patient, the patient eats it when he/she is in bed and has nothing else to do.
        /// </summary>
        public static void SetDelivered(Entity nurse, Entity patient)
        {
            HospitalizationComponent hospitalization = patient.GetComponent<HospitalizationComponent>();

            hospitalization.m_state.m_lunchReady = true;
            hospitalization.m_state.m_lunchEaten = false;
            NurseFoodDeliveryHelper.UpdateCabinet(hospitalization);

            TileObject place = NurseFoodDeliveryHelper.GetPlace(patient);
            AnimatedObjectComponent animatedObject = place.GetComponent<AnimatedObjectComponent>();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{patient.Name}, food on {place.m_state.m_gameDBObject.Entry.DatabaseID} at {place.m_state.m_position}, frame {animatedObject?.m_state.m_forcedFrame.ToString(CultureInfo.InvariantCulture)}, in own bed {hospitalization.IsInOwnBed()}");

            int points = Tweakable.Mod.NurseFoodDeliverySkillPoints();

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{nurse.Name}, food delivered to patient {patient.Name}, state {hospitalization.m_state.m_hospitalizationState}, points {points.ToString(CultureInfo.InvariantCulture)}");

            if (points > 0)
            {
                nurse.GetComponent<EmployeeComponent>().AddSkillPoints(Skills.Vanilla.SKILL_NURSE_QUALIF_PATIENT_CARE, points, true);
            }
        }

        /// <summary>
        /// Gets the time of eating in seconds, the food is visible on the bedside cabinet meanwhile.
        /// </summary>
        public static float GetEatingTime()
        {
            return UnityEngine.Mathf.Max(
                NurseFoodDeliveryHelper.VanillaEatingTime,
                DayTime.Instance.IngameTimeHoursToRealTimeSeconds(Tweakable.Mod.NeedHungerLunchEatingTimeMinutes() / 60f));
        }

        /// <summary>
        /// Gets the bedside cabinet, on which the food is placed, or the bed when there is no cabinet.
        /// </summary>
        public static TileObject GetPlace(Entity patient)
        {
            TileObject bed = patient.GetComponent<HospitalizationComponent>().m_state.m_bed.GetEntity();

            return bed.GetConnectedSlotObject(0) ?? bed;
        }

        private static TileObject FindTray(Entity nurse)
        {
            Room room = nurse.GetComponent<EmployeeComponent>().m_state.m_homeRoom.GetEntity();

            // tray used in a running delivery has an owner, so it is not free
            return (room == null) ? null : MapScriptInterface.Instance.FindClosestFreeObjectWithTag(
                nurse, null, nurse.GetComponent<WalkComponent>().GetCurrentTile(), room, Tags.Vanilla.MealTray, AccessRights.STAFF);
        }

        /// <summary>
        /// Checks whether it is time of a meal or of its late delivery. Patients sleep at night, vanilla also clears delivered and eaten food then.
        /// </summary>
        private static bool IsMealTime()
        {
            if ((!DayTime.Instance.IsOpenForStaff()) || NurseFoodDeliveryHelper.IsClearingTime())
            {
                return false;
            }

            float time = DayTime.Instance.GetDayTimeHours();

            return NurseFoodDeliveryHelper.MealSchedules
                .Select(s => Database.Instance.GetEntry<GameDBSchedule>(s))
                .Any(s => UnityEngine.Mathf.Repeat(time - s.StartTime, 24f)
                    < (UnityEngine.Mathf.Repeat(s.EndTime - s.StartTime, 24f) + NurseFoodDeliveryHelper.LateDeliveryHours));
        }

        /// <summary>
        /// Checks whether the next meal starts in a few minutes.
        /// </summary>
        private static bool IsClearingTime()
        {
            return NurseFoodDeliveryHelper.IsBeforeMeal(NurseFoodDeliveryHelper.ClearingHours);
        }

        private static bool IsBeforeMeal(float hours)
        {
            float time = DayTime.Instance.GetDayTimeHours();

            return NurseFoodDeliveryHelper.MealSchedules.Any(s =>
            {
                float remaining = UnityEngine.Mathf.Repeat(Database.Instance.GetEntry<GameDBSchedule>(s).StartTime - time, 24f);

                return (remaining > 0f) && (remaining <= hours);
            });
        }

        /// <summary>
        /// Checks whether the patient has a bed in a room with meals (observation, ward, HDU), is admitted and is not leaving.
        /// </summary>
        private static bool CanGetFood(HospitalizationComponent hospitalization)
        {
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();

            if ((!hospitalization.IsHospitalized())
                || hospitalization.m_state.m_dead
                || (bed == null)
                || NurseAdmissionHelper.IsLeaving(hospitalization.m_entity.GetComponent<BehaviorPatient>())
                || NurseAdmissionHelper.IsNeeded(hospitalization))
            {
                return false;
            }

            Room room = MapScriptInterface.Instance.GetRoomAt(bed.m_state.m_position, bed.GetFloorIndex());

            return (room != null) && room.m_roomPersistentData.m_roomType.Entry.HasTag(Tags.Vanilla.PatientLunch);
        }

        /// <summary>
        /// Checks whether a nurse is already going to the patient with food.
        /// </summary>
        private static bool IsClaimed(Entity patient, ProcedureScriptNurseFoodDelivery ignoredDelivery)
        {
            return ProcedureManager.GetInstance().m_scriptEntities
                .OfType<ProcedureScriptNurseFoodDelivery>()
                .Any(d => (d != ignoredDelivery) && (!d.IsIdle()) && (d.GetPatient() == patient));
        }

        /// <summary>
        /// Prepares the patient for the next meal. Vanilla does it at once after the end of the meal time (only when the food was eaten),
        /// such patient would get the same meal again in the time of late delivery (see HospitalizationComponentPatch.UpdateStateInBedTranspiler).
        /// </summary>
        private static void ClearPreviousMeal(HospitalizationComponent hospitalization)
        {
            if ((!hospitalization.m_state.m_lunchReady) && (!hospitalization.m_state.m_lunchEaten))
            {
                return;
            }

            if (!NurseFoodDeliveryHelper.IsClearingTime())
            {
                return;
            }

            if (hospitalization.m_state.m_lunchReady && (!hospitalization.m_state.m_lunchEaten))
            {
                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{hospitalization.m_entity.Name}, food was not eaten, state {hospitalization.m_state.m_hospitalizationState}");
            }

            hospitalization.m_state.m_lunchReady = false;
            hospitalization.m_state.m_lunchEaten = false;
            NurseFoodDeliveryHelper.UpdateCabinet(hospitalization);
        }

        /// <summary>
        /// Shows or hides the food on the bedside cabinet. Vanilla does it only for patients in state InBed,
        /// the food waits on the cabinet also for a patient who is somewhere else (toilet, examination).
        /// </summary>
        private static void UpdateCabinet(HospitalizationComponent hospitalization)
        {
            TileObject bed = hospitalization.m_state.m_bed.GetEntity();
            AnimatedObjectComponent animatedObject = bed?.GetConnectedSlotObject(0)?.GetComponent<AnimatedObjectComponent>();

            if (animatedObject == null)
            {
                return;
            }

            if (hospitalization.IsInOwnBed())
            {
                hospitalization.CallMethod("CheckBedCabinet", false);
                return;
            }

            // frames are the same as in vanilla CheckBedCabinet, which uses the room where the patient is
            int frame = hospitalization.m_entity.GetComponent<BehaviorPatient>().m_state.m_hadVisitor ? 1 : 0;

            if (hospitalization.m_state.m_lunchReady && (!hospitalization.m_state.m_lunchEaten))
            {
                bool normalLevel = hospitalization.m_entity.GetComponent<ProcedureComponent>().GetCurrentospitalizationLevel() == HospitalizationLevel.NORMAL;
                frame += normalLevel ? 4 : 2;
            }

            animatedObject.ForceFrame(frame);
        }

        private static float GetDistance(Entity nurse, TileObject tileObject)
        {
            WalkComponent walkComponent = nurse.GetComponent<WalkComponent>();

            float distance = GridMap.GetInstance().GetDistance(
                walkComponent.GetFloorIndex(), walkComponent.GetCurrentTile(), tileObject.GetFloorIndex(), tileObject.m_state.m_position, AccessRights.STAFF);

            // negative distance = not accessible, such patient is the last
            return (distance >= 0f) ? distance : float.MaxValue;
        }
    }
}
