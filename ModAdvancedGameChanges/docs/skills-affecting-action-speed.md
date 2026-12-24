# Skills affecting action speed

Which skill affects how long an action takes, on radiology and emergency. Read from the game's procedure scripts and database, not measured in the game.

Most actions use the formula from [Action time calculation](action-time-calculation.md): one skill and the efficiency of the employee doing the action, both read once when the action starts. Walking and animations are not affected. Radiology times are in [Radiology examination times](radiology-examination-times.md).

## Which skill is used

- Lab specialist: the skill in `RequiredStatLabQualificationRef` of the procedure.
- Doctor: the **first** skill in `RequiredDoctorQualifications` of the procedure which the doctor has. Other skills are ignored, even if their level is higher.

## Radiology

| Examination | Skill |
| -- | -- |
| X-ray, CT, MRI, angiography | *Radiology* |
| USG, elastography | *USG* |
| ECG, echo | *Cardiology* |
| Report after each examination (mod) | *Documentation* |
| Report after each pharmacy customer (mod) | *Documentation* |

## Emergency

| Skill | Actions |
| -- | -- |
| *General medicine* | Physical examinations, visual test, blood pressure, temperature, blood and other basic sampling, oral and nasal cavity inspection, bandages, casts, orthoses, stabilization, filing reports |
| *Acute medicine* | FAST, heart monitoring, critical care echo, laryngoscopy, ophthalmoscopy, ear examination, audiometry (audiometer is not required in the doctor's office), incision and drainage, life support, desmopressin, emergency care, wound closure and foreign object removal (changed by mod, *General medicine* in vanilla) |
| *Advanced diagnosis* | Differential diagnosis (only hospitalized patients, when the level of clinic employees is limited) |
| *Receptionist* (nurse) | Questions at reception (mod) |
| *Patient care* (nurse) | Decision at reception (mod) |
| *Documentation* (nurse) | Registration of the patient after reception (mod) |

Most procedures list only *General medicine*, so it has the biggest effect on how many patients emergency can handle.

## Actions with their own timing

These do not use `GetActionTime`, so efficiency and changes of the action time formula do not affect them:

| Action | Timing |
| -- | -- |
| Interview, analytic interview, consultative examinations | Each doctor's line is shorter by 0.25 s per *General medicine* level |
| Chest listening | Listening takes 7 s - *General medicine* level (6 s - 2 s) |
| Prescriptions, medication | No skill |
| Urine and stool sampling | No skill |
| Defibrillation | No skill (mod requires a specialization of the doctor instead of *General medicine*; does not apply to staff helping a collapsed patient) |

*Diagnosis* skill does not make any of these actions faster. It affects how well the doctor narrows down the diagnosis, and the mod uses it for the minimum number of examinations (3 + skill level).

## Source

`ProcedureScript.GetActionTime` (replaced in `ProcedureScriptPatch`), `SkillSet.GetAnyApplicableSkillLevel`, `ProcedureScriptExamination*`, `ProcedureScriptTreatment*`, `ProcedureScriptExaminationReceptionFastPatch`, `ProcedureScriptDoctorFilingReportsPatch`, and `Procedures/Examinations.xml` and `Procedures/Treatments.xml` in the game database.
