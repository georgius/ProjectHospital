# Doctors' tweakables
The points needed for doctors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_ALLOWED_CLINIC_DOCTORS_LEVEL | int | 3 | 1 | 5 | The maximum allowed level of clinic doctors in any department: 1 = Intern, 2 = Resident, 3 = Attending, 4 = Fellow, 5 = Specialist. It is applied if option **[AGC] Limit clinic doctors level** is turned on. The limit is applied when doctor gains experience points: a clinic doctor with level at or above this limit gets the limit level and loses the points gathered for next level. The limit is not applied when hiring doctors. |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_MINUTES | int | 5 | 1 | | The base time in game minutes for doctor to file a report. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_DOCTOR_FILLING_REPORT_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to doctor's main qualification skill after filing a report. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
