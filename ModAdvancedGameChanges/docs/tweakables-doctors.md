# Doctors' tweakables
The points needed for doctors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).
The level limit of clinic employees (`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL`) is described in [Clinic employees level limit](non-linear-employee-leveling.md#clinic-employees-level-limit).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES | int | 5 | 1 | | The base time in game minutes for doctor to file a report. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to doctor's main qualification skill after filing a report. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |

## Doctors in on-call rooms
Hospitalization is not finished in the mod yet. For now, doctors assigned to *On-call room* of any department do no medical work: they come to work, sit at their desk, fulfill their needs and go home.
They do not examine or treat hospitalized patients, do not operate and do not come to collapsed patients. Work already in progress in a saved game is finished.
Training selected by the player and [trainee exams](trainee-exam.md) (own exam, chief doctor in the committee) still work. The same applies to [nurses in nurse stations](tweakables-nurses.md#nurses-in-nurse-stations).

Consequences:
- hospitalized patients are not examined or treated. In the observation room they are transferred to another hospital after the [maximum time](tweakables-patients.md#observation-room),
- patients brought by ambulance stay where the ambulance left them, no nurse moves them to a bed,
- patients do not collapse, because no nurse is free for the rescue.

## Computer at the work desk
The computer at the work desk of doctors, nurses and lab specialists is on while the employee is at the desk or works in the same room (e.g. a doctor examines a patient). It shows documents when he/she works (doctors also when they have a patient) and a card game or a web page when he/she is idle. The computer is turned off when the employee leaves the room, or leaves the desk to fulfill needs, for free time or training.
