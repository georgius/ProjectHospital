# Patients' tweakables

| Tweakable | Type | Default | Minimum | Maximum | Description |
| :-- | :-- | :-- | :-- | :-- | :-- |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_HIGH_PRIORITY_MULTIPLIER | float | 1 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with high priority. The patient waiting longer than the result leaves hospital. With default values, the high priority patient waits at most 4 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_MEDIUM_PRIORITY_MULTIPLIER | float | 2 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with medium priority. With default values, the medium priority patient waits at most 8 hours. |
| AGC_TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS_LOW_PRIORITY_MULTIPLIER | float | 4 | > 0 | | The multiplier of vanilla `TWEAKABLE_PATIENT_MAX_WAIT_TIME_HOURS` (4 hours) for patients with low or unknown priority. With default values, the low priority patient waits at most 16 hours. |
| AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES | int | 10 | 1 | | The time in game minutes after which the patient blocked by ambiguous results (no planned examinations or treatments and no diagnosis) is sent home. |
| AGC_TWEAKABLE_COMPLICATED_DECISION_MINUTES | int | 3 | 1 | | The time in game minutes after which the AI decides about the patient blocked by complicated diagnosis: schedules next examination, or sends the patient home if no examination is possible. |

# Waiting rooms
Every time the patient comes to the waiting room of any department (also when returning from another department or after fulfilling needs elsewhere),
he/she first takes a ticket from a free queue machine (if there is any), then sits down or stands and waits.
The patient who did not leave the waiting room (e.g. used phone) does not take a new ticket.
The patient transferred to another department while waiting goes to the waiting room of the new department (after fulfilling current need).

# Radiology examinations of clinic patients
Examinations done by lab specialists of the *Radiology* department (X-ray, CT, MRI, angiography, USG, ECG, ...) are planned only when some *Radiology* department can do them:
- the department is not closed and has all required rooms,
- it has a waiting room and a valid room for the examination.

Lab specialists are not checked: the patient is sent to radiology also when no lab specialist is on shift.

If no *Radiology* department can do the examination, the doctor does not plan it. If there is nothing else to examine, the results are ambiguous (see AGC_TWEAKABLE_AMBIGUOUS_LEAVE_MINUTES).

The visit of radiology:
1. The doctor plans all radiology examinations useful for possible diagnoses at once, examinations of more probable diagnoses go first. Examinations and treatments done by the doctor go before radiology.
2. The doctor is released and the patient goes to the closest waiting room (same floor first) of any *Radiology* department which can do any of planned examinations.
3. When an examination finds the diagnosis, the remaining radiology examinations are cancelled (not for patients controlled by player).
4. When no *Radiology* department can do a planned examination anymore (e.g. it was closed), the examination is cancelled.
5. Without planned radiology examinations the patient returns to the waiting room of his/her department and is called by any free doctor (or by the doctor assigned by player).

Other examinations done by lab specialists (e.g. EEG in *Neurology*, USG and ECG in other department's own unit) are not planned for clinic patients.
