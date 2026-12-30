# Data Model: Dog Health Alerts

**Date**: 2026-12-29 | **Plan**: [plan.md](./plan.md)

## Saved with the game (`SniffTracker`, a GameComponent)

### PatientRecord
| Field | Type | Meaning |
|---|---|---|
| `pawnId` | int | The patient's `thingIDNumber` |
| `alerts` | list of AlertRecord | At most one per condition |
| `lastExaminedTick` | int, −1 = never | When our last finished examination ended |
| `missingSinceTick` | int, −1 = found | When the daily check first failed to find the pawn |

A record exists while it holds an alert or an examination less than 5 days old (the longest cooldown). It is dropped when the pawn is discarded or has not been found for 5 days.

### AlertRecord
| Field | Type | Meaning |
|---|---|---|
| `conditionDefName` | string | The alerted condition |
| `identified` | bool | True after a successful examination |

**States**: none → *unidentified* (a dog notices: one letter) → *identified* (an examination succeeds). Either one → none when the patient no longer has the condition. From none, dogs can alert again.

- Taking a condition off the player's list doesn't end its alert.
- A condition that turns into another one ends its alert; the new one starts from none.
- A condition that shows by itself doesn't change the state.

The cooldown isn't saved: time left = `lastExaminedTick` + the option's length − now. A changed option therefore counts from the last examination.

### DogRecord
| Field | Type | Meaning |
|---|---|---|
| `pawnId` | int | The dog's `thingIDNumber` |
| `lastFoundTick` | int | When this dog last noticed something |

A record exists while the longest (untrained) cooldown could still run; older ones are dropped once a day. Time left = `lastFoundTick` + the dog's present cooldown − now. A save without these records loads as dogs without a cooldown.

### Sniffing training by pawn
The game saves training by the skill's position, which shifts when another mod adds or removes a training skill. So the tracker also saves `sniffingIndex` (the skill's position, −1 in older saves) and a `sniffing` list of `pawnId`, `steps`, `learned`, `wanted`. When the position has changed, each pawn's values are restored as its training loads; the old position is cleared only if it still matches what was saved.

### Saved by the game itself, on the pawn
- **The operation**: a `Bill_ExamineAfterAlert` in the patient's `health.surgeryBills`. No fields of its own.
- **The note**: a `TNK_DogMedicalAlerted` hediff. No fields of its own.

Both only follow the alerts, which stay the one source of truth. The tracker brings them in line whenever it updates a record (every scan for pawns on a map, once a day elsewhere, and right after an alert or a finished examination):

| The pawn | Note | Operation |
|---|---|---|
| Is a patient with an unidentified alert | exactly one, added if missing | left as the player set it |
| Anything else | removed | removed |

This happens before a record is dropped, so nothing is left behind.

### In memory only
- **Last rolls**: for each dog and patient, the tick of the dog's last chance with them. Entries older than 2 hours are dropped once a day. Starts empty after loading.

## Saved with the options (`NoseSettings`, the same for all saves)

| Field | Type | Start |
|---|---|---|
| `conditionsOn` | list of def names | empty |
| `conditionsOff` | list of def names | empty |
| `dogsOn` | list of def names | empty |
| `dogsOff` | list of def names | empty |
| `cooldownHours` | int, 0 to 120 | 12 |

A name is never in both "on" and "off". Switching a starting entry back on only removes it from "off", and switching an added one off only removes it from "on". Unknown names are kept and skipped. A cooldown outside the range is brought back into it on loading.

## Worked out, never saved

- **Listed conditions**: set of HediffDef = (starting + on − off) that exist now.
- **Dogs**: set of animal ThingDef, in the same way. Exactly these races have Sniffing in `race.specialTrainables`, and only they are offered it: without Odyssey the game ignores that list, so a postfix holds to it (research.md, R6).

## Starting lists (`StarterLists`)

- Conditions: `AvP_XenomorphImpregnation`, `AvP_NeomorphImpregnation`, `AvP_ParasiteFever`, `USH_Necroa`, `Necronoid_Infection`, `Necronoid_InfectionOne`, `CCDevelopment_LasPlagas_Infection_Subordinate`, `CCDevelopment_LasPlagas_Infection_Superior`, `CCDevelopment_LasPlagas_Infection_Dominant`
- Animals: `Husky`, `LabradorRetriever`, `YorkshireTerrier`

## Rules on plain values

| Rule | In | Out |
|---|---|---|
| `SniffRules.NoticeChance` | level 0 to 7 | chance per roll: 0.30 + 0.10 per level, exactly 1 at level 7; a level outside the range counts as the nearest one |
| `SniffRules.Notices` | roll 0 to 1, level | yes when the roll is below the chance; always at a chance of 1, also for a roll of exactly 1 |
| `SniffRules.CooldownTicks` | level 0 to 7 | 40,000 − 5,000 per level; levels outside the range as above |
| `SniffRules.CooldownLeft` | last found (−1 = never), now, level | ticks, 0 = may notice again, never negative |
| `SniffRules.MayRoll` | last roll of this dog for this patient (−1 = never), now | yes when never, or at least `RetryTicks` (5,000) ago |
| `SniffRules.InReach` | squared distance, same room, both outdoors | yes / no, up to `ReachTiles` (20) |
| `SniffRules.CanSniff` | on the list, grown, of the colony, spawned, awake, downed | yes / no |
| `PatientRules.IsPatient` | dead, mechanoid, mutant, colonist, slave, prisoner, colony animal | yes / no |
| `ExamRules.Chance` | Medical 0 to 20, whether the doctor is the patient | 0.20 + 0.0375 per level, kept between 0.20 and 0.95; then × 0.7 on themselves (0.14 to 0.665) |
| `ExamRules.GoesFromList` | suspended, ticks of cooldown left, whether the doctor is the patient, whether somebody else could | yes when not suspended, no cooldown is left, and the patient is someone else or nobody else could |
| `ExamRules.TicksLeft` | last examined, now, cooldown hours | ticks, 0 = allowed |
| `ListRules.Effective` | starting, on, off | names in use |
| `ListRules.Switch` | starting, on, off, name, wanted | new on and off |

`SniffRules`, `ExamRules` and `StarterLists` are the only places that hold the numbers and starting lists.

## Defs

| Def | Name | Note |
|---|---|---|
| TrainableDef | `TNK_Sniffing` | Special skill, prerequisite tameness, 7 steps (`SniffRules.Levels`). Created in code at the end of startup, so that it is the last skill (research.md, R6; T014), not in XML. Its name must not change after release |
| JobDef | `TNK_ExamineAfterAlert` | |
| ReservationLayerDef | `TNK_Examination` | |
| RecipeDef | `TNK_ExamineAfterAlertOperation` | Not for a body part, no ingredients, no anaesthetic. In XML for `Human`; the other flesh races are added in code at startup (research.md, R12) |
| WorkGiverDef | `TNK_ExamineFromList` | Doctor work, `priorityInType` 55, `directOrderable` false (our own order covers it), `canBeDoneByMechs` false, needs Manipulation |
| HediffDef | `TNK_DogMedicalAlerted` | research.md, R13. Its name must not change after release |
| LetterDef | `TNK_DogAlert`, `TNK_Identified` | |

One picture: the customer's Sniffing icon, used on the dog's button.
