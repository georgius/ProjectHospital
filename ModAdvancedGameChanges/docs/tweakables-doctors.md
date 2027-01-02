# Doctors' tweakables
The points needed for doctors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The level limit of clinic employees (`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL`) is described in [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_DOCTOR_DIAGNOSIS_MINUTES | int | 5 | 1 | 60 | The base time in game minutes of the doctor's talk with a hospitalized patient before the diagnosis is stated, changed by *Diagnosis* skill and efficiency. See [Diagnosis of hospitalized patient](#diagnosis-of-hospitalized-patient). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES | int | 5 | 1 | | The base time in game minutes for doctor to file a report. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to doctor's main qualification skill after filing a report. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_ON_CALL_RESTING_CHANCE_PERCENT | int | 30 | 0 | 100 - AGC_TWEAKABLE_CONSULTANT_READING_CHANCE_PERCENT - AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT | The chance in percent that an idle doctor in On-call room, or lab specialist in On-call room of *Radiology* or *Medical laboratories*, or nurse in Nurses station, rests on a sofa when he/she changes idle activity, 0 = never. See [Idle doctors in on-call rooms](#idle-doctors-in-on-call-rooms). |
| AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA | float | 5 | 0 | 100 | The reduction of rest need after resting of an idle doctor, lab specialist or nurse on a sofa in On-call room or Nurses station without TV. |
| AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_TV | float | 10 | AGC_TWEAKABLE_ON_CALL_RESTING_NEED_REST_SOFA | 100 | The reduction of rest need after resting of an idle doctor, lab specialist or nurse on a sofa in On-call room or Nurses station with TV. |
| AGC_TWEAKABLE_HOSPITALIZATION_CHECK_MINUTES | int | 60 | 1 | 1440 | The time in game minutes (default 1 hour, at most 24 hours) after treatment of the main symptom, then the doctor checks the hospitalized patient and releases him/her or moves him/her to lower care. See [Release of hospitalized patient](#release-of-hospitalized-patient). |

## Doctors in on-call rooms
Hospitalization is not finished in the mod yet. For now, doctors assigned to *On-call room* of any department only do the [rounds](#doctors-rounds), [state diagnoses](#diagnosis-of-hospitalized-patient) and do [treatments at the bed and prescriptions](#treatment-of-hospitalized-patient). Otherwise they come to work, sit at their desk or [use other equipment of the room](#idle-doctors-in-on-call-rooms), fulfill their needs and go home.
They do not examine hospitalized patients, do not operate and do not resuscitate collapsed patients. They only [identify the reason of the collapse](tweakables-patients.md#collapse-of-hospitalized-patients) as any other medical employee, and stabilize patients in the trauma center. Work already in progress in a saved game is finished.
Training selected by the player and [trainee exams](trainee-exam.md) (own exam, chief doctor in the committee) still work. The same applies to [nurses in nurse stations](tweakables-nurses.md#nurses-in-nurse-stations), who only admit hospitalized patients, bring them food and check supplies.

Consequences:
- hospitalized patients are not examined, so only patients with a diagnosis or symptoms clear enough for it (or with a known symptom of high priority) are treated. Other patients in the observation room are transferred to another hospital after the [maximum time](tweakables-patients.md#observation-room),
- patients brought by ambulance stay where the ambulance left them, no nurse moves them to a bed,
- clinic patients do not collapse, because no nurse is free for the rescue,
- hospitalized patients collapse, the reason is identified and the patient is stabilized in the trauma center or taken to another hospital, heart failure is not solved yet, see [Collapse of hospitalized patients](tweakables-patients.md#collapse-of-hospitalized-patients).

### Doctor of hospitalized patient
Each hospitalized patient (observation, regular ward, HDU, ICU, trauma center) has an assigned doctor from the patient's department. The doctor must:
- have a desk in *On-call room*,
- have the *Diagnostics / observation* role (*Surgery / trauma* for a new patient in the trauma center, as in the vanilla game),
- be in the current shift, not fired, not in training or selected for it, and not in a [trainee exam](trainee-exam.md) (own exam or committee).

The closest doctor (by walking distance to the bed) who is free and can come at once is assigned. When more doctors are equally close, or when nobody is free, the doctor with the lowest number of hospitalized patients is assigned. When there are more, the one with the lowest employee level (doctors of level 1 are included, vanilla requires level 2), then the one with the lowest experience in this level, then a random one.

When the assigned doctor does not meet these conditions anymore (e.g. the shift or role changed), each of his/her patients gets another doctor in the same way. A running examination, treatment or transport of the patient is finished first. Patients do not return to the previous doctor when he/she is available again.
The player can select another doctor for the patient, the selection is kept until the selected doctor stops meeting the conditions. When nobody is available, the patient has no doctor until somebody is.

Patients in observation, regular ward and HDU get the doctor after a nurse talked with them and wrote the documentation, see [Admission of hospitalized patient](tweakables-nurses.md#admission-of-hospitalized-patient). A doctor from the previous place of hospitalization does not stay, unless selected by the player.

### Diagnosis of hospitalized patient
For a hospitalized patient the diagnosis is stated and treatments are planned only by the assigned doctor at the bed, or by the player. In the vanilla game both happen at any time, wherever the doctor is.

The doctor visits the patient when there is something to decide:
- the known symptoms are clear enough for the diagnosis (one possible diagnosis is left or the main symptom is known), or
- a treatment has to be planned: for a known symptom of high priority, for the diagnosis (stated also earlier or by the player), or for another [untreated symptom](#treatment-of-hospitalized-patient).

1. When the patient is [admitted](tweakables-nurses.md#admission-of-hospitalized-patient), the assigned doctor goes to the bed. The doctor must be idle, under the same conditions as for the [treatment](#treatment-of-hospitalized-patient). The patient waits until then.
2. The doctor talks with the patient. It takes `AGC_TWEAKABLE_DOCTOR_DIAGNOSIS_MINUTES` / skill ratio of *Diagnosis* / efficiency, see [Action time calculation](action-time-calculation.md).
3. At the end of the talk the doctor states the diagnosis, when symptoms are clear, and gets skill points as in the vanilla game. Then the doctor plans treatments.

- An earlier visit is not enough: whenever a new diagnosis or treatment is needed, the doctor comes again.
- Planned treatments are then [done](#treatment-of-hospitalized-patient) one after another without another visit. Treatments planned by the player are done without a visit too.
- Treatments and examinations planned in the clinic stay planned, also the diagnosis. When the doctor has something to add (e.g. a treatment of another symptom), he/she visits the patient first and then does all treatments. When there is nothing to add, the treatments planned in the clinic are done without a visit.
- The visit ends early when the player takes over the patient or selects another doctor, when nothing is left to decide, or when the doctor can not reach the patient. It is tried again when it is still needed.
- Patients controlled by the player are diagnosed and their treatments are planned only by the player.
- Patients brought by ambulance are not diagnosed on arrival. Emergency treatments of high priority symptoms are planned on arrival as in the vanilla game.

### Examination of hospitalized patient
The assigned doctor does planned examinations of his/her patients at the bed, one after another in the planned order, under the same conditions as the [treatment](#treatment-of-hospitalized-patient). Planned treatments go first. When the symptoms are clear, the doctor [states the diagnosis](#diagnosis-of-hospitalized-patient).

For a patient without diagnosis controlled by the hospital, the next examination is selected after each finished one:
- examinations of possible diagnoses which can be done at the bed go first, in the order of vanilla priorities (interview, physical examination, chest listening, palpation, ..., evaluation),
- examinations for which the assigned doctor has the skill go before the ones which need another doctor,
- samples for laboratories are the exception: they wait for all examinations at the bed with higher priority, also when another doctor has to do them (e.g. heart monitoring),
- other planned examinations (e.g. in radiology) wait and do not block them,
- differential diagnosis is not preferred, it is the last choice as in the vanilla game.

Examinations with equipment (e.g. temperature, blood pressure, CRP, audiometry, heart monitoring, FAST) are done when all needed equipment is in the patient's room. When it is used by somebody else, the examination waits.

When the assigned doctor has no skill for any of the planned examinations at the bed, another available doctor of the department who has it is assigned (not when the doctor was selected by the player). The doctor does not change while he/she has a planned treatment to do. When there is nobody, the examination waits.

**Hidden symptoms before release.** A treated patient in the observation room (main symptom is treated, no known symptom has high priority) who still has hidden symptoms which can be treated is examined before the release:
- only examinations which can uncover an unknown symptom of the patient's diagnosis and can be done at the bed, each of them once. Laboratories, radiology and special rooms are never used,
- symptoms without treatment in the patient's diagnosis are skipped (e.g. confusion of a patient with lupus), because nothing would be done with them,
- less serious symptoms are skipped by the certainty of diagnosis set for the department, as in the vanilla game: with high certainty all symptoms are examined, with medium certainty only the ones with medium or high hazard or discomfort, with low certainty only the high ones,
- found symptoms are treated before the release, see [Treatment of hospitalized patient](#treatment-of-hospitalized-patient). The examinations end as soon as the patient has no such hidden symptom,
- it is done during the time before the [release](#release-of-hospitalized-patient) check, the release waits for it when it takes longer,
- not for patients controlled by the player and patients after surgery.

**Patients controlled by the player.** Ordered examinations are done the same way, in the order in which they were ordered; the ones which can not be done now are skipped. Nothing is planned or cancelled automatically. An examination at the bed can be ordered also when the assigned doctor has no skill for it, but another available doctor of the department has it and can be assigned (in the vanilla game it can not be selected).

A doctor selected by the player is never changed. When he/she has no skill for an ordered examination at the bed, it waits and a notification is shown once: select another doctor, or cancel the examination.

**Samples for laboratories.** The hospital selects samples by priority like other examinations (they come after most of them), samples can also be ordered by the player or planned in the clinic. They are taken at the bed the same way and stored in the cabinet in the room, when the hospital has a laboratory for the test. Lab specialists with the role *Hospitalized patients* [collect and test it](tweakables-lab-specialists.md), the patient gets the result in the bed. Urine and stool samples are given in the bed too, the patient does not go to the toilet. All needed samples are taken without waiting for the result of each one. When nothing else is left, the patient waits for results in the bed and is not sent to a clinic; the maximum time in the observation room still applies.

For now only in the observation room and trauma center. Other examinations stay planned and wait.

### Treatment of hospitalized patient
The assigned doctor does planned treatments of his/her patients in observation, regular ward, HDU, ICU and trauma center, one after another in the planned order. A patient without a doctor waits until one is assigned.

- **Treatments at the bed** (e.g. bandage, cast, wound closure, injections): the doctor comes to the patient's room, takes equipment from a cabinet, treats the patient in bed and washes hands. All needed equipment has to be free in the patient's room: usually an equipment cabinet and a sink or disinfection. They are not required equipment of a regular ward and HDU, without them these treatments are not done there.
- **Prescriptions** (medicines, infusions, ...): the doctor writes them at a free mobile workstation in the patient's room or at the computer at own desk, whichever is closer to the doctor at that moment. The doctor sitting at own desk therefore writes them there, the doctor who just treated the patient uses the mobile workstation. All prescriptions planned in a row are written at once.
- **Recommendations** (rest, diet, exercise, ...): the doctor comes to the bed and tells them to the patient.

The doctor starts when he/she is idle or on the way to the workplace (so after one patient he/she continues with the next one without return to the desk), reading, preparing documents and resting are interrupted. A critical need, planned break, training or trainee exam goes first. A treatment which already started is finished also after the end of shift.
When the assigned doctor has no skill for any of the planned treatments, another available doctor of the department who has it is assigned (not when the doctor was selected by the player). When there is nobody, the treatment waits.

Most examinations of hospitalized patients are [not done for now](#examination-of-hospitalized-patient), therefore for patients controlled by the hospital:
- treatments of a diagnosed patient are planned (during the visit) and done also when examinations are planned (vanilla waits for them),
- when the main symptom is treated and no known symptom has high priority, the remaining planned examinations are cancelled, except the ones of [hidden symptoms](#examination-of-hospitalized-patient). Otherwise the patient would never be released.

**Before release.** A diagnosed patient controlled by the hospital is not released until the doctor comes, plans and does treatments of the other known symptoms (vanilla releases the patient from observation as soon as the main symptom is treated). It applies to prescriptions, recommendations and treatments at the bed which a doctor in *On-call room* can do and which belong to the diagnosis. One treatment is planned for each untreated symptom.
The patient is then released by the doctor, see [Release of hospitalized patient](#release-of-hospitalized-patient). The released patient with prescribed drugs goes to the [pharmacy](pharmacy-behavior.md#patients).

Surgeries, treatments in another room (e.g. rehabilitation, dialysis) and treatments with a nurse or lab specialist are not done yet.

### Release of hospitalized patient
The main symptom starts to be suppressed by its treatment. After `AGC_TWEAKABLE_HOSPITALIZATION_CHECK_MINUTES` (default 1 hour), when nothing else is planned and no known symptom has high priority, the assigned doctor in *On-call room* ends the hospitalization:
1. The doctor goes to the patient's bed and shortly talks with him/her (3 game minutes, only visual).
2. The doctor goes to a free mobile workstation in the patient's room or to the own computer in the *On-call room*, whichever is closer and free, and writes the release (`AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES`, changed by *General medicine* skill and efficiency). When no computer is free, the doctor does not start.
3. When it is written, the patient continues by the place of hospitalization:

| Place | Next step |
| -- | -- |
| Observation room, regular ward | The patient is released. |
| Trauma center | No check by the doctor, the patient is moved to another place, see [Trauma center](tweakables-patients.md#trauma-center). |
| HDU | The patient is moved to the regular ward of the department, never released. |
| Intensive care unit | The patient is moved to HDU of the department of the diagnosis (to the observation room when it is *Emergency*), never released. |

- The time is counted also from the arrival to the current place, so a patient from the intensive care unit is checked in HDU and in the ward again after the same time.
- The patient is moved only when a bed in the next place is free, otherwise he/she stays and it is tried again. Without a ward in the department the patient stays in HDU. A nurse from the *Nurse station* with the role for patient transfers and a wheelchair or stretcher are needed.
- It replaces the vanilla time of hospitalization (8 hours in observation, 12 in ward, 16 in HDU and intensive care unit) and the vanilla release hours (8:00 - 18:00).
- Patients are released from the regular ward only in the day shift, because they sleep at night. A patient in the ward whose time is over at night is checked in the morning. A check started before the end of the day shift can be finished after it. Patients are released from the observation room, and moved from intensive care unit to HDU and from HDU to ward, at any time.
- A treated patient in the observation room does not look for a ward, so there is no warning about a department without working hospitalization.
- The check is cancelled and repeated later when something happens to the patient meanwhile (e.g. collapse) or the patient gets another doctor. A check in progress continues after loading a saved game.
- It is the same as in the vanilla game for patients controlled by the player, patients after surgery in the observation room (they go to a ward) and patients in the intensive care unit when the department of the diagnosis has no working hospitalization.

The status of the doctor is *Going to check treated patient*, *Checking treated patient* or *Writing release of patient* with the name of the patient.

### Doctor's rounds
Between 9:00 and 11:00 the doctor visits all his/her patients in regular wards, HDU and ICU once a day, one after another, and plans examinations for them as in the vanilla game: the ones of the department's rounds (e.g. interview, physical examination, temperature) and the ones which can uncover hidden symptoms.

- The rounds start when the doctor is idle in the *On-call room*. Reading, preparing documents and resting are interrupted. A critical need, planned break, training or trainee exam goes first.
- Patients without a doctor (e.g. not [admitted](tweakables-nurses.md#admission-of-hospitalized-patient) yet) are visited when they get one before 11:00. Rounds in progress at 11:00 are finished.
- Patients in the observation room and trauma center, and patients controlled by the player, are not visited (as in vanilla).
- Examinations are only planned, because patients in wards, HDU and ICU are [not examined for now](#examination-of-hospitalized-patient). A patient with planned examinations is not released from the hospital, so patients who are already treated are only visited and no examinations are added.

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
