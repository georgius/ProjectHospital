using GLib;
using Lopital;

namespace ModAdvancedGameChanges.Helpers
{
    public static class NeedsHelper
    {
        /// <summary>
        /// Checks if the employee has a critical need (any need at least AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL),
        /// such employee is not free for patients and fulfills the need as soon as he/she is idle.
        /// </summary>
        public static bool HasCriticalNeed(Entity employee)
        {
            MoodComponent moodComponent = employee?.GetComponent<MoodComponent>();
            if (moodComponent == null)
            {
                return false;
            }

            foreach (Need need in moodComponent.m_state.m_needs)
            {
                if (need.m_currentValue >= Tweakable.Mod.FulfillNeedsThresholdCritical())
                {
                    return true;
                }
            }

            return false;
        }
    }
}
