# Pharmacy behavior
The pharmacy behavior is completely changed. The main change is possibility of pedestrians to go to pharmacy.
There are several tweakables affecting pharmacy for all characters and several affecting pharmacy behavior for pedestrians.

## General pharmacy tweakables
The general pharmacy behavior for all characters is affected by these tweakables, see [General pharmacy tweakables](tweakables-pharmacy.md#general-pharmacy-tweakables).

## Patients
The patients buy prescribed drugs by doctor, the prices are specified in game files.
If there are another possible treatments for symptoms of diseases not presribed by doctor, patients buy them by prices specified in game files.

## Pedestrians
The pedestrians buy between `1` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM` (randomly) of non-restricted drugs by price randomly between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM`
and between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM` (randomly)
of prescribed drugs by price randomly between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM`.

### Pedestrian pharmacy tweakables
The pedestrian pharmacy behavior is affected by these tweakables, see [Pedestrian pharmacy tweakables](tweakables-pharmacy.md#pedestrian-pharmacy-tweakables).
