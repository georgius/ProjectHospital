# Doctors' tweakables
The points needed for doctors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The level limit of clinic employees (`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL`) is described in [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES | int | 5 | 1 | | The base time in game minutes for doctor to file a report. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to doctor's main qualification skill after filing a report. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |

## Computer at the work desk
The computer at the work desk of doctors, nurses and lab specialists is on while the employee is at the desk or works in the same room (e.g. a doctor examines a patient). It shows documents when he/she works (doctors also when they have a patient) and a card game or a web page when he/she is idle. The computer is turned off when the employee leaves the room, or leaves the desk to fulfill needs, for free time or training.
