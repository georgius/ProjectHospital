# Miscellaneous tweakables
The tweakable `AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT` is described in [Non-linear skill leveling](non-linear-skill-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL | int | 3 | 1 | 5 | The maximum level (virtual levels included), which employees (doctors, nurses, lab specialists, janitors) can reach while working in clinic rooms of any department (janitors in all departments, except janitor admin room). Employees above it are not demoted. It is applied if option **[AGC] Limit clinic employees level** is turned on. See [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit). |
| AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of exam committee chairman's speech at the start of trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_CONSULTANT_SPEECH_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of consultant's speech (a consultant of *Training department* of trainee's staff type or the pedestrian replacing him/her) after chairman's speech in trainee exam. See [Trainee exam](trainee-exam.md#speeches). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | int | 10 | 1 | 60 | The duration in game minutes of one question of trainee exam. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_2_QUESTIONS | int | 20 | 1 | | The count of questions of trainee exam to exam level 2 (default 3 hours 20 minutes of questions). See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_3_QUESTIONS | int | 30 | 1 | | The count of questions of trainee exam to exam level 3 (default 5 hours of questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_4_QUESTIONS | int | 40 | 1 | | The count of questions of trainee exam to exam level 4 (default 6 hours 40 minutes of questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_LEVEL_5_QUESTIONS | int | 50 | 1 | | The count of questions of trainee exam to exam level 5 (default 8 hours 20 minutes of questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS | int | 5 | 1 | | The count of trainee exam questions between breaks, in break the trainee and the committee can fulfill their needs. See [Trainee exam](trainee-exam.md). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_CHANCE_PERCENT | int | 10 | 0 | 100 | The chance in percent, that the sitting trainee goes to a viewer during exam question, checked every 4 real seconds. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | int | 2 | 1 | AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | The minimum duration in game minutes of using a viewer by the trainee during exam question. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MAXIMUM | int | 5 | AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_MINUTES_MINIMUM | AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES | The maximum duration in game minutes of using a viewer by the trainee during exam question. See [Trainee exam](trainee-exam.md#exam-questions). |
| AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS | int | 5 | 1 | | The maximum points given to the trainee by each of 4 exam committee members after each exam question, each member gives this value × trainee's skill ratio with luck, randomly rounded (see [Evaluation](trainee-exam.md#evaluation)). See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_LUCK_PERCENT | int | 10 | 0 | 100 | The maximum luck of the trainee in percent, random from -value to +value for the whole trainee exam, added to trainee's skill ratio, 0 = no luck. It has no effect on a trainee with the tested skill at the target level or above. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_MINIMUM_PASS_PROBABILITY_PERCENT | int | 25 | 0 | 100 | The minimum probability in percent to pass trainee exam, calculated from the level of the tested skill, the exam is not planned until it is reached, 0 = always planned. See [Trainee exam](trainee-exam.md#minimum-probability-to-pass). |
| AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT | int | 75 | 1 | 100 | The percentage of maximum exam points required to pass trainee exam. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT | int | 85 | AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT | 100 | The percentage of maximum exam points required to pass trainee exam *magna cum laude*. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT | int | 95 | AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT | 100 | The percentage of maximum exam points required to pass trainee exam *summa cum laude*. See [Trainee exam](trainee-exam.md#evaluation). |
| AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING | int | 20 | 1 | 720 | The game minutes, which an employee in Consultant room is idle at the desk before going to one training session in the Trainee room. See [Training](#training). |
| AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT | int | 40 | 0 | 100 | The chance in percent that an idle employee in Consultant room, doctor in On-call room, nurse in Nurses station or lab specialist in On-call room of *Radiology* or *Medical laboratories* starts reading a book when he/she changes idle activity, 0 = never. See [Reading and printing](#reading-and-printing). |
| AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT | int | 20 | 0 | 100 - AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT | The chance in percent that an idle employee in Consultant room, doctor in On-call room, nurse in Nurses station or lab specialist in On-call room of *Radiology* or *Medical laboratories* prepares and prints documents when he/she changes idle activity, 0 = never. |
| AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM | int | 10 | 1 | 60 | The minimum duration in game minutes of reading a book in Consultant room, On-call room or Nurses station, also of [resting of an idle employee](tweakables-doctors.md#idle-doctors-in-on-call-rooms) in On-call room or Nurses station. |
| AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM | int | 20 | AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM | 60 | The maximum duration in game minutes of reading a book in Consultant room, On-call room or Nurses station, also of [resting of an idle employee](tweakables-doctors.md#idle-doctors-in-on-call-rooms) in On-call room or Nurses station. |
| AGC_TWEAKABLE_CONSULTANT_READING_SKILL_POINTS | int | 3 | 0 | | The skill points (divided among skills as after a training session) and the same experience points for one finished reading in Consultant room, On-call room or Nurses station, 0 = no points. |
| AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS | int | 50 | 0 | | The skill points of Consultant specialization (and the same experience points) the consultant gets for one finished trainee consultation, 0 = no points. See [Consultation](#consultation). |
| AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_1_RATIO | float | 0.33 | 0 | 1 | The ratio of `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` the consultant with exam level 1 gets (exam levels 4 and 5 get full points). See [Consultation](#consultation). |
| AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_2_RATIO | float | 0.5 | 0 | 1 | The ratio of `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` the consultant with exam level 2 gets. |
| AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_3_RATIO | float | 0.66 | 0 | 1 | The ratio of `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` the consultant with exam level 3 gets. |
| AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM | int | 10 | 1 | 60 | The minimum duration in game minutes of one activity in a training session (also in vanilla paid training), 60 = one activity in the whole session. See [Activities](#activities). |
| AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM | int | 20 | AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM | 60 | The maximum duration in game minutes of one activity in a training session. See [Activities](#activities). |
| AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT | int | 70 | 0 | 100 | The percentage of training points, which are added to the skill tested in the next trainee exam, when no trained skill is selected. The rest is divided equally among other skills. See [Training](#training). |
| AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS | int | 10 | 1 | | The base value of skill points for trainees in *Training department*, added after each training session. See [Training](#training). |

## Vanilla tweakables
The mod changes these vanilla tweakables:

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| TWEAKABLE_MAX_INSURANCE_COMPANIES | int | 99 (vanilla 3) | | | The maximum count of insurance companies the hospital can have contract with. Not validated by mod. |

## Training
Employees of *Training department* work in the **Trainee room** (prefab *Trainee room*, one room in the department), one room for doctors, nurses, lab specialists and janitors.
The room is also the classroom of the department (it replaces the vanilla *Classroom*): its employees study only here (beamer chairs, bookcase, computer, and for doctors, nurses and lab specialists also X-ray, radiology and pathology viewers: one more activity with the same chance as the vanilla ones, not twice in a row, the viewers of the same type are turned on while used); when studying on a computer, the employee uses only the computer at his/her own desk, and computers at desks of other employees are never used for studying; a desk computer is turned on only while its employee studies on it; when no place is free, they wait at their desk and try again later.
All other employees (outside the Trainee room and the Consultant room) have vanilla paid training in the classroom of *Administrative department*; when it does not exist or has no free place, they are trained in the Trainee room (only on a free computer or chair, which is not a work desk of a trainee) for the same price and time.
Every desk (computer) can be used by any of them, by one employee in each shift. In logistics view:
- right click on an empty desk switches the staff type of the desk (doctor, nurse, lab specialist, janitor), hiring at the desk offers candidates of this type,
  an occupied desk shows the type of its owner (the switched type is not kept in saved game, after loading an empty desk shows doctor or the type of the other shift's owner),
- an employee can be assigned or hired to a desk also when somebody else is just studying on its computer; he/she waits in the common room until the training session ends,
- the assign button (three dots) of a desk lists employees of the department of the staff type shown on the desk in the shift,
- an employee selected for a workspace can be placed at any desk of the room.

The room has no required staff, it does not show missing staff without a lab specialist.

The department can also have a **Consultant room** (prefab *Consultant room*, one room in the department, required equipment: computer, printer, office desk, office chair, bookcase, sofa).
Doctors, nurses, lab specialists and janitors employed there work at their desks (when idle, they relax at the computer, sit, hold a phone, type, [read books and print documents](#reading-and-printing); janitors neither clean nor manage janitors; an idle janitor at the desk shows status *Idle*, not vanilla *Managing janitors*).
When an employee in the consultant room is idle at the desk for `AGC_TWEAKABLE_CONSULTANT_IDLE_MINUTES_BEFORE_TRAINING` game minutes, he/she goes to one training session in the Trainee room (only on a free computer or chair, which is not a work desk of a trainee) and then returns to the desk.
No trained skill is selected for this session, so the points are divided among skills (see [Training](#training)), mostly to the skill tested in the next trainee exam (the Consultant specialization, when the employee has it); an employee with all skills on maximum level does not go.
The session is free and it is evaluated the same way as training of trainees (see [Training](#training)), except that a pending trainee exam is taken at the desk.
The player can also send the employee to one such session by the training icon of a skill in the character panel: it is free, the balance of the hospital does not matter, only a free place in the Trainee room is needed (no classroom of *Administrative department*); when more skills are selected, one of them is chosen randomly and the selection is cleared after the session.
When there is no free place in the Trainee room, the employee stays at the desk and tries again after the next idle time (no notification).
An employee of the consultant room is the **consultant in exam committees** of trainees of the same staff type (see [Trainee exam](trainee-exam.md#committee)): while marked for the committee of a scheduled exam, he/she does not go to training nor to consultations and waits at the desk.
They have no roles, their supervisor is always the chief doctor of *Training department*, also for janitors (never the janitor manager) and lab specialists (never the chief of *Emergency*). Janitors in the consultant room are not managed by the janitor manager, so no rooms to clean can be selected for them.
Desks are switched and assigned in logistics view the same way as in the Trainee room, and the room does not show missing staff either.
Anyone can work in the consultant room, no specialization is required.

Doctors of *Training department* (trainees, consultants, chief) have no patients, so the character panel shows *None* in *Last 20 patients* and *Previous day*, the same as for nurses, lab specialists and janitors.

The prestige of *Training department* depends on the satisfaction of its staff only (the same as in *Radiology*) and counts in the hospital prestige.

### Reading and printing
An idle employee in the Consultant room (doctor, nurse, lab specialist, janitor) uses also other equipment of the room. After 5 game minutes at the desk, and then at every change of idle activity, he/she can start:
- **reading** (chance `AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT`): takes a book from a free bookcase (a bookshelf only when no bookcase is free) and reads it on a free sofa in the room, or at own desk when no sofa is free,
  for a random time between `AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM` and `AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM`; a finished reading gives `AGC_TWEAKABLE_CONSULTANT_READING_SKILL_POINTS` skill points,
  divided among skills as after a training session (see [Training](#training)), and the same experience points,
- **printing** (chance `AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT`): works on documents at own computer for 2 - 5 game minutes, takes them from a free printer in the room and returns to the desk (no points).

Reading and printing belong to the idle time before own training session, but the session starts only after they are finished.
The employee can be called to a consultation at any time. Reading and printing are ended early (without points) also by employee's needs, end of shift, trainee exam (own or as committee member) and training selected by the player.
The status is *Reading a book* or *Preparing and printing documents*. A running activity continues after loading a saved game (the time of reading is chosen again, the time already read counts; writing of documents before printing is lost).

Idle lab specialists in the On-call rooms of *Radiology* and *Medical laboratories* read and print in the same way, with the same tweakables, and also rest on a sofa, see [Reading, printing and resting in on-call rooms](tweakables-lab-specialists.md#reading-printing-and-resting-in-on-call-rooms).
Idle doctors in *On-call rooms* and nurses in *Nurses stations* do the same and also rest on a sofa, see [Idle doctors in on-call rooms](tweakables-doctors.md#idle-doctors-in-on-call-rooms).

### Insurance company
Insurance company **TraineeCare** rewards building of *Training department* and passed trainee exams. It sends no patients and has no requirements, the contract can be signed at any time.
The objectives are completed one after another, only with signed contract (rooms built and exams passed before signing count too):

| Objective | Reward |
| :-- | :-- |
| 1 working Trainee room | $15000 |
| 1 working Exam room | $15000 |
| 1 working Consultant room | $10000 |
| 2 working Exam rooms | $10000 |
| First employee passed the exam for exam level 2 | $5000 |
| First employee passed the exam for exam level 3 | $10000 |
| First employee passed the exam for exam level 4 | $30000 |
| First employee passed the exam for exam level 5 | $120000 |

A room is working when it has all required equipment, is accessible and its department is not closed, no staff is needed.
The exam can be passed by any employee (doctor, nurse, lab specialist, janitor) with any result except *failed*, see [Trainee exam](trainee-exam.md#evaluation). Levels gained without exam (hired with the level, or no open *Training department*) do not count.
An exam passed while a previous objective is not completed yet is remembered, its reward is paid when the previous objectives are completed.
The company is defined in `Database\ModInsuranceCompanies.xml`.

### Consultation
Once per shift (so once per day) a trainee in a training workspace has a **consultation** with a consultant of the same staff type
(doctor with doctor, nurse with nurse, lab specialist with lab specialist, janitor with janitor) instead of one training session (procedure `AGC_TRAINEE_CONSULTATION`):
- before each training session the trainee checks whether he/she has not had a consultation in this shift yet, has no scheduled trainee exam,
  a consultant is free and an exam room of *Training department* is free (see [Trainee exam](trainee-exam.md#exam-room), the consultation needs only 2 free office chairs);
  otherwise the trainee goes to the training session and checks again before the next one,
- a free consultant works in the Consultant room in the same shift as the trainee, is idle at the desk (no patient, no procedure, not walking, not reserved), without critical need,
  not in training, without own pending or scheduled exam and not needed in an exam committee; with more free consultants the one with the highest level is chosen,
- when no consultant is idle, a consultant in his/her own training session in the Trainee room (see above) is called (the same conditions, the highest level is chosen):
  the session is cancelled and the studied part is evaluated as a training session (see below) with the points multiplied by the studied part
  (time spent in all studying activities of the session / session time, nothing while still going to the first one), then the consultant goes to the consultation; after it the consultant returns to the desk,
- before going to the exam room the consultant prints materials on a free printer in the Consultant room (skipped when no printer is free or accessible), the trainee waits in the exam room meanwhile,
- the consultant takes the chair at the table with a printer, the trainee the chair at a table mess (the same as committee chairman and trainee in the exam),
- the consultation takes one training session (1 game hour) from the moment both sit: the consultant explains and the trainee asks (bubbles), the consultant turns on all beamer screens in the room,
  the computer at the consultant's chair is turned on and the consultant works on it from time to time, and the trainee uses X-ray, radiology and pathology viewers in the room
  the same way as in the [trainee exam](trainee-exam.md#exam-questions) (`AGC_TWEAKABLE_TRAINEE_EXAM_VIEWER_*` tweakables); a **janitor** consultation uses only the beamer (no computer, no viewers),
- after the consultation the trainee gets the satisfaction modifier *had consultation with consultant* (`AGC_SAT_MOD_TRAINEE_CONSULTATION`, +3, can be changed in `ModSatisfactionModifiers.xml`),
  which lasts until the start of the trainee's next shift (vanilla reset of satisfaction modifiers), the consultant returns to the desk and the trainee continues with training,
- after the consultation the consultant gets `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` skill points to his/her Consultant specialization
  (when he/she has it and it is not on maximum level, see [Non-linear skill leveling](non-linear-skill-leveling.md), *Fast learner* / *Slow learner* apply)
  and the same experience points to employee level (see [Non-linear employee leveling](non-linear-employee-leveling.md), multiplied by `LEVELING_RATE_PERCENT`, limited by the next exam level);
  the points depend on the consultant's exam level (see [Trainee exam](trainee-exam.md#level-up-after-exam)), with default values 50 points:

  | Consultant's exam level | Points | Default |
  | :-- | :-- | --: |
  | 1 | `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` × `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_1_RATIO`, rounded | 17 |
  | 2 | `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` × `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_2_RATIO`, rounded | 25 |
  | 3 | `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` × `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_LEVEL_3_RATIO`, rounded | 33 |
  | 4, 5 | `AGC_TWEAKABLE_CONSULTATION_CONSULTANT_SKILL_POINTS` | 50 |

- after the consultation the trainee gets the consultant's points (above, after the level ratio) multiplied by (1 + consultant's Consultant specialization in percent / 100),
  the percent as shown in the skill panel (skill level 1.0 = 0 %, 5.0 = 100 %, a consultant without the specialization counts as 0 %), so the trainee gets 1× to 2× the consultant's points, rounded;
  the points are added to skills the same way as after a training session (see below, *Fast learner* / *Slow learner* apply, a skill on maximum level is removed from training)
  and the same experience points to employee level (limited by the next exam level); a trainee without a trained skill gets only the experience points,
  e.g. consultant with exam level 4 (50 points) and Consultant specialization 60 % gives the trainee 80 points,
- the consultation is interrupted (without bonus) when the trainee or the consultant is fired or *Training department* is closed; the end of shift does not interrupt it,
- equipment in the room is turned off at the end, the same way as after the exam,
- status: trainee *Consultation: going to exam room*, *Consultation: waiting for consultant - \<consultant\>*, *Consultation - \<consultant\>*; consultant *Consultation: printing materials*, *Consultation: going to exam room*, *Consulting trainee - \<trainee\>*,
- the consultation is kept with saved game.

When a trainee exam has its committee ready but all exam rooms are used and one of them by a consultation, the exam is not rescheduled, it waits for the room (at most one training session).

Doctors, nurses, lab specialists and janitors can select the specialization **Consultant** as their first specialization in the character panel, the same way as vanilla specializations
(it is offered in addition to vanilla ones, it is never assigned randomly when an employee gets the first specialization):
SKILL_DOC_SPEC_CONSULTANT, SKILL_NURSE_SPEC_CONSULTANT, SKILL_LAB_SPECIALIST_SPEC_CONSULTANT or SKILL_JANITOR_SPEC_CONSULTANT (extra leveling percent 0).
As with vanilla specializations, the level of the previous specialization is remembered and restored when it is selected again.
A doctor with Consultant specialization gets a random second specialization of *Emergency* department when leveling up (Consultant has no second specializations).

The training icons of skills in the character panel of an employee in training workspace only select which skills are trained: it is free, the balance of the hospital and free places in the Trainee room do not matter.
More skills can be selected, a click on a selected skill removes it. The selection is kept for next sessions. No skill has to be selected, then the points are divided among skills (see below).

When a training session of an employee in training workspace or Consultant room of *Training department* finishes:
1. the skill points are `AGC_TWEAKABLE_TRAINING_HOUR_SKILL_POINTS` multiplied by random value between 0 and 3,
2. if the employee has a supervisor (other than the employee itself), the points are multiplied by random value between 0 and supervisor's skill level
   (SKILL_DOC_QUALIF_GENERAL_MEDICINE for chief doctor, DLC_SKILL_JANITOR_SPEC_MANAGER for janitor manager),
3. the points are added to skills (see [Non-linear skill leveling](non-linear-skill-leveling.md)):
   - when the player selected a trained skill, it gets all points (with more selected skills one of them chosen randomly),
   - when no skill is selected, the skill tested in the next trainee exam (see [Evaluation](trainee-exam.md#evaluation)) gets `AGC_TWEAKABLE_TRAINING_EXAM_SKILL_PERCENT` percent of points
     and the rest is divided equally among other qualifications and specializations; a skill on maximum level gets nothing, its part goes to the remaining skills.
     An employee without next exam level (maximum level) has the points divided equally among all skills,
4. all points are also added as experience points to employee's level (see [Non-linear employee leveling](non-linear-employee-leveling.md)),
5. if a trained skill reaches maximum level (5.0), it is removed from training and the player is notified,
6. if the employee has enough points for the next exam level (real or virtual level) and enough [probability to pass](trainee-exam.md#minimum-probability-to-pass), the employee takes a trainee exam before the next training session,
   the level or the specialization is applied after passing the exam, see [Trainee exam](trainee-exam.md#level-up-after-exam).

With default value, the trainee gets on average 15 skill points per session without supervisor, and about 37 skill points per session with supervisor with skill level 5.

### Activities
A training session takes 1 game hour of studying (as in vanilla), but the employee does not spend it with one activity. After a random time between `AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MINIMUM` and `AGC_TWEAKABLE_TRAINING_ACTIVITY_MINUTES_MAXIMUM` game minutes
he/she changes to another one (beamer, book, computer, viewer), e.g. 15 minutes computer, 12 minutes book, 18 minutes beamer and 15 minutes X-ray viewer:
- the same activity is not chosen twice in a row when a place for another one is free,
- when no place for another activity is free, the employee continues with the current one and tries it again after the next random time,
- the last activity takes the whole remaining time, when it is not longer than the maximum; no activity is planned shorter than the minimum, except the rest of the session when both values are close to each other,
- walking between activities is not counted in the hour, so the session takes a little longer; points, price and count of hours do not change.

It applies to trainees, consultants and also to vanilla paid training. A trainee consultation is not affected.
