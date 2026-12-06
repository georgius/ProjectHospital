using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;
using ModAdvancedGameChanges.Lopital;

namespace ModAdvancedGameChanges.Helpers
{
    public static class TraineeExamHelper
    {
        // the pending trainee exam is marked by satisfaction modifier (value 0),
        // satisfaction modifiers are saved with the game, new fields cannot be saved

        public static bool IsExamPending(Entity character)
        {
            return character.GetComponent<MoodComponent>()?.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending) ?? false;
        }

        public static void SetExamPending(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if ((moodComponent != null) && (!moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending)))
            {
                moodComponent.AddSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam pending");
            }
        }

        public static void ClearExamPending(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();

            if ((moodComponent != null) && moodComponent.HasSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending))
            {
                moodComponent.RemoveSatisfactionModifier(SatisfationModifiers.Mod.TraineeExamPending);

                Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, trainee exam not pending");
            }
        }

        /// <summary>
        /// Checks if the employee has to go home (end of shift, fired, department closed).
        /// No side effects.
        /// </summary>
        public static bool IsNeededGoHome(Entity character)
        {
            BehaviorDoctor doctor = character.GetComponent<BehaviorDoctor>();
            if (doctor != null)
            {
                return BehaviorDoctorPatch.IsNeededHandleGoHome(doctor);
            }

            BehaviorNurse nurse = character.GetComponent<BehaviorNurse>();
            if (nurse != null)
            {
                return BehaviorNursePatch.IsNeededHandleGoHome(nurse);
            }

            BehaviorLabSpecialist labSpecialist = character.GetComponent<BehaviorLabSpecialist>();
            if (labSpecialist != null)
            {
                return BehaviorLabSpecialistPatch.IsNeededHandleGoHome(labSpecialist);
            }

            BehaviorJanitor janitor = character.GetComponent<BehaviorJanitor>();
            if (janitor != null)
            {
                return BehaviorJanitorPatch.IsNeededHandleGoHome(janitor);
            }

            return false;
        }

        /// <summary>
        /// Checks if the employee wants to fulfill any need, with the same thresholds as employee behaviors.
        /// No side effects, unlike IsNeededHandleFullfillNeeds() of behaviors, which also starts the need procedure.
        /// </summary>
        public static bool IsNeededFulfillNeeds(Entity character)
        {
            MoodComponent moodComponent = character.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return false;
            }

            Need rest = moodComponent.GetNeed(Needs.Vanilla.Rest);
            bool hardWorker = character.GetComponent<PerkComponent>()?.m_perkSet.HasPerk(Perks.Vanilla.HardWorker) ?? false;

            foreach (Need need in moodComponent.GetNeedsSortedFromMostCritical())
            {
                if ((need.m_currentValue > UnityEngine.Random.Range(Tweakable.Mod.FulfillNeedsThreshold(), Needs.NeedMaximum)) || (need.m_currentValue > Tweakable.Mod.FulfillNeedsThresholdCritical()))
                {
                    if ((need == rest) && (need.m_currentValue <= Tweakable.Mod.FulfillNeedsThresholdCritical()) && hardWorker)
                    {
                        // skip rest, hard worker does not take free time breaks
                        continue;
                    }

                    return true;
                }
            }

            return false;
        }
    }
}
