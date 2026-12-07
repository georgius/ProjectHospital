# Miscellaneous tweakables
The tweakable `AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT` is described in [Non-linear skill leveling](non-linear-skill-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of exam committee chairman's speech at the start of trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_TRAINING_CHIEF_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of *Training department* chief's speech after chairman's speech in trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_BLOCK_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of one block of trainee exam. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_FIRST_SPECIALIZATION_BLOCKS | int | 18 | 1 | | The count of blocks of trainee exam of first specialization (default 3 game hours). See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_SECOND_SPECIALIZATION_BLOCKS | int | 36 | AGC_TWEAKABLE_TRAINEE_EXAM_FIRST_SPECIALIZATION_BLOCKS | | The count of blocks of trainee exam of second specialization (default 6 game hours). See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_BLOCKS_BETWEEN_BREAKS | int | 5 | 1 | | The count of trainee exam blocks between breaks, in break the trainee and the committee can fulfill their needs. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT | int | 10 | 0 | 100 | The chance in percent, that the sitting trainee goes to a viewer in exam block, checked every 4 real seconds. See [Trainee exam](trainee-exam.md#exam-blocks). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | int | 2 | 1 | AGC_TWEAKABLE_TRAINEE_EXAM_BLOCK_MINUTES | The minimum duration in game minutes of using a viewer by the trainee in exam block. See [Trainee exam](trainee-exam.md#exam-blocks). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM | int | 5 | AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | AGC_TWEAKABLE_TRAINEE_EXAM_BLOCK_MINUTES | The maximum duration in game minutes of using a viewer by the trainee in exam block. See [Trainee exam](trainee-exam.md#exam-blocks). |
| AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS | int | 10 | 1 | | The base value of skill points for trainees in *Training department*, added after each training session. See [Training](#training). |

## Vanilla tweakables
The mod changes these vanilla tweakables:

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| TWEAKABLE_MAX_INSURANCE_COMPANIES | int | 99 (vanilla 3) | | | The maximum count of insurance companies the hospital can have contract with. Not validated by mod. |

## Training
When a training session of an employee in training workspace of *Training department* finishes:
1. one of trained skills is chosen randomly,
2. the skill points are `AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS` multiplied by random value between 0 and 3,
3. if the employee has a supervisor (other than the employee itself), the points are multiplied by random value between 0 and supervisor's skill level
   (SKILL_DOC_QUALIF_GENERAL_MEDICINE for chief doctor, DLC_SKILL_JANITOR_SPEC_MANAGER for janitor manager),
4. the points are added to the chosen skill (see [Non-linear skill leveling](non-linear-skill-leveling.md)) and as experience points to employee's level (see [Non-linear employee leveling](non-linear-employee-leveling.md)),
5. if the chosen skill reaches maximum level (5.0), it is removed from training and the player is notified,
6. if the employee gained a new level (real or virtual, see [Non-linear employee leveling](non-linear-employee-leveling.md)), the employee takes a trainee exam
   before the next training session, see [Trainee exam](trainee-exam.md).

With default value, the trainee gets on average 15 skill points per session without supervisor, and about 37 skill points per session with supervisor with skill level 5.
