# Pharmacy behavior
The pharmacy behavior is completely changed. The main change is possibility of pedestrians to go to pharmacy.
There are several tweakables affecting pharmacy for all characters and several affecting pharmacy behavior for pedestrians.

## General pharmacy tweakables
The general pharmacy behavior for all characters is affected by these tweakables:

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES |
| Type | int |
| Default | 120 |
| Minimum | 1 |
| Maximum | |
| Description | The maximum waiting time in pharmacy in minutes for all characters. If character is waiting longer, the character leaves pharmacy without payment. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES |
| Type | int |
| Default | 1 |
| Minimum | 1 |
| Maximum | |
| Description | The base time in game minutes for pharmacist question. See more [Action time calculation](docs/action-time-calculation.md). |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES |
| Type | int |
| Default | 5 |
| Minimum | 1 |
| Maximum | |
| Description | The base time in game minutes for pharmacist to search drugs in shelfs. See more [Action time calculation](#action-time-calculation). |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS |
| Type | int |
| Default | 3 |
| Minimum | 1 |
| Maximum | |
| Description | The skill points to be added to `DLC_SKILL_LAB_SPECIALIST_SPEC_PHARMACOLOGY` and to employee level. |

## Patients
The patients buy prescribed drugs by doctor, the prices are specified in game files.
If there are another possible treatments for symptoms of diseases not presribed by doctor, patients buy them by prices specified in game files.

## Pedestrians
The pedestrians buy between `1` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM` (randomly) of non-restricted drugs by price randomly between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM`
and between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM` (randomly)
of prescribed drugs by price randomly between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM`.

### Pedestrian pharmacy tweakables
The pedestrian pharmacy behavior is affected by these tweakables:

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_COUNT |
| Type | int |
| Default | 15 |
| Minimum | 0 |
| Maximum | |
| Description | The pedestrians' count simulated by game. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT |
| Type | float |
| Default | 50 |
| Minimum | 0 |
| Maximum | 100 |
| Description | The probability in percent that pedestrian will go to pharmacy in day shift. In other case, pedestrian will just walk around hospital. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT |
| Type | float |
| Default | 10 |
| Minimum | 0 |
| Maximum | 100 |
| Description | The probability in percent that pedestrian will go to pharmacy in night shift. In other case, pedestrian will not appear. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM |
| Type | int |
| Default | 5 |
| Minimum | 1 |
| Maximum | |
| Description | The maximum count of non-restricted drugs (drugs without prescription) to be buyed by pedestrian. The minimum is hard coded to 1. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM |
| Type | int |
| Default | 0 |
| Minimum | 0 |
| Maximum | |
| Description | The minimum count of restricted drugs (drugs with prescription) to be buyed by pedestrian. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM |
| Type | int |
| Default | 3 |
| Minimum | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM |
| Maximum | |
| Description | The maximum count of restricted drugs (drugs with prescription) to be buyed by pedestrian. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM |
| Type | int |
| Default | 10 |
| Minimum | 0 |
| Maximum | |
| Description | The minimum payment for non-restricted drugs (drugs without prescription). |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM |
| Type | int |
| Default | 50 |
| Minimum | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM |
| Maximum | |
| Description | The maximum payment for non-restricted drugs (drugs without prescription). |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM |
| Type | int |
| Default | 60 |
| Minimum | 0 |
| Maximum | |
| Description | The minimum payment for restricted drugs (drugs with prescription). |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM |
| Type | int |
| Default | 130 |
| Minimum | AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM |
| Maximum | |
| Description | The maximum payment for restricted drugs (drugs with prescription). |