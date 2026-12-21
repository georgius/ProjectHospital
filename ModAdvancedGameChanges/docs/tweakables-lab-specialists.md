# Lab specialists' tweakables
| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS | int | 3 | 0 | 50 | The skill points to be added to SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION (*Documentation*) skill for each examination or treatment the lab specialist did with a patient, without experience points, 0 = no points. See [Documentation](#documentation). |
| AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS | int | 1 | 1 | 50 | The skill points to be added to SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION (*Biochemistry*) skill (and experience points) for each sample the lab specialist collected and stored in a laboratory of *Medical laboratories*. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME | int | 10 | 1 | 60 | The base action time in seconds of all examinations and treatments done by lab specialists of *Radiology* department: X-ray, CT, MRI, angiography, USG, elastography, ECG, echo, urgent blood analysis and shock wave lithotripsy (vanilla 20). Lower value means faster procedures. It does not affect the same procedures (e.g. USG, ECG) done in other departments. See [Radiology examination times](radiology-examination-times.md) and [Action time calculation](action-time-calculation.md). |

The lab specialists are also affected by these tweakables described elsewhere:

| Tweakables | Described in |
| :-- | :-- |
| AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 - AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4 | [Non-linear employee leveling](non-linear-employee-leveling.md) - points needed for lab specialists' employee levels. |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS | [Pharmacy tweakables](tweakables-pharmacy.md) - pharmacists (lab specialists in pharmacy) serving customers, see also [Pharmacy behavior](pharmacy-behavior.md). |
| AGC_TWEAKABLE_FULFILL_NEEDS_\*, AGC_TWEAKABLE_NEED_\* | [Needs tweakables](tweakables-needs.md) - needs, free time and lunch of all employees, see also [Needs fulfilling](needs-fulfilling.md). Studying in free time adds skill points to SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION skill. |
| AGC_TWEAKABLE_SKILL_RATIO_MINIMUM, AGC_TWEAKABLE_EFFICIENCY_\* | [Action time calculation](action-time-calculation.md) - action time of all employees. |

The option **[AGC] Biochemistry lab employee** forces lab specialists in *Medical laboratories* department to have *Advanced biochemistry* skill. The hiring panel of *Medical laboratories* then offers no lab specialists without the specialization; biochemists are offered only for the *Advanced biochemist* position. With **[AGC] Force employee lowest hire level** no biochemists are offered at all (same as receptionists): hire lab specialists elsewhere and let them gain the *Biochemistry* specialization.

# Documentation
Lab specialists have two qualifications, as doctors and janitors: *Biochemistry* and *Documentation* (`SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION`, writing reports and keeping records of examination results), which is tested in the [trainee exam](trainee-exam.md#evaluation) for exam level 3.

New lab specialists have it on a random level, the same way as *Biochemistry* with **[AGC] Force employee lowest hire level**: between employee's level - 1 and employee's level (at least 1.0).
Lab specialists from a saved game made without this qualification get it when the game is loaded, on the same random level as a new lab specialist of their employee level.

The skill is improved by:
- examinations and treatments of patients done by the lab specialist in any department, e.g. X-ray, USG, ECG (`AGC_TWEAKABLE_LAB_SPECIALIST_EXAMINATION_DOCUMENTATION_SKILL_POINTS`), not by lab tests,
- served customers in the pharmacy (`AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS`),
- training in *Training department* (see [Training](tweakables-miscellaneous.md#training)).

The skill does not affect the speed of any action yet.

# Medical laboratories
Lab specialists of *Medical laboratories* are based in the *On-call room* (mandatory, more lab specialists in one shift, *Science education* or *Advanced biochemistry* skill is required). Nobody is assigned to the hematology, microbiology and histology labs, their required equipment is the same as in the vanilla game.

A doctor can order a lab test (for clinic and hospitalized patients) when *Medical laboratories*:
- are not closed and have all required rooms,
- have a valid laboratory for the test (hematology, microbiology or histology lab).

It does not matter whether any lab specialist is on shift. The doctor must be able to take the sample, same as in the vanilla game.

Samples of all patients are taken by a doctor and stored in the cabinet in the room. When a clinic patient gives a urine or stool sample, the patient goes to the toilet and returns with the sample to the doctor. The doctor goes to the cabinet, uses the biohazard bin (if there is any in the room), and washes hands. In the vanilla game the patient does not return to the doctor and the sample is not handled by anybody.

All samples wait in one common queue. The oldest sample is collected first, 10 minutes after sampling at the earliest, by a free lab specialist from the laboratory on-call room who:
- has the skill required by the test,
- has the role for the patient: *Clinic patients* or *Hospitalized patients*. The role covers all work with the sample, collecting and testing,
- has the lowest *Advanced biochemistry* skill of all such free lab specialists (no skill is the lowest), or the lowest *Biochemistry* skill when *Advanced biochemistry* is equal, so experienced biochemists stay free for testing.

The lab specialist takes all samples he or she can handle from the room at once. The laboratory of each sample is chosen at that moment: the one with the fewest unfinished samples from all valid laboratories for the test, or the closest one when there are more of them. The lab specialist stores the samples in the fridges of chosen laboratories, gets `AGC_TWEAKABLE_LAB_SPECIALIST_COLLECT_SAMPLE_SKILL_POINTS` skill points for each of them, and goes for other samples or returns to the on-call room.

When the patient dies or is transferred to another hospital, all samples of the patient are discarded, wherever they are. Samples of a patient who went home are kept and collected.

All lab tests are done in *Medical laboratories*. Laboratories of all other departments (including DLCs and other mods, except *Radiology* and *Training department*) are checked when the game starts:
- A laboratory is a room type with tag `lab_specialist_workspace`, which has also tag `stat_lab` or is used by some lab test. Other workplaces of lab specialists (sonography, cardiology, neurology, pharmacy, ...) are not changed.
- If all examinations done in the laboratory (by room tags) can be done in *Medical laboratories* (`FallbackLabDepartmentRef` is `DPT_LAB`), the room type is removed from the department, including its room templates. In the game it is the optional *Hematology lab* of *Infectious diseases* department (DLC).
- If any examination cannot be done in *Medical laboratories*, an error is written to the game log and the mod is disabled.

The laboratory already built in other department stays in the hospital, it should be demolished and its lab specialist moved or fired.
