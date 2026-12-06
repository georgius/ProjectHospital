# Tweakables
The **Advanced game changes** mod has many tweakable values.
See following list of tweakables, their default values and description grouped by category.

## Changing tweakables
The tweakables are stored in `Database\ModTweakables.xml` file in the mod folder. To change a tweakable, edit its `<Value>` in the file and restart the game.
The file also overrides some vanilla tweakables, they are described in the category pages (marked as vanilla).

The tweakables are validated when the game loads settings. If any tweakable is missing or has invalid value (e.g. out of its minimum - maximum range),
the error is written to the game log file (`output_log.txt`) and **the whole mod is disabled**, not only the affected feature.
If the mod seems to do nothing, check the game log file for lines starting with `AGC:`.

## Tweakables by category
- [Doctors' tweakables](tweakables-doctors.md)
- [Nurses' tweakables](tweakables-nurses.md)
- [Lab specialists' tweakables](tweakables-lab-specialists.md)
- [Janitors' tweakables](tweakables-janitors.md)
- [Patients' tweakables](tweakables-patients.md)
- [Pharmacy tweakables](tweakables-pharmacy.md)
- [Needs tweakables](tweakables-needs.md)
- [Miscellaneous tweakables](tweakables-miscellaneous.md)

## Tweakables described with features
- [Non-linear skill leveling](non-linear-skill-leveling.md#skill-leveling-tweakables) - skill intervals and skill points
- [Non-linear employee leveling](non-linear-employee-leveling.md#employee-leveling-tweakables) - points needed for employee levels
- [Action time calculation](action-time-calculation.md) - employee efficiency and minimum skill ratio
