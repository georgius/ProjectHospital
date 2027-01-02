# Patients' tweakables

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_INSURANCE_MOBILE_PATIENTS_REWARD_PERCENT | int | 150 | 10 | 1000 | The percent of the original count of mobile patients from insurance companies, from the start of contract and in rewards (100 = vanilla). See [Patient counts of insurance companies](#patient-counts-of-insurance-companies). |
| AGC_TWEAKABLE_INSURANCE_IMMOBILE_PATIENTS_REWARD_PERCENT | int | 150 | 10 | 1000 | The percent of the original count of immobile patients from insurance companies, from the start of contract and in rewards (100 = vanilla). |
| AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_START_PERCENT | int | 35 | 0 | 100 | The percent of walk-in patients who come in the first hour of day shift. See [Arrival of patients](#arrival-of-patients). |
| AGC_TWEAKABLE_PATIENT_ARRIVAL_DAY_SHIFT_PERCENT | int | 30 | 0 | 100 | The percent of walk-in patients who come evenly spaced through the whole day shift. |
| AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_START_PERCENT | int | 20 | 0 | 100 | The percent of walk-in patients who come in the first hour of night shift. |
| AGC_TWEAKABLE_PATIENT_ARRIVAL_NIGHT_SHIFT_PERCENT | int | 15 | 0 | 100 | The percent of walk-in patients who come evenly spaced through the whole night shift. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER | float | 1 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with high priority. The patient waiting longer than the result leaves hospital. With default values, the high priority patient waits at most 4 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER | float | 2 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with medium priority. With default values, the medium priority patient waits at most 8 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER | float | 4 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with low or unknown priority. With default values, the low priority patient waits at most 16 hours. |
| AGC_TWEAKABLE_OBSERVATION_MAXIMUM_STAY_MINUTES | int | 1440 | 0 | 4320 | The maximum time in game minutes (default 24 hours, at most 3 days) which the patient can stay in the observation room, then he/she is transferred to another hospital. See [Observation room](#observation-room). |
| AGC_TWEAKABLE_TRAUMA_CENTER_MAXIMUM_STAY_MINUTES | int | 1440 | 0 | 4320 | The maximum time in game minutes (default 24 hours) which the patient who is not treated can stay in the trauma center, then he/she is transferred to another hospital, see [Trauma center](#trauma-center). |
| AGC_TWEAKABLE_COLLAPSE_IDENTIFICATION_MINUTES | int | 3 | 1 | 60 | The base time in game minutes in which a medical employee identifies the reason of collapse of a hospitalized patient, changed by skill and efficiency. See [Collapse of hospitalized patients](#collapse-of-hospitalized-patients). |
| AGC_TWEAKABLE_COLLAPSE_SURVIVAL_PERCENT_1 ... _8 | int | 100, 50, 20, 10, 5, 2, 1, 0 | 0 | 100 | The base chance in percents that the patient survives the first, second, ... medium or high collapse. The last one is used for the eighth and every next collapse. Used for hospitalized and clinic patients. See [Survival of collapse](#survival-of-collapse). |
| AGC_TWEAKABLE_COLLAPSE_HEART_FAILURE_SURVIVAL_DECREASE_PERCENT | float | 1 | 0 | 100 | Percents of the chance to survive heart failure of a hospitalized patient, which are lost in each game minute from the collapse to the shock by a defibrillator. See [Survival of collapse](#survival-of-collapse). |
| AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES | int | 30 | 1 | 60 | The maximum time in game minutes, in which a collapsed hospitalized patient waits for a free place in the trauma center and a stretcher, and then again (from the arrival to the trauma center) for a doctor and nurse for the stabilization. When it is over, an ambulance takes the patient to another hospital. See [Collapse of hospitalized patients](#collapse-of-hospitalized-patients). |
| AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES | int | 10 | 1 | | The time in game minutes after which the patient blocked by ambiguous results (no planned examinations or treatments and no diagnosis) is sent home. |
| AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES | int | 3 | 1 | | The time in game minutes after which the AI decides about the patient blocked by complicated diagnosis: schedules next examination, or sends the patient home if no examination is possible. |

# Arrival of patients
When the option **[AGC] Patients arrive by staff shifts** is turned on (default), walk-in patients of each insurance company are split into four groups:

| Group | Default | Without night clinic |
| :-- | :-- | :-- |
| first hour of day shift | 35 % | 55 % |
| whole day shift, evenly spaced | 30 % | 45 % |
| first hour of night shift | 20 % | - |
| whole night shift, evenly spaced | 15 % | - |

The percents are set by `AGC_TWEAKABLE_PATIENT_ARRIVAL_*_PERCENT` tweakables. **Their sum must be 100**, otherwise the whole mod is disabled (see [Changing tweakables](tweakables.md#changing-tweakables)).

The night clinic works when both *Emergency* and the department to which the patient comes have a clinic doctor in night shift. Without it, patients of night groups come in the day groups.
When *Emergency* has no clinic doctor in night shift, the hospital is open for patients only in opening hours (8:00 - 18:00), so the day groups are limited to them: the first group comes at 8:00 - 9:00, the second one at 8:00 - 18:00.

Immobile patients, patients returning on another day and patients of events are not affected. When the option is turned off, the vanilla arrival times are used.

# Patient counts of insurance companies
Every insurance company sends some patients per day from the start of the contract, and some of its objectives are rewarded by more patients. Both counts are multiplied by `AGC_TWEAKABLE_INSURANCE_MOBILE_PATIENTS_REWARD_PERCENT` (mobile patients)
and `AGC_TWEAKABLE_INSURANCE_IMMOBILE_PATIENTS_REWARD_PERCENT` (immobile patients), e.g. with default 150 % the reward of 20 patients per day is changed to 30.
The result is rounded to the nearest number and it is at least 1. The new counts are shown in the list of insurance companies and in the objectives. All insurance companies are changed, including DLCs, campaigns and other mods.

- The count from the start of the contract is changed also for contracts in saved games, when patients for the next day are generated.
- The daily increase of patients (only in the challenge scenario) is not changed.
- The reward which sets the patient count is stored in the saved game when the objective is completed. Rewards received before the change of tweakable keep their count until the next such reward of the insurance company.
- The final count of patients is still changed by hospital prestige and events, as in vanilla.

# Patients go through emergency
When the option **[AGC] Patients go through emergency** is turned on (default), all walk-in patients generated for the day come to *Emergency* first. No one comes directly to a specialized department with a referral,
patients get there only from *Emergency* (transferred by a doctor of *Emergency*, or taken by a free doctor of the specialized department). When the option is turned off, some patients come with a referral directly to a specialized department, as in vanilla.
Immobile patients are not affected. The option requires restart of game after changing.

With the option turned on, specialized departments (all departments with clinic except *Emergency*, including DLCs and other mods) have no reception and no waiting room. *Radiology* keeps its waiting room.
Patients of specialized departments wait in the waiting room of *Emergency* (the least full one, if there are more), also after examination in *Radiology*. Who does not find a place to sit or stand there goes home.
The clinic of a specialized department works only when *Emergency* has a usable waiting room, otherwise the department shows missing rooms.
Receptions and waiting rooms built before stay in the department, but nobody uses them and they can be removed.

Doctors of specialized departments call their patients from the waiting room of *Emergency*, and a free one can also take a suitable patient of *Emergency*, see [Waiting rooms](#waiting-rooms).

# Waiting rooms
Every time the patient comes to the waiting room of any department (also when returning from another department or after fulfilling needs elsewhere),
he/she first takes a ticket from a free queue machine (if there is any), then sits down or stands and waits.
The patient who did not leave the waiting room (e.g. used phone) does not take a new ticket.
The patient transferred to another department while waiting goes to the waiting room of the new department (after fulfilling current need). It can be the waiting room of *Emergency*, see [Patients go through emergency](#patients-go-through-emergency).
When the waiting room is removed or rebuilt while patients wait there, they go to another (or the rebuilt) waiting room. They go home if there is none or if it is full.

Patients in the waiting room are called in this order:
1. patients with code blue,
2. patients with higher priority (unknown priority is the same as low priority),
3. patients with the same priority by progress of their visit:
   1. diagnosed patients,
   2. patients with only one possible diagnosis,
   3. patients in progress: after the interview, or released by a doctor who took a break (see [needs fulfilling](needs-fulfilling.md)),
   4. other (new) patients,
4. patients waiting longer.

When patients of more departments wait in the waiting room of *Emergency* (option **[AGC] Patients go through emergency** turned on), the order is the same, but each department has its own turn:
the first patient of each department can be called, so patients of one department do not block the others.

With the same option turned on, a patient of a specialized department can be called by any free doctor from clinic offices of the department, the closest one is chosen. The office does not have to be near the waiting room.

A doctor from a clinic office of a specialized department who has no own patients to call can take a patient of *Emergency* from the waiting room (with the same option turned on). Suitable patients are taken by priority, then by the highest probability of a diagnosis of the doctor's department (by known symptoms and occurrence of diseases, departments without a working clinic are ignored), then in the order above (progress of the visit, waiting time). The patient is suitable when:
- the patient has some possible diagnosis of the doctor's department, also when a diagnosis of another department is more probable,
- the doctor has something to examine there,
- all examinations already planned can be done there,
- the patient has no diagnosis and no assigned doctor, and does not wait for radiology or for results of examinations,
- no doctor of *Emergency* is free (otherwise he/she calls the patient).

The patient is transferred to the doctor's department. Own patients go first: while any of them only fulfills needs or is on the way to the waiting room, the doctor waits for him/her.
Doctors and patients controlled by player are not affected.

The priority is set at reception by the most dangerous known symptom. The patient who skips reception (no reception or no receptionist, e.g. at night) has low priority,
it is raised after the interview with doctor, if a more dangerous symptom is found.

The waiting time is counted in game time while the patient waits in the waiting room or fulfills needs, and it is reset when the patient is called. Vanilla counts only half of the time spent in the waiting room (with default game settings), so patients wait there up to twice as long as the maximum waiting time.

The patient controlled by player (or by controlled doctor) feels neglected after one hour of waiting for player's decision. Only the time when the patient waits for the player is counted, not the time of examinations. It is summed up for the whole visit of the doctor's office.

# Collapse of clinic patients
A patient with a dangerous symptom can collapse while waiting in reception or in the waiting room. The time to collapse is random and depends on the symptom (from 0.5 to 24 hours).
It starts when the patient comes to reception or to the waiting room, whatever is first, not when he/she appears on the map as in vanilla.
For a returning patient it starts again in the same way, the time spent at home is not counted and the patient cannot collapse there.

The rest is the same as in vanilla: the patient collapses when there is enough free space nearby and free staff, otherwise he/she keeps waiting and it is tried again.
Nobody collapses during shift change, from half an hour before to half an hour after the start of the day and night shift (also hospitalized patients). When the time runs out during an examination, the patient collapses after returning to the waiting room.
The collapsed patient leaves the queue and is hospitalized, or taken to another hospital when there is no bed.
The patient gets code blue, see [below](#collapse-of-hospitalized-patients).

# Collapse of hospitalized patients
A hospitalized patient collapses in the bed as soon as the time runs out (not during shift change), also when no staff is free. In the vanilla game the patient waits with the collapse until somebody can help.
When the time runs out during an examination or treatment, it is finished first and the patient collapses right after it (after returning to bed when it was in another room). Other planned examinations and treatments do not start before the collapse, they stay planned.

The patient gets code blue, the highest priority, in the moment of the collapse, also when controlled by the player (see [Order of hospitalized patients](#order-of-hospitalized-patients), also lab samples are processed first, and the patient is the first in the waiting room when sent to a clinic). The game treats such patient as a patient with a dangerous symptom. Code blue ends when the collapse is over, the main symptom is treated and no known symptom has high hazard. Code blue set by the player before the collapse is not ended.

The reason of the collapse (e.g. *Dyspnea*) is not known at once as in the vanilla game, somebody has to identify it:
1. The closest free medical employee of the whole hospital runs to the patient: a doctor, nurse or lab specialist of any department and room, because all of them have some medical education. Free is an employee of the current shift who is idle (also reading or resting) and has no critical need, doctors and nurses also on the way to their workplace. When nobody is free, the patient waits. A doctor with *Anesthesiology* goes only when nobody else is free, because he/she increases the chance of survival during the help.
2. The employee examines the patient. It takes `AGC_TWEAKABLE_COLLAPSE_IDENTIFICATION_MINUTES` / skill ratio / efficiency, see [Action time calculation](action-time-calculation.md). The skill is *Diagnosis* of a doctor, *Patient care* of a nurse and *Science education* of a lab specialist.
3. The symptom is shown. After low or medium collapse the employee stays with the patient, otherwise he/she returns to work.

What happens next depends on the collapse:
- **Low and medium collapse** (all reasons except heart failure): the patient goes to the trauma center. The employee who identified the reason (doctor, nurse or lab specialist) takes the patient there and returns the stretcher, no role is needed. There must be a free place in the trauma center and a free stretcher, the closest one of the whole hospital is used. A stretcher is optional equipment of waiting rooms and the radiology on-call room, so it can be close to patients waiting in radiology. Until then the employee stays with the patient. When nobody is with the patient (e.g. the employee left), a free nurse from a nurse station (of the patient's department or *Emergency*) with the *Patient transfers* role does it. The patient belongs to *Emergency* from this moment.
  - A doctor and a nurse of *Emergency* are called in the same moment and run to the reserved place. When somebody of them is not free, the transport does not wait: the doctor and nurse are searched during the transport and after the arrival. The nurse is called after the doctor is found:
    - The doctor is from an on-call room and has the *Trauma center* role. Doctors with the *Anesthesiology* skill are preferred (higher is better), then a higher level, then more experience, then the closest one.
    - The nurse is from a nurse station and has the *Trauma stabilization* role. A higher level is preferred, then more experience, then the closest one. A nurse or doctor who brought the patient can help with the stabilization too, after returning the stretcher.
  - The doctor and nurse wait for the patient and stabilize him/her together. The time is the same as in vanilla (20 seconds / skill ratio / efficiency, the skill is *General medicine* of the doctor). Then the collapse ends, and the patient is treated in the trauma center or goes to another place, see [Trauma center](#trauma-center).
  - When it is not possible within `AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES` after the identification, an ambulance takes the patient to another hospital, the employee stays with the patient until it comes and then returns the hospital stretcher on which the patient was lying. The same limit starts again when the patient arrives at the trauma center, until both the doctor and nurse are called.
  - Help for the collapsed patient (identification, transport and stabilization) interrupts everything what idle employees do in on-call rooms and nurse stations, also a [supply check](tweakables-nurses.md#supply-check). Critical needs, needs and breaks in progress and other work are finished first.
  - From the collapse until the doctor and nurse are called, doctors and nurses of *Emergency* who can stabilize the patient (see above) start only critical needs. Other needs and planned breaks are postponed.
  - The patient who already is in the trauma center stays there, only the doctor and nurse are called.
  - The patient who already is in the intensive care unit stays there. The rescue there is not finished in the mod yet, the patient stays collapsed.
- **High collapse** (*Heart failure*): the patient is resuscitated in the bed where he/she lies, in every room (also in the intensive care unit and trauma center):
  - A free medical employee of the whole hospital (the same rules as for the identification, no skill is needed) runs for the defibrillator in the room of the patient. A doctor is preferred, then a nurse, then a lab specialist; the closest one of the same profession is chosen. The closest other one of any profession is called to help. When nobody else is free, the first one does everything alone.
  - The first employee gives the shock. Then the patient is ventilated for 20 seconds / skill ratio / efficiency, the skill is the main qualification of the second employee (of the first one when he/she is alone).
  - When the patient survives, heart failure is treated, the patient is stable and stays in the bed. The defibrillator is returned.
  - The stable patient goes to the trauma center only when something can be done there: the main symptom (or a known symptom with high hazard) can be treated there by a doctor of the current shift, or the patient has no diagnosis and an examination is possible in the hospital. There must be a free place and a free nurse with a stretcher, collapsed patients are first. The patient is not stabilized again, next steps are the same as for [other patients there](#trauma-center). Patients in the intensive care unit and patients controlled by player stay.
  - Otherwise the patient stays in the bed and it is checked again all the time. When no treatment is available in time, an ambulance takes the patient to another hospital: after the [maximum time](#observation-room) in the observation room, after 0.5 hour without available treatment in other places (vanilla). The heart can fail again in the meantime.
  - When nobody is free or there is no free defibrillator in the room within `AGC_TWEAKABLE_COLLAPSE_TRANSPORT_MAXIMUM_WAIT_MINUTES` after the collapse, an ambulance takes the patient to another hospital.

The collapsed patient is not examined, treated, fed or released, does not die before the help ends, and the [maximum time](#observation-room) in the observation room does not end the stay. The patient sent away by the player is taken by an ambulance at once. A rescue already running in a saved game is finished.

The time of patients brought by ambulance is the same as in vanilla.

## Survival of collapse
It is decided at the end of the stabilization or resuscitation whether the hospitalized patient survives (in the vanilla game at the start of the collapse):
1. Low collapse is always survived and is not counted.
2. The base chance depends on how many medium and high collapses the patient already had, see `AGC_TWEAKABLE_COLLAPSE_SURVIVAL_PERCENT_1` ... `_8`.
3. Vanilla `TWEAKABLE_COLLAPSE_ANESTHEZIOLOGIST_PERCENT_BOOST` (60 %) is added when a doctor with the *Anesthesiology* skill stabilizes or resuscitates the patient. The result is at most 100 %.
4. After heart failure, `AGC_TWEAKABLE_COLLAPSE_HEART_FAILURE_SURVIVAL_DECREASE_PERCENT` is subtracted for each game minute from the collapse to the shock. For example the first heart failure with the shock after 15 minutes is survived with a chance of 85 %.

The patient who does not survive dies as in the vanilla game: he/she is taken to pathology by a nurse of pathology with the *Patient transfers* role, when pathology is working, otherwise disappears. When death is turned off in the game settings, the patient is taken to another hospital.

Survival of clinic patients is decided as in the vanilla game, only the base chance is taken from the tweakables.

# Order of hospitalized patients
Doctors in on-call rooms and nurses in nurse stations serve hospitalized patients in this order:
1. patients with code blue,
2. patients with higher priority. It is the higher one of the set priority and the danger of the most dangerous known symptom,
3. patients who are in the hospital longer (since the arrival of the current visit),
4. random.

It applies to [admission by a nurse](tweakables-nurses.md#admission-of-hospitalized-patient), to [diagnosis](tweakables-doctors.md#diagnosis-of-hospitalized-patient), [treatment](tweakables-doctors.md#treatment-of-hospitalized-patient) and [release](tweakables-doctors.md#release-of-hospitalized-patient) by the assigned doctor, to transport from the intensive care unit and the high dependency unit to lower care, and to all help for [collapsed patients](#collapse-of-hospitalized-patients), also to the free place in the trauma center.
- Each patient is treated by own assigned doctor, so only patients of the same doctor are compared there. The doctor can go to a more important patient between the diagnosis and treatment of one patient. Work in progress is not interrupted.
- The patient who cannot be served now for another reason (e.g. no free equipment) does not block the others.
- Food is delivered after all this work, to the closest patient first.
- For patients who already were in the hospital in a saved game from an older version of the mod, the time can be shorter than the real one.

The order in [waiting rooms](#waiting-rooms) is different.

# Returning patients
The patient who went home returns to the hospital on the next day (between 8:15 and 9:45), as in the vanilla game, when:
- some lab tests of the patient are not finished (not when the patient was already treated for the correct diagnosis and sent home), or
- the patient was treated for a wrong diagnosis.

Symptoms of the returning patient are already known, so the patient skips reception and goes directly to the waiting room of his/her department (or of *Emergency*, see [Patients go through emergency](#patients-go-through-emergency)).
The priority is set by the most dangerous known symptom, the waiting time starts from zero, and the patient can be called by any free doctor. All other rules of the waiting room apply.
Patients who died, were transferred to another hospital or came because of an event do not return. Immobile patients are brought by ambulance as in the vanilla game.

# Clinic patients without diagnosis
The doctor does examinations of possible diagnoses which belong to the current department. When there is no such examination left and the diagnosis is not known:
1. When a lab test of the patient is not finished, the patient waits for results in the waiting room. Such patient is at the end of the queue and no doctor calls him/her. The status is *Waiting for results*.
2. Otherwise the patient goes to the department of the most probable diagnosis (when more departments are equal, to the one with more possible diagnoses). The department must be open, its clinic must be working in the current shift and it must have some examination for the patient (otherwise the department of the next most probable diagnosis is checked).
3. When there is no such department, the patient is hospitalized in the observation room of *Emergency*, if there is a free bed and staff. This happens only once, not after the patient was already hospitalized in *Emergency*.
4. When it is not possible, the results are ambiguous (see AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES).

The patient gets results of each lab test as soon as they are ready, if he/she is in the waiting room or between examinations. The waiting time then starts from zero and any free doctor can call the patient, also when other tests are not finished yet.
The patient who waits too long (see the maximum waiting time above) goes home, returns on the next day and gets the results after coming to the waiting room.
The same applies to the patient whose visit takes longer than vanilla `TWEAKABLE_PATIENT_LEAVE_TIME_HOURS` (24 hours). The patient who already has results of all lab tests does not leave because of this limit and waits until a doctor calls him/her, only the maximum waiting time applies.

Patients controlled by player get the results too, but they are called as usual and the player decides about the next step.
When a hospitalized patient has no examination left for diagnoses of the current department, examinations of all other possible diagnoses are used.

# Observation room
Clinic patients (of *Emergency* and of all specialized clinics) go from the doctor's office to the observation room of *Emergency* in these cases:

**Hospitalization is required.** The patient is diagnosed and the treatment of the main symptom (or other planned treatment) requires hospitalization.
- When there is no free bed, the patient waits for it in the waiting room. He/she is at the end of the queue and no doctor calls him/her, the maximum waiting time applies.
- When observation is not working (*Emergency* is closed, the observation room does not exist or is not valid, hospitalization in *Emergency* has no staff, rooms or stretchers), the patient goes home without treatment.

**High priority.** The patient has a known symptom with high (the most dangerous) hazard and a doctor of any clinic finished at least one examination. The priority found only at reception is not enough.
- When there is no free bed or observation is not working, the patient continues in the clinic and it is tried again before the next step of the doctor.
- Planned radiology examinations are finished before.

**Nothing is left to examine**, see [Clinic patients without diagnosis](#clinic-patients-without-diagnosis).

So mostly patients with high priority are in the observation room and patients with medium, low and unknown priority in clinics.
The trauma center is only for patients brought by ambulance and for collapsed patients. Patients controlled by player are not affected, the player decides.

**Maximum time.** The patient can stay in the observation room at most `AGC_TWEAKABLE_OBSERVATION_MAXIMUM_STAY_MINUTES` (default 24 hours), then an ambulance transfers him/her to another hospital.
- The time starts when the patient arrives to the bed in the observation room and runs also during examinations and treatments outside of it. A running examination or treatment is finished before the transfer.
- It applies to all patients in the observation room, also those brought by ambulance or collapsed. The time ends when the patient goes to a ward, trauma center or intensive care unit.
- Treated patients (treatment of the main symptom started or finished) are not transferred, they stay until they are cured.
- With value 0 the patient is transferred immediately after arrival.
- The patient controlled by player stays, the player decides. When the control is returned to the hospital, the whole time since arrival counts.
- It replaces the vanilla limit of 0.5 hour for patients without available treatment, without diagnosis or without working hospitalization in the department of the diagnosis. They stay in the bed (also when the department of the diagnosis does not exist) and continue when it is solved in time (the treatment is checked every 0.5 hour). A treated patient is released by the doctor and needs no ward, see [Release of hospitalized patient](tweakables-doctors.md#release-of-hospitalized-patient).
- When the treatment of a hospitalized patient is not available, a popup says which one and the player can decide: make the treatment available, or open the patient by *Go to* and send him/her to another hospital. It is shown once, and again after each next collapse. It is used in all places of hospitalization instead of the vanilla popup, which says that the patient is getting ready to leave.
- The vanilla limit of 0.5 hour for a broken bed or room is not changed. When *Emergency* is closed, patients are transferred at once as in the vanilla game.

Treated patients are [released by the doctor](tweakables-doctors.md#release-of-hospitalized-patient). Other steps in and after the observation room are the same as in the vanilla game.

**Only some examinations for now.** Doctors in on-call rooms do [examinations without equipment](tweakables-doctors.md#examination-of-hospitalized-patient) and [treat the patients](tweakables-doctors.md#treatment-of-hospitalized-patient) and nurses in nurse stations only [admit the patients](tweakables-nurses.md#admission-of-hospitalized-patient) and [bring them food](tweakables-nurses.md#food-for-hospitalized-patients). Patients still go to the observation room, but other examinations are not done there, so patients without a diagnosis, or whose treatment is not supported yet, stay until the maximum time.

# Trauma center

Works like an operating theater: a stabilized patient controlled by the hospital is treated there when it is possible and then goes to another place. Nobody is released directly from the trauma center.

| Patient | Next step |
| -- | -- |
| Main symptom is treated (treatment started or finished, no known symptom with high hazard) and nothing more can be treated in the trauma center | Observation room. Without a free bed the patient waits and blocks the trauma center, without time limit. |
| Without diagnosis | Examinations are planned. When nothing more can be examined, the patient goes to HDU of the most probable department (by known symptoms). |
| With diagnosis, but the treatment can not be done in the trauma center | Intensive care unit, otherwise HDU of the department of the diagnosis. |

- A place is used only when its department is not closed, has working hospitalization and a free bed. Otherwise the patient stays, blocks the trauma center and it is tried again all the time.
- Only prescriptions, recommendations and treatments at the bed can be done in the trauma center for now, so a patient who needs a surgery counts as a patient who can not be treated.
- Only [examinations at the bed](tweakables-doctors.md#examination-of-hospitalized-patient) are done for now, including samples for laboratories (not in radiology and other examination rooms). A patient whose diagnosis needs radiology usually stays until the maximum time.
- *Emergency* has no HDU, so an emergency patient who can not be treated can go only to the intensive care unit. Only one department is tried for a patient without a diagnosis.
- A nurse from the *Nurse station* of *Emergency* or of the next department, with the role for patient transfers, and a stretcher of her/his department are needed.
- The patient is not stabilized again in the intensive care unit.

**Maximum time.** A patient who is not treated can stay at most `AGC_TWEAKABLE_TRAUMA_CENTER_MAXIMUM_STAY_MINUTES` (default 24 hours), then an ambulance transfers him/her to another hospital. The patient waiting for results of lab tests is transferred too, a low value can be too short for them. The time starts when the patient is stabilized, and starts again in every new place. With value 0 the patient who is not treated is transferred immediately after the stabilization.

Patients controlled by player are not affected, the player decides.

# Treatment of the main symptom
When the doctor cannot prescribe the treatment of the main symptom (it needs a doctor or an office of another department), the diagnosed patient goes to the department of the diagnosis. Treatments already planned by the first doctor are done there first, then the doctor plans the treatment of the main symptom. When it is not possible even there, the patient is reported as without treatment as in the vanilla game.
The patient controlled by player returns to the doctor when all planned treatments are done and the main symptom is not treated or the diagnosis is not selected, and waits for the player's decision. When the player then selects the diagnosis and its main symptom is already treated, the patient leaves as treated.

# Differential diagnosis
When the option **[AGC] Limit clinic employees level** is turned on (default), differential diagnosis is not available for clinic patients, regardless of their doctor's skills. Hospitalized patients are not affected.
The whiteboard, which makes it faster, is therefore removed from the recommended equipment of all clinic offices (rooms with tag `any_outpatient_office`, including DLCs and other mods).
When the option is turned off, both work as in vanilla. The option requires restart of game after changing, see [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

# Audiometry
Audiometry reveals only secondary symptoms (*Hearing problems*, *Diminished hearing*), it is never needed to find the diagnosis. Almost all diagnoses with these symptoms belong to *Internal medicine*.
The audiometer is therefore removed from the required equipment of all clinic offices (rooms with tag `any_outpatient_office`, including DLCs and other mods), except internal medicine offices (tag `internal_medicine_office`).
Rooms of hospitalization are not changed. Where the examination is allowed (emergency, general surgery, infectious diseases), it can still be done in a clinic office with an audiometer placed by the player.

# Missing equipment of examination
Clinic patients are examined only in the office of their doctor. After the diagnosis, examinations of symptoms not found yet are planned also when their equipment is not in the office (e.g. audiometry in *Emergency*). When such examination should start:
- the patient goes to the department of the diagnosis, if its clinic is working and a doctor on shift has the equipment in his/her office. Other planned examinations are done there too,
- otherwise the examination is cancelled and the visit continues. The symptom can stay undiscovered.

For the patient controlled by player the examination is only cancelled, the player decides about the department. When the equipment is only used by somebody else or broken, the patient waits for it.
The doctor does not plan examinations without equipment in his/her office for patients without diagnosis.

# Radiology examinations of clinic patients
Examinations done by lab specialists of the *Radiology* department (X-ray, CT, MRI, angiography, USG, ECG, ...) are planned only when some *Radiology* department can do them:
- the department is not closed and has all required rooms,
- it has a waiting room and a valid room for the examination.

Lab specialists are not checked: the patient is sent to radiology also when no lab specialist is on shift.

If no *Radiology* department can do the examination, the doctor does not plan it. If there is nothing else to examine, see [Clinic patients without diagnosis](#clinic-patients-without-diagnosis).

The visit of radiology:
1. The doctor plans all radiology examinations useful for possible diagnoses at once, examinations of more probable diagnoses go first. Examinations and treatments done by the doctor go before radiology.
2. The doctor is released and the patient goes to the closest waiting room (same floor first) of any *Radiology* department which can do any of planned examinations.
3. Results of each examination are known when the lab specialist finishes the report, see [Radiology reports](tweakables-lab-specialists.md#radiology-reports). Another lab specialist can do the next planned examination in the meantime. When the results find the diagnosis, the remaining radiology examinations are cancelled (not for patients controlled by player), except the one for which the patient was already called.
4. When no *Radiology* department can do a planned examination anymore (e.g. it was closed), the examination is cancelled.
5. Without planned radiology examinations the patient returns to the waiting room of his/her department and is called by any free doctor (or by the doctor assigned by player).

## Patients in the list of radiology
Patients sent to radiology are shown also in the patient list of the *Radiology* department and in its number of waiting patients in hospital management. They are in the list from the moment they go to radiology until their last radiology examination is finished, also during breaks. The status shows the examination they wait for or are undergoing.

The patients still belong to the department which sent them (see the column *Department*): payment, statistics and diagnosis are not changed.

## Patients in the list of medical laboratories
Patients with a lab test are shown also in the patient list of the *Medical laboratories* department, both clinic and hospitalized ones. They are in the list from the moment the sample is taken until the results are ready. The status in this list shows the progress of each test: *Sample waiting for collection*, *Sample waiting for test* (on the way to the laboratory or in the fridge), *Test in progress* or *Test done, report is missing*. Other lists and panels show the usual status of the patient.

Same as in radiology, the patients still belong to the department which sent them and they are removed from the list when they die, are transferred to another hospital, are sent home or leave. A patient who went home with an unfinished test appears again when he/she returns and the results are still not ready. The number of waiting patients in hospital management does not include them, because they do not wait in *Medical laboratories*.

## Calling the patient
Every patient waiting in *Radiology* is checked when he/she starts waiting and then every game minute:
- The lab specialist must be on shift, work in the *Radiology on-call room*, have the skill required by the examination and the role for clinic patients, and be free (sitting at the desk, or idle in the examination room).
- The examination room must be valid, not used or reserved (also by a janitor cleaning it), with free required equipment.
- A lab specialist already in a free examination room is preferred, then the shortest distance between lab specialist and room.
- Patients are called in order of the queue, but a patient who can not be examined now (e.g. CT is occupied) does not block the others.

The lab specialist and the room are reserved and the waiting time of the patient is reset:
- With a ticket machine and a monitor in the waiting room the monitor calls the patient and the lab specialist goes to the examination room at once.
- Otherwise the lab specialist goes to the waiting room and calls the patient, then both go to the examination room.

When the lab specialist or the room is not available anymore (e.g. fired, room removed), or the examination does not start in one hour, the patient returns to the waiting room and the lab specialist to the desk.

## The examination
X-ray, CT, MRI and angiography start when both the patient and the lab specialist are in the reserved room:
- The lab specialist uses equipment and the desk with computer in the examination room, not the desk in the *Radiology on-call room*. Without an office chair he/she works at the desk standing.
- When required equipment is missing or used, the patient returns to the waiting room and the lab specialist is released.
- Sending the patient home, dismissing the lab specialist or the end of the shift are applied when the examination is finished.

After the examination:
- The patient returns to the waiting room in *Radiology* (and takes a new ticket) when there is another planned radiology examination, otherwise to his/her department.
- The lab specialist fulfills his/her critical needs, if there are any, and writes the [report](tweakables-lab-specialists.md#radiology-reports) at his/her own desk, the examination room is free for the next patient. Until the report is finished, the results are not known and the patient (status *Waiting for results*) is not called by a doctor. Another free lab specialist can call him/her for the next planned radiology examination, but patients who do not wait for results go first. The patient can fulfill needs.
- After the report the lab specialist goes home or fulfills needs when necessary. Otherwise he/she takes another waiting patient, or stays at the desk in the *Radiology on-call room* when there is nobody to examine.

Other examinations done by lab specialists (e.g. EEG in *Neurology*, USG and ECG in other department's own unit) are not planned for clinic patients.
