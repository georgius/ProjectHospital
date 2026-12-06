# Nurses' tweakables
The points needed for nurses' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The nurses' free time and lunch are described in [Needs fulfilling](needs-fulfilling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_MINUTES | int | 1 | 1 | | The base time in game minutes for receptionist to ask patient about symptoms, adjusted by SKILL_NURSE_SPEC_RECEPTIONIST skill. See [Reception](#reception) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_DECISION_MINUTES | int | 3 | 1 | | The base time in game minutes for receptionist to decide what to do next after each patient's answer, adjusted by SKILL_NURSE_QUALIF_PATIENT_CARE skill. See [Reception](#reception) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS | int | 1 | 1 | | The skill points to be added to SKILL_NURSE_SPEC_RECEPTIONIST skill after each question. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_NURSE_RECEPTION_NEXT_QUESTION_SKILL_POINTS | int | 5 | 1 | | The skill points to be added to SKILL_NURSE_QUALIF_PATIENT_CARE skill when receptionist decides to ask next question (the patient reported a symptom and the decision succeeded). See [Reception](#reception) and [Non-linear skill leveling](non-linear-skill-leveling.md). |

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
