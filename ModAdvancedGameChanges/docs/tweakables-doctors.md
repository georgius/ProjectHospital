# Doctors' tweakables
The points needed for doctors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The level limit of clinic employees (`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL`) is described in [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES | int | 5 | 1 | | The base time in game minutes for doctor to file a report. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to doctor's main qualification skill after filing a report. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT | int | 30 | 0 | 100 - AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT - AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT | The chance in percent that an idle doctor in On-call room, or lab specialist in On-call room of *Radiology* or *Medical laboratories*, or nurse in Nurses station, rests on a sofa when he/she changes idle activity, 0 = never. See [Idle doctors in on-call rooms](#idle-doctors-in-on-call-rooms). |
| AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA | float | 5 | 0 | 100 | The reduction of rest need after resting of an idle doctor, lab specialist or nurse on a sofa in On-call room or Nurses station without TV. |
| AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV | float | 10 | AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA | 100 | The reduction of rest need after resting of an idle doctor, lab specialist or nurse on a sofa in On-call room or Nurses station with TV. |

## Doctors in on-call rooms
Hospitalization is not finished in the mod yet. For now, doctors assigned to *On-call room* of any department only do the [rounds](#doctors-rounds). Otherwise they come to work, sit at their desk or [use other equipment of the room](#idle-doctors-in-on-call-rooms), fulfill their needs and go home.
They do not examine or treat hospitalized patients, do not operate and do not come to collapsed patients. Work already in progress in a saved game is finished.
Training selected by the player and [trainee exams](trainee-exam.md) (own exam, chief doctor in the committee) still work. The same applies to [nurses in nurse stations](tweakables-nurses.md#nurses-in-nurse-stations), who only admit hospitalized patients, bring them food and check supplies.

Consequences:
- hospitalized patients are not examined or treated. In the observation room they are transferred to another hospital after the [maximum time](tweakables-patients.md#observation-room),
- patients brought by ambulance stay where the ambulance left them, no nurse moves them to a bed,
- patients do not collapse, because no nurse is free for the rescue.

### Doctor of hospitalized patient
Each hospitalized patient (observation, regular ward, HDU, ICU, trauma center) has an assigned doctor from the patient's department. The doctor must:
- have a desk in *On-call room*,
- have the *Diagnostics / observation* role (*Surgery / trauma* for a new patient in the trauma center, as in the vanilla game),
- be in the current shift, not fired, not in training or selected for it, and not in a [trainee exam](trainee-exam.md) (own exam or committee).

The doctor with the lowest number of hospitalized patients is assigned. When there are more, the one with the lowest employee level (doctors of level 1 are included, vanilla requires level 2), then the one with the lowest experience in this level, then a random one.

When the assigned doctor does not meet these conditions anymore (e.g. the shift or role changed), each of his/her patients gets another doctor in the same way. A running examination, treatment or transport of the patient is finished first. Patients do not return to the previous doctor when he/she is available again.
The player can select another doctor for the patient, the selection is kept until the selected doctor stops meeting the conditions. When nobody is available, the patient has no doctor until somebody is.

Patients in observation, regular ward and HDU get the doctor after a nurse talked with them and wrote the documentation, see [Admission of hospitalized patient](tweakables-nurses.md#admission-of-hospitalized-patient).

### Doctor's rounds
Between 9:00 and 11:00 the doctor visits all his/her patients in regular wards, HDU and ICU once a day, one after another, and plans examinations for them as in the vanilla game: the ones of the department's rounds (e.g. interview, physical examination, temperature) and the ones which can uncover hidden symptoms.

- The rounds start when the doctor is idle in the *On-call room*. Reading, preparing documents and resting are interrupted. A critical need, planned break, training or trainee exam goes first.
- Patients without a doctor (e.g. not [admitted](tweakables-nurses.md#admission-of-hospitalized-patient) yet) are visited when they get one before 11:00. Rounds in progress at 11:00 are finished.
- Patients in the observation room and trauma center, and patients controlled by the player, are not visited (as in vanilla).
- Examinations are only planned, because hospitalized patients are not examined for now. A patient with planned examinations is not released from the hospital, so patients who are already treated are only visited and no examinations are added.

The status of the doctor is *Doing patient rounds*. Rounds in progress continue after loading a saved game.

### Idle doctors in on-call rooms
After 5 game minutes at the desk, and then at every change of idle activity, a doctor in *On-call room* can start:
- **reading** a book (with small skill and experience points) or **printing** documents, in the same way and with the same tweakables as consultants, see [Reading and printing](tweakables-miscellaneous.md#reading-and-printing),
- **resting** (chance `AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT`) on a free sofa in the room, for a random time between `AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MINIMUM` and `AGC_TWEAKABLE_CONSULTANT_READING_MINUTES_MAXIMUM`.
  When there is a TV in the room, the doctor watches it. The rest need is then reduced by `AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV`, without TV by `AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA` (multiplied by a random factor as [other needs](needs-fulfilling.md)).
  The TV is turned off when the last resting employee leaves the sofa.

A bookcase, sofa and TV are not required equipment of the room, an activity without its equipment is not started.
This rest is only a pastime: it does not replace a [planned break](needs-fulfilling.md#planned-breaks), but a rested doctor can skip it. Planned breaks, critical needs, end of shift, trainee exam and training selected by the player end the activity early, without points and without reduction of rest need.
The status is *Reading a book*, *Preparing and printing documents*, *Resting on a sofa* or *Watching TV*. A running activity continues after loading a saved game (the time of resting is chosen again).

## Computer at the work desk
The computer at the work desk of doctors, nurses and lab specialists is on while the employee is at the desk or works in the same room (e.g. a doctor examines a patient). It shows documents when he/she works (doctors also when they have a patient) and a card game or a web page when he/she is idle. The computer is turned off when the employee leaves the room, or leaves the desk to fulfill needs, for free time or training, to read a book or to rest on a sofa.
