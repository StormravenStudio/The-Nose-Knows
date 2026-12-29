# Data Model: Dog Health Alerts

**Date**: 2026-12-29 | **Plan**: [plan.md](./plan.md)

## Saved with the game (`SniffTracker`, a GameComponent)

### PatientRecord
| Field | Type | Meaning |
|---|---|---|
| `pawnId` | int | The patient's `thingIDNumber` |
| `alerts` | list of AlertRecord | At most one per condition |
| `lastExaminedTick` | int, −1 = never | When our last finished examination ended |

A record exists while it holds an alert or an examination less than 5 days old (the longest cooldown). It is dropped when the pawn no longer exists.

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
| `SniffRules.NoticeChance` | trained | chance per scan |
| `SniffRules.InReach` | squared distance, same room, both outdoors | yes / no |
| `SniffRules.CanSniff` | on the list, grown, of the colony, spawned, awake, downed | yes / no |
| `PatientRules.IsPatient` | dead, mechanoid, mutant, colonist, slave, prisoner, colony animal | yes / no |
| `ExamRules.Chance` | Medical 0 to 20 | 0.20 + 0.0375 per level, kept between 0.20 and 0.95 |
| `ExamRules.TicksLeft` | last examined, now, cooldown hours | ticks, 0 = allowed |
| `ListRules.Effective` | starting, on, off | names in use |
| `ListRules.Switch` | starting, on, off, name, wanted | new on and off |

`SniffRules`, `ExamRules` and `StarterLists` are the only places that hold the numbers and starting lists.

## Defs

| Def | Name | Note |
|---|---|---|
| TrainableDef | `TNK_Sniffing` | Special skill, prerequisite tameness, 3 steps. Created in code at the end of startup, so that it is the last skill (research.md, R6; T014), not in XML. Its name must not change after release |
| JobDef | `TNK_ExamineAfterAlert` | |
| ReservationLayerDef | `TNK_Examination` | |
| LetterDef | `TNK_DogAlert`, `TNK_Identified` | |

The skill needs one picture, an icon for the Training tab. A placeholder is used until the customer's is ready.
