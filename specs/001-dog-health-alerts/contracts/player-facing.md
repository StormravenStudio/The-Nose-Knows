# Contract: What the player sees

**Date**: 2026-12-29 | **Plan**: [../plan.md](../plan.md)

The wording lives in `Languages/English/Keyed/` and Def labels. Tests check these texts, so a change here is a change to the tests too.

## Letters and messages

| When | Kind | Text |
|---|---|---|
| A dog notices something | Letter, title "Dog alert: {patient}" | "{dog} is alerting to an unknown health condition on {patient}.\n\nA doctor can examine {patient} to find out what it is." |
| Examination succeeds | Letter, title "Identified: {patient}" | "{doctor} examined {patient} and found out what the dogs were alerting to: {conditions}." |
| Examination fails | Message | "{doctor} examined {patient} but couldn't identify the condition." |

The alert never contains a condition's name, description or mod. Following a letter takes the camera to the patient. If a condition couldn't be made to show, the success letter reads the same.

## The order

Select a colonist, right-click the patient: **"Examine {patient} after the dog's alert"**

| State | Line |
|---|---|
| Unidentified alert, cooldown over | Can be clicked |
| Cooldown running | Greyed out: "can be examined again in {time}" |
| No way there | Greyed out: "no path" |
| Another doctor is doing our examination | Greyed out: "already being examined" |
| No unidentified alert, not a patient, the doctor themselves, or a colonist who can't do doctor work | No line |

While working, the doctor's activity reads "examining {patient} after a dog's alert".

## The Training tab

**Sniffing**: "The animal is much more likely to notice health conditions on people and animals that come near it, and is ready to notice the next one sooner. Dogs can do this without training, only not as well, and every level of training helps." Shown only for animals on the dogs list.

## Options

Three pages: Conditions, Dogs, Examination. The layout follows the approved mockup and is not part of this contract until the customer has approved it. What it must do is in the spec (User Story 4, User Story 6, FR-020 to FR-023).
