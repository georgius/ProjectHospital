# Lab specialists' tweakables
| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS | int | 3 | 0 | 50 | The skill points to be added to SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION (*Documentation*) skill for each examination or treatment the lab specialist did with a patient and for each report of a lab test, without experience points, 0 = no points. See [Documentation](#documentation). |
| AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS | int | 1 | 1 | 50 | The skill points to be added to SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION (*Biochemistry*) skill (and experience points) for each sample the lab specialist collected and stored in a laboratory of *Medical laboratories*. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES | int | 15 | 1 | 120 | The duration in in-game minutes of each lab test step on lab equipment (tags `stat_lab_exam` and `lab_eq`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES | int | 2 | 1 | 120 | The duration in in-game minutes of each lab test step on biohazard trash (tag `biohazard_trash`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES | int | 2 | 1 | 120 | The duration in in-game minutes of each lab test step of washing hands (tag `clean_hands`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES | int | 30 | 1 | 120 | The duration in in-game minutes of each lab test step in fume hood (tag `fume_hood`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES | int | 30 | 1 | 120 | The duration in in-game minutes of each lab test step on microscope (tag `microscope`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES | int | 180 | 1 | 720 | The duration in in-game minutes of each lab test step in incubator (tag `mic_incubator`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES | int | 20 | 1 | 120 | The duration in in-game minutes of each lab test step on hematology analyzer (tag `hematoanalyzer`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES | int | 40 | 1 | 160 | The duration in in-game minutes of each lab test step on lab analyzer (tag `lab_analyzer`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES | int | 40 | 1 | 160 | The duration in in-game minutes of each lab test step on stool analyzer (tag `stool_analyzer`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES | int | 20 | 1 | 120 | The duration in in-game minutes of each lab test step in ultracentrifuge (tag `ultracentrifuge`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES | int | 45 | 1 | 180 | The duration in in-game minutes of each lab test step on RIA analyzer (tags `RIA` and `ria`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES | int | 120 | 1 | 400 | The duration in in-game minutes of each lab test step in thermal cycler (tag `pcr`, vanilla 6), used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_SKILL | string | SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION | | | The skill of the lab specialist used in lab test steps on lab equipment (tags `stat_lab_exam` and `lab_eq`), any lab specialist skill, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_SKILL | string | SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION | | | The skill of the lab specialist used in lab test steps on biohazard trash (tag `biohazard_trash`), any lab specialist skill, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_SKILL | string | SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION | | | The skill of the lab specialist used in lab test steps of washing hands (tag `clean_hands`), any lab specialist skill, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_SKILL | string | SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY | | | The skill of the lab specialist used in lab test steps in fume hood (tag `fume_hood`), any lab specialist skill, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_SKILL | string | SKILL_LAB_SPECIALIST_SPEC_BIOCHEMISTRY | | | The skill of the lab specialist used in lab test steps on microscope (tag `microscope`), any lab specialist skill, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS | int | 5 | 0 | 50 | The skill points to be added to the skill of each finished lab test step which blocks the lab specialist (and experience points), 0 = no points, used only with the option **[AGC] Realistic laboratory tests**. See [Realistic laboratory tests](#realistic-laboratory-tests). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_BACTERIA_CULTIVATION_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of microbial cultivation, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_FUNGAL_CULTIVATION_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of fungal cultivation, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_BIOPSY_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of biopsy, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_PCR_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of PCR, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_RT_PCR_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of RT-PCR, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_ELISA_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of ELISA, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_SEROLOGY_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of serologic testing, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_GENITAL_SCREENING_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of genital screening, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_GENITAL_SWAB_MINUTES | int | 15 | 1 | 60 | The base time in in-game minutes of writing the report of genital swab analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_BLOOD_TEST_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of blood test, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_CBC_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of CBC, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_FECAL_ELASTASE_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of elastase test, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_PERITONEAL_FLUID_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of peritoneal fluid analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_SPINAL_FLUID_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of spinal fluid analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_SEMEN_ANALYSIS_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of semen analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_STOOL_ANALYSIS_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of stool analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_URINE_ANALYSIS_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of urine analysis, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_LAB_TEST_REPORT_OTHER_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report of any other lab test, e.g. from other mods, divided by *Documentation* skill level. See [Lab test reports](#lab-test-reports). |
| AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME | int | 10 | 1 | 60 | The base action time in seconds of all examinations and treatments done by lab specialists of *Radiology* department: X-ray, CT, MRI, angiography, USG, elastography, ECG, echo, urgent blood analysis and shock wave lithotripsy (vanilla 20). Lower value means faster procedures. It does not affect the same procedures (e.g. USG, ECG) done in other departments. See [Radiology examination times](radiology-examination-times.md) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES | int | 5 | 1 | 60 | The base time in in-game minutes of writing the report after each examination done by lab specialists of *Radiology* department, changed by *Documentation* skill and efficiency. See [Radiology reports](#radiology-reports) and [Action time calculation](action-time-calculation.md). |

The lab specialists are also affected by these tweakables described elsewhere:

| Tweakables | Described in |
| :-- | :-- |
| AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 - AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4 | [Non-linear employee leveling](non-linear-employee-leveling.md) - points needed for lab specialists' employee levels. |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS, AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES | [Pharmacy tweakables](tweakables-pharmacy.md) - pharmacists (lab specialists in pharmacy) serving customers, see also [Pharmacy behavior](pharmacy-behavior.md). |
| AGC_TWEAKABLE_FULFILL_NEEDS_\*, AGC_TWEAKABLE_NEED_\* | [Needs tweakables](tweakables-needs.md) - needs, free time and lunch of all employees, see also [Needs fulfilling](needs-fulfilling.md). Studying in free time adds skill points to SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION skill. |
| AGC_TWEAKABLE_SKILL_RATIO_MINIMUM, AGC_TWEAKABLE_EFFICIENCY_\* | [Action time calculation](action-time-calculation.md) - action time of all employees. |

The option **[AGC] Biochemistry lab employee** forces lab specialists in *Medical laboratories* department to have *Advanced biochemistry* skill. The hiring panel of *Medical laboratories* then offers no lab specialists without the specialization; biochemists are offered only for the *Advanced biochemist* position. With **[AGC] Force employee lowest hire level** no biochemists are offered at all (same as receptionists): hire lab specialists elsewhere and let them gain the *Biochemistry* specialization.

The same applies to *Radiology*: its hiring panel offers only radiologists, USG and cardiology specialists, so with **[AGC] Force employee lowest hire level** it offers no lab specialists. Lab specialists without the *Radiology* specialization cannot do X-ray, CT, MRI and other radiology examinations. To get a radiologist:
1. Hire a lab specialist in another department and let him/her gain the [first specialization](non-linear-employee-leveling.md#lab-specialists). It is random and never *Radiology*.
2. Change the specialization to *Radiology* in the skill panel of the employee.
3. Move the lab specialist to *Radiology* in the character panel, when he/she is at home.

# Documentation
Lab specialists have two qualifications, as doctors and janitors: *Biochemistry* and *Documentation* (`SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION`, writing reports and keeping records of examination results), which is tested in the [trainee exam](trainee-exam.md#evaluation) for exam level 3.

New lab specialists have it on a random level, the same way as *Biochemistry* with **[AGC] Force employee lowest hire level**: between employee's level - 1 and employee's level (at least 1.0).
Lab specialists from a saved game made without this qualification get it when the game is loaded, on the same random level as a new lab specialist of their employee level.

The skill is improved by:
- examinations and treatments of patients done by the lab specialist in any department, e.g. X-ray, USG, ECG (`AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS`),
- [reports of lab tests](#lab-test-reports) (the same tweakable),
- reports of served customers in the pharmacy (`AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS`),
- training in *Training department* (see [Training](tweakables-miscellaneous.md#training)).

The skill makes writing of [radiology reports](#radiology-reports), [lab test reports](#lab-test-reports) and [reports of dispensed drugs](pharmacy-behavior.md#report-of-dispensed-drugs) in the pharmacy faster.

# Reading, printing and resting in on-call rooms
An idle lab specialist in the *On-call room* of *Radiology* or *Medical laboratories* reads books (with small skill and experience points) and prints documents in the same way as consultants, see [Reading and printing](tweakables-miscellaneous.md#reading-and-printing). The same tweakables `AGC_TWEAKABLE_CONSULTANT_READING_...` and `AGC_TWEAKABLE_CONSULTANT_PRINTING_CHANCE_PERCENT` are used.
He/she also rests on a sofa or watches TV with a small reduction of rest need, in the same way and with the same tweakables `AGC_TWEAKABLE_ON_CALL_RESTING_...` as [idle doctors in on-call rooms](tweakables-doctors.md#idle-doctors-in-on-call-rooms).

- A bookcase (or bookshelf) is necessary for reading, it is not required equipment of the room, nor are a sofa and a TV for resting. The room template has everything except a TV.
- Work has priority. A lab specialist who is reading, resting or writing documents is free: a patient of *Radiology* can be called, and samples and tests of *Medical laboratories* are taken at once. The activity ends without points and without reduction of rest need. Only walking to the bookcase, sofa or printer and using it is finished first.

# Radiology reports
After each examination done by a lab specialist of *Radiology* department (X-ray, CT, MRI, angiography, USG, elastography, ECG, echo, ...) the patient leaves and the lab specialist writes a report at his/her own desk in the *Radiology on-call room*. The examination room is free right after the examination, another lab specialist can examine the next patient there. The status of the lab specialist shows *Writing report* with the name of the examination and of the patient.

- When the lab specialist has a critical need (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`, see [Needs tweakables](tweakables-needs.md)), he/she fulfills all critical needs first, each of them once, and then goes to the desk and writes the report. The status shows *Fulfilling needs before report*. The lab specialist does not go home and takes no other work until the report is finished. A need which can not be fulfilled (e.g. no free toilet) is skipped. When the shift is already over, the needs are skipped and the report is written right away, because the lab specialist of the next shift waits for the desk.
- When the hunger is critical, the lab specialist goes to [staff lunch](needs-fulfilling.md#staff-lunch) at once and the report waits. The first free lab specialist of *Radiology* writes it before calling the next patient (it can be also the same one after lunch). It does not apply after the end of the shift.
- The time is `AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES` / skill ratio of *Documentation* / efficiency, see [Radiology examination times](radiology-examination-times.md#report).
- The lab specialist is occupied until the report is finished. A dismissed lab specialist finishes the report first (also when he/she just fulfills needs), the same applies to the end of the shift (the lab specialist of the next shift with the same desk waits).
- When the lab specialist has no desk anymore (e.g. removed by player), he/she writes the report where he/she stands.
- Results of a clinic patient are known when the report is finished. Until then no doctor calls the patient, but another lab specialist can do the next planned radiology examination, see [The examination](tweakables-patients.md#the-examination).
- Results of a hospitalized patient are known right after the examination.
- *Documentation* skill points for the examination are added when the report is finished.
- Shock wave lithotripsy is a treatment, it has no report.

# Medical laboratories
Lab specialists of *Medical laboratories* are based in the *On-call room* (mandatory, more lab specialists in one shift, *Science education* or *Advanced biochemistry* skill is required). Nobody is assigned to the hematology, microbiology and histology labs, their required equipment is the same as in the vanilla game.

*Medical laboratories* have no waiting room (mandatory in the vanilla game), patients do not go there. Lab specialists collect the samples. A waiting room built before stays in the department, it is not used and can be removed.

A doctor can order a lab test (for clinic and hospitalized patients) when *Medical laboratories*:
- are not closed and have all required rooms,
- have a valid laboratory for the test (hematology, microbiology or histology lab).

It does not matter whether any lab specialist is on shift. The doctor must be able to take the sample, same as in the vanilla game.

Samples of all patients are taken by a doctor and stored in the cabinet in the room. When a clinic patient gives a urine or stool sample, the patient goes to the toilet and returns with the sample to the doctor. The doctor goes to the cabinet, uses the biohazard bin (if there is any in the room), and washes hands. In the vanilla game the patient does not return to the doctor and the sample is not handled by anybody.

All samples wait in one common queue, ordered by priority of the patient (same as in the waiting room: collapsed patients first, then by the highest priority), then by time of sampling. The first sample is collected, 10 minutes after sampling at the earliest, by a free lab specialist from the laboratory on-call room who:
- has the skill required by the test,
- has the role for the patient: *Clinic patients* or *Hospitalized patients*. The role covers all work with the sample, collecting and testing,
- has the lowest *Advanced biochemistry* skill of all such free lab specialists (no skill is the lowest), or the lowest *Biochemistry* skill when *Advanced biochemistry* is equal, so experienced biochemists stay free for testing.

The lab specialist takes all samples he or she can handle from the room at once. The laboratory of each sample is chosen at that moment: the one with the fewest unfinished samples from all valid laboratories for the test, or the closest one when there are more of them. The lab specialist stores the samples in the fridges of chosen laboratories, gets `AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS` skill points for each of them, and goes for other samples or returns to the on-call room.

When the patient dies or is transferred to another hospital, all samples of the patient are discarded, wherever they are. Samples of a patient who went home without correct treatment are kept and collected, because the patient returns for the results.

When a patient (clinic or hospitalized) is diagnosed, samples waiting in a cabinet or a fridge are discarded if their test cannot find any important hidden symptom of the diagnosis. Important symptoms are the same as in the vanilla game: symptoms with high hazard or discomfort, and less serious ones when the department has a higher threshold of certainty. Therefore:
- tests which the doctor orders after the diagnosis are done, until the hidden symptoms are found in another way or the patient is sent home,
- a sample which a lab specialist is just collecting is stored in the fridge first, a test which already started is finished,
- a discarded test can be ordered again (e.g. when the diagnosis was wrong),
- a treated hospitalized patient does not wait for the results before release,
- samples of patients controlled by player are kept.

When a patient is cured (correctly treated) and sent home, all his/her samples waiting in a cabinet or a fridge are discarded too. Such patient never returns for the results.

All lab tests are done in *Medical laboratories*. Laboratories of all other departments (including DLCs and other mods, except *Radiology* and *Training department*) are checked when the game starts:
- A laboratory is a room type with tag `lab_specialist_workspace`, which has also tag `stat_lab` or is used by some lab test. Other workplaces of lab specialists (sonography, cardiology, neurology, pharmacy, ...) are not changed.
- If all examinations done in the laboratory (by room tags) can be done in *Medical laboratories* (`FallbackLabDepartmentRef` is `DPT_LAB`), the room type is removed from the department, including its room templates. In the game it is the optional *Hematology lab* of *Infectious diseases* department (DLC).
- If any examination cannot be done in *Medical laboratories*, an error is written to the game log and the mod is disabled.

The laboratory already built in other department stays in the hospital, it should be demolished and its lab specialist moved or fired.

## Testing of samples
Lab specialists test the samples stored in fridges of laboratories. An idle lab specialist from the laboratory on-call room selects work in this order:
1. started test, when nobody works on it and equipment for its next step is free,
2. sample waiting in a fridge, when equipment for the first step of its test is free,
3. collecting of samples from cabinets, when no test can be started or continued now.

Started tests, samples in fridges and samples in cabinets are each ordered by priority of the patient, then by time of sampling.

A cabinet is reserved only for the time necessary. The lab specialist reserves it after coming to the room and releases it after taking the samples, also during an examination, when the doctor is not using the cabinet.
When the doctor is just using it, the lab specialist waits in the room, and when the lab specialist is using it, the doctor waits.

### Build mode
Cabinets, fridges and laboratory equipment with a sample inside:
- cannot be deleted until the sample is taken or discarded (same as objects in use in the vanilla game). It applies also to an object which is just being moved (*Delete* key),
- can be moved one by one and the samples stay inside, also when moving is cancelled or undone. A sample in a moved fridge or equipment is tested in the laboratory where the object stands now. When it is not a laboratory for the test, the sample is lost after leaving build mode. A cabinet can be moved anywhere,
- cannot be moved together with a whole area, the area is shown as in use.

When the object with a sample disappears in any other way, the sample is lost. The patient does not get any results and a doctor can order the same examination again. In the vanilla game the patient gets the results without any work of the laboratory.

The test is done by a free lab specialist who has the skill required by the test and the role for the patient (same as for collecting), and the skill of the next step (see [Realistic laboratory tests](#realistic-laboratory-tests)), with the highest *Advanced biochemistry* skill, then the highest *Biochemistry* skill. When there are more of them, one is chosen randomly.

The lab specialist goes to the fridge, takes one sample and goes directly to the equipment for the first step in the same laboratory. When the equipment works alone, the sample stays in it and the lab specialist is free: he or she can start a test of another sample, or collect samples.

Each step is isolated. After a step which blocks the lab specialist he or she continues with the started test with the highest priority of the patient, then the oldest one, if equipment for its next step is free. When it is the same test, he or she goes directly to the next equipment (without returning to the desk). The lab specialist does not continue when he or she goes to fulfill needs, goes home (end of shift, closed department), is dismissed or goes to training.

When the lab specialist leaves or continues with other test, the original test is unassigned, the sample stays in the equipment and the test is continued by any free lab specialist, selected by the same rules. A started step is always finished first. A sample waits (in the fridge or in the equipment of its last step) when there is no free equipment for the next step, or no free lab specialist with its skill.

In the vanilla game the test of a player-controlled patient who is going to the doctor is finished when it stays in one step (or waits) longer than 1 hour. With the mod there is no such limit.

## Lab test reports
The last step of every lab test (also without the option **[AGC] Realistic laboratory tests**) is a report. The results are ready when the report is finished, for clinic and hospitalized patients.

- The report is written at a desk with computer in the laboratory of the test, the desk is reserved for that time. When all desks in the laboratory are in use, the lab specialist writes the report at his/her own desk in the *On-call room*. Without any desk he/she writes it where he/she stands. The computer in the laboratory is turned on only while the report is written.
- The time is the base time of the lab test (`AGC_TWEAKABLE_LAB_TEST_REPORT_*_MINUTES`) divided by the level of *Documentation* skill.
- The same rules as for other steps apply: the lab specialist who finished the test continues with the report, unless he/she has to leave or a more urgent started test is waiting. Then any free lab specialist with the skill required by the test and the role for the patient writes the report.
- A started report is always finished, also at the end of the shift or after dismissal.
- When the patient dies or is transferred, the report is cancelled.
- The lab specialist gets `AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS` skill points of *Documentation* for each finished report.

The status of the lab specialist shows *Writing report* with the name of the test and of the patient. The list of patients of *Medical laboratories* shows *Test done, report is missing* until the report is finished.

## Realistic laboratory tests
With the option **[AGC] Realistic laboratory tests** (on by default, requires restart) the steps of all lab tests done in *Medical laboratories* (including DLCs and other mods) are changed when the game starts. Database files are not changed.

In the vanilla game each lab test is a sequence of steps, each on equipment with some tag and with a duration of 6 minutes. A step either blocks the lab specialist (he or she stays at the equipment, the time is divided by *Science education* level, plus *Advanced biochemistry* level when the lab specialist has it) or not (the equipment works alone, the time is not changed by skills).

Changes:
- Steps on lab equipment (tags `stat_lab_exam` and `lab_eq`, the same kind of equipment) take `AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_MINUTES` minutes.
- The first such step of each lab test always blocks the lab specialist (sample preparation), in the vanilla game it does not block in microbial and fungal cultivation. Other steps on lab equipment (second step of ELISA, serologic testing, biopsy, genital screening and swab analysis) keep their blocking.
- Steps on biohazard trash (tag `biohazard_trash`) take `AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_MINUTES` minutes and steps of washing hands (tag `clean_hands`) take `AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_MINUTES` minutes. Both always block the lab specialist (same as in the vanilla game).
- Steps in fume hood (tag `fume_hood`) take `AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_MINUTES` minutes and steps on microscope (tag `microscope`) take `AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_MINUTES` minutes. Both always block the lab specialist; in the vanilla game the microscope does not block in biopsy, microbial cultivation, genital screening and swab analysis.
- Steps on other equipment take minutes by their tweakables and never block the lab specialist (the equipment works alone, same as in the vanilla game): incubator (`AGC_TWEAKABLE_LAB_TEST_INCUBATOR_MINUTES`), hematology analyzer (`AGC_TWEAKABLE_LAB_TEST_HEMATOLOGY_ANALYZER_MINUTES`), lab analyzer (`AGC_TWEAKABLE_LAB_TEST_LAB_ANALYZER_MINUTES`), stool analyzer (`AGC_TWEAKABLE_LAB_TEST_STOOL_ANALYZER_MINUTES`), ultracentrifuge (`AGC_TWEAKABLE_LAB_TEST_ULTRACENTRIFUGE_MINUTES`), RIA analyzer (`AGC_TWEAKABLE_LAB_TEST_RIA_MINUTES`) and thermal cycler (`AGC_TWEAKABLE_LAB_TEST_THERMAL_CYCLER_MINUTES`).
- Steps on equipment not listed here (e.g. from other mods) are not changed, they are written to the game log.
- Each blocking step has a skill of the lab specialist set by a tweakable: lab equipment, biohazard trash and washing hands use *Science education* (`AGC_TWEAKABLE_LAB_TEST_STAT_LAB_EXAM_SKILL`, `AGC_TWEAKABLE_LAB_TEST_BIOHAZARD_TRASH_SKILL`, `AGC_TWEAKABLE_LAB_TEST_CLEAN_HANDS_SKILL`), fume hood and microscope use *Advanced biochemistry* (`AGC_TWEAKABLE_LAB_TEST_FUME_HOOD_SKILL`, `AGC_TWEAKABLE_LAB_TEST_MICROSCOPE_SKILL`). The time of the step is divided by the level of its skill only (vanilla: *Science education* level plus *Advanced biochemistry* level). A lab specialist without the skill cannot do the step: he or she stops working on the test and the sample waits in the equipment of the last step (or in the fridge) for a lab specialist who has the skill. When no lab specialist with the skill works in *Medical laboratories*, the test is not finished.
- After each blocking step the lab specialist gets `AGC_TWEAKABLE_LAB_TEST_STEP_SKILL_POINTS` skill points to the skill of the step (and experience points). In the vanilla game the points are added to both skills after the whole test. Steps of equipment working alone give no points.
- Blocking steps on equipment not listed here (e.g. from other mods) have no own skill: their time is divided as in the vanilla game and they give no points.

Total times of vanilla lab tests without the [report](#lab-test-reports) at skill level 1 with default tweakables (the time of blocking steps is shorter with higher skills):

| Lab test | Total |
| :-- | :-- |
| CBC, blood test | 39 min |
| Urine analysis | 59 min |
| Stool analysis | 59 min |
| Spinal and peritoneal fluid analysis | 1 h 19 min |
| Elastase test | 64 min |
| ELISA, serologic testing | 1 h 19 min |
| Biopsy | 1 h 4 min |
| PCR, RT-PCR | 2 h 19 min |
| Microbial and fungal cultivation | 4 h 19 min |

The changed steps are written to the game log when the game starts.

## Computer at the work desk
The computer at the work desk of doctors, nurses and lab specialists (including receptionists, pharmacists, radiology and laboratory staff) is on while the employee is at the desk or works in the same room (e.g. a doctor examines a patient). It shows documents when he/she works (e.g. writes a report) and a card game or a web page when he/she is idle. The computer is turned off when the employee leaves the room, or leaves the desk to fulfill needs, for free time or training, to read a book or to rest on a sofa.
