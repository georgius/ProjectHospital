# Nurses' tweakables
The points needed for nurses' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The nurses' free time and lunch are described in [Needs fulfilling](needs-fulfilling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES | int | 1 | 1 | | The base time in game minutes for receptionist to ask patient about symptoms, adjusted by SKILL_NURSE_SPEC_RECEPTIONIST skill. See [Reception](#reception) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES | int | 3 | 1 | | The base time in game minutes for receptionist to decide what to do next after each patient's answer, adjusted by SKILL_NURSE_QUALIF_PATIENT_CARE skill. See [Reception](#reception) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS | int | 1 | 1 | | The skill points to be added to SKILL_NURSE_SPEC_RECEPTIONIST skill after each question. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS | int | 5 | 1 | | The skill points to be added to SKILL_NURSE_QUALIF_PATIENT_CARE skill when receptionist decides to ask next question (the patient reported a symptom and the decision succeeded). See [Reception](#reception) and [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES | int | 2 | 1 | 60 | The base time in game minutes for receptionist to register the patient after the examination at reception, the patient waits for it in reception, changed by *Documentation* skill and efficiency. See [Reception](#reception) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS | int | 2 | 0 | 50 | The skill points to be added to SKILL_NURSE_QUALIF_DOCUMENTATION (*Documentation*) skill for each registration, without experience points, 0 = no points. See [Documentation](#documentation). |
| AGC_TWEAKABLE_NURSE_ADMISSION_TALK_MINUTES | int | 3 | 1 | 60 | The base time in game minutes of the nurse's talk with a patient who came to observation, ward or HDU, changed by *Patient care* skill and efficiency. See [Admission of hospitalized patient](#admission-of-hospitalized-patient) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_ADMISSION_TALK_SKILL_POINTS | int | 3 | 0 | 50 | The skill points to be added to SKILL_NURSE_QUALIF_PATIENT_CARE (*Patient care*) skill for each finished talk with an admitted patient, 0 = no points. |
| AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_MINUTES | int | 3 | 1 | 60 | The base time in game minutes for writing the documentation after the talk, changed by *Documentation* skill and efficiency. See [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_SKILL_POINTS | int | 3 | 0 | 50 | The skill points to be added to SKILL_NURSE_QUALIF_DOCUMENTATION (*Documentation*) skill for each finished documentation of an admitted patient, without experience points, 0 = no points. |
| AGC_TWEAKABLE_NURSE_FOOD_DELIVERY_SKILL_POINTS | int | 2 | 0 | 50 | The skill points to be added to SKILL_NURSE_QUALIF_PATIENT_CARE (*Patient care*) skill for each patient who got food, 0 = no points. See [Food for hospitalized patients](#food-for-hospitalized-patients). |
| AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_INTERVAL_HOURS | int | 4 | 0 | 12 | The interval in hours of checking supplies in *Nurses station* by one nurse, starting at the start of the shift, 0 = never. See [Supply check](#supply-check). |
| AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_RECORD_MINUTES | int | 2 | 1 | 60 | The base time in game minutes for writing the record after the supply check, changed by *Documentation* skill and efficiency. See [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_DOCUMENTATION_SKILL_POINTS | int | 3 | 0 | 50 | The skill points to be added to SKILL_NURSE_QUALIF_DOCUMENTATION (*Documentation*) skill for each finished supply check, without experience points, 0 = no points. |
| AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_OPTIONAL_DOCUMENTATION_SKILL_POINTS | int | 2 | 0 | 50 | The additional *Documentation* skill points for each kind of optional furniture (scrubs shelf, warming cabinet) checked, 0 = no points. |

## Nurses in nurse stations
For now, nurses assigned to *Nurses station* of any department only [admit hospitalized patients](#admission-of-hospitalized-patient), [bring them food](#food-for-hospitalized-patients), [check supplies](#supply-check), and [identify the reason of a collapse, transport the collapsed patient and help with the stabilization](tweakables-patients.md#collapse-of-hospitalized-patients). Otherwise they come to work, sit at their desk or use other equipment of the room, fulfill their needs and go home. They move patients only [from intensive care unit to HDU and from HDU to ward](tweakables-doctors.md#release-of-hospitalized-patient), and [collapsed patients to the trauma center](tweakables-patients.md#collapse-of-hospitalized-patients). They do not assist in surgeries.
See [Doctors in on-call rooms](tweakables-doctors.md#doctors-in-on-call-rooms) for details and consequences. Receptionists are not affected.

An idle nurse reads books (with small skill and experience points), prints documents and rests on a sofa or watches TV (with a small reduction of rest need), in the same way and with the same tweakables as [idle doctors in on-call rooms](tweakables-doctors.md#idle-doctors-in-on-call-rooms).
A bookcase, printer, sofa and TV are not required equipment of *Nurses station*, they have to be placed in the room, otherwise nurses only sit at their desks and check supplies.

### Nurses station in radiology
*Radiology* can have one optional *Nurses station*. Nurses are hired at its desks as in other departments, or moved to *Radiology* in the character panel (when the nurse is at home). More nurses can work there in one shift. The number of nurses is shown in the hiring panel, not in the staff overview of the department.

For now they only spend time at the workplace and check supplies, as described above. Transport of hospitalized patients to radiology examinations is not finished yet.

### Admission of hospitalized patient
When a patient comes to a bed in the observation room, regular ward or HDU, a free nurse admits the patient:
1. The nurse goes to the bed and talks with the patient. It takes `AGC_TWEAKABLE_NURSE_ADMISSION_TALK_MINUTES` / skill ratio of *Patient care* / efficiency. The nurse gets `AGC_TWEAKABLE_NURSE_ADMISSION_TALK_SKILL_POINTS` to *Patient care* skill.
2. The nurse writes the documentation at a free mobile workstation in the patient's room when it is closer than his/her own desk, otherwise at his/her own desk. It takes `AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_MINUTES` / skill ratio of *Documentation* / efficiency. The nurse gets `AGC_TWEAKABLE_NURSE_ADMISSION_DOCUMENTATION_SKILL_POINTS` to *Documentation* skill.
3. The patient gets a [doctor](tweakables-doctors.md#doctor-of-hospitalized-patient).

The default 3 minutes take 15 minutes at skill level 1, 6.7 minutes at level 2 and 2.5 minutes at level 5 (with 100 % efficiency), see [Action time calculation](action-time-calculation.md).

The nurse must be from the patient's department, have a desk in *Nurses station* and the *Patient care* role, be in the current shift, idle or on the way to the workplace (so after one task he/she continues with the next one without return to the desk) and without a critical need, planned break or training. Reading, preparing documents and resting are interrupted, a supply check is finished first.
The closest nurse (by walking distance to the bed) is selected. When more nurses are equally close, the one with the lowest level ([virtual levels](non-linear-employee-leveling.md) included), then the one with the lowest experience, then a random one. When nobody is free, the patient waits without a doctor.

- The admission is done again when the patient comes to another place (e.g. from the observation room to a ward). A patient moved between a ward and HDU of the same department keeps the doctor meanwhile.
- Patients in the trauma center and intensive care unit get the doctor at once.
- A resuscitated patient who waits for the [transport to the trauma center](tweakables-patients.md#collapse-of-hospitalized-patients) is not admitted before it. When the transport does not start within `AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES`, the patient is admitted in the current place.
- The nurse's critical needs are fulfilled after the documentation.
- When the admission is interrupted (e.g. the patient is transferred to another hospital), nothing is finished; a patient who stays is admitted again from the start.
- Patients without diagnosis, treatment or working ward, whose hospitalization is blocked, do not wait for the nurse.

### Food for hospitalized patients
Nurses bring breakfast (8:00 - 9:00), lunch (12:00 - 13:00) and dinner (18:00 - 19:00) to patients in the observation room, regular wards and HDU. When no nurse is free in this time (e.g. all of them have a break), the food is delivered up to 2 hours later, but not after 20:00 (dinner):
1. The nurse takes a *Meal tray* in his/her own *Nurses station* and pushes it. It is optional equipment of the room, without it nobody brings food.
2. The nurse goes to the closest patient of the department without food, leaves the tray near the bed (when there is a free tile in the room) and puts the food on the cabinet at the bed. Then the nurse takes the tray and goes to the next patient. The nurse gets `AGC_TWEAKABLE_NURSE_FOOD_DELIVERY_SKILL_POINTS` to *Patient care* skill for each patient.
3. The patient eats in bed, when he/she has nothing else to do. It takes `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES` (as [lunch of employees](needs-fulfilling.md), about 2 minutes in vanilla), examinations and treatments wait meanwhile. When the doctor has just finished the visit and can start a planned treatment, the treatment is first and the patient eats after it. The food is on the cabinet until it is eaten. Food of a patient who is just elsewhere (toilet, vending machine, examination) waits on the cabinet.
4. At the end of the round the nurse returns the tray to its place.

One tray is used by one nurse at a time, until the nurse finishes the round. The number of meal trays is therefore the maximum number of nurses from the *Nurses station* who deliver food at once.
The conditions and the selection of the nurse are the same as for the [admission](#admission-of-hospitalized-patient): *Patient care* role, the closest nurse first (by walking distance to the meal tray), then the lowest level and experience.

- The round ends when all patients have food, the meal time (with the 2 hours for late delivery) or the shift is over, the nurse has a critical need or should go to training, or a new patient waits for admission and no other nurse is free. The remaining patients get food from another nurse, or later from the same one.
- While any patient waits for food, nurses with *Patient care* role and a free *Meal tray* in their *Nurses station* fulfill only critical needs (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`). Other needs, planned breaks and own lunch are postponed. It starts 30 minutes before the meal, but nurses can still go to the toilet until the meal starts. A need or break which has already started is finished.
- When the delivery is interrupted, the tray is back at its place at once. When something was built there meanwhile, the closest free tile is used.
- The admission has priority: no round starts while a patient waits for it, and a patient who is not admitted yet gets food after the admission.
- Food which was not eaten is taken away 5 minutes before the next meal, so the patient gets the next one (in vanilla such patient gets no more food that day).
- Patients whose hospitalization is blocked (without diagnosis, treatment or working ward) get food and eat it too (in vanilla they do not eat).
- Patients in the trauma center and intensive care unit get no food, as in vanilla.

### Supply check
One nurse of each *Nurses station* checks supplies at the start of the shift and then every `AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_INTERVAL_HOURS` hours, but not in the last 2 hours of the shift:
1. The nurse opens an equipment cabinet (required in the room, can be also mobile), then a scrubs shelf and a warming cabinet, when they are in the room and free. One piece of each kind is checked.
2. The nurse writes a record at his/her own desk, it takes `AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_RECORD_MINUTES` / skill ratio of *Documentation* / efficiency (the same as [registration](#reception)).
3. The nurse gets `AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_DOCUMENTATION_SKILL_POINTS` to *Documentation* skill, and `AGC_TWEAKABLE_NURSE_SUPPLY_CHECK_OPTIONAL_DOCUMENTATION_SKILL_POINTS` for each kind of optional furniture (scrubs shelf, warming cabinet) checked.

The check is started by the first nurse who is idle at the desk and changes idle activity, so it can start a few minutes later. Critical needs, planned breaks, end of shift, trainee exam and training selected by the player end the check early without points, and so does a [collapsed patient](tweakables-patients.md#collapse-of-hospitalized-patients). Any nurse of the station can start it again.
The status is *Checking supplies*. Finished checks are not saved: after loading a saved game the check is done again. A nurse who was on the way to the furniture or using it when the game was saved continues.

## Documentation
Nurses have two qualifications, as other employees: *Patient care* and *Documentation* (`SKILL_NURSE_QUALIF_DOCUMENTATION`, registering patients and keeping records of nursing care), which is tested in the [trainee exam](trainee-exam.md#evaluation) for exam level 3.

New nurses have it on a random level, between employee's level - 1 and employee's level (at least 1.0).
Nurses from a saved game made without this qualification get it when the game is loaded, on the same random level as a new nurse of their employee level.

The skill is improved by registrations at reception (`AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS`), by [admissions of hospitalized patients](#admission-of-hospitalized-patient) and [supply checks](#supply-check) in nurse stations and by training in *Training department* (see [Training](tweakables-miscellaneous.md#training)). It makes the registration and writing of records faster.

## Reception
The receptionist examines the patient at reception:
1. The receptionist asks the patient about symptoms, it takes `AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES`.
   If the receptionist has *People person* perk, the hidden perks of patient are revealed.
   The receptionist gets `AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS` to SKILL_NURSE_SPEC_RECEPTIONIST skill.
2. The patient answers. If the patient knows about some symptom not yet revealed, the patient reports the most dangerous one.
3. The receptionist decides what to do next, it takes `AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES`.
   If the patient reported a symptom, the receptionist continues asking when random value between 1 and 5 is lower than receptionist's SKILL_NURSE_QUALIF_PATIENT_CARE skill level
   (roughly (*skill\_level* - 1) / 4 probability, so the receptionist with lowest skill level never continues and with highest skill level almost always continues).
   - When continuing, the receptionist gets `AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS` to SKILL_NURSE_QUALIF_PATIENT_CARE skill and asks again (step 1).
   - Otherwise the reception is finished, the patient's priority is set by the most dangerous known symptom and the interview is scheduled.
4. The receptionist registers the patient at his/her own desk. The patient waits in reception, sitting, or standing when there is no free chair, and goes to the waiting room when the registration is finished. The next patient is called after it too.
   - The time is `AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_MINUTES` / skill ratio of *Documentation* / efficiency, see [Action time calculation](action-time-calculation.md). The default 2 minutes take 10 minutes at skill level 1, 4.4 minutes at level 2, 2.9 minutes at level 3 and 1.7 minutes at level 5 (with 100 % efficiency).
   - Critical needs of the receptionist are fulfilled after the registration, before the next patient.
   - The patient does not fulfill needs while waiting. When the registration is interrupted, the patient goes to the waiting room at once.
   - The receptionist does not go home and takes no other work until the registration is finished, also when he/she is dismissed or the shift is over.
   - The status of the receptionist shows *Registering patient* with the name of the patient, the status of the patient *Waiting for registration*.
   - The receptionist gets `AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS` to SKILL_NURSE_QUALIF_DOCUMENTATION skill.

## Computer at the work desk
The computer at the work desk of doctors, nurses and lab specialists (including receptionists, pharmacists, radiology and laboratory staff) is on while the employee is at the desk or works in the same room (e.g. a doctor examines a patient). It shows documents when he/she works (e.g. writes a report) and a card game or a web page when he/she is idle. The computer is turned off when the employee leaves the room, or leaves the desk to fulfill needs, for free time or training, to read a book or to rest on a sofa.
