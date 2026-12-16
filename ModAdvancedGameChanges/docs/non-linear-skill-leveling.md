# Non-linear skill leveling
The non-linear skill leveling is similar to non-linear employee level.
It is controlled by main tweakable `AGC_TWEAKABLE_SKILL_LEVELS` and several other tweakables.
The option **[AGC] Non-linear leveling** controls both non-linear skill leveling and [Non-linear employee leveling](non-linear-employee-leveling.md).
When the option is turned off, the vanilla skill and employee leveling is used.

## Skill intervals
The skill level is a decimal number from 1.0 to 5.0. The range is split into `AGC_TWEAKABLE_SKILL_LEVELS` equal intervals,
each interval has its own `AGC_TWEAKABLE_SKILL_POINTS_X` (intervals are counted from 0) - the skill points needed to raise the skill by one whole level (1.0) while the skill level is in the interval.
Filling an interval needs `AGC_TWEAKABLE_SKILL_POINTS_X` multiplied by the interval width (4.0 / `AGC_TWEAKABLE_SKILL_LEVELS`).

With default values (5 intervals, each 0.8 skill level wide):

| Skill level | Points per whole skill level | Default | Points needed to fill interval |
| -- | -- | --: | --: |
| 1.0 - 1.8 | AGC_TWEAKABLE_SKILL_POINTS_0 | 450 | 360 |
| 1.8 - 2.6 | AGC_TWEAKABLE_SKILL_POINTS_1 | 900 | 720 |
| 2.6 - 3.4 | AGC_TWEAKABLE_SKILL_POINTS_2 | 1 800 | 1 440 |
| 3.4 - 4.2 | AGC_TWEAKABLE_SKILL_POINTS_3 | 3 600 | 2 880 |
| 4.2 - 5.0 | AGC_TWEAKABLE_SKILL_POINTS_4 | 7 200 | 5 760 |

Simply put, each interval needs double the points of the previous interval, so raising a skill from 1.0 to 5.0 needs 11 160 points.

## Adding skill points
When an employee gets skill points for an action (the points are specified by tweakables of the action, e.g. `AGC_TWEAKABLE_NURSE_RECEPTION_QUESTION_SKILL_POINTS`), the points are:
1. increased by extra leveling percent of the skill specified in game files, if `AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT` is 1,
2. multiplied by 1.3 if employee has *Fast learner* perk, or by 0.7 if employee has *Slow learner* perk,
3. divided by `AGC_TWEAKABLE_SKILL_POINTS_X` of the current interval and added to skill level.

The skill level never goes above 5.0.

## Skill leveling tweakables

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_SKILL_LEVELS | int | 5 | 1 | | The count of equal intervals the skill level range (1.0 - 5.0) is split into. For each interval there must be `AGC_TWEAKABLE_SKILL_POINTS_X` tweakable, from `AGC_TWEAKABLE_SKILL_POINTS_0` to `AGC_TWEAKABLE_SKILL_POINTS_(AGC_TWEAKABLE_SKILL_LEVELS - 1)`. |
| AGC_TWEAKABLE_SKILL_POINTS_0 | int | 450 | 1 | | The skill points needed to raise the skill by one whole level (1.0) in the interval 0 (with default values skill level 1.0 - 1.8). |
| AGC_TWEAKABLE_SKILL_POINTS_1 | int | 900 | 1 | | The skill points needed to raise the skill by one whole level (1.0) in the interval 1 (with default values skill level 1.8 - 2.6). |
| AGC_TWEAKABLE_SKILL_POINTS_2 | int | 1800 | 1 | | The skill points needed to raise the skill by one whole level (1.0) in the interval 2 (with default values skill level 2.6 - 3.4). |
| AGC_TWEAKABLE_SKILL_POINTS_3 | int | 3600 | 1 | | The skill points needed to raise the skill by one whole level (1.0) in the interval 3 (with default values skill level 3.4 - 4.2). |
| AGC_TWEAKABLE_SKILL_POINTS_4 | int | 7200 | 1 | | The skill points needed to raise the skill by one whole level (1.0) in the interval 4 (with default values skill level 4.2 - 5.0). |
| AGC_TWEAKABLE_ENABLE_EXTRA_LEVELING_PERCENT | int | 0 | 0 | 1 | Enables (1) or disables (0) the extra leveling percent specified in game files for skill. When enabled, the skill points are multiplied by (100 + extra leveling percent) / 100. |
