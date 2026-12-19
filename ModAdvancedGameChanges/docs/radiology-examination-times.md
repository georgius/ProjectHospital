# Radiology examination times

Estimated time needed to examine one patient on each radiology device. The numbers are calculated from the game's procedure scripts and animation lengths, they were not measured in the game.

## With mod changes (default settings)

| Examination | Real time (seconds) | Novice | Average | Expert |
| -- | -- | -- | -- | -- |
| X-ray (including barium swallow) | 28 + 3T | 171 min | 57 min | 31 min |
| CT | 25 + 3T | 170 min | 56 min | 30 min |
| MRI | 26 + 3T | 170 min | 56 min | 30 min |
| CT enterography | 36 + 3T | 174 min | 60 min | 34 min |
| Angiography | 29 + 2T | 118 min | 42 min | 25 min |
| USG, elastography, ECG, echo | 20 + T | 61 min | 23 min | 15 min |

Novice, average and expert times are in in-game minutes. At normal speed, 1 real second is 24 in-game seconds (0.4 minute).

T is the action time with base time 20 seconds, see [Action time calculation](action-time-calculation.md). It is calculated once, when the examination starts:

`T = 20 seconds / skill ratio / efficiency`, where `skill ratio = (skill level - 1) / 4 + AGC_TWEAKABLE_SKILL_RATIO_MINIMUM`

| Employee | Skill level | Skill ratio | Efficiency | T |
| -- | -- | -- | -- | -- |
| Novice | 1 | 0.2 | 75 % | 133 s |
| Average | 3 | 0.7 | 75 % | 38 s |
| Expert | 5 | 1.2 | 100 % | 17 s |

## Comparison with vanilla (mod changes disabled)

`T = 20 seconds / skill level / efficiency` in vanilla, i.e. 27 s (novice), 9 s (average) and 4 s (expert). Times are mod / vanilla in in-game minutes:

| Examination | Novice | Average | Expert |
| -- | -- | -- | -- |
| X-ray (including barium swallow) | 171 / 43 | 57 / 22 | 31 / 16 |
| CT | 170 / 42 | 56 / 21 | 30 / 15 |
| MRI | 170 / 42 | 56 / 21 | 30 / 15 |
| CT enterography | 174 / 47 | 60 / 25 | 34 / 19 |
| Angiography | 118 / 33 | 42 / 19 | 25 / 15 |
| USG, elastography, ECG, echo | 61 / 19 | 23 / 12 | 15 / 10 |

Vanilla divides the base time by skill level (1 - 5), the mod by skill ratio (0.2 - 1.2 in default settings). With the same base time and efficiency, the mod is more than 4 times slower at every skill level:

| Skill level | Skill ratio | T vanilla (75 % efficiency) | T mod (75 % efficiency) | Mod / vanilla |
| -- | -- | -- | -- | -- |
| 1 | 0.20 | 26.7 s | 133.3 s | 5.00 |
| 2 | 0.45 | 13.3 s | 59.3 s | 4.44 |
| 3 | 0.70 | 8.9 s | 38.1 s | 4.29 |
| 4 | 0.95 | 6.7 s | 28.1 s | 4.21 |
| 5 | 1.20 | 5.3 s | 22.2 s | 4.17 |

This affects every vanilla script that calls `GetActionTime` with a fixed vanilla base time and is not changed by the mod, not only radiology:

| Scripts | Base time |
| -- | -- |
| Examinations: `General`, `GeneralEquipment`, `OptionalEquipment`, `SmallEquipment`, `SpecialEquipment`, `VisualTest`, `Xray`, `Radiology`, `Angiography` | 20 |
| Treatments: `TreatmentProcedure`, `TreatmentStabilization`, `TreatmentStabilizationICU` | 20 |
| Surgeries: `TreatmentSurgery*` | 10 for the first doctor, 8 for the other staff |
| Autopsy: `DLCProcedureScriptAutopsy` | `TWEAKABLE_AUTOSPY_TIME_CONSTANT` |

Actions with base times from the mod's tweakables (reception, filing reports, pharmacy, cleaning) use the same `GetActionTime`, but their base times were chosen for the mod's formula. Changing the formula changes them too.

## Notes

- Used skill: *Radiology* for X-ray, CT, MRI and angiography, *USG* for USG and elastography, *Cardiology* for ECG and echo.
- With mod changes, an average radiologist examines about 1 patient per in-game hour in one X-ray, CT or MRI room (vanilla nearly 3), if patients come without gaps.
- Walking inside the room (7 - 11 seconds, included in the tables) and handling of the ECG device are guesses. Larger rooms are slower.
- Not included: walking to radiology, stretcher transport and waiting. An aggressive patient adds about 5 seconds.

## Source

| Examination | Game class |
| -- | -- |
| X-ray | `ProcedureScriptExaminationXray` |
| CT, MRI | `ProcedureScriptExaminationRadiology` |
| Angiography | `ProcedureScriptExaminationAngiography` |
| USG, elastography, ECG, echo | `ProcedureScriptExaminationGeneralEquipment` |

T is calculated by `ProcedureScript.GetActionTime` (replaced in `ProcedureScriptPatch`), efficiency by `EmployeeComponent.GetEfficiencyPercent` (replaced in `EmployeeComponentPatch`). `DurationHours` of these examinations is 0 in the game database, so the time comes only from the scripts.
