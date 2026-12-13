# Miscellaneous tweakables
The tweakable `AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT` is described in [Non-linear skill leveling](non-linear-skill-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of exam committee chairman's speech at the start of trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of consultant's speech (the chief of *Training department* or the doctor or pedestrian replacing him/her) after chairman's speech in trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of one question of trainee exam. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_FIRST_SPECIALIZATION_QUESTIONS | int | 20 | 1 | | The count of questions of trainee exam of first specialization (default 3 hours 20 minutes of questions). See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_SECOND_SPECIALIZATION_QUESTIONS | int | 40 | AGC_TWEAKABLE_TRAINEE_EXAM_FIRST_SPECIALIZATION_QUESTIONS | | The count of questions of trainee exam of second specialization (default 6 hours 40 minutes of questions). See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS | int | 5 | 1 | | The count of trainee exam questions between breaks, in break the trainee and the committee can fulfill their needs. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT | int | 10 | 0 | 100 | The chance in percent, that the sitting trainee goes to a viewer during exam question, checked every 4 real seconds. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | int | 2 | 1 | AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | The minimum duration in game minutes of using a viewer by the trainee during exam question. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM | int | 5 | AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | The maximum duration in game minutes of using a viewer by the trainee during exam question. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS | int | 5 | 1 | | The maximum points given to the trainee by each of 4 exam committee members after each exam question, each member gives this value × trainee's skill ratio, randomly rounded (see [Evaluation](trainee-exam.md#evaluation)). See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT | int | 75 | 1 | 100 | The percentage of maximum exam points required to pass trainee exam. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT | int | 85 | AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT | 100 | The percentage of maximum exam points required to pass trainee exam *magna cum laude*. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT | int | 95 | AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT | 100 | The percentage of maximum exam points required to pass trainee exam *summa cum laude*. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING | int | 20 | 1 | 720 | The game minutes, which an employee in Consultant room is idle at the desk before going to one training session in the Trainee room. See [Training](#training). |
| AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS | int | 10 | 1 | | The base value of skill points for trainees in *Training department*, added after each training session. See [Training](#training). |

## Vanilla tweakables
The mod changes these vanilla tweakables:

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| TWEAKABLE_MAX_INSURANCE_COMPANIES | int | 99 (vanilla 3) | | | The maximum count of insurance companies the hospital can have contract with. Not validated by mod. |

## Training
Employees of *Training department* work in the **Trainee room** (prefab *Trainee room*, one room in the department), one room for doctors, nurses, lab specialists and janitors.
The room is also the classroom of the department (it replaces the vanilla *Classroom*): its employees study only here (beamer chairs, bookcase, computer, and for doctors, nurses and lab specialists also X-ray, radiology and pathology viewers: one more activity with the same chance as the vanilla ones, not twice in a row, the viewers of the same type are turned on while used); when studying on a computer, the employee uses only the computer at his/her own desk, and computers at desks of other employees are never used for studying; a desk computer is turned on only while its employee studies on it; when no place is free, they wait at their desk and try again later.
Employees of other departments are trained only in the classroom of *Administrative department*.
Every desk (computer) can be used by any of them, by one employee in each shift. In logistics view:
- right click on an empty desk switches the staff type of the desk (doctor, nurse, lab specialist, janitor), hiring at the desk offers candidates of this type,
  an occupied desk shows the type of its owner (the switched type is not kept in saved game, after loading an empty desk shows doctor or the type of the other shift's owner),
- the assign button of a desk lists all employees of the department,
- an employee selected for a workspace can be placed at any desk of the room.

The room has no required staff, it does not show missing staff without a lab specialist.

The department can also have a **Consultant room** (prefab *Consultant room*, one room in the department, required equipment: computer, printer, office desk, office chair).
Doctors, nurses, lab specialists and janitors employed there work at their desks (doctors, nurses and lab specialists browse on the computer, janitors neither clean nor manage janitors).
When an employee in the consultant room is idle at the desk for `AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING` game minutes, he/she goes to one training session in the Trainee room (only on a free computer or chair, which is not a work desk of a trainee) and then returns to the desk.
The trained skill is the Consultant specialization until it reaches maximum level, otherwise a random skill (qualification or specialization) which is not on maximum level; an employee with all skills on maximum level does not go.
The session is free and it is evaluated the same way as training of trainees (see [Training](#training)), except that a pending trainee exam is taken at the desk.
When there is no free place in the Trainee room, the employee stays at the desk and tries again after the next idle time (no notification).
They have no roles, their supervisor is always the chief doctor of *Training department*, also for janitors (never the janitor manager) and lab specialists (never the chief of *Emergency*). Janitors in the consultant room are not managed by the janitor manager, so no rooms to clean can be selected for them.
Desks are switched and assigned in logistics view the same way as in the Trainee room, and the room does not show missing staff either.
Anyone can work in the consultant room, no specialization is required.

Doctors, nurses, lab specialists and janitors can select the specialization **Consultant** as their first specialization in the character panel, the same way as vanilla specializations
(it is offered in addition to vanilla ones, it is never assigned randomly when an employee gets the first specialization):
SKILL_DOC_SPEC_CONSULTANT, SKILL_NURSE_SPEC_CONSULTANT, SKILL_LAB_SPECIALIST_SPEC_CONSULTANT or SKILL_JANITOR_SPEC_CONSULTANT (extra leveling percent 0).
As with vanilla specializations, the level of the previous specialization is remembered and restored when it is selected again.
A doctor with Consultant specialization gets a random second specialization of *Emergency* department when leveling up (Consultant has no second specializations).

When a training session of an employee in training workspace or Consultant room of *Training department* finishes:
1. one of trained skills is chosen randomly,
2. the skill points are `AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS` multiplied by random value between 0 and 3,
3. if the employee has a supervisor (other than the employee itself), the points are multiplied by random value between 0 and supervisor's skill level
   (SKILL_DOC_QUALIF_GENERAL_MEDICINE for chief doctor, DLC_SKILL_JANITOR_SPEC_MANAGER for janitor manager),
4. the points are added to the chosen skill (see [Non-linear skill leveling](non-linear-skill-leveling.md)) and as experience points to employee's level (see [Non-linear employee leveling](non-linear-employee-leveling.md)),
5. if the chosen skill reaches maximum level (5.0), it is removed from training and the player is notified,
6. if the employee has enough points for the next exam level (real or virtual level), the employee takes a trainee exam before the next training session,
   the level or the specialization is applied after passing the exam, see [Trainee exam](trainee-exam.md#level-up-after-exam).

With default value, the trainee gets on average 15 skill points per session without supervisor, and about 37 skill points per session with supervisor with skill level 5.
