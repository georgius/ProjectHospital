# Action time calculation
Each action in game (e.g. doctors' examinations, doctors' treatments, nurses' actions, 
lab specialists' actions, janitors' actions) has base time of execution - *base\_action\_time*.
Also each action time is related to some *skill*, so *skill\_level* is part of calculation formulas.
Let the $\mathit{skill\\_level} \in \langle 1.0, 5.0 \rangle$ and define *skill\_ratio* as

```math
\mathit{skill\_ratio}=\frac{\mathit{skill\_level} - 1.0}{4.0} + \mathsf{AGC\_TWEAKABLE\_SKILL\_RATIO\_MINIMUM}
```

or with default settings $\mathit{skill\\_ratio} \in \langle 0.2, 1.2 \rangle$.
Because in many formulas are present random numbers, define

```math
\mathrm{random} \begin{pmatrix} 10.0 \\ 0.0 \end{pmatrix}
```

as random number in interval $\langle 0.0, 10.0 \rangle$.

The action time is calculated with following formula

```math
\mathit{action\_time} = \frac{\mathit{base\_action\_time}}{\mathit{skill\_ratio}} \cdot \frac{100.0}{\mathit{efficiency}}
```

Define $\mathit{efficiency}$ as

```math
\mathit{efficiency} = \mathrm{max}(\mathsf{AGC\_TWEAKABLE\_EFFICIENCY\_MINIMUM}, \mathit{mood} + \mathit{chief} + \mathit{shift} - \mathit{needs})
```

##### <ins>Mood</ins>

Define $\mathit{mood}$ as

```math
\mathit{mood} = \frac{\mathit{satisfaction}}{100.0} \cdot \mathrm{random} \begin{pmatrix} \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_SATISFACTION\_MAXIMUM} \\ \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_SATISFACTION\_MINIMUM} \end{pmatrix}
```

where $\mathit{satisfaction} \in \langle 0.0, 100.0 \rangle$.
In other words, higher satisfaction means higher efficiency is increased.

##### <ins>Chief</ins>

Define $\mathit{chief}$ as

```math
\mathit{chief} = \begin{cases} 
\text{if employee's chief has perk \textbf{Good Boss}} & \Rightarrow \mathrm{random} \begin{pmatrix} \mathsf{AGC\_TWEAKABLE\_EFFICIENCY\_GOOD\_BOSS\_MAXIMUM} \\ \mathsf{AGC\_TWEAKABLE\_EFFICIENCY\_GOOD\_BOSS\_MINIMUM} \end{pmatrix}
 \\
\text{otherwise} & \Rightarrow 0
\end{cases}
```

In other words, if employee's chief has perk **Good Boss**, efficiency is increased, otherwise efficiency is not affected.

##### <ins>Shift</ins>

Define $\mathit{shift}$ as

```math
\mathit{shift} = \mathit{shift\_preference} \cdot \mathrm{random} \begin{pmatrix} \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_SHIFT\_PREFERENCE\_MAXIMUM} \\ \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_SHIFT\_PREFERENCE\_MINIMUM} \end{pmatrix}
```

where $\mathit{shift\\_preference}$

```math
\mathit{shift\_preference} = \begin{cases} 
\text{if employee has perk \textbf{Early Bird}} & \Rightarrow \begin{cases} \text{assigned to day shift} & \Rightarrow 1 \\ \text{assigned to night shift} & \Rightarrow -1 \end{cases} \\
\text{if employee has perk \textbf{Night Owl}} & \Rightarrow \begin{cases} \text{assigned to day shift} & \Rightarrow -1 \\ \text{assigned night shift} & \Rightarrow 1 \end{cases} \\
\text{otherwise} & \Rightarrow 0
\end{cases}
```

In other words, if employee has perk **Early Bird** and employee is assigned to day shift, efficiency is increased, otherwise efficiency is decreased.
The same is for employee with perk **Night Owl**. When employee does not have these perks, efficiency is not affected.

##### <ins>Needs</ins>
Each employee has several needs - *Hunger*, *Bladder* and *Rest*. 
Let each need value is in interval $\langle 0.0, 100.0 \rangle$ and when need is fully satisfied it has value $0.0$,
when need is empty it has value $100.0$.

Define $\mathit{needs}$ as

```math
\begin{align*}
\mathit{needs} &= \frac{\mathit{bladder}}{100.0} \cdot \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_NEED\_BLADDER\_PENALTY} \\
&+ \frac{\mathit{hunger}}{100.0} \cdot \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_NEED\_HUNGER\_PENALTY} \\
&+ \frac{\mathit{rest}}{100.0} \cdot \mathrm{AGC\_TWEAKABLE\_EFFICIENCY\_NEED\_REST\_PENALTY}
\end{align*}
```

## Action time tweakables

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_SKILL_RATIO_MINIMUM |
| Type | float |
| Default | 0.2 |
| Minimum | 0.001 |
| Maximum | 5.0 |
| Description | The minimum value of $\mathit{skill\\_ratio}$. In default settings, with minimum possible skill level ($\mathit{skill\\_level}=1.0$) the $\mathit{skill\\_ratio}=0.2$, with maximum possible skill level ($\mathit{skill\\_level}=5.0$) the $\mathit{skill\\_ratio}=1.2$. When $\mathit{skill\\_ratio}$ is lower than 1, the action time is longer as base action time, when $\mathit{skill\\_ratio}$ is greater than 1, the action time is shorter than base action time.  |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_MINIMUM |
| Type | float |
| Default | 20.0 |
| Minimum | 1.0 |
| Maximum | 100.0 |
| Description | The minimum efficiency. The efficiency value does not go under this value in any circumstances. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM |
| Type | float |
| Default | 90.0 |
| Minimum | 0.0 |
| Maximum | 200.0 |
| Description | The minimum value for random satisfaction interval. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MAXIMUM |
| Type | float |
| Default | 110.0 |
| Minimum | AGC_TWEAKABLE_EFFICIENCY_SATISFACTION_MINIMUM |
| Maximum | 200.0 |
| Description | The maximum value for random satisfaction interval. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM |
| Type | float |
| Default | 5.0 |
| Minimum | 0.0 |
| Maximum | 100.0 |
| Description | The minimum value to be added to efficiency if employee's chief has perk **Good Boss**. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MAXIMUM |
| Type | float |
| Default | 10.0 |
| Minimum | AGC_TWEAKABLE_EFFICIENCY_GOOD_BOSS_MINIMUM |
| Maximum | 100.0 |
| Description | The maximum value to be added to efficiency if employee's chief has perk **Good Boss**. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM |
| Type | float |
| Default | 20.0 |
| Minimum | 0.0 |
| Maximum | 100.0 |
| Description | The minimum value to be added to efficiency if employee has shift perk (**Early Bird** or **Night Owl**) and is assigned to correct shift. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MAXIMUM |
| Type | float |
| Default | 40.0 |
| Minimum | AGC_TWEAKABLE_EFFICIENCY_SHIFT_PREFERENCE_MINIMUM |
| Maximum | 100.0 |
| Description | The maximum value to be added to efficiency if employee has shift perk (**Early Bird** or **Night Owl**) and is assigned to correct shift. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_NEED_BLADDER_PENALTY |
| Type | float |
| Default | 30.0 |
| Minimum | 0.0 |
| Maximum | |
| Description | The maximum penalty for efficiency if employee has full bladder. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_NEED_HUNGER_PENALTY |
| Type | float |
| Default | 20.0 |
| Minimum | 0.0 |
| Maximum | |
| Description | The maximum penalty for efficiency if employee is hungry. |

| Name | Value |
| :-- | :-- |
| Tweakable | AGC_TWEAKABLE_EFFICIENCY_NEED_REST_PENALTY |
| Type | float |
| Default | 80.0 |
| Minimum | 0.0 |
| Maximum | |
| Description | The maximum penalty for efficiency if employee is exhausted. |