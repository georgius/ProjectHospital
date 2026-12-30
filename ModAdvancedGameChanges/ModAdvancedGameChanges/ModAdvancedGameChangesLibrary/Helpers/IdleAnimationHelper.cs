using GLib;
using Lopital;
using ModAdvancedGameChanges.Constants;

namespace ModAdvancedGameChanges.Helpers
{
    /// <summary>
    /// Animations of doctors, nurses and lab specialists, who are idle at their desk. After a short sitting they randomly alternate
    /// relaxing at computer, sitting, holding a phone and (rarely) typing. The current activity is recognized by the current animation
    /// (saved with the game), behavior's flag <c>m_isBrowsing</c> means that any of these activities is running.
    /// </summary>
    public static class IdleAnimationHelper
    {
        private enum Activity
        {
            RelaxPc,
            Sit,
            Phone,
            Type
        }

        /// <summary>
        /// Updates the animation of idle employee. Call only when the employee is idle and sits on his/her work chair.
        /// </summary>
        /// <returns>The new value of <c>m_isBrowsing</c>.</returns>
        public static bool Update(Entity character, float timeInState, float deltaTime, bool isBrowsing)
        {
            if (character.GetComponent<WalkComponent>().IsBusy() || character.GetComponent<UseComponent>().IsUsing())
            {
                return isBrowsing;
            }

            AnimModelComponent animModelComponent = character.GetComponent<AnimModelComponent>();

            if (animModelComponent.m_state.m_animationQueue.Count > 0)
            {
                // change of animation is in progress
                return isBrowsing;
            }

            if (!isBrowsing)
            {
                if (timeInState > IdleAnimationHelper.MinutesToSeconds(IdleAnimationHelper.StartMinutes))
                {
                    return IdleAnimationHelper.StartNext(character, null);
                }

                if (IdleAnimationHelper.IsFinished(animModelComponent))
                {
                    // not looping animation stays on its last frame, the employee looks frozen
                    animModelComponent.PlayAnimation(Animations.Vanilla.SitIdle, true);
                }

                return false;
            }

            if (IdleAnimationHelper.IsFinished(animModelComponent))
            {
                return IdleAnimationHelper.StartNext(character, null);
            }

            Activity activity = IdleAnimationHelper.GetActivity(animModelComponent);
            float minimumMinutes = (activity == Activity.Type) ? IdleAnimationHelper.TypeMinimumMinutes : IdleAnimationHelper.ActivityMinimumMinutes;
            float averageMinutes = (activity == Activity.Type) ? IdleAnimationHelper.TypeAverageAdditionalMinutes : IdleAnimationHelper.ActivityAverageAdditionalMinutes;

            if ((animModelComponent.m_state.m_animationTime > IdleAnimationHelper.MinutesToSeconds(minimumMinutes))
                && (UnityEngine.Random.value < (deltaTime / IdleAnimationHelper.MinutesToSeconds(averageMinutes))))
            {
                return IdleAnimationHelper.StartNext(character, activity);
            }

            return true;
        }

        /// <summary>
        /// Ends the animation when the employee sitting at desk stops being idle. The last animation is never looping,
        /// animations queued later (without force) wait for the end of the current one.
        /// </summary>
        public static void Finish(Entity character, bool isBrowsing)
        {
            AnimModelComponent animModelComponent = character.GetComponent<AnimModelComponent>();

            if (isBrowsing)
            {
                IdleAnimationHelper.QueueEnd(animModelComponent, IdleAnimationHelper.GetActivity(animModelComponent));
            }
            else if ((animModelComponent.m_state.m_animationQueue.Count == 0)
                && animModelComponent.m_state.m_currentAnimationLooping
                && (animModelComponent.m_state.m_currentAnimationID == Animations.Vanilla.SitIdle))
            {
                animModelComponent.PlayAnimation(Animations.Vanilla.SitIdle, false);
            }
        }

        /// <summary>
        /// Puts away the phone held by idle employee.
        /// </summary>
        public static void RemovePhone(Entity character)
        {
            PropComponent propComponent = character.GetComponent<PropComponent>();

            if ((propComponent != null) && (propComponent.m_state.m_prop == IdleAnimationHelper.PhoneProp))
            {
                propComponent.m_state.m_prop = null;
            }
        }

        /// <summary>
        /// Starts the next activity. An employee in the Consultant room and a lab specialist or doctor in on-call room and a nurse in nurse station can also go for a book or print documents, all except the Consultant room also rest on a sofa, a nurse in nurse station also checks supplies (see <see cref="ConsultantActivityHelper"/>).
        /// </summary>
        /// <param name="previous">The running activity, <c>null</c> when there is none.</param>
        /// <returns>The new value of <c>m_isBrowsing</c>.</returns>
        private static bool StartNext(Entity character, Activity? previous)
        {
            ConsultantActivityHelper.ActivityType consultantActivity = ConsultantActivityHelper.Choose(character);

            if (consultantActivity == ConsultantActivityHelper.ActivityType.Reading)
            {
                IdleAnimationHelper.RemovePhone(character);
                ConsultantActivityHelper.StartReading(character);
                return false;
            }

            if (consultantActivity == ConsultantActivityHelper.ActivityType.Resting)
            {
                IdleAnimationHelper.RemovePhone(character);
                ConsultantActivityHelper.StartResting(character);
                return false;
            }

            if (consultantActivity == ConsultantActivityHelper.ActivityType.SupplyCheck)
            {
                IdleAnimationHelper.RemovePhone(character);
                ConsultantActivityHelper.StartSupplyCheck(character);
                return false;
            }

            bool printing = consultantActivity == ConsultantActivityHelper.ActivityType.Printing;

            if (previous.HasValue && (!(printing && (previous.Value == Activity.Type))))
            {
                IdleAnimationHelper.QueueEnd(character.GetComponent<AnimModelComponent>(), previous.Value);
            }

            if (printing)
            {
                if (previous != Activity.Type)
                {
                    IdleAnimationHelper.Start(character, Activity.Type);
                }

                ConsultantActivityHelper.StartPrinting(character);
            }
            else
            {
                IdleAnimationHelper.Start(character, IdleAnimationHelper.ChooseActivity(previous));
            }

            return true;
        }

        private static void Start(Entity character, Activity activity)
        {
            AnimModelComponent animModelComponent = character.GetComponent<AnimModelComponent>();
            bool usesComputer = (activity == Activity.RelaxPc) || (activity == Activity.Type);

            IdleAnimationHelper.RemovePhone(character);

            // after an end animation of the previous activity (not looping) wait for its end, otherwise start at once
            bool force = animModelComponent.m_state.m_animationQueue.Count == 0;

            switch (activity)
            {
                case Activity.RelaxPc:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitRelaxPcIn, false, force);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitRelaxPcIdle, true, false);
                    break;
                case Activity.Type:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIn, false, force);
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeIdle, true, false);
                    break;
                case Activity.Phone:
                    character.GetComponent<PropComponent>().m_state.m_prop = IdleAnimationHelper.PhoneProp;
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdleHoldPhone, true, force);
                    break;
                default:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, true, force);
                    break;
            }

            TileObject workDesk = character.GetComponent<EmployeeComponent>().m_state.m_workDesk.GetEntity();

            if (usesComputer)
            {
                WorkDeskComputerHelper.ShowRelaxScreen(workDesk);
            }
            else if (!WorkDeskComputerHelper.IsControlled(character))
            {
                // otherwise the last screen of the idle employee stays
                workDesk?.GetComponent<AnimatedObjectComponent>()?.ForceFrame(WorkDeskComputerHelper.FrameDocuments);
            }

            Debug.LogDebug(System.Reflection.MethodBase.GetCurrentMethod(), $"{character.Name}, idle activity {activity}");
        }

        private static void QueueEnd(AnimModelComponent animModelComponent, Activity activity)
        {
            switch (activity)
            {
                case Activity.RelaxPc:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitRelaxPcOut, false, true);
                    break;
                case Activity.Type:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitTypeOut, false, true);
                    break;
                default:
                    animModelComponent.QueueAnimation(Animations.Vanilla.SitIdle, false, true);
                    break;
            }
        }

        private static Activity GetActivity(AnimModelComponent animModelComponent)
        {
            switch (animModelComponent.m_state.m_currentAnimationID)
            {
                case Animations.Vanilla.SitIdle:
                    return Activity.Sit;
                case Animations.Vanilla.SitIdleHoldPhone:
                    return Activity.Phone;
                case Animations.Vanilla.SitTypeIn:
                case Animations.Vanilla.SitTypeIdle:
                    return Activity.Type;
                default:
                    return Activity.RelaxPc;
            }
        }

        private static Activity ChooseActivity(Activity? previous)
        {
            Activity activity;

            do
            {
                int random = UnityEngine.Random.Range(0, 100);

                activity = (random < 50) ? Activity.RelaxPc
                    : (random < 70) ? Activity.Sit
                    : (random < 90) ? Activity.Phone
                    : Activity.Type;
            }
            while (activity == previous);

            return activity;
        }

        private static bool IsFinished(AnimModelComponent animModelComponent)
        {
            return (!animModelComponent.m_state.m_currentAnimationLooping) && animModelComponent.IsIdle();
        }

        private static float MinutesToSeconds(float minutes)
        {
            return DayTime.Instance.IngameTimeHoursToRealTimeSeconds(minutes / 60f);
        }

        private const string PhoneProp = "phone";

        private const float StartMinutes = 5f;
        private const float ActivityMinimumMinutes = 5f;
        private const float ActivityAverageAdditionalMinutes = 10f;
        private const float TypeMinimumMinutes = 1f;
        private const float TypeAverageAdditionalMinutes = 2f;
    }
}
