# Trainee exam
An employee in *Training department* takes a trainee exam after gaining a new level (real or virtual, see [Non-linear employee leveling](non-linear-employee-leveling.md)) in a training session (see [Training](tweakables-miscellaneous.md#training)).
The exam is procedure `AGC_TRAINEE_EXAM` taken in an exam room of *Training department* before an exam committee of 4 members.

After the trainee and the committee sit in the exam room, the exam starts with [speeches](#speeches) of the chairman and the chief of *Training department*, followed by [exam questions](#exam-questions).
The trainee and the committee stay in the exam room until the exam ends (also after the end of shift, see [Interruption](#interruption)).

## Pending exam
The employee has at most one pending exam, also when gaining more levels at once.
The pending exam is shown in employee's satisfaction tooltip as *waiting for trainee exam* (no effect on satisfaction) and it is kept with saved game.

The trainee takes the pending exam before the next training session, also when the exam was interrupted (see [Interruption](#interruption)).

## Waiting at workplace
The trainee returns to his/her workplace and waits there until a free exam room and the whole committee are available.
While waiting, the trainee:
- goes home at the end of shift,
- checks needs every 10 game minutes and goes to fulfill them (see [Needs fulfilling](needs-fulfilling.md)),
- checks the exam room and the committee every game minute.

The exam room and the committee are reserved at once, only when both are available. Then the trainee and all committee members go to the exam room and each of them takes a chair.

## Exam room
The exam room is a valid room of *Training department* with `exam_workspace` tag (*Exam room*). The room is free when:
- it is not reserved by another exam,
- it has at least 5 free office chairs (trainee and 4 committee members).

The room and the chairs are released when the exam ends or is interrupted (see [Interruption](#interruption)).

Seating:
- the **committee chairman** (the chief of the department of trainee's specialization, or the pedestrian replacing him/her) takes the chair at the table with a computer and a printer (the free chair closest to a computer and a printer in the room),
- the **trainee** takes the free chair closest to a *table mess* decoration (`OBJECT_DLC_TABLE_MESS`); with more table messes one of them is chosen randomly, without any table mess the trainee takes a random free chair,
- the **chief of Training department** (or the pedestrian replacing him/her) takes the free chair closest to another table mess, chosen the same way (a random free chair when no other table mess is left),
- pedestrians replace missing chiefs in order: the chairman first, then the chief of Training department,
- other committee members take the free chair closest to where they are when the exam is reserved,
- when a participant sits on a chair with a computer, the computer is turned on,
- when the exam is interrupted, all switchable equipment in the exam room not used by anybody is turned off: objects with a non-automatic light (computers, laptops, TVs, X-ray viewers, table lamps) and beamer screens,
- if the room has no computer or no printer, the chairman also takes the closest free chair.

## Committee
The committee consists of:
1. the chief of *Training department*, if the chief is not the trainee,
2. the chief of the department of trainee's specialization (second specialization preferred): the department, which has the specialization as first, second or surgery doctor specialization,
3. pedestrians up to 4 members.

A chief of the opposite shift than the trainee is replaced by a pedestrian.
A chief of the same shift must be available, otherwise the trainee waits:
- **chief in training** finishes the current training session and then waits for the exam at his/her workplace instead of starting the next session.
  Like the trainee, the waiting chief checks needs every 10 game minutes; when a need has to be fulfilled, the chief stops waiting, fulfills the need, returns to workplace and waits again,
- **other chief** is held for the exam as soon as he/she is free (idle, filing reports or having free time without any procedure, not reserved by patient).
  Filing reports is interrupted, remaining reports are filed later. The held chief does not take new patients until the exam starts.
  The held chief waits at his/her workplace. Every 10 game minutes the chief checks needs (the same way as an idle doctor);
  when a need has to be fulfilled, the hold is released, the chief fulfills the need and is held again as soon as he/she is free.

A waiting or held chief is released, when no trainee with pending exam in the same shift needs him/her anymore, or when his/her shift is over.
While waiting or held, the chief does not fulfill needs.

The pedestrians can be waiting off map or walking on the street, pedestrians going to pharmacy or in another committee are not used.
Committee pedestrians can enter staff only areas, after the exam they walk back.

## Speeches
The exam starts with two speeches (see [Miscellaneous tweakables](tweakables-miscellaneous.md)):
1. the speech of the committee chairman (chief of the department of trainee's specialization or the pedestrian replacing him/her), it takes `AGC_TWEAKABLE_TRAINEE_EXAM_COMMITTEE_CHIEF_SPEECH_MINUTES` game minutes,
2. the speech of the chief of *Training department* (or the pedestrian replacing him/her), it takes `AGC_TWEAKABLE_TRAINEE_EXAM_TRAINING_CHIEF_SPEECH_MINUTES` game minutes.

During a speech:
- the speaker talks (*answer* and occasionally *exclamation* bubbles),
- the listeners react from time to time: the trainee is nervous (*sweating* bubble), other committee members agree (*neutral* or *thumb up* bubble).

Without the speaker (no committee member left) the speech is silent, it still takes the same time.

## Exam questions
After the speeches the committee examines the trainee by questions, each question takes `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes (see [Miscellaneous tweakables](tweakables-miscellaneous.md)):
- the trainee with second specialization takes `AGC_TWEAKABLE_TRAINEE_EXAM_SECOND_SPECIALIZATION_QUESTIONS` questions,
- other trainees take `AGC_TWEAKABLE_TRAINEE_EXAM_FIRST_SPECIALIZATION_QUESTIONS` questions.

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
  then they are turned off and the trainee returns to his/her chair.

When a break starts or the exam ends or is interrupted while the trainee uses a viewer, the viewer is turned off
(at break the trainee returns to his/her chair).

After each `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTIONS_BETWEEN_BREAKS` continuous exam questions one break follows (not after the last exam question).
The break takes at least `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes and it is not counted as exam question.
During the break nobody talks or works on computer. The trainee and committee chiefs fulfill their needs (see [Needs fulfilling](needs-fulfilling.md)):
- every 4 real seconds each of them checks needs, a need over `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD` is fulfilled,
  when its procedure is available: bladder (WC) and hunger (food); rest has no procedure, the break itself is the rest,
- rooms of *Training department* (where the exam room is) are preferred for both bladder and hunger, rooms of their own departments can be far away,
- after fulfilling the need he/she returns to his/her chair in the exam room; when the need could not be fulfilled (e.g. the food was taken by another participant),
  he/she tries again at the next check,
- needs are checked for at most 2 × `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_MINUTES` game minutes of the break, so a failing need procedure cannot hold the exam forever,
- the others (also committee pedestrians, they have no needs) stay seated in the exam room.

The break ends, when its time is over and everybody sits on his/her chair again (the break is longer, when somebody still fulfills a need).
Before the break ends, needs are checked once more, so nobody returns to the exam with an unfulfilled need, when it can be fulfilled.
When the break ends, the rest need of the trainee and committee chiefs is reduced by `AGC_TWEAKABLE_NEED_REST_OTHER` (see [Needs tweakables](tweakables-needs.md)).

From going to the exam room until the end of the exam the trainee and the committee fulfill needs only in breaks.

When all questions are finished, the exam ends: the exam is not pending anymore, the committee is released (chiefs return to work, pedestrians walk back)
and the trainee continues with the next training session (or goes home or fulfills needs). The exam is evaluated, see [Evaluation](#evaluation).

## Evaluation
After each exam question every committee member (chiefs and pedestrians) gives the trainee random points from 0 to `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS`
(see [Miscellaneous tweakables](tweakables-miscellaneous.md)). Breaks give no points.

The maximum points of the exam are exam questions × 4 committee members × `AGC_TWEAKABLE_TRAINEE_EXAM_QUESTION_POINTS`,
with default values 20 × 4 × 5 = 400 points for first specialization and 40 × 4 × 5 = 800 points for second specialization.

When the exam ends, the result is given by the gained points as percentage of the maximum points:

| Result | Points |
| :-- | :-- |
| *summa cum laude* | at least `AGC_TWEAKABLE_TRAINEE_EXAM_SUMMA_CUM_LAUDE_PERCENT` (default 95 %) |
| *magna cum laude* | at least `AGC_TWEAKABLE_TRAINEE_EXAM_MAGNA_CUM_LAUDE_PERCENT` (default 85 %) |
| passed | at least `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT` (default 75 %) |
| failed | less than `AGC_TWEAKABLE_TRAINEE_EXAM_PASS_PERCENT` |

The result is only written to the game log yet, it has no effect in the game.
When the exam is interrupted, the points are lost, the exam starts again from the first question.

## Interruption
Before the exam room and the committee are reserved, the exam is interrupted when the trainee goes home (end of shift, fired, department closed)
or goes to fulfill needs (only while waiting at workplace). The exam stays pending.

From the moment the trainee and the committee go to the exam room, they do not go home at the end of shift, they stay until the exam ends
(then the trainee and the chiefs go home, if their shift is over). The exam is interrupted only by firing or closing *Training department*:
- **fired trainee** or **closed Training department**: the committee is released (chiefs return to work, pedestrians walk back), the trainee goes home,
- **fired committee chief**: the committee, the exam room and the chairs are released, the fired chief goes home,
  the trainee returns to his/her workplace and waits for a free exam room and the whole committee again (see [Waiting at workplace](#waiting-at-workplace)).

When the committee is released, the exam stays pending.

## Status
| Character | Status |
| :-- | :-- |
| trainee | *Trainee exam: going to workplace*, *Trainee exam: waiting for exam*, *Trainee exam: going to exam room*, *Trainee exam: waiting for committee*, *Trainee exam: listening to chairman's speech*, *Trainee exam: listening to training department chief's speech*, *Exam: question \<question\>/\<questions\>, rating \<rating\>* (exam question), *Exam: break after question \<question\>/\<questions\>, rating \<rating\>* and the same with *, fulfilling needs* (break) |
| chief | *Reserved for trainee exam: \<trainee name\>* (held or waiting chief), *Exam committee: going to exam room*, *Exam committee: giving speech* (speaker), *Exam committee: listening to chairman's speech*, *Exam committee: listening to training department chief's speech*, *Exam committee: examining trainee* (exam question), *Exam committee: break*, *Exam committee: break, fulfilling needs* (break) |

The trainee's rating is the gained exam points in percent of the maximum points of finished exam questions (see [Evaluation](#evaluation)), *-* before the first question is finished.

## Saved game
The pending exam, the exam state (including count of finished exam questions, gained exam points and trainee's use of a viewer), the reserved exam room and the committee are kept with saved game.
Working on computer is not kept, after loading the game committee members start working on computer again randomly.
A chief in training waiting for the exam is not kept, after loading the game he/she takes one more training session and then waits again.
