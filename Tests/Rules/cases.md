# Rule cases: The Nose Knows

The rules that can be checked by calling the built mod, without opening RimWorld. Written from the spec, before the code. Each row has one test in `RuleTests.cs`, with the same ID; the runner fails when a row has no test.

The methods are those of data-model.md, "Rules on plain values". The numbers of FR-006, FR-013, FR-014 and FR-031 may be tuned in the playtest: the rows marked "today's value" hold them, and the other rows are worded against the rule. The 20 tiles of FR-005 are the customer's own.

A "roll" is one chance of one dog with one patient. "In hours" means game hours of 2,500 ticks. `Retry` is `SniffRules.RetryTicks`, `U` is `CooldownTicks(trained: false)` and `T` is `CooldownTicks(trained: true)`. The "time to alert" of a dog close to a patient all the time is (rolls needed − 1) × `Retry`: the first roll comes at once.

| ID | Rule | Given | Expected | Spec |
|---|---|---|---|---|
| R1 | Chance per roll, untrained, today's value | `NoticeChance(trained: false)` | 0.25 | FR-006 |
| R2 | Chance per roll, trained, today's value | `NoticeChance(trained: true)` | 0.75 | FR-006 |
| R3 | A trained dog needs on average at most a third of the time | the average time to alert worked out from each chance p: (1 / p − 1) × `Retry` | both chances are above 0 and at most 1, and 3 × (1 / `NoticeChance(true)` − 1) <= (1 / `NoticeChance(false)` − 1) | FR-006, US5-2, SC-004 |
| R4 | The same over many trials | a fixed `Verse.Rand` seed; 20,000 simulated alerts each way, rolling until `Rand.Value < NoticeChance`; each alert's time is (rolls − 1) × `Retry` | the average trained time is at most a third of the average untrained time. Compare times, never numbers of rolls: today's average rolls are 4/3 and 4, exactly a third, which would fail by chance | US5-2, SC-004 |
| R5 | Three visits to an untrained dog, more than 2 hours apart, warn more often than not | 1 − (1 − `NoticeChance(false)`)³ | above 0.5 | SC-011 |
| R6 | One visit to a trained dog is enough more often than not | `NoticeChance(true)` | above 0.5 | SC-011 |
| R7 | In reach, well inside | `InReach(1, sameRoom: true, bothOutdoors: false)` | yes | FR-005 |
| R8 | In reach, just inside 20 tiles | `InReach(399, true, false)` | yes | FR-005 |
| R9 | In reach, exactly 20 tiles | `InReach(400, true, false)` and `InReach(400, false, true)` | yes both times ("within 20 tiles") | FR-005 |
| R10 | Just outside 20 tiles | `InReach(401, true, false)` | no | FR-005 |
| R11 | Outside the distance, outdoors | `InReach(401, false, true)` | no | FR-005 |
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
| R81 | Dog's cooldown, untrained, today's value | `CooldownTicks(trained: false)` | 30000 (12 hours) | FR-031 |
| R82 | Dog's cooldown, trained, today's value | `CooldownTicks(trained: true)` | 10000 (4 hours) | FR-031 |
| R83 | The trained cooldown is the shorter one | `T`, `U` | 0 < `T` < `U` | FR-031, US5-2 |
| R84 | A dog that never found anything has no cooldown | `CooldownLeft(lastFound: -1, now, trained)` for now 0 and 100000, trained and not | 0 every time | FR-031 |
| R85 | Just found | `CooldownLeft(100000, 100000, false)` and `(100000, 100000, true)` | `U` and `T` | FR-031, US1-14 |
| R86 | Cooldown running | `CooldownLeft(100000, 104000, false)` and `(100000, 104000, true)` | `U` − 4000 and `T` − 4000 | FR-031 |
| R87 | One tick before the end | `CooldownLeft(100000, 100000 + U − 1, false)` and `(100000, 100000 + T − 1, true)` | 1 both times | FR-031 |
| R88 | Exactly over | `CooldownLeft(100000, 100000 + U, false)` and `(100000, 100000 + T, true)` | 0 both times | FR-031, US1-14 |
| R89 | Long over | `CooldownLeft(100000, 900000, trained)`, trained and not | 0, never negative | FR-031 |
| R90 | Found at the very first tick counts as found | `CooldownLeft(0, 0, false)` and `(0, 0, true)` | `U` and `T` | FR-031 |
| R91 | Learned the skill mid-cooldown, trained length already passed | now = 100000 + `T` + 2000, `CooldownLeft(100000, now, false)` and `(100000, now, true)` | `U` − `T` − 2000 (above 0) untrained, 0 trained: it counts at once, from the last find | Edge: learns Sniffing during its cooldown |
| R92 | A dog that may roll: never rolled for this patient | `MayRoll(lastRoll: -1, now: 0)` and `MayRoll(-1, 100000)` | yes both times | FR-006 |
| R93 | No second roll at once or just under 2 hours later | `MayRoll(100000, 100000)` and `MayRoll(100000, 100000 + Retry − 1)` | no both times | FR-006, US1-15 |
| R94 | A new roll exactly 2 hours later, and after | `MayRoll(100000, 100000 + Retry)` and `MayRoll(100000, 900000)` | yes both times | FR-006, US1-15 |
| R95 | A roll at the very first tick counts as a roll | `MayRoll(0, 0)`, `MayRoll(0, Retry − 1)`, `MayRoll(0, Retry)` | no, no, yes | FR-006 |
| R96 | Time between rolls of the same dog and patient, today's value | `RetryTicks` | 5000 (2 hours) | FR-006 |
| R97 | The scans are close enough for a short visit to a room | `ScanIntervalTicks` | above 0 and at most 100 | FR-006, US1-13 |
| R98 | Average time to alert, today's values | the two averages of R4 | untrained between 5.5 and 6.5 hours, trained between 0.6 and 0.75 hours | FR-006, Clarifications |
| R99 | Nearly all sick colonists by the second visit to a trained dog, today's value | 1 − (1 − `NoticeChance(true)`)² | at least 0.9 | Clarifications |
