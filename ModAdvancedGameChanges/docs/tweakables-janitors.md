# Janitors' tweakables
The points needed for janitors' employee levels are described in [Non-linear employee leveling](non-linear-employee-leveling.md).

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES | int | 1 | 1 | | The base time in game minutes for janitor to clean tile with dirt (whole tile, regardless of dirt level). See [Cleaning time](#cleaning-time). |
| AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES | int | 5 | 1 | | The base time in game minutes for janitor to clean tile with blood (whole tile, regardless of dirt level). See [Cleaning time](#cleaning-time). |
| AGC_TWEAKABLE_JANITOR_CLOSE_TILE_SKILL_POINTS | int | 2 | 0 | 50 | The skill points to be added to SKILL_JANITOR_QUALIF_EFFICIENCY skill (and experience points) when a janitor starts cleaning a close dirty tile. The tile is close, when it was selected on the same floor in 5x5 tiles with the janitor in the center (from -2 to +2 in both directions). See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| AGC_TWEAKABLE_JANITOR_DISTANT_TILE_SKILL_POINTS | int | 1 | 0 | 50 | The skill points to be added to SKILL_JANITOR_QUALIF_EFFICIENCY skill (and experience points) when a janitor starts cleaning any other dirty tile in the current room or in other rooms. There are no points for a distant tile outside of these rooms (the closest dirty indoor tile on the floor or the closest dirty outdoor tile on the floor, when no room needs cleaning). See more [Non-linear skill leveling](non-linear-skill-leveling.md). |

## Vanilla tweakables
The mod changes or uses these vanilla tweakables:

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| TWEAKABLE_JANITOR_DEXTERITY_SKILL_POINTS | int | 1 (vanilla 5) | 1 | | The skill points to be added to SKILL_JANITOR_QUALIF_DEXTERITY skill after cleaning a tile. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| TWEAKABLE_REPEAT_ACTION_FREE_TIME_SKILL_POINTS | int | 5 (vanilla 20) | 1 | | The skill points for studying in free time (all employees, not only janitors), multiplied by random 0.0 - 1.0 and rounded down. See [Needs fulfilling](needs-fulfilling.md). |
| TWEAKABLE_MAIN_SKILL_POINTS | int | 5 (same as vanilla) | 1 | | The base skill points for janitor managers. When a janitor finds a dirty tile in any room, supervising janitor manager gets a random part of these points to DLC_SKILL_JANITOR_SPEC_MANAGER skill. The tweakable is also used by vanilla game. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |
| TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT | int | 10 | 1 | 100 | The maximum cleaning time bonus in percent for janitors supervised by janitor manager. Defined by *Hospital Services DLC*. See [Cleaning time](#cleaning-time). |

## Searching for dirty tile
After each cleaned tile the janitor searches for the next one in this order:
1. the current room - depends on SKILL_JANITOR_QUALIF_EFFICIENCY skill, the janitor with low skill often skips this step,
2. the dirtiest tile in rooms of janitor's department on the current floor,
3. the dirtiest tile in rooms of janitor's department on any floor,
4. the closest dirty indoor tile on the current floor (also corridors and rooms of other departments),
5. the closest dirty outdoor tile on the current floor (e.g. pavement, bridge or balcony), see [Cleaning outside](#cleaning-outside),
6. the closest dirty outdoor tile in locked area (e.g. public pavement across the road), only on the ground floor.

In each step the tiles with blood are first. Reserved rooms (e.g. during surgery) are skipped in steps 2 and 3.

If the janitor has assigned rooms, they are searched before steps 2 and 3 (on the current floor, then on any floor).
The janitor without assigned rooms prefers rooms without assigned janitors in steps 2 and 3.

### More janitors and the same tile
- The selected tile is not reserved while the janitor is going to it, another (e.g. closer) janitor can select it too.
- The tile is reserved when a janitor starts cleaning it. Reserved tiles are skipped when searching.
- When the tile is meanwhile cleaned or reserved by someone else, the janitor stops and searches for another tile. The tile is clean, when it is without blood and its dirt level is at most 10.

## Cleaning outside
When a janitor does not find any dirty tile inside, he/she cleans the closest dirty outdoor tile on the current floor (tiles with blood first). On upper floors these are e.g. bridges and balconies.
- Only floors which can get dirty are cleaned (e.g. pavement), not grass and roads.
- Tiles in locked area are cleaned only when there is no other dirty tile.
- Tiles on ambulance parking are not cleaned.
- Tiles which the janitor cannot reach are not cleaned.
- A janitor resting in free time returns to work because of tiles outside of department rooms (steps 4 - 6) only when they are on the floor with his/her workplace.

## Cleaning time
The cleaning time of a tile is calculated as:
1. the base time `AGC_TWEAKABLE_JANITOR_CLEANING_TIME_DIRT_MINUTES` or `AGC_TWEAKABLE_JANITOR_CLEANING_TIME_BLOOD_MINUTES` by dirt type,
2. adjusted by janitor's SKILL_JANITOR_QUALIF_DEXTERITY skill and efficiency, see [Action time calculation](action-time-calculation.md),
3. multiplied by random value between 0.5 and 1.0, if janitor has *Chemist* perk,
4. shortened by bonus (at most 100 %), which is sum of:
   - **janitor manager bonus** if janitor is supervised by janitor manager: `TWEAKABLE_JANITOR_MANAGER_CLEANING_BONUS_PERCENT` divided by random value between 1 and (6 - manager's DLC_SKILL_JANITOR_SPEC_MANAGER skill level). With default value, the manager with skill level 5 gives always 10 % bonus, the manager with skill level 1 gives 2 - 10 % bonus,
   - **cart bonus** random between 0 % and 20 %, if janitor has cleaning cart available.
