# Patients' tweakables

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER | float | 1 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with high priority. The patient waiting longer than the result leaves hospital. With default values, the high priority patient waits at most 4 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER | float | 2 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with medium priority. With default values, the medium priority patient waits at most 8 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER | float | 4 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with low or unknown priority. With default values, the low priority patient waits at most 16 hours. |
| AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES | int | 10 | 1 | | The time in game minutes after which the patient blocked by ambiguous results (no planned examinations or treatments and no diagnosis) is sent home. |
| AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES | int | 3 | 1 | | The time in game minutes after which the AI decides about the patient blocked by complicated diagnosis: schedules next examination, or sends the patient home if no examination is possible. |
