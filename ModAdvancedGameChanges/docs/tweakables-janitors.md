# Janitors' tweakables
The points needed for janitors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES | int | 1 | 1 | | The base time in game minutes for janitor to clean tile with dirt (whole tile, regardless of dirt level). See [Cleaning time](#cleaning-time). |
| AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES | int | 5 | 1 | | The base time in game minutes for janitor to clean tile with blood (whole tile, regardless of dirt level). See [Cleaning time](#cleaning-time). |
| AGC_TWEAKABLE_JANITOR_CURRENT_ROOM_SKILL_POINTS | int | 2 | 1 | | The skill points to be added to SKILL_JANITOR_QUALIF_EFFICIENCY skill (and experience points) when a janitor finds a dirty tile in the current room. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |

## Vanilla tweakables
The mod changes or uses these vanilla tweakables:

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| TWEAKABLE_JANITOR_DEXTERITY_SKILL_POINTS | int | 1 (vanilla 5) | 1 | | The skill points to be added to SKILL_JANITOR_QUALIF_DEXTERITY skill after cleaning a tile. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| TWEAKABLE_MAIN_SKILL_POINTS | int | 5 (same as vanilla) | 1 | | The base skill points for janitors. When a janitor finds a dirty tile in other than the current room, SKILL_JANITOR_QUALIF_EFFICIENCY skill gets these points multiplied by random 0.25 - 0.75 (for the current room see `AGC_TWEAKABLE_JANITOR_CURRENT_ROOM_SKILL_POINTS`). When a janitor finds a dirty tile in any room, supervising janitor manager gets a random part of them to DLC_SKILL_JANITOR_SPEC_MANAGER skill. The tweakable is also used by vanilla game. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT | int | 10 | 1 | 100 | The maximum cleaning time bonus in percent for janitors supervised by janitor manager. Defined by *Hospital Services DLC*. See [Cleaning time](#cleaning-time). |

## Cleaning time
The cleaning time of a tile is calculated as:
1. the base time `AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES` or `AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES` by dirt type,
2. adjusted by janitor's SKILL_JANITOR_QUALIF_DEXTERITY skill and efficiency, see [Action time calculation](action-time-calculation.md),
3. multiplied by random value between 0.5 and 1.0, if janitor has *Chemist* perk,
4. shortened by bonus (at most 100 %), which is sum of:
   - **janitor manager bonus** if janitor is supervised by janitor manager: `TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT` divided by random value between 1 and (6 - manager's DLC_SKILL_JANITOR_SPEC_MANAGER skill level). With default value, the manager with skill level 5 gives always 10 % bonus, the manager with skill level 1 gives 2 - 10 % bonus,
   - **cart bonus** random between 0 % and 20 %, if janitor has cleaning cart available.
