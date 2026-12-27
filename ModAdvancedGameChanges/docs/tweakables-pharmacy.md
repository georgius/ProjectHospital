# Pharmacy tweakables
See more about pharmacy in [Pharmacy behavior](pharmacy-behavior.md).

## General pharmacy tweakables
These tweakables affect pharmacy behavior for all characters.

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES | int | 120 | 1 | | The maximum waiting time in pharmacy in game minutes for all characters. If character is waiting longer, the character leaves pharmacy without payment. |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES | int | 1 | 1 | | The base time in game minutes for pharmacist question. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT | int | 4 | 1 | 20 | The count of the closest free pharmacist drug shelves, from which the pharmacist randomly chooses one for each restricted drug, 1 = always the closest one. See [Visit of pharmacy](pharmacy-behavior.md#visit-of-pharmacy). |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES | int | 5 | 1 | | The base time in game minutes for pharmacist to search drugs in shelves. See more [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES | int | 2 | 1 | 60 | The base time in game minutes of writing report after each served customer, changed by *Documentation* skill and efficiency. See [Report of dispensed drugs](pharmacy-behavior.md#report-of-dispensed-drugs) and [Action time calculation](action-time-calculation.md). |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS | int | 2 | 0 | 50 | The skill points to be added to SKILL_LAB_SPECIALIST_QUALIF_DOCUMENTATION (*Documentation*) skill of the pharmacist for each finished report of served customer, without experience points, 0 = no points. See [Documentation](tweakables-lab-specialists.md#documentation). |
| AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS | int | 3 | 1 | | The skill points to be added to DLC_SKILL_LAB_SPECIALIST_SPEC_PHARMACOLOGY skill and to employee level after searching drugs. See more [Non-linear skill leveling](non-linear-skill-leveling.md). |

## Pedestrian pharmacy tweakables
These tweakables affect pharmacy behavior for pedestrians.

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_PEDESTRIAN_COUNT | int | 15 | 0 | | The pedestrians' count simulated by game. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT | float | 50 | 0 | 100 | The probability in percent that pedestrian will go to pharmacy in day shift. In other case, pedestrian will just walk around hospital. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT | float | 10 | 0 | 100 | The probability in percent that pedestrian will go to pharmacy in night shift. In other case, pedestrian will not appear. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM | int | 5 | 1 | | The maximum count of non-restricted drugs (drugs without prescription) to be bought by pedestrian. The minimum is hard coded to 1. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM | int | 0 | 0 | | The minimum count of restricted drugs (drugs with prescription) to be bought by pedestrian. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM | int | 3 | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM | | The maximum count of restricted drugs (drugs with prescription) to be bought by pedestrian. |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM | int | 10 | 0 | | The minimum payment for non-restricted drugs (drugs without prescription). |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM | int | 50 | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM | | The maximum payment for non-restricted drugs (drugs without prescription). |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM | int | 60 | 0 | | The minimum payment for restricted drugs (drugs with prescription). |
| AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM | int | 130 | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM | | The maximum payment for restricted drugs (drugs with prescription). |
