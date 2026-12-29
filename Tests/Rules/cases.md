# Rule cases: The Nose Knows

The rules that can be checked by calling the built mod, without opening RimWorld. Written from the spec, before the code. Each row has one test in `RuleTests.cs`, with the same ID; the runner fails when a row has no test.

The methods are those of data-model.md, "Rules on plain values". The numbers of FR-005, FR-006, FR-013 and FR-014 may be tuned in the playtest: the rows marked "today's value" hold them, and the other rows are worded against the rule.

"Scan" is one look of one dog at one condition. "In hours" means game hours of 2,500 ticks.

| ID | Rule | Given | Expected | Spec |
|---|---|---|---|---|
| R1 | Notice chance, untrained, today's value | `NoticeChance(trained: false)`, one scan every 250 ticks | 0.0125 (8 hours on average) | FR-006 |
| R2 | Notice chance, trained, today's value | `NoticeChance(trained: true)`, one scan every 250 ticks | 0.05 (2 hours on average) | FR-006 |
| R3 | A trained dog needs at most a third of the time | the two chances | `NoticeChance(true) >= 3 * NoticeChance(false)`, and both are above 0 and at most 1 | FR-006, US5-2, SC-004 |
| R4 | Over many trials the trained dog is at least three times as fast | 20,000 simulated alerts each way with `Verse.Rand`, counting scans until `Rand.Value < NoticeChance` | average trained count is at most a third of the average untrained count | US5-2, SC-004 |
| R5 | A patient close to one untrained dog for the untrained average time is usually warned | chance of at least one hit in (8 hours / scan interval) untrained scans | between 0.55 and 0.70 ("about 6 times out of 10") | Clarifications, FR-006 |
| R6 | With a trained dog, nearly always | the same stretch, trained scans | above 0.95 | Clarifications |
| R7 | In reach, well inside | `InReach(1, sameRoom: true, bothOutdoors: false)` | yes | FR-005 |
| R8 | In reach, just inside 5 tiles | `InReach(24, true, false)` | yes | FR-005 |
| R9 | In reach, exactly 5 tiles, today's distance | `InReach(25, true, false)` | yes ("within 5 tiles") | FR-005 |
| R10 | Just outside 5 tiles | `InReach(26, true, false)` | no | FR-005 |
| R11 | Outside the distance, outdoors | `InReach(26, false, true)` | no | FR-005 |
| R12 | Close, both outdoors | `InReach(4, false, true)` | yes | FR-005 |
| R13 | Close, but a wall between: not the same room, not both outdoors | `InReach(4, false, false)` | no | FR-005, Edge: wall |
| R14 | Close, same room and both outdoors at once (the open map) | `InReach(4, true, true)` | yes | FR-005 |
| R15 | A dog that may sniff | `CanSniff(onList: true, grown: true, ofColony: true, spawned: true, awake: true, downed: false)` | yes | FR-001 |
| R16 | Not on the dogs list | as R15, onList false | no | FR-001 |
| R17 | Puppy | as R15, grown false | no | FR-002, US1-10 |
| R18 | Wild, or someone else's | as R15, ofColony false | no | FR-002, US1-12 |
| R19 | Carried, in a caravan or otherwise not on the map | as R15, spawned false | no | Edge: carried, caravans |
| R20 | Asleep | as R15, awake false | no | FR-005, Edge: asleep |
| R21 | Downed | as R15, downed true | no | FR-005, Edge: downed |
| R22 | Colonist is a patient (children, babies and lodgers count as colonists) | `IsPatient` with only colonist true | yes | FR-003 |
| R23 | Slave | only slave true | yes | FR-003, US1-6 |
| R24 | Prisoner | only prisoner true | yes | FR-003, US1-6 |
| R25 | Colony animal | only colony animal true | yes | FR-003, US1-6 |
| R26 | Visitor, raider or wild animal | every flag false | no | FR-003, US1-7 |
| R27 | Dead | dead true, together with each of colonist, slave, prisoner, colony animal in turn | no every time | Edge: patient dies |
| R28 | Mechanoid | mechanoid true, together with each of the four in turn | no every time | FR-003, Edge |
| R29 | Ghoul | mutant true, together with each of the four in turn | no every time | FR-003, Edge |
| R30 | Examination chance at Medical 0, today's value | `Chance(0)` | 0.20 | FR-014 |
| R31 | Examination chance at Medical 20, today's value | `Chance(20)` | 0.95 | FR-014 |
| R32 | The chance rises evenly | `Chance(n + 1) - Chance(n)` for n 0 to 19 | each is above 0 and equals `(Chance(20) - Chance(0)) / 20` (within 0.0001) | FR-014, US3-6 |
| R33 | Low skill | `Chance(3)` | `Chance(0) + 3 * (Chance(20) - Chance(0)) / 20` | FR-014 |
| R34 | High skill | `Chance(15)` | `Chance(0) + 15 * (Chance(20) - Chance(0)) / 20` | FR-014 |
| R35 | Medical 15 is at least twice Medical 3 | `Chance(15)`, `Chance(3)` | `Chance(15) >= 2 * Chance(3)` | SC-006 |
| R36 | Below the lowest skill | `Chance(-1)` | equals `Chance(0)` | FR-014 |
| R37 | Above the highest skill | `Chance(21)` and `Chance(100)` | equal `Chance(20)` | FR-014 |
| R38 | Examination length, today's value | the length `ExamRules` holds | 2,500 ticks (one hour) | FR-013 |
| R39 | Never examined | `TicksLeft(lastExamined: -1, now: 100000, cooldownHours: 12)` | 0 | FR-017 |
| R40 | Never examined, early in a new game | `TicksLeft(-1, 0, 120)` | 0 | FR-017 |
| R41 | Examined at the very first tick | `TicksLeft(0, 0, 12)` | 30000 | FR-017 |
| R42 | Just examined | `TicksLeft(100000, 100000, 12)` | 30000 | FR-017 |
| R43 | Cooldown running | `TicksLeft(100000, 115000, 12)` | 15000 | FR-017 |
| R44 | One tick before the end | `TicksLeft(100000, 129999, 12)` | 1 | FR-017 |
| R45 | Exactly over | `TicksLeft(100000, 130000, 12)` | 0 | FR-017 |
| R46 | Long over | `TicksLeft(100000, 900000, 12)` | 0, never negative | FR-017 |
| R47 | No cooldown | `TicksLeft(100000, 100000, 0)` | 0 | FR-022 |
| R48 | Longest cooldown | `TicksLeft(100000, 100000, 120)` | 300000 | FR-022 |
| R49 | Lengthened while running: counts from the last examination | `TicksLeft(100000, 115000, 24)` | 45000 | Edge: cooldown changed |
| R50 | Shortened while running, below the time already passed | `TicksLeft(100000, 115000, 4)` | 0 | Edge: cooldown changed |
| R51 | Default cooldown | a new `NoseSettings` | cooldown is 12 hours | FR-022 |
| R52 | A new settings object has no changes | a new `NoseSettings` | conditionsOn, conditionsOff, dogsOn and dogsOff are all empty | FR-024, FR-025 |
| R53 | Cooldown below the range is repaired on loading | stored value -1 | 0 | FR-022, data-model |
| R54 | Cooldown above the range is repaired on loading | stored value 121, and 100000 | 120 | FR-022 |
| R55 | Cooldown at the edges of the range is kept | stored values 0, 1, 119, 120 | unchanged | FR-022 |
| R56 | Starting conditions | `StarterLists`, conditions | exactly `AvP_XenomorphImpregnation`, `AvP_NeomorphImpregnation`, `AvP_ParasiteFever`, `USH_Necroa`, `Necronoid_Infection`, `Necronoid_InfectionOne`, `CCDevelopment_LasPlagas_Infection_Subordinate`, `CCDevelopment_LasPlagas_Infection_Superior`, `CCDevelopment_LasPlagas_Infection_Dominant`, nine, no duplicates | FR-024 |
| R57 | Starting dogs | `StarterLists`, animals | exactly `Husky`, `LabradorRetriever`, `YorkshireTerrier` | FR-025, US6-1 |
| R58 | Unchanged lists give the starting list | `Effective({A, B}, {}, {})` | A, B | US4-1 |
| R59 | Empty everything | `Effective({}, {}, {})` | empty | US4-2 |
| R60 | An added name is in use | `Effective({A, B}, {C}, {})` | A, B, C | US4-5 |
| R61 | A removed starting name is not | `Effective({A, B}, {}, {A})` | B | US4-6, US4-7 |
| R62 | An update adds a starting name: it arrives, the player's changes stay | `Effective({A, B, D}, {C}, {A})` | B, C, D | US4-7, research R9 |
| R63 | A name both added and now a starting name counts once | `Effective({A, C}, {C}, {})` | A and C, each once | FR-023 |
| R64 | Remove a starting name | `Switch({A}, {}, {}, A, false)` | on empty, off {A} | US4-6 |
| R65 | Switch a removed starting name back on | `Switch({A}, {}, {A}, A, true)` | on empty, off empty | data-model |
| R66 | Add a name | `Switch({A}, {}, {}, B, true)` | on {B}, off empty | US4-5 |
| R67 | Remove an added name | `Switch({A}, {B}, {}, B, false)` | on empty, off empty | data-model |
| R68 | Asking for what already is | `Switch({A}, {B}, {}, A, true)` and `Switch({A}, {B}, {}, B, true)` | on {B} once, off empty, both times | FR-023 |
| R69 | Removing twice leaves one entry | `Switch({A}, {}, {A}, A, false)` | on empty, off {A} once | FR-023 |
| R70 | A name the player added that an update made a starting name can still be removed | `Switch({B}, {B}, {}, B, false)` | B is not in use afterwards, and is not in both on and off | FR-023 |
| R71 | Names whose mod is missing are kept when something else is switched | `Switch({A}, {GoneOn}, {GoneOff}, B, true)` | GoneOn still on, GoneOff still off | FR-028, SC-008 |
| R72 | A name is never in both on and off | 1,000 random `Switch` calls over names {A, B, C, D}, starting {A, B} | after every call on and off share no name, neither holds a name twice, and `Effective` contains the switched name exactly when wanted | data-model |
| R73 | The input lists can be reused | `Switch({A}, {}, {}, A, false)` then `Effective` on the returned on and off | A is not in use; `StarterLists` still holds what it held | FR-024 |
| R74 | A patient record with an alert and no examination is kept | `KeepRecord(alerts: 1, lastExamined: -1, now: 100000)` | yes | data-model: PatientRecord |
| R75 | A record with no alert and no examination is dropped, also early in a new game | `KeepRecord(0, -1, 100000)` and `KeepRecord(0, -1, 0)` | no both times | data-model: PatientRecord |
| R76 | Examined at the very first tick counts as examined | `KeepRecord(0, 0, 0)` | yes | data-model: PatientRecord |
| R77 | No alert, one tick under 5 days since the examination | `KeepRecord(0, 100000, 399999)` | yes | data-model: PatientRecord |
| R78 | No alert, exactly 5 days since the examination | `KeepRecord(0, 100000, 400000)` | no ("less than 5 days old") | data-model: PatientRecord |
| R79 | No alert, long past 5 days | `KeepRecord(0, 100000, 900000)` | no | data-model: PatientRecord |
| R80 | An alert keeps the record however old the examination is | `KeepRecord(1, 100000, 900000)` | yes | data-model: PatientRecord |
