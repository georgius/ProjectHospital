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

## Nurses in nurse stations
For now, nurses assigned to *Nurses station* of any department do no work: they come to work, sit at their desk or use other equipment of the room, fulfill their needs and go home. They do not move patients, assist in surgeries or come to collapsed patients.
See [Doctors in on-call rooms](tweakables-doctors.md#doctors-in-on-call-rooms) for details and consequences. Receptionists are not affected.

An idle nurse reads books (with small skill and experience points), prints documents and rests on a sofa or watches TV (with a small reduction of rest need), in the same way and with the same tweakables as [idle doctors in on-call rooms](tweakables-doctors.md#idle-doctors-in-on-call-rooms).
A bookcase, printer, sofa and TV are not required equipment of *Nurses station*, they have to be placed in the room, otherwise nurses only sit at their desks.

## Documentation
Nurses have two qualifications, as other employees: *Patient care* and *Documentation* (`SKILL_NURSE_QUALIF_DOCUMENTATION`, registering patients and keeping records of nursing care), which is tested in the [trainee exam](trainee-exam.md#evaluation) for exam level 3.

New nurses have it on a random level, between employee's level - 1 and employee's level (at least 1.0).
Nurses from a saved game made without this qualification get it when the game is loaded, on the same random level as a new nurse of their employee level.

The skill is improved by registrations at reception (`AGC_TWEAKABLE_NURSE_RECEPTION_REGISTRATION_DOCUMENTATION_SKILL_POINTS`) and by training in *Training department* (see [Training](tweakables-miscellaneous.md#training)). It makes the registration faster.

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
