# Non-linear employee leveling
The option **[AGC] Non-linear leveling** controls both non-linear employee leveling and [Non-linear skill leveling](non-linear-skill-leveling.md).
When the option is turned off, the vanilla employee and skill leveling is used (the [clinic employees level limit](#clinic-employees-level-limit) still applies, if turned on).

There are several differences between doctors and other staff employee levels, because doctors have 5 levels, while other staff have only 3 levels.

## Adding experience points
When an employee gets experience points for an action, the points are:
1. multiplied by vanilla tweakable `LEVELING_RATE_PERCENT` (default 45),
2. multiplied by 1.1 if employee has *Fast learner* perk, or by 0.9 if employee has *Slow learner* perk,
3. added to employee's points.

When the employee's points reach the points needed for next level, the employee gets the next level and the points are reset to 0 (points over the needed value are lost).
When the hospital has open *Training department*, the new level, the new specialization and the virtual levels are reached only after a passed trainee exam, see [Trainee exam](trainee-exam.md#level-up-after-exam).

## Doctors
The non-linear employee leveling for doctors is straightforward.

| Doctor's level | Points needed for next level | Default |
| -- | -- | --: |
| Intern		 | AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_1 | 30 000 |
| Resident		 | AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_2 | 60 000 |
| Attending	     | AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_3 | 120 000 |
| Fellow		 | AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_4 | 240 000 |
| Specialist	 | maximum level | |

In table you can see the points needed for each level, and the default values.
Simply put, the points needed for each level is double the previous level.

The doctor gains first specialization at `Resident` level and second specialization at `Fellow` level.
The level of clinic doctors can be limited, see [Clinic employees level limit](#clinic-employees-level-limit).

## Nurses, lab specialists and janitors
The nurses, lab specialists and janitors have only 3 employee levels instead of 5 as doctors.
To simulate same behavior as for doctors, there are added 2 virtual employee levels, see following tables.
The levels are virtual, because the game user interface supports only 3 levels for these employees.

The employee needs `LEVEL_POINTS_1 + LEVEL_POINTS_2` points to get from the first level to the second level, and `LEVEL_POINTS_3 + LEVEL_POINTS_4` points to get from the second level to the third level.
The points needed for next level reported to the game are this sum.

When the employee's points reach `LEVEL_POINTS_1` (first virtual level) and the employee does not have a specialization yet, the employee gains a random specialization,
similar as doctor gains first specialization at `Resident` level - after `AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_1`.
The second virtual level (`LEVEL_POINTS_3`) only splits the points needed for next level, there is no second specialization (unlike doctors at `Fellow` level).

### Nurses
The nurse needs `AGC_TWEAKABLE_NURSE_LEVEL_POINTS_1 + AGC_TWEAKABLE_NURSE_LEVEL_POINTS_2` points to
increase employee level from `Nursing intern` to `Registered nurse`.
The value is same as for doctors increasing from `Intern` to `Attending`.
Nurse gains specialization after `AGC_TWEAKABLE_NURSE_LEVEL_POINTS_1` points, randomly one of: *Receptionist*, *Medical surgery*, *Clinical specialist*.

| Nurse's level | Points needed for next level | Default |
| -- | -- | --: |
| Nursing intern | AGC_TWEAKABLE_NURSE_LEVEL_POINTS_1 | 30 000 |
| Nursing intern | AGC_TWEAKABLE_NURSE_LEVEL_POINTS_2 | 60 000 |
| Registered nurse | AGC_TWEAKABLE_NURSE_LEVEL_POINTS_3 | 120 000 |
| Registered nurse | AGC_TWEAKABLE_NURSE_LEVEL_POINTS_4 | 240 000 |
| Nurse specialist | maximum level | |

### Lab specialists
The lab specialist needs `AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 + AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_2` points to
increase employee level from `Junior scientist` to `Senior scientist`.
The value is same as for doctors increasing from `Intern` to `Attending`.
Lab specialist gains specialization after `AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1` points, randomly one of: *Biochemistry*, *USG*, *Cardiology*, *Neurology*.

| Lab specialist's level | Points needed for next level | Default |
| -- | -- | --: |
| Junior scientist | AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 | 30 000 |
| Junior scientist | AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_2 | 60 000 |
| Senior scientist | AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_3 | 120 000 |
| Senior scientist | AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4 | 240 000 |
| Master scientist | maximum level | |

### Janitors
The janitor needs `AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_1 + AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_2` points to
increase employee level from `Janitor` to `Senior janitor`.
The value is same as for doctors increasing from `Intern` to `Attending`.
Janitor gains specialization after `AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_1` points, randomly one of: *Vendor*, *Manager*.

| Janitor's level | Points needed for next level | Default |
| -- | -- | --: |
| Janitor | AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_1 | 30 000 |
| Janitor | AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_2 | 60 000 |
| Senior janitor | AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_3 | 120 000 |
| Senior janitor | AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_4 | 240 000 |
| Master janitor | maximum level | |

## Clinic employees level limit
When the option **[AGC] Limit clinic employees level** is turned on (default), employees working in clinic do not get over the level
`AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL` (default 3). To reach higher levels, the employee has to work in another room (e.g. on-call room or nurse station, janitor admin room for janitors).

The limit applies to all employees (doctors, nurses, lab specialists, janitors) by their assigned room, virtual levels are counted too:

| Limit | Doctors | Nurses, lab specialists, janitors |
| :-- | :-- | :-- |
| 1 | Intern | first level, without specialization |
| 2 | Resident | first level, with specialization |
| 3 | Attending | second level |
| 4 | Fellow | second level, with at least `LEVEL_POINTS_3` points |
| 5 | Specialist (no limit) | third level (no limit) |

Affected are:
- **janitors** of all departments (cleaning closets, gift shop), also of departments without clinic (*Intensive care unit*, *Pathology*),
- **other employees** assigned to clinic rooms of any department:
  - clinic departments: doctor's offices, reception,
  - *Radiology*: on-call room,
  - *Laboratories*: hematology, microbiology and histology lab,
  - *Administrative department*: pharmacy.

Not affected are:
- employees in **janitor admin room**, **trainee room** and **consultant room** (including janitors),
- doctors, nurses and lab specialists in rooms of hospitalization,
- employees without assigned room.

The employee on the allowed level:
- keeps the level and the points gathered so far, but does not gain more experience points (skills are improved as usual),
- does not take trainee exam, an exam pending from before (e.g. from previous workplace) is cancelled.

The employee is never demoted: an employee above the limit (e.g. hired with higher level, or moved from hospitalization) keeps his/her level and specializations.
After moving to a room without limit, the employee continues with the kept points.

The same option makes differential diagnosis unavailable for clinic patients, see [Differential diagnosis](tweakables-patients.md#differential-diagnosis).

## Employee leveling tweakables
The tweakable `AGC_TWEAKABLE_ALLOWED_CLINIC_EMPLOYEES_LEVEL` is described in [Miscellaneous tweakables](tweakables-miscellaneous.md).
All level points tweakables are `int` with minimum 1 and no maximum.

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_1 - AGC_TWEAKABLE_DOCTOR_LEVEL_POINTS_4 | int | 30000, 60000, 120000, 240000 | 1 | | The points needed for doctor's next level, see [Doctors](#doctors). |
| AGC_TWEAKABLE_NURSE_LEVEL_POINTS_1 - AGC_TWEAKABLE_NURSE_LEVEL_POINTS_4 | int | 30000, 60000, 120000, 240000 | 1 | | The points needed for nurse's (virtual) levels, see [Nurses](#nurses). |
| AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_1 - AGC_TWEAKABLE_LAB_SPECIALIST_LEVEL_POINTS_4 | int | 30000, 60000, 120000, 240000 | 1 | | The points needed for lab specialist's (virtual) levels, see [Lab specialists](#lab-specialists). |
| AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_1 - AGC_TWEAKABLE_JANITOR_LEVEL_POINTS_4 | int | 30000, 60000, 120000, 240000 | 1 | | The points needed for janitor's (virtual) levels, see [Janitors](#janitors). |
