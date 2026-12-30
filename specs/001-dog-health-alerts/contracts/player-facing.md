# Contract: What the player sees

**Date**: 2026-12-29 | **Plan**: [../plan.md](../plan.md)

The wording lives in `Languages/English/Keyed/` and Def labels. Tests check these texts, so a change here is a change to the tests too.

## Letters and messages

| When | Kind | Text |
|---|---|---|
| A dog notices something | Letter, title "Dog alert: {patient}" | "{dog} is alerting to an unknown health condition on {patient}.\n\nA doctor can examine {patient} to find out what it is." |
| Examination succeeds | Letter, title "Identified: {patient}" | "{doctor} examined {patient} and found out what the dogs were alerting to: {conditions}." |
| Examination fails | Message | "{doctor} examined {patient} but couldn't identify the condition." |
| A doctor's own examination succeeds | Letter, title "Identified: {patient}" | "{doctor} did a self-examination and found out what the dogs were alerting to: {conditions}." |
| A doctor's own examination fails | Message | "{doctor} did a self-examination but couldn't identify the condition." |

The alert never contains a condition's name, description or mod. Following a letter takes the camera to the patient. If a condition couldn't be made to show, the success letter reads the same.

## The order

Select a colonist, right-click the patient: **"Examine {patient} after the dog's alert"**

| State | Line |
|---|---|
| Unidentified alert, cooldown over | Can be clicked |
| Cooldown running | Greyed out: "can be examined again in {time}" |
| No way there | Greyed out: "no path" |
| Another doctor is doing our examination | Greyed out: "already being examined" |
| No unidentified alert, not a patient, or a colonist who can't do doctor work | No line |

A doctor right-clicked by themselves gets the same line, worded **"Do a self-examination after the dog's alert"**, with the same greyed-out reasons.

While working, the doctor's activity reads "examining {patient} after a dog's alert", or "doing a self-examination after a dog's alert".

## The operation

On the patient's Operations tab, in the list behind "Add bill": **"Examine after a dog's alert"**. Description: "A doctor examines the patient to find out what a dog was alerting to. It takes an hour, needs no bed or medicine, and can be tried again after the time set in the mod options. It stays on the list until the condition is identified."

| State | In the list of operations to add |
|---|---|
| Unidentified alert, cooldown or not | Can be added |
| Already on the patient's list | Greyed out: "already on the list" |
| No unidentified alert, or not a patient | Not there |

The entry on the patient's list has the same name, the game's own remove and suspend buttons, and a small line below it:

| State | Line |
|---|---|
| Cooldown running | "Can be examined again in {time}" |
| A doctor is doing our examination | "Being examined" |
| Otherwise | "Waiting for a doctor" |

The game's messages about missing medical beds don't appear for it, as no bed is needed.

## The note on the health tab

**"Dog Medical Alerted"**. Description: "A dog has alerted to this patient. A doctor needs to examine them to find out why." No severity, no stage and no body part.

## The Training tab

**Sniffing**: "The animal is much more likely to notice health conditions on people and animals that come near it, and is ready to notice the next one sooner. Dogs can do this without training, only not as well, and every level of training helps." Shown only for animals on the dogs list.

The mod adds no picture to the Training tab.

## The dog's button

On the button bar of a selected colony dog that is grown, on the dogs list and on the map. Label: **"Sniffing"**. Picture: the Sniffing icon. Clicking does nothing.

| State | Look |
|---|---|
| Ready (no cooldown) | Normal |
| On cooldown | Greyed out, with the time left written on it (the game's usual way of writing a period, as in the order's "can be examined again in {time}") |

Hover text, one line each (Keyed keys in brackets):

1. "Sniffing level {LEVEL} of {MAX}" (`TNK_DogButtonLevel`)
2. "Chance to notice: {CHANCE}" (`TNK_DogButtonChance`, a whole percentage such as "30%")
3. "Cooldown after a find: {TIME}" (`TNK_DogButtonCooldown`)
4. "Ready." (`TNK_DogButtonReady`) or "On cooldown: {TIME} left." (`TNK_DogButtonResting`)
5. "A dog that finds nothing waits 2 hours before trying the same patient again." (`TNK_DogButtonRetry`)

Level, chance and cooldown are those of the dog's present level.

## Options

Three pages: Conditions, Dogs, Examination. The layout follows the approved mockup. The button that drops the player's changes on a page reads **"Return to Default"** and works at once. What it must do is in the spec (User Story 4, User Story 6, FR-020 to FR-023).
