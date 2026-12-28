# Trainee exam
When the hospital has open *Training department*, employees get a new level or a new specialization only after passing a trainee exam
(see [Level up after exam](#level-up-after-exam)). A trainee in *Training department* takes the exam before a training session (see [Training](tweakables-miscellaneous.md#training)),
an employee of another department takes it when free (see [Pending exam](#pending-exam)).
The exam is procedure `AGC_TRAINEE_EXAM` taken in an exam room of *Training department* before an exam committee of 4 members.

After the trainee and the committee sit in the exam room, the exam starts with [speeches](#speeches) of the chairman and the consultant (a consultant of *Training department* of the trainee's staff type), followed by [exam questions](#exam-questions).
The trainee and the committee stay in the exam room until the exam ends (also after the end of shift, see [Interruption](#interruption)).

## Level up after exam
When the hospital has open *Training department*, the level up of all employees (also outside *Training department*) waits for a passed trainee exam.

Each employee has an **exam level** from 1 to 5, the level reached with trainee exam, shown in employee's satisfaction tooltip as *exam level X*
(satisfaction modifier `AGC_SAT_MOD_EXAM_LEVEL_X`, no effect on satisfaction, kept with saved game):

| Exam level | Doctor | Nurse, lab specialist, janitor (non-linear leveling) | Nurse, lab specialist, janitor (vanilla leveling) |
| :-- | :-- | :-- | :-- |
| 1 | `Intern` | first level | first level |
| 2 | `Resident` (first specialization) | first level, first specialization at `LEVEL_POINTS_1` | not used |
| 3 | `Attending` | second level | second level |
| 4 | `Fellow` (second specialization) | second level, virtual level at `LEVEL_POINTS_3` | not used |
| 5 | `Specialist` | third level | third level |

See [Non-linear employee leveling](non-linear-employee-leveling.md) for virtual levels and `LEVEL_POINTS_X` tweakables.

The exam levels 2 - 5 reached with *magna cum laude* or *summa cum laude* (see [Evaluation](#evaluation)) give a permanent satisfaction bonus,
the satisfaction modifier replaces `AGC_SAT_MOD_EXAM_LEVEL_X` (the employee has always exactly one exam level modifier):

| Result | Satisfaction modifier | Value |
| :-- | :-- | :-- |
| passed (or level without exam) | `AGC_SAT_MOD_EXAM_LEVEL_X` (*exam level X*) | 0 |
| *magna cum laude* | `AGC_SAT_MOD_EXAM_LEVEL_X_MAGNA_CUM_LAUDE` (*exam level X, magna cum laude*) | +3 |
| *summa cum laude* | `AGC_SAT_MOD_EXAM_LEVEL_X_SUMMA_CUM_LAUDE` (*exam level X, summa cum laude*) | +5 |

Only the result of the latest exam counts: the bonus is replaced (or removed) with the next exam level.
The values can be changed in `ModSatisfactionModifiers.xml`.

- every employee has at least exam level 1, an employee without exam level (new employee, older saved game) gets the exam level of his/her current level
  (nurse, lab specialist or janitor with specialization or with points at least `LEVEL_POINTS_1` on first level has exam level 2,
  with points at least `LEVEL_POINTS_3` on second level has exam level 4),
- the employee gains points as usual, but the level and specializations do not change; the points never exceed the points of the next exam level (points above it are lost), so no level is skipped before passing the exam; the same limit applies always, also without open *Training department* and on maximum level (a clinic employee on allowed level does not gain points at all and never takes an exam),
- when the points are enough for the next exam level and the employee has enough probability to pass (see [Minimum probability to pass](#minimum-probability-to-pass)), the exam is pending,
- after a passed exam (any result except *failed*, see [Evaluation](#evaluation)) the employee gets the next exam level (one level per exam):
  - real level (doctors, exam level 3 and 5 of other employees): the level up is applied the same way as without exam (points are reset to 0, the level up notification is shown),
  - second specialization of doctor (exam level 4) is random from second specializations of doctor's department; a department without them (e.g. *Training department*) uses the department of doctor's first specialization, or *Emergency* department,
  - exam level 2 of nurse, lab specialist or janitor: random first specialization (when the employee has none yet), the notification is shown,
  - exam level 4 of nurse, lab specialist or janitor: only the exam level changes,
- after a failed exam nothing changes, the employee keeps the points and waits 7 days before the next exam (see [Pending exam](#pending-exam)),
- the clinic employees level limit (`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL`) limits the exam level too, a pending exam of employee on the limit is cancelled,
  see [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

Without open *Training department* (none built, or closed) the employees level up immediately, the same way as without trainee exam,
and the exam level follows the employee's level.

## Pending exam
The employee has at most one pending exam, also when gaining more levels at once.
The pending exam is shown in employee's satisfaction tooltip as *waiting for trainee exam* (no effect on satisfaction) and it is kept with saved game.

The exam is not taken at once, it is **scheduled for the employee's next shift**: when the employee's shift ends (the game switches between day and night shift),
the pending exam is scheduled, shown as *trainee exam scheduled* (satisfaction modifier `AGC_SAT_MOD_TRAINEE_EXAM_SCHEDULED`, no effect on satisfaction, kept with saved game).
When the exam becomes pending while the employee is not in his/her shift (e.g. after training at the end of shift, or when the retake waiting ends at the start of a day),
it is scheduled at once. So the exam is always taken from the start of a shift (for day shift typically the next day), when the trainee and the committee employees (chairman chief, consultant)
of the same shift come to work and are available:
- the trainee is reserved for the exam as soon as he/she is free at work (see below) and waits at workplace,
- the chairman chief is held for the exam as soon as he/she is free at work, before he/she takes patients, the consultant does not start own training or consultation (see [Committee](#committee)).

The committee employees of a scheduled exam (the chairman chief and the consultant, see [Committee](#committee), only those in the same shift as the trainee)
are marked too, shown in employee's satisfaction tooltip as *trainee exam committee scheduled* (satisfaction modifier `AGC_SAT_MOD_TRAINEE_EXAM_COMMITTEE_SCHEDULED`,
no effect on satisfaction, kept with saved game). Only a marked chief is held for the exam and only a marked consultant stays at the desk for it. The marks follow the scheduled exams: they are updated every real second
(e.g. when a department gets a new chief or the consultant is in another exam) and removed when the exam ends.

Only a scheduled exam is taken. When it is not finished in the shift (e.g. interrupted, see [Interruption](#interruption)), it stays scheduled and is taken in the next shift.

After a failed exam the employee cannot take the exam for 7 game days, shown in employee's satisfaction tooltip as *trainee exam retake in X days*
(satisfaction modifiers `AGC_SAT_MOD_TRAINEE_EXAM_RETAKE_DAYS_7` till `AGC_SAT_MOD_TRAINEE_EXAM_RETAKE_DAYS_1`, kept with saved game).
The failed exam disappoints the employee: the satisfaction is -14 on the first day (7 remaining days) and improves by 2 each day (-2 on the last day),
the values can be changed in `ModSatisfactionModifiers.xml`.
The remaining days are counted down at the start of each day, after the last day the exam is pending again (the employee keeps the points), when the employee has enough [probability to pass](#minimum-probability-to-pass),
and scheduled for the next shift.

The scheduled exam is taken also when it was interrupted (see [Interruption](#interruption)):
- **trainee in *Training department*** takes the exam before the next training session (at the start of shift before the first one),
- **employee of another department** (doctor, nurse, lab specialist, janitor) takes the exam when he/she is free (idle, not reserved, no procedure, not going home or fulfilling needs)
  and *Training department* has an exam room (see [Exam room](#exam-room), it may be reserved by another exam, the trainee then waits for it).
  Like going to training, the employee leaves his/her patients and does not take new ones until the exam ends,
  then he/she returns to work. Without any exam room the employee keeps working.

The employee is called trainee in the exam, also when he/she is not in *Training department*.

## Minimum probability to pass
The exam is not planned (not pending, no notification) until the probability to pass it is at least `AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT` (default 25 %, 0 = always planned).
The employee works and trains as usual meanwhile, keeps the points (points above the next exam level are lost) and improves the skills.
The probability is checked when the employee gains experience points, when the shift changes and after the last day of waiting for retake.

The probability is calculated from the skill ratio of the tested skill (see [Evaluation](#evaluation)), `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT` and `AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT`:
(skill ratio + luck − pass) / (2 × luck), limited to 0 - 100 %. It is 100 % with the tested skill at the target level or above.
Without luck (0) it is 100 % with skill ratio at least `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT`, otherwise 0 %. Random rounding of points is not included.

With default values the exam is planned from this level of the tested skill (the skill panel shows skill level 1 - 5 as 0 - 100 %):

| Exam level | Minimum skill level | In skill panel |
| :-- | :-- | :-- |
| 2 | 1.70 | 18 % |
| 3 | 2.40 | 35 % |
| 4 | 3.10 | 53 % |
| 5 | 3.80 | 70 % |

An employee with enough points, but without enough skill, has the last line in the satisfaction tooltip *not enough skill for trainee exam: \<skill\> \<level\> %, minimum \<minimum\> %*
(the tested skill in percent as in the skill panel). It is calculated when the tooltip is shown, it is not shown while waiting for the retake after a failed exam.

An exam already scheduled in an older saved game is taken regardless of the probability.

## Waiting at workplace
The trainee returns to his/her workplace and waits there until a free exam room and the whole committee are available.
While waiting, the trainee:
- goes home at the end of shift,
- checks needs every 10 game minutes and goes to fulfill them (see [Needs fulfilling](needs-fulfilling.md)),
- checks the exam room and the committee every game minute.

The exam room and the committee are reserved at once, only when both are available. Then the trainee and all committee members go to the exam room and each of them takes a chair.

When the whole committee is available and an exam room is used by a trainee consultation (see [Consultation](tweakables-miscellaneous.md#consultation)), the exam waits for the room (held chiefs stay held), the consultation takes at most one training session.
When the whole committee is available, but all exam rooms are used by other exams, the committee does not wait for a room:
the exam is rescheduled to trainee's next shift (it is pending again and scheduled when the shift ends, see [Pending exam](#pending-exam)),
the committee chief and consultant are unmarked and released to work, the trainee continues his/her work or training.
Without any exam room in *Training department* the trainee keeps waiting (the chiefs are not held then).

## Exam room
The exam room is a valid room of *Training department* with `exam_workspace` tag (*Exam room*). It is also used for trainee consultations (see [Consultation](tweakables-miscellaneous.md#consultation)). The room is free when:
- it is not reserved by another exam or a trainee consultation,
- it has at least 5 free office chairs (trainee and 4 committee members).

The room and the chairs are released when the exam ends or is interrupted (see [Interruption](#interruption)).

The exam room shows its **workload** like patient rooms: *Usage day* and *Usage night* in the room info (vanilla levels none, low, medium, high, critical),
the room is counted in the workload of rooms in the department statistics of *Training department* and in the room usage notification at the end of shift.
The room is used while it is reserved by an exam or a trainee consultation (from going to the room until the end); the vanilla statistic is the average of the last 12 game hours of the shift (day and night separately), kept with saved game.

When an exam or a consultation was missed only because no exam room was free, all exam rooms show also **No free exam room** with the number of missed exams and consultations (another exam room would help):
- **exam**: the committee was ready, but all exam rooms were used by other exams, the exam was rescheduled to the next shift (trainee is marked by `AGC_SAT_MOD_TRAINEE_EXAM_NO_EXAM_ROOM`),
- **consultation**: a consultant was free, but no exam room was free (trainee is marked by `AGC_SAT_MOD_TRAINEE_CONSULTATION_NO_EXAM_ROOM`, until the consultation starts later in the shift).

The numbers are counts of employees with these satisfaction modifiers (no effect on satisfaction, visible on the employee, kept with saved game).
The game clears them at the start of the day for employees at home, otherwise at the start of employee's next shift.

Seating:
- the **committee chairman** (see [Committee](#committee), or the pedestrian replacing him/her) takes the free chair at the table with a printer (a table with also a computer is preferred), or the free chair closest to a computer and a printer when there is no free chair at such table,
- the **trainee** takes the free chair at the table with a *table mess* decoration (`OBJECT_DLC_TABLE_MESS`), or the closest free chair when there is no free chair at such table; with more table messes one of them is chosen randomly, without any table mess the trainee takes a random free chair,
- the **consultant** (see [Committee](#committee), or the pedestrian replacing him/her) takes the free chair at the table with another table mess, chosen the same way (a random free chair when no other table mess is left),
- pedestrians replace missing members in order: the chairman first, then the consultant,
- other committee members take the free chair closest to where they are when the exam is reserved,
- when a participant sits on a chair with a computer, the computer is turned on,
- when the exam is interrupted, all switchable equipment in the exam room not used by anybody is turned off: objects with a non-automatic light (computers, laptops, TVs, table lamps), X-ray, radiology and pathology viewers and beamer screens; the same happens when the exam ends,
- if no table with a printer has a free chair and the room has no computer or no printer, the chairman also takes the closest free chair.

## Committee
The committee consists of:
1. the **consultant**: a consultant of *Training department* (employee in the *Consultant room*) of the same staff type as the trainee
   (doctor, nurse, lab specialist or janitor), otherwise a pedestrian.

   The consultant must work in the same shift as the trainee, must not be the trainee, fired, with own pending exam or already in the committee of another trainee's exam
   (so more exam rooms are used in parallel). From more consultants the one with the highest level is chosen (the same one while the levels do not change),
   so trainees of the same staff type with scheduled exams in the same shift usually share the consultant and their exams run one after another,
2. the **chairman**, the first existing of:
   1. the chief of the department of trainee's specialization (second specialization preferred): the department, which has the specialization as first, second or surgery doctor specialization,
   2. the chief of *Emergency* department,
   3. a pedestrian.

   The chief does not exist, when the department or its chief does not exist, the chief works in the opposite shift than the trainee,
   or the chief is the trainee, the chief of *Training department*, fired or has own pending exam.
   A chairman in the committee of another trainee's exam is not replaced, the trainee waits,
3. pedestrians up to 4 members: pedestrians in suits (business clothing style) are preferred, then casual pedestrians without shorts, then any pedestrians.

The chairman chief and the consultant are marked for the committee from the start of the shift with the scheduled exam (also before the trainee comes to work).
Both must be available, otherwise the trainee waits.

The **consultant** is held by the mark: a marked consultant does not start a new own training session or a trainee consultation (see [Consultation](tweakables-miscellaneous.md#consultation)),
he/she finishes the current one and stays at his/her desk. He/she fulfills needs and goes home at the end of shift as usual.
The consultant is available, when he/she is idle at the desk (not walking, no procedure), in his/her shift and without a critical need.

The **chairman chief**:
- **chief in training** finishes the current training session and then waits for the exam at his/her workplace instead of starting the next session.
  Like the trainee, the waiting chief checks needs every 10 game minutes; when a need has to be fulfilled, the chief stops waiting, fulfills the need, returns to workplace and waits again,
- **other chief** is held for the exam as soon as he/she is free (idle, filing reports or having free time without any procedure, not reserved by patient),
  when *Training department* has an exam room.
  Filing reports is interrupted, remaining reports are filed later. The held chief does not take new patients until the exam starts;
  a marked chief is not free for new patients even before the hold (e.g. when he/she arrives to workplace, a waiting patient cannot call him/her first).
  The held chief waits at his/her workplace. Every 10 game minutes the chief checks needs (the same way as an idle doctor);
  when a need has to be fulfilled, the hold is released, the chief fulfills the need and is held again as soon as he/she is free.

A marked consultant, a waiting or held chief is released, when no trainee with scheduled exam in the same shift needs him/her anymore, or when his/her shift is over.

A chief or a consultant with own pending exam is not a committee member, he/she is replaced (the chairman by the next chief in the list above or a pedestrian,
the consultant by another consultant or a pedestrian), so two exams never wait for each other.

The pedestrians can be waiting off map or walking on the street, pedestrians going to pharmacy or in another committee are not used.
Committee pedestrians can enter staff only areas, after the exam they walk back.

## Speeches
The exam starts with two speeches (see [Miscellaneous tweakables](tweakables-miscellaneous.md)):
1. the speech of the committee chairman (see [Committee](#committee)), it takes `AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES` game minutes,
2. the speech of the consultant (see [Committee](#committee), or the pedestrian replacing him/her), it takes `AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES` game minutes.

During a speech:
- the speaker talks (*answer* and occasionally *exclamation* bubbles),
- the listeners react from time to time: the trainee is nervous (*sweating* bubble), other committee members agree (*neutral* or *thumb up* bubble).

Without the speaker (no committee member left) the speech is silent, it still takes the same time.

## Exam questions
After the speeches the committee examines the trainee by questions, each question takes `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes (see [Miscellaneous tweakables](tweakables-miscellaneous.md)):
the count of questions depends on the exam level the trainee takes the exam to (see [Level up after exam](#level-up-after-exam)).
With default values (10 minutes per question, break after each 5 questions, a break takes at least 10 minutes, usually about 25 minutes with needs):

| Exam to level | Questions | Default | Questions time | Breaks | Exam time with speeches, minimum | Usual exam time |
| :-- | :-- | --: | --: | --: | --: | --: |
| 2 | `AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_2_QUESTIONS` | 20 | 3 h 20 min | 3 | 4 h 10 min | ~5 h 15 min |
| 3 | `AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_3_QUESTIONS` | 30 | 5 h | 5 | 6 h 10 min | ~7 h 45 min |
| 4 | `AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_4_QUESTIONS` | 40 | 6 h 40 min | 7 | 8 h 10 min | ~10 h 15 min |
| 5 | `AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_5_QUESTIONS` | 50 | 8 h 20 min | 9 | 10 h 10 min | ~12 h 45 min |

The usual exam time includes about 20 minutes of walking of the trainee and the committee to the exam room. The exam is not interrupted by the end of the shift.

At the start of the first exam question the trainee turns on all beamer screens in the exam room (*exclamation* bubble),
the screens stay on through the whole exam (also during breaks) and they are turned off with other equipment when the committee is released.

During exam questions:
- committee members ask questions (*question* bubble),
- the trainee answers (*answer* bubble, occasionally *exclamation* or *sweating* bubble),
- committee members react to answers from time to time (*thumb up*, *neutral* or *sad* bubble),
- committee members sitting at a chair with a computer randomly start and stop working on the computer (typing),
- the trainee (except janitor) randomly (chance `AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT` every 4 real seconds) goes to a free X-ray viewer, radiology viewer or pathology viewer in the exam room
  and looks at it for `AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM` - `AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM` game minutes,
  all viewers of the same group in the exam room are turned on (all X-ray viewers show the same one of 4 images, all radiology or pathology viewers show the image),
  then the trainee returns to his/her chair. The viewers stay turned on until the end of the exam (also during breaks); when the trainee uses a viewer of the same group again, the shown image changes (X-ray viewers show a new random image).

When a break starts while the trainee uses a viewer, the trainee stops using it and returns to his/her chair, the viewer stays on.

After each `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS` continuous exam questions one break follows (not after the last exam question).
The break takes at least `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes and it is not counted as exam question.
During the break nobody talks or works on computer. The trainee and committee employees (chairman chief, consultant) fulfill their needs (see [Needs fulfilling](needs-fulfilling.md)):
- every 4 real seconds each of them checks needs, a need over `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD` is fulfilled,
  when its procedure is available: bladder (WC) and hunger (food); rest has no procedure, the break itself is the rest,
- rooms of *Training department* (where the exam room is) are preferred for bladder, rooms of their own departments can be far away; the closest food of any department is used for hunger,
- after fulfilling the need he/she returns to his/her chair in the exam room; when the need could not be fulfilled (e.g. the food was taken by another participant),
  he/she tries again at the next check,
- needs are checked for at most 2 × `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes of the break, so a failing need procedure cannot hold the exam forever,
- the others (also committee pedestrians, they have no needs) stay seated in the exam room.

The break ends, when its time is over and everybody sits on his/her chair again (the break is longer, when somebody still fulfills a need).
Before the break ends, needs are checked once more, so nobody returns to the exam with an unfulfilled need, when it can be fulfilled.
When the break ends, the rest need of the trainee and committee employees is reduced by `AGC_TWEAKABLE_NEED_REST_OTHER` (see [Needs tweakables](tweakables-needs.md)).

From going to the exam room until the end of the exam the trainee and the committee fulfill needs only in breaks.

When all questions are finished, the exam ends: the exam is not pending anymore, the committee is released (chief and consultant return to work, pedestrians walk back)
and the trainee continues with the next training session (or goes home or fulfills needs). The exam is evaluated, see [Evaluation](#evaluation).

## Evaluation
The exam tests one skill of the trainee, by the exam level the trainee takes the exam for (see [Level up after exam](#level-up-after-exam)):

| Exam level | Tested skill | Fallback |
| :-- | :-- | :-- |
| 2 | first base skill (doctor: general medicine, nurse: patient care, lab specialist: science education, janitor: efficiency) | |
| 3 | second base skill (doctor: diagnosis, nurse and lab specialist: documentation, janitor: dexterity) | first base skill |
| 4 | first specialization | first base skill |
| 5 | second specialization | first specialization, first base skill |

An employee of the Consultant room with the Consultant specialization is tested in this specialization at all exam levels.
Training without a selected skill prefers the tested skill (see [Training](tweakables-miscellaneous.md#training)).

The target skill level is the exam level (e.g. 2.0 for exam level 2). The **skill ratio** is (skill level − 1) / (exam level − 1),
from 0 (skill level 1.0) to 1 (skill level at the target or above).

The trainee has **luck** for the whole exam: a random value from -`AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT` to +`AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT` (default 10 %),
chosen when the exam room and the committee are reserved, and added to the skill ratio (the result is limited to 0 - 1).
A trainee with the skill level at the target or above has no bad luck, the skill ratio stays 1.
The luck is kept with saved game, an exam started again after an interruption has new luck.

After each exam question every committee member (chief, consultant and pedestrians) gives the trainee `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS` × skill ratio (with luck) points,
randomly rounded down or up (e.g. 3.4 gives 3 points with 60 % chance and 4 points with 40 % chance), so the expected exam result is the skill ratio with luck
(see [Miscellaneous tweakables](tweakables-miscellaneous.md)). Breaks give no points.

The skill level needed for the result with default percentages and neutral luck:

| Exam level | Passed (75 %) | *magna cum laude* (85 %) | *summa cum laude* (95 %) |
| :-- | :-- | :-- | :-- |
| 2 | 1.75 | 1.85 | 1.95 |
| 3 | 2.50 | 2.70 | 2.90 |
| 4 | 3.25 | 3.55 | 3.85 |
| 5 | 4.00 | 4.40 | 4.80 |

The skill level needed for the chance to pass with default percentages and luck 10 % (approximately, without rounding of points):

| Exam level | 0 % | 25 % | 50 % | 75 % | 100 % |
| :-- | :-- | :-- | :-- | :-- | :-- |
| 2 | 1.65 | 1.70 | 1.75 | 1.80 | 1.85 |
| 3 | 2.30 | 2.40 | 2.50 | 2.60 | 2.70 |
| 4 | 2.95 | 3.10 | 3.25 | 3.40 | 3.55 |
| 5 | 3.60 | 3.80 | 4.00 | 4.20 | 4.40 |

The maximum points of the exam are exam questions × 4 committee members × `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS`,
with default values 20 × 4 × 5 = 400 points for first specialization and 40 × 4 × 5 = 800 points for second specialization.

When the exam ends, the result is given by the gained points as percentage of the maximum points:

| Result | Points |
| :-- | :-- |
| *summa cum laude* | at least `AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT` (default 95 %) |
| *magna cum laude* | at least `AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT` (default 85 %) |
| passed | at least `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT` (default 75 %) |
| failed | less than `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT` |

The result is written to the game log. The passed exam (*passed*, *magna cum laude* or *summa cum laude*) applies the level up,
see [Level up after exam](#level-up-after-exam). The *cum laude* results give a satisfaction bonus with the exam level.
The first employee who passes the exam for each exam level brings the hospital a reward from insurance company *TraineeCare*, see [Insurance company](tweakables-miscellaneous.md#insurance-company).
When the exam is interrupted, the points are lost, the exam starts again from the first question.

## Interruption
Before the exam room and the committee are reserved, the exam is interrupted when the trainee goes home (end of shift, fired, department closed)
or goes to fulfill needs (only while waiting at workplace). The exam stays pending.

From the moment the trainee and the committee go to the exam room, they do not go home at the end of shift, they stay until the exam ends
(then the trainee, the chief and the consultant go home, if their shift is over). Employees of the next shift using the same desks do not wait for them, they start working at once. The exam is interrupted only by firing or closing *Training department*:
- **fired trainee** or **closed Training department**: the committee is released (chief and consultant return to work, pedestrians walk back), the trainee goes home,
- **fired committee chief or consultant**: the committee, the exam room and the chairs are released, the fired employee goes home,
  the trainee returns to his/her workplace and waits for a free exam room and the whole committee again (see [Waiting at workplace](#waiting-at-workplace)).

When the committee is released, the exam stays pending.

## Notifications
The trainee exam has its own notifications, their level (popup, log, none) and color can be changed in game options, *Messages*:

| Notification | When | Default |
| :-- | :-- | :-- |
| *Ready for exam* (`AGC_NOTIF_TRAINEE_EXAM_READY`) | the employee has enough experience for the next exam level, the exam is pending (taken in the next shift) | log |
| *Exam started* (`AGC_NOTIF_TRAINEE_EXAM_STARTED`) | the exam room and the committee are reserved, the trainee and the committee go to the exam room | popup |
| *Exam finished* (`AGC_NOTIF_TRAINEE_EXAM_FINISHED`) | the exam ends with a result (*failed*, *passed*, *magna cum laude*, *summa cum laude*) and rating | popup |

After a failed exam, *Ready for exam* is shown again when the exam is pending again (after 7 days). When the exam is interrupted after the committee was reserved
(see [Interruption](#interruption)), *Exam started* is shown again with the next start.

## Status
| Character | Status |
| :-- | :-- |
| trainee | *Exam: going to workplace*, *Exam: waiting for exam*, *Exam: going to exam room*, *Exam: waiting for committee*, *Exam: listening to chairman's speech*, *Exam: listening to consultant's speech*, *Exam: question \<question\>/\<questions\>, rating \<rating\>* (exam question), *Exam: break after question \<question\>/\<questions\>, rating \<rating\>* and the same with *, fulfilling needs* (break) |
| chief, consultant | *Reserved for trainee exam - \<trainee name\>* (held or waiting chief, marked consultant idle at desk), *Exam committee: going to exam room*, *Exam committee: giving speech* (speaker), *Exam committee: listening to chairman's speech*, *Exam committee: listening to consultant's speech*, *Exam committee: examining trainee* (exam question), *Exam committee: break*, *Exam committee: break, fulfilling needs* (break) |

The trainee's rating is the gained exam points in percent of the maximum points of finished exam questions (see [Evaluation](#evaluation)), *-* before the first question is finished.

## Saved game
The pending and scheduled exam, the committee marks of chiefs and consultants, the exam state (including count of finished exam questions, gained exam points, luck and trainee's use of a viewer), the reserved exam room and the committee are kept with saved game.
Working on computer is not kept, after loading the game committee members start working on computer again randomly.
A chief in training waiting for the exam is not kept, after loading the game he/she takes one more training session and then waits again.
