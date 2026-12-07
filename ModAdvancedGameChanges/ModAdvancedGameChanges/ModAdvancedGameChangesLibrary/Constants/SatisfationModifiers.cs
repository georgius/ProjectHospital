namespace ModAdvancedGameChanges.Constants
{
    public static class SatisfationModifiers
    {
        public static class Mod
        {
            /// <summary>Marker (value 0) of pending trainee exam, satisfaction modifiers are saved with the game.</summary>
            public const string TraineeExamPending = "AGC_SAT_MOD_TRAINEE_EXAM_PENDING";

            /// <summary>Marker (value 0) of exam level 1 - 5 (level reached with trainee exam), see <see cref="Helpers.ExamLevelHelper"/>.</summary>
            public static string ExamLevel(int level)
            {
                return "AGC_SAT_MOD_EXAM_LEVEL_" + level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        public static class Vanilla
        {
            public const string Bored = "SAT_MOD_BORED";
            public const string CouldNotDryHands = "SAT_MOD_COULDNT_DRY_HANDS";
            public const string CouldNotWashHands = "SAT_MOD_COULDNT_WASH_HANDS";
            public const string CouldNotSit = "SAT_MOD_COULDNT_SIT";
            public const string Entertained = "SAT_MOD_BOREDOM_REDUCED";
            public const string HadCoffee = "SAT_HAD_COFFEE";
            public const string HadLunch = "SAT_MOD_HAD_LUNCH";
            public const string HadLunchStanding = "SAT_MOD_HAD_LUNCH_STANDING";
            public const string Hangover = "SAT_MOD_HUNGOVER";
            public const string Rested = "SAT_MOD_RESTED";
            public const string Untreated = "SAT_MOD_UNTREATED";
        }
    }
}
