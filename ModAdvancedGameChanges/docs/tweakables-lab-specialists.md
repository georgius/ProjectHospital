# Lab specialists' tweakables
| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME | int | 10 | 1 | 60 | The base action time in seconds of all examinations and treatments done by lab specialists of *Radiology* department: X-ray, CT, MRI, angiography, USG, elastography, ECG, echo, urgent blood analysis and shock wave lithotripsy (vanilla 20). Lower value means faster procedures. It does not affect the same procedures (e.g. USG, ECG) done in other departments. See [Radiology examination times](radiology-examination-times.md) and [Action time calculation](action-time-calculation.md). |

The lab specialists are also affected by these tweakables described elsewhere:

| Tweakables | Described in |
| :-- | :-- |
| AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 - AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4 | [Non-linear employee leveling](non-linear-employee-leveling.md) - points needed for lab specialists' employee levels. |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES, AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS | [Pharmacy tweakables](tweakables-pharmacy.md) - pharmacists (lab specialists in pharmacy) serving customers, see also [Pharmacy behavior](pharmacy-behavior.md). |
| AGC_TWEAKABLE_FULFILL_NEEDS_\*, AGC_TWEAKABLE_NEED_\* | [Needs tweakables](tweakables-needs.md) - needs, free time and lunch of all employees, see also [Needs fulfilling](needs-fulfilling.md). Studying in free time adds skill points to SKILL_LAB_SPECIALIST_QUALIF_SCIENCE_EDUCATION skill. |
| AGC_TWEAKABLE_SKILL_RATIO_MINIMUM, AGC_TWEAKABLE_EFFICIENCY_\* | [Action time calculation](action-time-calculation.md) - action time of all employees. |

The option **[AGC] Biochemistry lab employee** forces lab specialists in *Medical laboratories* department to have *Advanced biochemistry* skill. The hiring panel of *Medical laboratories* then offers no lab specialists without the specialization; biochemists are offered only for the *Advanced biochemist* position. With **[AGC] Force employee lowest hire level** no biochemists are offered at all (same as receptionists): hire lab specialists elsewhere and let them gain the *Biochemistry* specialization.

# Medical laboratories
All lab tests are done in *Medical laboratories*. The optional *Hematology lab* of *Infectious diseases* department (DLC) was removed, including its room templates, because the *Hematology lab* in *Medical laboratories* does the same tests (blood test, CBC, serology, PCR, RT-PCR, ELISA, fecal elastase).
The lab already built in *Infectious diseases* stays in the hospital, it should be demolished and its lab specialist moved or fired.
