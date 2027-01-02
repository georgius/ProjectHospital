# Needs fulfilling
The fulfilling of needs of patients and employees is completely changed.
The needs are affected by several tweakables, see [Needs tweakables](tweakables-needs.md).

## Needs
The needs have values from 0 (fulfilled) to 100 (critical) and grow over time:

| Need | Characters | Fulfilled by |
| :-- | :-- | :-- |
| Bladder | patients, employees | using toilet |
| Boredom | patients | using distraction object, using phone, yawning |
| Hunger | patients, employees | using vending machine or water dispenser, snack in cafeteria, staff lunch (employees only) |
| Rest | employees | free time |

The mod doubles the growth of rest need compared to the vanilla game.

## When characters go to fulfill needs
The needs are checked from the highest one. When an employee has more critical needs (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`), they are fulfilled in this order: bladder, hunger, rest. A character goes to fulfill a need when:
- the need is above a random value between `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD` and 100, or
- the need is above `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`,

and the procedure fulfilling the need is available (e.g. there is a free toilet).

The procedure is planned (the objects are reserved) and it starts when the character has nothing else to do
(when an employee goes home before it starts, the plan is cancelled and the objects are free for others):
- **patients** check their needs when they are idle or waiting standing in waiting room,
- **employees** check their needs when they are free, before going to workplace or training. An employee with any need at or above `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL` is not free for work.
  - a **doctor** with such need does not continue with the current patient: between procedures in doctor's office (examinations, treatments)
    the patient's doctor is cleared (also a doctor assigned by player) and the patient goes to the waiting room, where another free doctor can take him/her.
    The released patient goes before new patients of the same priority in the waiting room queue, together with patients after the interview (see [waiting rooms](tweakables-patients.md#waiting-rooms)),
    until a doctor calls him/her (satisfaction modifier `AGC_SAT_MOD_PATIENT_DOCTOR_RELEASED`, *doctor took a break*, no effect on satisfaction, kept with saved game).
    A patient leaving the queue to fulfill own needs keeps his/her place: the waiting time, which orders patients of the same priority and progress, keeps counting while the patient fulfills needs.
    The doctor fulfills the need as soon as he/she is idle. A patient in the waiting room with an assigned doctor with such need is not called by the doctor,
    the doctor is cleared and another free doctor can take the patient. Hospitalized patients are not affected.
    Without this, a doctor with a long chain of procedures of one patient could not fulfill needs for hours, and procedures took longer and longer
    (efficiency falls with needs, see [Action time calculation](action-time-calculation.md)).
  - a **nurse** or **lab specialist** with such need is not chosen for a new patient (receptionist, treatment, pharmacist), the patient is served by another free one
    or waits in the queue; they do not keep a clinic patient across procedures, so a patient never has to be released.

When a hospitalized patient is collapsed, doctors and nurses who can stabilize him/her in the trauma center start only critical needs, see [Collapse of hospitalized patients](tweakables-patients.md#collapse-of-hospitalized-patients).

Rest need is different: employees rest in [planned breaks](#planned-breaks), or when the rest need is above `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`. Employees with *Hard worker* perk do not have planned breaks.

### More needs at once
Most of the time is spent by walking, so an employee who already left work because of a need or a planned break fulfills also other needs before returning:
- toilet and food or staff lunch, when the need is at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_TOGETHER` (default 40),
- the next planned break, when the rest need is at least this value and the break starts in less than half of the time between breaks (2 hours with 2 breaks in 12 hour shift).

Each need is fulfilled only once before returning, unless it is critical. When somebody else takes the vending machine or other food on the way, the employee looks for another free one. The [maximum of employees](#maximum-of-employees-fulfilling-needs) is not checked again, the employee is counted as one until he/she returns to work.
Nurses who have to bring [food to patients](tweakables-nurses.md#food-for-hospitalized-patients) return after the first need as before.

### Maximum of employees fulfilling needs
Only `AGC_TWEAKABLE_FULFILL_NEEDS_MAXIMUM_EMPLOYEES_PERCENT` of colleagues (rounded down, at least one) can fulfill needs at the same time. All needs count together: toilet, food, staff lunch, planned break and rest because of critical rest need.
Colleagues are employees of the same:
- department and shift,
- category: doctors, nurses, lab specialists, janitors,
- part of the department: hospitalization (desk in *On-call room*, *Nurses station* or an examination room of the department for hospitalized patients, e.g. sonography or cardiovascular unit) or clinic (all other rooms, also reception, laboratories and radiology).

For example 2 nurses in *Nurses station* go to toilet, lunch or break one after another, regardless of doctors and of nurses at reception.

When the maximum is reached:
- other employees continue in their work and are free for new work, until somebody returns or their need is critical,
- a **critical need** (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`) ignores the maximum, but the employee fulfilling it is counted for others,
- a planned break is postponed. It is skipped as usual, when the rest need is too low (see [planned breaks](#planned-breaks)).

There is no limit for an employee who is the only one in the group in the shift. Free time of employees without work and breaks in trainee exam are not limited.

## Own department
Employees prefer toilets and common rooms (also for staff lunch) of their own department.

When option *[AGC] Patients go through emergency* is on, clinic offices of specialized departments are usually in the area of *Emergency*, while the rest of the department can be far away.
Employees working in clinic offices of specialized departments therefore use *Emergency* as their own department too: from both departments the closer place is used.
It does not apply to other employees of the department (e.g. in inpatient offices or on-call room), and when *Emergency* is closed.

## Need reduction
When a need is fulfilled, it is reduced by a value specified by tweakable of the activity (e.g. `AGC_TWEAKABLE_NEED_BLADDER`),
multiplied by a random percentage between `AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MINIMUM` and `AGC_TWEAKABLE_FULFILL_NEEDS_REDUCTION_MAXIMUM`.

When the need is reduced:
- below `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`, the *critical* satisfaction modifier of the need is removed (e.g. *Tired*),
- below `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD`, the *satisfied* satisfaction modifier of the need is added (e.g. *Rested*).

## Bladder
The character goes to the closest free toilet:
1. in his/her department (see [own department](#own-department)) on the same floor,
2. in any department on the same floor,
3. in any department on any floor (closest floor first).

Patients waiting in *Radiology* prefer toilets of *Radiology*, participants of trainee exam prefer toilets of *Training department*. Toilets of other closed departments are not used.

The character uses toilet, the bladder need is reduced by `AGC_TWEAKABLE_NEED_BLADDER`.

## Boredom
The patient:
- when sitting, uses phone for a while, the boredom need is reduced by `AGC_TWEAKABLE_NEED_BOREDOM_USING_PHONE`, the patient is *Entertained*,
- otherwise uses the closest free distraction object in the room (e.g. magazines, TV), the boredom need is reduced by `AGC_TWEAKABLE_NEED_BOREDOM_USING_OBJECT`, the patient is *Entertained*,
- otherwise sits on the closest free chair in the room and uses phone,
- otherwise yawns for a while, the boredom need is reduced by `AGC_TWEAKABLE_NEED_BOREDOM_YAWNING`, the patient is *Bored*.

## Hunger
Outside of staff lunch the employee goes to the closest free food of any department: vending machine, water dispenser or snack in cafeteria (sandwich, fruit, donut, juice).
Food on the same floor is preferred, then food on the closest floor.

### Vending machine, water dispenser, snack in cafeteria
The character uses the object, the hunger need is reduced by `AGC_TWEAKABLE_NEED_HUNGER`.

Water dispenser is free. The price is the same for vending machine and snack in cafeteria:
- patient pays between `AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MINIMUM` and `AGC_TWEAKABLE_VENDING_PAYMENT_PATIENT_MAXIMUM` (only if patient should pay),
- employee pays between `AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MINIMUM` and `AGC_TWEAKABLE_VENDING_PAYMENT_EMPLOYEE_MAXIMUM`.

The payment is income (food category) of the department where the vending machine is placed, or of *Administrative department* for snack in cafeteria.

### Staff lunch
The employee goes to lunch once per shift, when hungry at the staff lunch time (day shift after 12:00, night shift after 0:00, until the end of the shift). The night shift lunch can be disabled by option *[AGC] Night shift staff lunch*.
The employee looks for a place for lunch in this order:
1. cafeteria on the same floor,
2. cafeteria on any floor (closest floor first),
3. common room of employee's department (see [own department](#own-department)) on the same floor,
4. common room of employee's department on any floor (closest floor first),
5. any common room (closest floor first),
6. if lunch is not possible, the closest vending machine, water dispenser or snack in cafeteria. It does not count as lunch, the employee can have lunch later.

The number of employees at lunch is limited together with other needs, see [Maximum of employees fulfilling needs](#maximum-of-employees-fulfilling-needs). Others work and wait for their turn.

An employee with **critical hunger** (at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD_CRITICAL`) works slowly, so he/she always goes to lunch and not only for a snack. The staff lunch time, the maximum of employees fulfilling needs and previous lunch in the same shift are ignored. Only the option *[AGC] Night shift staff lunch* is respected.
- A patient of a clinic doctor and a customer of a pharmacist return to the queue.
- The report of dispensed drugs is skipped, see [Pharmacy](pharmacy-behavior.md#report-of-dispensed-drugs).
- The report of a radiology examination or lab test is written by any other free lab specialist of the department, see [Radiology reports](tweakables-lab-specialists.md#radiology-reports) and [Lab test reports](tweakables-lab-specialists.md#lab-test-reports).

An employee with **critical rest need**, who is also hungry (hunger need at least `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD`) at the staff lunch time and did not have lunch yet, goes to lunch instead of resting, because the lunch reduces both needs. The maximum of employees fulfilling needs is ignored, because the employee leaves work anyway. Reports are skipped or left for others in the same way as with critical hunger.

Cafeteria without any chair is skipped. If the meal counter or fridge is just used by somebody else, the employee goes there anyway and waits in the room, because it is blocked only for a few minutes.

The eating takes `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_EATING_TIME_MINUTES` (twice as long for employees with *Hedonist* perk), then the employee *Had lunch* and:
- in cafeteria the hunger need is reduced by `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_CAFETERIA` and the rest need by `AGC_TWEAKABLE_NEED_REST_LUNCH_CAFETERIA`,
- in common room the hunger need is reduced by `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM` and the rest need by `AGC_TWEAKABLE_NEED_REST_LUNCH_COMMON_ROOM`,
- when eating standing in common room (it takes only about 2 minutes), the hunger need is reduced only by `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COMMON_ROOM_STANDING` and the rest need is not reduced.

In **cafeteria** the employee:
1. looks at cafeteria board (skipped, if there is no board),
2. takes meal from meal counter (pays between `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MINIMUM` and `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_MEAL_MAXIMUM`),
3. eats on a free chair (waits, if all chairs are used),
4. takes a snack (fruit or donut) if available (pays between `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MINIMUM` and `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_SNACK_MAXIMUM`),
5. takes a juice if available (pays between `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MINIMUM` and `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_JUICE_MAXIMUM`),
6. takes a coffee if coffee machine is available (pays between `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MINIMUM` and `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_PAYMENT_COFFEE_MAXIMUM`) and drinks it on a sofa,
7. pays for everything at once, the payment is income of *Administrative department* (food category), the same as for snack in cafeteria.

In **common room** the employee:
1. takes food from fridge,
2. eats on a free chair (or standing, if there is no free chair),
3. takes a coffee if coffee machine is available and drinks it on a sofa.

The lunch in common room is free.

Meal counter and fridge are blocked only while the employee takes food from them, others wait for a free one in the room.

Drinking coffee takes `AGC_TWEAKABLE_NEED_HUNGER_LUNCH_COFFEE_TIME_MINUTES`, then the rest need is reduced by `AGC_TWEAKABLE_NEED_REST_OTHER` and the employee *Had coffee*.

## Rest
The employee fulfills rest need by free time. The employee looks for a free place (a sofa or a fancy chair, for studying a bookcase) in this order:
1. common room of employee's department (see [own department](#own-department)),
2. employee's own workroom, only when the employee takes the break because of rest need. Only a sofa is used for resting there (e.g. in on-call room), not a fancy chair (e.g. in pharmacy),
3. common room of any department.

While resting in own workroom, the employee is fulfilling needs and does not work, the same as in common room.

### Planned breaks
Each employee without *Hard worker* perk has `AGC_TWEAKABLE_NEED_REST_BREAKS` breaks in a shift (default 2), evenly spaced in the working time. For example with 12 hour shifts the day shift (7:00 - 19:00) has breaks at 11:00 and 15:00, the night shift at 23:00 and 3:00.
- Employees of the same department, profession and shift have the breaks shifted by up to 1 hour before or after this time (less with more breaks), so they do not leave all at once.
- When a break is due, the employee finishes the current work (e.g. the patient) and is not free for the next one. Other needs are fulfilled first.
- The break is skipped when the rest need is below `AGC_TWEAKABLE_NEED_REST_BREAKS_MINIMUM_NEED` (default 20) at that time, e.g. soon after lunch. The next break is not affected.
- When too many colleagues are [fulfilling needs](#maximum-of-employees-fulfilling-needs), the employee continues in work and takes the break later.
- A missed break is taken later, but two breaks are never taken one after another.
- Nurses in nurse stations postpone breaks and needs which are not critical, while [patients wait for food](tweakables-nurses.md#food-for-hospitalized-patients).
- Rest because of critical rest need replaces a planned break which is close to it. Lunch does not replace a break.
- Taken breaks are not saved. After loading a saved game, breaks which should have already started are skipped.

### Free time without work
The free time is also used when the employee has nothing to do, then only common rooms are used.
Such free time ends early (the rest need is reduced only by the finished part of the rest):
- when the shift of the employee is over, he/she goes home,
- when the employee waits for the workplace used by the opposite shift and the workplace becomes free, he/she goes to work.

The free time activity is one of:
- **resting** - watching TV or resting on a sofa,
- **studying** - using an education object, the employee gets random skill points (less than `TWEAKABLE_REPEAT_ACTION_FREE_TIME_SKILL_POINTS`, default 5, vanilla 20) to qualification skill (doctors: general medicine, nurses: patient care, lab specialists: science education, janitors: efficiency),
- **playing games** - playing games on phone.

When the rest need is above `AGC_TWEAKABLE_FULFILL_NEEDS_THRESHOLD`, the employee chooses the preferred activity: studying for employees with *Scholar* perk, playing games for employees with *Gamer* perk, resting for other employees.
Otherwise the activity is random.

The activity takes `AGC_TWEAKABLE_NEED_REST_MINUTES`, then the rest need is reduced by:
- `AGC_TWEAKABLE_NEED_REST_PREFERRED` after the preferred activity,
- `AGC_TWEAKABLE_NEED_REST_OTHER` after other activity.

After resting in own workroom the rest need is reduced only by `AGC_TWEAKABLE_NEED_REST_WORKROOM_PERCENT` (default 70 %) of these values.
