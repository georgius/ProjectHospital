# Radiology examination times

Estimated time needed to examine one patient on each radiology device. The numbers are calculated from the game's procedure scripts and animation lengths, they were not measured in the game.

## With mod changes (default settings)

| Examination | Real time (seconds) | Novice | Average | Expert |
| -- | -- | -- | -- | -- |
| X-ray (including barium swallow) | 28 + 3T | 91 min | 34 min | 21 min |
| CT | 25 + 3T | 90 min | 33 min | 20 min |
| MRI | 26 + 3T | 90 min | 33 min | 20 min |
| CT enterography | 36 + 3T | 94 min | 37 min | 24 min |
| Angiography | 29 + 2T | 65 min | 27 min | 18 min |
| USG, elastography, ECG, echo | 20 + T | 35 min | 16 min | 11 min |

Novice, average and expert times are in in-game minutes. At normal speed, 1 real second is 24 in-game seconds (0.4 minute).

T is the action time with base time `AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME` (default 10 seconds), see [Action time calculation](action-time-calculation.md). The base time is used for lab specialists of *Radiology* department; USG, elastography, ECG and echo done in other departments have base time 20 seconds (61 / 23 / 15 minutes). The same applies to shock wave lithotripsy, the only treatment done in *Radiology* department (not in the table, it uses T once and *USG* skill). T is calculated once, when the examination starts:

`T = base time / skill ratio / efficiency`, where `skill ratio = (skill level - 1) / 4 + AGC_TWEAKABLE_SKILL_RATIO_MINIMUM`

| Employee | Skill level | Skill ratio | Efficiency | T (base time 10) | T (base time 20) |
| -- | -- | -- | -- | -- | -- |
| Novice | 1 | 0.2 | 75 % | 67 s | 133 s |
| Average | 3 | 0.7 | 75 % | 19 s | 38 s |
| Expert | 5 | 1.2 | 100 % | 8 s | 17 s |

Skill level is the level of the used skill, not the employee's level. Novice is a lab specialist who just gained the specialization (exam level 2), the skill starts at level 1.0.

### Report

After each examination the lab specialist writes a report at his/her own desk, the examination room is free and a clinic patient waits for the results. The time is not included in the table above, but it has to be added to get the time the lab specialist is occupied. It has the same formula with base time `AGC_TWEAKABLE_RADIOLOGY_REPORT_MINUTES` (default 5 in-game minutes) and *Documentation* skill:

| *Documentation* level | 75 % efficiency | 100 % efficiency |
| -- | -- | -- |
| 1 | 33.3 min | 25.0 min |
| 2 | 14.8 min | 11.1 min |
| 3 | 9.5 min | 7.1 min |
| 4 | 7.0 min | 5.3 min |
| 5 | 5.6 min | 4.2 min |

## Comparison with vanilla (mod changes disabled)

Without the report, which vanilla does not have.

`T = 20 seconds / skill level / efficiency` in vanilla, i.e. 27 s (novice), 9 s (average) and 4 s (expert). Times are mod / vanilla in in-game minutes:

| Examination | Novice | Average | Expert |
| -- | -- | -- | -- |
| X-ray (including barium swallow) | 91 / 43 | 34 / 22 | 21 / 16 |
| CT | 90 / 42 | 33 / 21 | 20 / 15 |
| MRI | 90 / 42 | 33 / 21 | 20 / 15 |
| CT enterography | 94 / 47 | 37 / 25 | 24 / 19 |
| Angiography | 65 / 33 | 27 / 19 | 18 / 15 |
| USG, elastography, ECG, echo | 35 / 19 | 16 / 12 | 11 / 10 |

Vanilla divides the base time by skill level (1 - 5), the mod by skill ratio (0.2 - 1.2 in default settings). With the same base time and efficiency, the mod is more than 4 times slower at every skill level (table for base time 20 seconds):

| Skill level | Skill ratio | T vanilla (75 % efficiency) | T mod (75 % efficiency) | Mod / vanilla |
| -- | -- | -- | -- | -- |
| 1 | 0.20 | 26.7 s | 133.3 s | 5.00 |
| 2 | 0.45 | 13.3 s | 59.3 s | 4.44 |
| 3 | 0.70 | 8.9 s | 38.1 s | 4.29 |
| 4 | 0.95 | 6.7 s | 28.1 s | 4.21 |
| 5 | 1.20 | 5.3 s | 22.2 s | 4.17 |

This affects every vanilla script that calls `GetActionTime` with a fixed vanilla base time and is not changed by the mod. Examinations and treatments in *Radiology* department are no longer affected, they use `AGC_TWEAKABLE_RADIOLOGY_PROCEDURE_BASE_TIME`:

| Scripts | Base time |
| -- | -- |
| Examinations: `General`, `GeneralEquipment` (outside *Radiology* department), `OptionalEquipment`, `SmallEquipment`, `SpecialEquipment`, `VisualTest` | 20 |
| Treatments: `TreatmentProcedure` (outside *Radiology* department), `TreatmentStabilization`, `TreatmentStabilizationICU` | 20 |
| Surgeries: `TreatmentSurgery*` | 10 for the first doctor, 8 for the other staff |
| Autopsy: `DLCProcedureScriptAutopsy` | `TWEAKABLE_AUTOSPY_TIME_CONSTANT` |

Actions with base times from the mod's tweakables (reception, filing reports, pharmacy, cleaning) use the same `GetActionTime`, but their base times were chosen for the mod's formula. Changing the formula changes them too.

## Notes

- Used skill: *Radiology* for X-ray, CT, MRI and angiography, *USG* for USG and elastography, *Cardiology* for ECG and echo.
- With mod changes, an average radiologist (with average *Documentation*) examines about 1.4 patients per in-game hour including reports (vanilla nearly 3), if patients come without gaps. Walking between the examination room and the desk is not included. The room is not occupied during reports, more lab specialists can use one X-ray, CT or MRI room.
- Walking inside the room (7 - 11 seconds, included in the tables) and handling of the ECG device are guesses. Larger rooms are slower.
- Not included: walking to radiology, stretcher transport and waiting. An aggressive patient adds about 5 seconds.

## Source

| Examination | Game class |
| -- | -- |
| X-ray | `ProcedureScriptExaminationXray` |
| CT, MRI | `ProcedureScriptExaminationRadiology` |
| Angiography | `ProcedureScriptExaminationAngiography` |
| USG, elastography, ECG, echo | `ProcedureScriptExaminationGeneralEquipment` |
| Report | `ProcedureScriptRadiologyReport` (mod) |

T is calculated by `ProcedureScript.GetActionTime` (replaced in `ProcedureScriptPatch`), efficiency by `EmployeeComponent.GetEfficiencyPercent` (replaced in `EmployeeComponentPatch`). `DurationHours` of these examinations is 0 in the game database, so the time comes only from the scripts.
