# Needs tweakables
See more about needs in [Needs fulfilling](needs-fulfilling.md).

The needs (bladder, boredom, hunger, rest) have values from 0 (fulfilled) to 100 (critical).
When a need is reduced by some value, the value is multiplied by a random percentage between `AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM` and `AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM`.

The penalties of needs to employee efficiency are described in [Action time calculation](action-time-calculation.md).

## Fulfilling needs

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD | float | 50 | 0 | 100 | The need threshold. A character with need above a random value between this threshold and 100 goes to fulfill the need. A need reduced below this threshold adds the *satisfied* satisfaction modifier of the need. Employee's free time with rest need above this threshold is spent by preferred activity (see `AGC_TWEAKABLE_NEED_REST_PREFERRED`). |
| AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL | float | 85 | AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD | 100 | The critical need threshold. A character with need above this threshold always goes to fulfill the need, an employee with any need at or above this threshold is not free for work. A need reduced below this threshold removes the *critical* satisfaction modifier of the need. *Hard worker* employees do not take free time for rest need unless it is above this threshold. |
| AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER | float | 40 | 0 | AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD | The need threshold of an employee who is already away from work because of another need. Each need at or above this value is fulfilled before the employee returns to work. See [More needs at once](needs-fulfilling.md#more-needs-at-once). |
| AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM | float | 50 | 0 | 100 | The minimum percentage of the value by which the need is reduced. |
| AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM | float | 100 | AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM | 100 | The maximum percentage of the value by which the need is reduced. |
| AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT | float | 50 | 0 | 100 | The maximum percentage of employees of the same department, shift, category (doctors, nurses, lab specialists, janitors) and part of the department (clinic or hospitalization), who can fulfill needs (toilet, food, staff lunch, planned break) at the same time (rounded down, at least one employee). Others continue in work until somebody returns. 100 means no limit. Employees with critical need ignore the limit. See [Maximum of employees fulfilling needs](needs-fulfilling.md#maximum-of-employees-fulfilling-needs). |

## Bladder

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NEED_BLADDER | float | 150 | 0 | | The value by which the bladder need is reduced after using toilet. |

## Boredom

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NEED_BOREDOM_USING_OBJECT | float | 70 | 0 | | The value by which the boredom need of patient is reduced after using an object (e.g. reading magazine, watching TV). |
| AGC_TWEAKABLE_NEED_BOREDOM_USING_PHONE | float | 30 | 0 | | The value by which the boredom need of patient is reduced after using phone. |
| AGC_TWEAKABLE_NEED_BOREDOM_YAWNING | float | 10 | 0 | | The value by which the boredom need of patient is reduced after yawning (when there is nothing else to do). |

## Hunger

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NEED_HUNGER | float | 40 | 0 | | The value by which the hunger need is reduced after using vending machine, water dispenser or snack in cafeteria (outside of staff lunch). |
| AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM | int | 5 | 0 | | The minimum payment of patient for using vending machine. |
| AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MAXIMUM | int | 10 | AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM | | The maximum payment of patient for using vending machine. |
| AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM | int | 2 | 0 | | The minimum payment of employee for using vending machine or snack in cafeteria (outside of staff lunch). |
| AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MAXIMUM | int | 5 | AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM | | The maximum payment of employee for using vending machine or snack in cafeteria (outside of staff lunch). |

## Staff lunch

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_CAFETERIA | float | 160 | 0 | | The value by which the hunger need of employee is reduced after eating lunch in cafeteria. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM | float | 80 | 0 | | The value by which the hunger need of employee is reduced after eating lunch in common room on a chair. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM_STANDING | float | 50 | 0 | | The value by which the hunger need of employee is reduced after eating lunch in common room standing, when there is no free chair. |
| AGC_TWEAKABLE_NEED_REST_LUNCH_CAFETERIA | float | 80 | 0 | | The value by which the rest need of employee is reduced after eating lunch in cafeteria (drinking coffee after lunch reduces it further). |
| AGC_TWEAKABLE_NEED_REST_LUNCH_COMMON_ROOM | float | 60 | 0 | | The value by which the rest need of employee is reduced after eating lunch in common room on a chair (drinking coffee after lunch reduces it further). |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES | float | 20 | 0 | | The time in game minutes of eating lunch. Employees with *Hedonist* perk eat twice as long. Used also for [meals of hospitalized patients](tweakables-nurses.md#food-for-hospitalized-patients) (at least 5 seconds of real time at normal speed). |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COFFEE_TIME_MINUTES | float | 10 | 0 | | The time in game minutes of drinking coffee after lunch. Drinking coffee reduces rest need by `AGC_TWEAKABLE_NEED_REST_OTHER`. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM | int | 5 | 0 | | The minimum payment of employee for meal. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MAXIMUM | int | 10 | AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM | | The maximum payment of employee for meal. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM | int | 2 | 0 | | The minimum payment of employee for snack. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MAXIMUM | int | 6 | AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM | | The maximum payment of employee for snack. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM | int | 0 | 0 | | The minimum payment of employee for juice. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MAXIMUM | int | 2 | AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM | | The maximum payment of employee for juice. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM | int | 2 | 0 | | The minimum payment of employee for coffee. |
| AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MAXIMUM | int | 6 | AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM | | The maximum payment of employee for coffee. |

## Rest

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_NEED_REST_MINUTES | float | 20 | 0 | | The time in game minutes of employee's free time activity (resting, studying, playing games). |
| AGC_TWEAKABLE_NEED_REST_PREFERRED | float | 100 | 0 | | The value by which the rest need is reduced after preferred free time activity: studying for employees with *Scholar* perk, playing games for employees with *Gamer* perk, resting for other employees. |
| AGC_TWEAKABLE_NEED_REST_OTHER | float | 50 | 0 | | The value by which the rest need is reduced after other free time activity, after drinking coffee at lunch and at the end of trainee exam break (see [Trainee exam](trainee-exam.md#exam-questions)). |
| AGC_TWEAKABLE_NEED_REST_WORKROOM_PERCENT | float | 70 | 0 | 100 | The percentage of the rest need reduction, when the employee takes the break in own workroom instead of common room (see [Rest](needs-fulfilling.md#rest)). 70 means 70 % of the usual reduction, 100 means no penalty. |
| AGC_TWEAKABLE_NEED_REST_BREAKS | int | 2 | 0 | 5 | The number of planned breaks of employees in a shift, evenly spaced in the working time. Employees with *Hard worker* perk do not have planned breaks. 0 means no planned breaks, then all employees rest only when the rest need is critical. See [Planned breaks](needs-fulfilling.md#planned-breaks). |
| AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED | float | 20 | 0 | 100 | The planned break is skipped when the rest need of the employee is below this value at the time of the break. 0 means no break is skipped. See [Planned breaks](needs-fulfilling.md#planned-breaks). |
