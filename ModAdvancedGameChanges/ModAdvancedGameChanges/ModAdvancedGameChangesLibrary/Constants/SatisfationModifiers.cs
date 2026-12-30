namespace ModAdvancedGameChanges.Constants
{
    public static class SatisfationModifiers
    {
        public static class Mod
        {
            /// <summary>Marker (value 0) of pending trainee exam, satisfaction modifiers are saved with the game.</summary>
            public const string TraineeExamPending = "AGC_SAT_MOD_TRAINEE_EXAM_PENDING";

            /// <summary>
            /// Marker (value 0) of trainee exam scheduled for employee's next shift (replaces <see cref="TraineeExamPending"/>),
            /// satisfaction modifiers are saved with the game.
            /// </summary>
            public const string TraineeExamScheduled = "AGC_SAT_MOD_TRAINEE_EXAM_SCHEDULED";

            /// <summary>
            /// Marker (value 0) of chief needed in committee of a scheduled trainee exam, satisfaction modifiers are saved with the game.
            /// </summary>
            public const string TraineeExamCommitteeScheduled = "AGC_SAT_MOD_TRAINEE_EXAM_COMMITTEE_SCHEDULED";

            /// <summary>
            /// Marker (value 0) of patient released by doctor with critical need between procedures, the patient goes before new patients of the same priority
            /// in waiting room queue until called again, satisfaction modifiers are saved with the game.
            /// </summary>
            public const string PatientDoctorReleased = "AGC_SAT_MOD_PATIENT_DOCTOR_RELEASED";

            /// <summary>
            /// Marker (value 0) of hospitalized patient whose admission by a nurse (talk and documentation) is finished in the current place of hospitalization,
            /// satisfaction modifiers are saved with the game. See <see cref="Helpers.NurseAdmissionHelper"/>.
            /// </summary>
            public const string PatientAdmitted = "AGC_SAT_MOD_PATIENT_ADMITTED";

            /// <summary>
            /// Trainee had a consultation with a consultant in this shift (satisfaction bonus). Not kept by <see cref="Lopital.MoodComponentPatch"/>,
            /// so it is cleared at the start of employee's next shift, the trainee has at most one consultation per shift (day).
            /// </summary>
            public const string TraineeConsultation = "AGC_SAT_MOD_TRAINEE_CONSULTATION";

            /// <summary>
            /// Marker (value 0) of trainee whose exam was rescheduled, because all exam rooms were used by other exams.
            /// Not kept by <see cref="Lopital.MoodComponentPatch"/>, so it is cleared with other satisfaction modifiers (start of day or of employee's next shift).
            /// </summary>
            public const string TraineeExamNoExamRoom = "AGC_SAT_MOD_TRAINEE_EXAM_NO_EXAM_ROOM";

            /// <summary>
            /// Marker (value 0) of trainee who had no consultation, because a consultant was free, but no exam room was free.
            /// Removed when the consultation starts later, otherwise cleared as <see cref="TraineeExamNoExamRoom"/>.
            /// </summary>
            public const string TraineeConsultationNoExamRoom = "AGC_SAT_MOD_TRAINEE_CONSULTATION_NO_EXAM_ROOM";

            /// <summary>Marker of remaining days (1 - 7) until trainee exam can be taken again after failed exam, satisfaction -2 per remaining day.</summary>
            public static string TraineeExamRetakeDays(int days)
            {
                return "AGC_SAT_MOD_TRAINEE_EXAM_RETAKE_DAYS_" + days.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            /// <summary>
            /// Marker of exam level 1 - 5 (level reached with trainee exam) with result of the exam, see <see cref="Helpers.ExamLevelHelper"/>.
            /// Passed exam (or level without exam) has value 0, exam levels 2 - 5 passed with magna cum laude or summa cum laude
            /// have satisfaction bonus (AGC_SAT_MOD_EXAM_LEVEL_X_MAGNA_CUM_LAUDE, AGC_SAT_MOD_EXAM_LEVEL_X_SUMMA_CUM_LAUDE).
            /// </summary>
            public static string ExamLevel(int level, Helpers.TraineeExamResult result = Helpers.TraineeExamResult.Passed)
            {
                string marker = "AGC_SAT_MOD_EXAM_LEVEL_" + level.ToString(System.Globalization.CultureInfo.InvariantCulture);

                if (level > 1)
                {
                    switch (result)
                    {
                        case Helpers.TraineeExamResult.MagnaCumLaude:
                            return marker + "_MAGNA_CUM_LAUDE";
                        case Helpers.TraineeExamResult.SummaCumLaude:
                            return marker + "_SUMMA_CUM_LAUDE";
                    }
                }

                return marker;
            }

            /// <summary>
            /// All markers of exam level (passed, magna cum laude, summa cum laude).
            /// </summary>
            public static System.Collections.Generic.IEnumerable<string> ExamLevelMarkers(int level)
            {
                yield return SatisfationModifiers.Mod.ExamLevel(level);

                if (level > 1)
                {
                    yield return SatisfationModifiers.Mod.ExamLevel(level, Helpers.TraineeExamResult.MagnaCumLaude);
                    yield return SatisfationModifiers.Mod.ExamLevel(level, Helpers.TraineeExamResult.SummaCumLaude);
                }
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
