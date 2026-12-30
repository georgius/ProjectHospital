# Pharmacy behavior
The pharmacy behavior is completely changed. The main change is possibility of pedestrians to go to pharmacy.
The pharmacy is the *Pharmacy* room in the *Administrative* department, so the [**Hospital Services DLC**](https://store.steampowered.com/app/1282550/Project_Hospital__Hospital_Services/) is required.

Customers of the pharmacy are patients and pedestrians. The pharmacy behavior is affected by several tweakables, see [Pharmacy tweakables](tweakables-pharmacy.md).

## Drugs
There are two kinds of drugs in the pharmacy:
- **unrestricted drugs** (drugs without prescription) - customer takes them from customer drug shelves,
- **restricted drugs** (drugs with prescription) - pharmacist brings them from pharmacist drug shelves.

## Visit of pharmacy
The visit of pharmacy is same for patients and pedestrians:
1. The customer goes to a random free place in the pharmacy. If there is no free place, the customer leaves.
2. The customer takes unrestricted drugs from customer drug shelves, one drug from one randomly selected free shelf. If there is no free shelf, the customer stops taking unrestricted drugs (the rest of them is not bought).
3. The customer gets in the pharmacy queue and sits on a free chair or stands on a free place in the pharmacy.
4. When it is the customer's turn and a pharmacist is free, the customer goes to the closest free pharmacist.
   - If the customer is waiting longer than `AGC_TWEAKABLE_PHARMACY_CUSTOMER_MAXIMUM_WAITING_TIME_MINUTES`, the customer leaves without payment.
   - If there is no pharmacist assigned to the pharmacy, the customer leaves without payment.
5. The pharmacist asks the customer, it takes `AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES`, see [Action time calculation](action-time-calculation.md).
   If the pharmacist has the *People person* perk, the perk is revealed. The perks of patient are revealed too.
6. For each restricted drug:
   1. the customer asks for the drug (shows prescription or pills),
   2. the pharmacist goes to a randomly selected one of the `AGC_TWEAKABLE_PHARMACY_PHARMACIST_CLOSEST_DRUG_SHELVES_COUNT` (default 4) free pharmacist drug shelves closest to him/her (if there are fewer free shelves, one of them; if there is no free shelf, the pharmacist waits for one),
   3. the pharmacist searches the drug, it takes `AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_MINUTES`, see [Action time calculation](action-time-calculation.md),
   4. the pharmacist gets `AGC_TWEAKABLE_PHARMACY_PHARMACIST_SEARCH_DRUG_SKILL_POINTS` skill points to `DLC_SKILL_LAB_SPECIALIST_SPEC_PHARMACOLOGY` skill and to employee level, see [Non-linear skill leveling](non-linear-skill-leveling.md),
   5. the pharmacist returns to workplace and asks the customer again (`AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES`). When the customer wants another restricted drug and the pharmacist has a critical need, the customer [returns to the queue](#return-to-queue).
7. The customer pays for all drugs, it takes `AGC_TWEAKABLE_PHARMACY_PHARMACIST_QUESTION_MINUTES`. The payment goes to the *Administrative* department.
8. The patient goes home, the pedestrian walks away from hospital. The pharmacist writes a [report](#report-of-dispensed-drugs).

The *Patients waiting for pharmacy* hospital statistic shows all customers in the pharmacy queue, including pedestrians.

## Return to queue
When the pharmacist returns with a drug, the customer wants another restricted drug and the pharmacist has a critical need (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`), the customer returns to the pharmacy queue and the pharmacist fulfills needs. It works like for patients of doctors in clinic. Unfulfilled needs decrease the efficiency, so serving of a customer with more drugs would take many hours without it.

- The customer is before customers who were not served yet. When more customers returned to the queue, the first returned customer is the first.
- The customer is served by the first free pharmacist, who asks the customer again and brings only the remaining drugs. The pharmacist who finishes the customer writes the report.
- The maximum waiting time starts again. When the customer waits longer, he/she leaves without payment also for drugs which were already brought.
- When the shift is already over, the customer does not return to the queue and the pharmacist finishes the customer.
- The customer does not return to the queue after the last restricted drug, critical needs are fulfilled before the [report](#report-of-dispensed-drugs).

## Report of dispensed drugs
After each customer who paid, the pharmacist writes a report at his/her own workplace in the pharmacy. The customer does not wait for it. The status of the pharmacist shows *Writing report of dispensed drugs* with the name of the customer. When the customer already left the map (pedestrians are removed after leaving), the name is not shown.

- The time is `AGC_TWEAKABLE_PHARMACY_REPORT_MINUTES` / skill ratio of *Documentation* / efficiency, see [Action time calculation](action-time-calculation.md):

| *Documentation* level | 75 % efficiency | 100 % efficiency |
| -- | -- | -- |
| 1 | 13.3 min | 10.0 min |
| 2 | 5.9 min | 4.4 min |
| 3 | 3.8 min | 2.9 min |
| 4 | 2.8 min | 2.1 min |
| 5 | 2.2 min | 1.7 min |

- The pharmacist serves the next customer when the report is finished, the other customers wait in the queue (or go to another free pharmacist).
- When the pharmacist has a critical need (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`), he/she fulfills all critical needs first, each of them once. The status shows *Fulfilling needs before report of dispensed drugs*. When the shift is already over, the needs are skipped and the pharmacist writes the report right away, because the pharmacist of the next shift waits for the workplace.
- When the hunger is critical, the report is skipped (without skill points) and the pharmacist goes to [staff lunch](needs-fulfilling.md#staff-lunch) at once.
- The pharmacist does not go home until the report is finished, also after the end of the shift or when dismissed.
- When the report is finished, the pharmacist gets `AGC_TWEAKABLE_PHARMACY_PHARMACIST_DOCUMENTATION_SKILL_POINTS` *Documentation* skill points.
- There is no report after a customer who left without payment.

## Patients
The patient goes to pharmacy when leaving hospital after being treated and after paying for treatment, if the pharmacy is available (there is a pharmacy with a pharmacist of the current shift in the hospital, the pharmacist can be busy; a pharmacist commuting, going home or in training does not count).
Otherwise the patient goes home directly.
The same applies to a treated patient released from hospitalization (e.g. from the observation room), when he/she has a prescribed drug or a symptom for which the pharmacy sells a drug.

- **Restricted drugs** are the drugs prescribed by doctor (planned treatments picked up in pharmacy). The patient pays their prices specified in game files.
- **Unrestricted drugs** are the drugs picked up in pharmacy for symptoms the patient still has. For each drug, the patient pays its price specified in game files and the drug suppresses the symptoms it treats.

## Pedestrians
The pedestrians going to pharmacy can be disabled by option *[AGC] Enable pedestrians go to pharmacy*.

The game simulates `AGC_TWEAKABLE_PEDESTRIAN_COUNT` pedestrians. At the start of each day, missing pedestrians are created and pedestrians over the count are removed (only pedestrians not walking at the moment).
Each pedestrian appears again after a random time between 0.5 and 2 game hours. Then the pedestrian:
- goes to pharmacy with probability `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_DAY_PERCENT` in day shift or `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_PROBABILITY_NIGHT_PERCENT` in night shift, if the pharmacy is available (there is a pharmacy with a pharmacist of the current shift in the hospital, the pharmacist can be busy; a pharmacist commuting, going home or in training does not count),
- otherwise in day shift walks around hospital, stays for a while and walks away,
- otherwise in night shift does not appear and tries again later.

The pedestrian buys:
- **unrestricted drugs**: random count between `1` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_UNRESTRICTED_ITEMS_MAXIMUM`, the price of each drug is random between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_UNRESTRICTED_ITEMS_PAYMENT_MAXIMUM`,
- **restricted drugs**: random count between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_BUY_RESTRICTED_ITEMS_MAXIMUM`, the price of each drug is random between `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MINIMUM` and `AGC_TWEAKABLE_PEDESTRIAN_PHARMACY_RESTRICTED_ITEMS_PAYMENT_MAXIMUM`.

The counts include both minimum and maximum. For example with default values, the pedestrian buys 1 to 5 unrestricted drugs and 0 to 3 restricted drugs.
