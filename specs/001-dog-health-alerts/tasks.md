# Tasks: Dog Health Alerts

**Input**: Design documents from `/specs/001-dog-health-alerts/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/player-facing.md](./contracts/player-facing.md)

**Tests**: Written before the code by the QA Analyst: `Tests/Rules/cases.md` and `Pickle/Features/*.feature`. The tasks below add what those tests need (rule test methods, custom steps). Nobody but the QA Analyst changes a feature file or `cases.md`. What each custom step must do, the master save and which file runs when are in [test-steps.md](./test-steps.md).

**Format**: `[ID] [P?] [Story?] Description`. [P] = can be done alongside its neighbours. The story order differs from the priority numbers where one story needs another; see Dependencies.

**In every phase**: build, then `dotnet run --project Tests/Rules -c Release`, then only the Pickle scenarios of that phase plus `loads-cleanly`. All game access in Pickle steps happens on the main thread.

---

## Phase 1: Setup

**Goal**: A mod that builds, loads without errors and has a test save.

- [x] T001 Create `Source/TheNoseKnows.csproj` from the 1.7 half of TattooMagic's project: `net10.0` only, output to `Assemblies/`, publish to `Mods/TheNoseKnows` without version folders or `LoadFolders.xml`, internals visible to `RuleTests` and the steps assembly
- [x] T002 Create `Source/TheNoseKnowsMod.cs`, `Source/Startup.cs` and `Source/NoseDefOf.cs` (no patches, no options window yet)
- [x] T003 [P] Create the Defs of data-model.md, "Defs", in `Defs/TrainableDefs/Sniffing.xml`, `Defs/JobDefs/ExamineAfterAlert.xml`, `Defs/ReservationLayerDefs/Examination.xml` and `Defs/LetterDefs/Letters.xml`, with a placeholder icon in `Textures/TheNoseKnows/Sniffing.png`
- [x] T004 [P] Create `Languages/English/Keyed/TheNoseKnows.xml` with the texts of contracts/player-facing.md
- [x] T005 Create `Pickle/Steps/TheNoseKnows.Steps.csproj` with the main-thread helper, log capture and self-building master test save, following ColonistNamePlates (`Pickle/Steps/Harness.cs`, `LogCapture.cs`, `MasterMap.cs`, `MasterBuild.cs`, `MasterSave.cs`), with the content of test-steps.md, "Master save"; and the phase 1 steps listed there

**Checkpoint**: `loads-cleanly.feature` passes. Draft pull request opened.

---

## Phase 2: Probes

**Goal**: Answers to P1 to P6 (research.md, Probes) before anything depends on them. Probe code lives in `Pickle/Steps/ProbeSteps.cs` and `Pickle/Features/probes.feature`, tagged `@probe`; the developer writes both, and they are not acceptance tests.

- [x] T006 Probe P3 in `Pickle/Steps/ProbeSteps.cs`: put Sniffing in the husky's `specialTrainables`; is it offered on the husky's Training tab and not on the cow's, with all DLCs and with none
- [x] T007 Probe P4 in `Pickle/Steps/ProbeSteps.cs`: save a dog with some learned skills without our skill, load it with ours in the order the game gives it, also with a skill from a mod that loads after ours, and compare
- [x] T008 Probes P5 and P6 in `Pickle/Steps/ProbeSteps.cs`: our letter at each pause setting; `ForceWait` on a walking colonist, prisoner and cow
- [x] T009 Probes P1 and P2 in `Pickle/Steps/ProbeSteps.cs`, run in the separate setup with the optional mods: `SetVisible()` on both hidden conditions of Aliens: Xenomorph, then ask its removal operations whether they are available, and list the public members of its condition class; `SetVisible()` on an illness Realistic Diseases & Exposure hides, then check that its examination is offered and works
- [x] T010 Record the answers and the chosen fallbacks in `specs/001-dog-health-alerts/research.md`, then remove `Pickle/Steps/ProbeSteps.cs` and `Pickle/Features/probes.feature`

**Checkpoint**: Every probe has an answer in research.md, and tasks marked "after P…" are adjusted to it.

---

## Phase 3: Foundation (lists, settings, rules)

**Goal**: What every story needs. No window yet: tests change the options through the settings.

- [x] T011 [P] Create `Source/Rules/SniffRules.cs`, `Source/Rules/PatientRules.cs`, `Source/Rules/ExamRules.cs` and `Source/Rules/ListRules.cs` with the methods of data-model.md, "Rules on plain values". They hold all distances, times and odds
- [x] T012 [P] Create `Source/Lists/StarterLists.cs` with the starting lists of data-model.md
- [x] T013 Create `Source/Lists/NoseSettings.cs`, saving only the player's changes. Its cooldown follows data-model.md `NoseSettings.cooldownHours`; its lists follow `NoseSettings.conditionsOn`, `NoseSettings.conditionsOff`, `NoseSettings.dogsOn` and `NoseSettings.dogsOff` in data-model.md
- [x] T014 Create `Source/Lists/ActiveLists.cs`: the listed conditions and dogs as sets of Defs, worked out in `Source/Startup.cs` and after every change, skipping unknown names without a log line, and keeping `race.specialTrainables` in step with the dogs list (after P3, P4). P4: also move `TNK_Sniffing` out of `Defs/TrainableDefs/Sniffing.xml` and create the Def in code at the end of startup, last, then call `TrainableUtility.Reset()`; `NoseDefOf` can no longer fill its field by itself, and the label and description still have to be translatable (research.md, R6)
- [x] T015 Write `Tests/Rules/RuleTests.cs`: one test for each row of `Tests/Rules/cases.md`

**Checkpoint**: All rule tests pass.

---

## Phase 4: User Story 1, a dog warns you (P1) 🎯 MVP

**Goal**: A dog near a patient with a listed condition leads to a letter that doesn't name it.

**Independent test**: An untrained grown husky close to a colonist with a listed hidden condition gives one letter naming the dog and the colonist, not the condition.

- [x] T016 [US1] Create `Source/Sniffing/SniffTracker.cs`: a GameComponent that scans each map every 250 ticks, maps on different ticks, carriers first and dogs only when there are carriers (research.md, R1 to R3), with an internal scan that takes the dice roll of each dog as a parameter
- [x] T017 [US1] Create `Source/Sniffing/PatientRecord.cs` with the patient and alert records in memory, at most one alert per condition as in data-model.md `PatientRecord.alerts`
- [x] T018 [US1] Create `Source/Sniffing/AlertLetter.cs`: takes only the dog and the patient, never the condition (P5: the letter Def stays as it is)
- [x] T019 [US1] Write the steps the QA Analyst listed for this story in `Pickle/Steps/SniffSteps.cs`

**Checkpoint**: User Story 1's scenarios pass.

---

## Phase 5: User Story 2, one letter, not a stream (P1)

**Goal**: One letter per condition and patient until it is gone, also after loading.

**Independent test**: Several dogs next to a patient already alerted on give no second letter; cure it and give it again, and a new letter arrives.

- [x] T020 [US2] End alerts when the condition is gone, in `Source/Sniffing/SniffTracker.cs`: at each scan for patients on a map, once a day for those elsewhere, and drop records as data-model.md, "PatientRecord", says
- [x] T021 [US2] Save and load the records in `Source/Sniffing/PatientRecord.cs` and `Source/Sniffing/SniffTracker.cs` as plain values: `PatientRecord.pawnId`, `PatientRecord.lastExaminedTick`, `AlertRecord.conditionDefName` and `AlertRecord.identified` as in data-model.md
- [x] T022 [US2] Write this story's steps in `Pickle/Steps/SniffSteps.cs`

**Checkpoint**: User Stories 1 and 2 pass. The mod is usable from here.

---

## Phase 6: User Story 5, training makes a dog faster (P2)

**Goal**: Sniffing can be taught and makes a dog notice four times as fast.

**Independent test**: Over many trials, a trained dog's average time to alert is at most a third of an untrained one's.

- [x] T023 [US5] Use the trained chance only for dogs that have fully learned Sniffing, in `Source/Sniffing/SniffTracker.cs`
- [x] T024 [US5] Needed (P3: without Odyssey every animal is offered the skill): `Source/Patches/Patch_CanAssignToTrain_Sniffing.cs`, a postfix that answers for our skill only, checks its target and logs once if it is missing
- [x] T025 [US5] Write this story's steps in `Pickle/Steps/TrainingSteps.cs`

**Checkpoint**: User Story 5's scenarios pass.

---

## Phase 7: User Story 3, a doctor finds out what it is (P2)

**Goal**: The order, the examination, the result and the cooldown.

**Independent test**: With an unidentified alert, a guaranteed success names and shows the condition; a guaranteed failure reveals nothing and starts the cooldown.

- [x] T026 [US3] Create `Source/Examination/Examination.cs`: one roll for all unidentified alerts, success or failure told as in contracts/player-facing.md, `SetVisible()` on every instance, the examination time stored in data-model.md `PatientRecord.lastExaminedTick`, with an internal entry that takes the roll as a parameter (P2: an illness another mod keeps hidden stays hidden and is only named, with no special case)
- [x] T027 [US3] Create `Source/Examination/JobDriver_ExamineAfterAlert.cs`: walk over, let the patient wait, 2,500 ticks with a progress bar, result only in the last step; stops without result or cooldown when interrupted, or when the patient has no unidentified alert left (research.md, R8). P6: the job ends the patient's `Wait_MaintainPosture` itself when it finishes or is interrupted, as the wait can overrun its expiry by hundreds of ticks
- [x] T028 [US3] Create `Source/Examination/FloatMenuOptionProvider_ExamineAfterAlert.cs` with every state in contracts/player-facing.md, "The order"
- [x] T029 [US3] Needed (P1: `SetVisible()` doesn't show them): `Source/Examination/XenomorphEmbryos.cs`, calling `AvP.HediffComp_XenoEmbryo.Reveal()` by name, only when that mod is active, with one log line if it is missing; name the member in `docs/connected-mods.md`. Spores still incubating (severity 0.01) stay invisible and are only named
- [x] T030 [US3] Write this story's steps in `Pickle/Steps/ExaminationSteps.cs`

**Checkpoint**: User Story 3's scenarios and the edge cases about examinations pass, and so do the `@lists` scenarios of `us4-options` and `us6-other-dogs`, with their steps in `Pickle/Steps/OptionsSteps.cs`.

**Result 2026-12-29**: passed with DLCs (71 passed, 15 `@window` skipped) and without (69 passed, 17 skipped), together with us5-training and loads-cleanly. The "Looks" steps of test-steps.md (select a pawn, open the newest letter, open the right-click menu) are in no task yet: write them with T038.

---

## Phase 8: User Story 7, other mods and saves (P1)

**Goal**: Nothing breaks when mods come and go, and the game stays fast.

**Independent test**: With Realistic Diseases & Exposure active, our examination and then that mod's both work on the same patient during our cooldown.

- [x] T031 [US7] Write the steps for saves made without the mod, names whose mod is missing, and the speed measurement of SC-010 in `Pickle/Steps/CompatibilitySteps.cs`
- [x] T032 [US7] Write the steps for the setup with the optional mods (their examinations after ours, the starting list with each of them) in `Pickle/Steps/OptionalModSteps.cs`, using Def names only, so they build and load without those mods
- [x] T033 [US7] Fix what these runs show, in the files concerned under `Source/`
- [x] T034 [US7] Fill in "Version checked" and "What was tested" in `docs/connected-mods.md`

**Checkpoint**: User Story 7's scenarios pass with none, each and all of the starter mods.

**Result 2026-12-29**: passed. Without the optional mods 12 of 12 (us7-compatibility, loads-cleanly); with all five 30 of 30 (optional-mods, loads-cleanly); loads-cleanly with each starter mod alone 7 of 7. No code fixes were needed (T033).

---

## Phase 8b: Noticing, as the customer changed it in the scenario review (US1, US2, US5, US7)

**Goal**: A patient coming near gives a dog one chance; a find puts that dog on its own cooldown; training improves both (spec, "The customer's scenario review"; research.md, R1 and R2). Replaces what T011, T016 and T023 built for this.

**Independent test**: A sick colonist walks into a room with a dog and out again; with the roll forced, one letter arrives, and the dog stays silent about the next sick colonist until its cooldown is over.

- [x] T042 [US1] Bring `Source/Rules/SniffRules.cs` in line with data-model.md, "Rules on plain values" (chance, cooldown, retry, reach, 60 ticks), and `Tests/Rules/RuleTests.cs` with the changed rows of `Tests/Rules/cases.md`
- [x] T043 [US1] In `Source/Sniffing/SniffTracker.cs`: one roll per dog and patient, one condition per hit, the dog's cooldown, and the last rolls in memory; the dice roll replaceable by tests while the game runs
- [x] T044 [US1] Save the dogs' cooldowns: `Source/Sniffing/DogRecord.cs` with `DogRecord.pawnId` and `DogRecord.lastFoundTick` as in data-model.md, dropped once a day when over
- [x] T045 [P] [US5] Bring the player's texts in line: the skill's description in `Languages/English/Keyed/TheNoseKnows.xml` as in contracts/player-facing.md, and the wording about time and distance in `About/About.xml` and `README.md`
- [x] T046 [US1] Bring the steps in `Pickle/Steps/` in line with test-steps.md, "Phase 8b", and measure SC-010 again

**Checkpoint**: All rule tests, and us1, us2, us3, us5, us7, the `@lists` scenarios and loads-cleanly pass; optional-mods passes in its own setup.

**Result 2026-12-29**: passed. All rule tests (99); with DLCs 149 passed, 15 `@window` skipped; optional-mods 30 of 30; without DLCs us1, us2, us5 and loads-cleanly, after one racy test was corrected (a real scan could run just after loading). SC-010: with 20 dogs and 100 sick patients the scans take 0.76% of the game's time when no roll is due (the usual case) and 1.59% if every roll were due in every scan.

**The customer's 7 levels** (came in while the above was built; spec, "The customer's scenario review"): every level improves the chance and the cooldown. Replaces the two-value numbers of T042 and the "fully learned" check of T023.

- [x] T047 [US5] Give Sniffing 7 steps in `Source/Lists/ActiveLists.cs`, and make the chance, the hit and the cooldown in `Source/Rules/SniffRules.cs` depend on the level as in data-model.md, "Rules on plain values", with `Tests/Rules/RuleTests.cs`
- [x] T048 [US5] Use the dog's present level in `Source/Sniffing/SniffTracker.cs` (research.md, R2), and bring the skill's description in line with contracts/player-facing.md
- [x] T049 [US5] Bring the steps in `Pickle/Steps/` in line with test-steps.md, "The 7 levels"

**Checkpoint**: The same runs as for T046 pass again.

**Result 2026-12-29**: passed. All rule tests (106); with DLCs 158 passed, 15 `@window` skipped; optional-mods 30 of 30; without DLCs us1, us2, us5, us6 and loads-cleanly, after the step that follows a letter was made to wait for the camera to stop (US1-5 had failed once on that). SC-010: 0.77% when no roll is due, 1.45% if every roll were due in every scan. The new look state "Training tab at level 3" needs the "Looks" steps, like the others (T038).

---

## Phase 9: User Stories 4 and 6, the options window (P2, P3)

**The mockup is approved (2026-12-29).** Everything before this phase can be finished without it.

**Goal**: The player changes the conditions, the dogs and the cooldown.

**Independent test**: Find a base game disease by name, switch it on, restart: it is still on, and dogs alert to it. Add an animal to the dogs list: it alerts and can be trained; remove it and it does neither.

- [x] T035 [US4] Create `Source/Options/OptionRows.cs`: the rows of all conditions and all animals with name, mod and lower-case search text, made once, filtered only on change (research.md, R10)
- [x] T036 [US4] Create `Source/Options/NoseSettingsWindow.cs` with the Conditions and Examination pages as in the approved mockup, open it from `Source/TheNoseKnowsMod.cs`, and apply changes at once; the slider keeps to data-model.md `NoseSettings.cooldownHours`
- [x] T037 [US6] Add the Dogs page to `Source/Options/NoseSettingsWindow.cs`
- [x] T038 [US4] Add the window's steps for both stories, including the search time of SC-009 with 5,000 rows, to `Pickle/Steps/OptionsSteps.cs`. The QA Analyst takes `@wip` off the `@window` scenarios

**Checkpoint**: User Stories 4 and 6 pass.

**Result 2026-12-29**: passed. Rule tests 106; full run with DLCs 216 scenarios, 192 passed, 23 skipped (optional mods), 1 failed on a wrong search text in a new look scenario, corrected; the 20 look scenarios then all passed. Window steps are in `Pickle/Steps/WindowSteps.cs` and `LookSteps.cs`. The window pictures match the approved mockup.

---

## Phase 10: Finish

- [x] T039 [P] Put the customer's icon in `Textures/TheNoseKnows/Sniffing.png` (check in the look check that the black scent lines show on the Training tab)
- [x] T040 [P] Write what players will notice under `## Unreleased` in `CHANGELOG.md`, and bring `README.md` up to date
- [x] T041 Go through `specs/001-dog-health-alerts/quickstart.md` and correct what no longer fits

After this: both reviews, the full test run, the look check and the playtest, as in the studio's workflow.

**Look check 2026-12-29**: 20 states, all match the approved layout and icon, after adding the icon to the Training tab (PR 2). The first playtest build is uploaded.

**Pre-merge result 2026-12-29** (after the review fixes): passed. Full run with DLCs 224 scenarios, 200 passed, 24 skipped (optional mods), rule tests included; `optional-mods` 24 of 24 and `loads-cleanly` 7 of 7 with all five other mods; `loads-cleanly` 7 of 7 with each starter mod alone; without DLCs `us1`, `us2`, `us5`, `us6` and `loads-cleanly`. One test was wrong without DLCs (the training skill just before Sniffing is then Tameness, which a tamed dog holds): the QA Analyst confirmed it and split the scenario in two; `us5-training` then 26 of 26 with and without DLCs. No code changes.

---

## Phase 11: Change request C1

The dog's button (FR-032 to FR-034), from the playtest.

- [x] T042 Add the Sniffing button to the colony's grown dogs on the Dogs list and on the map: `Source/Sniffing/Command_Sniffing.cs`, `Source/Patches/Patch_Pawn_GetGizmos_SniffingButton.cs`, the hover texts in `Languages/English/Keyed/`
- [x] T043 Take the icon off the Training tab (`Patch_TrainingCard_SniffingIcon` removed)
- [x] T044 Update `## Unreleased` in `CHANGELOG.md`
- [x] T045 Add the button's steps to `Pickle/Steps/ButtonSteps.cs` and drop the step for the Training tab's icon

---

## Phase 12: Change requests C2 to C4 and the button's name

From the first playtest, into the same test version as C1. Tests first (QA Analyst): the scenarios of User Story 3 (14 to 16, and 12 as changed), User Stories 9 and 10, the rule cases, and the look states. "Edge - a doctor can't examine themselves" in `us3-examination.feature` tests the rule C4 replaces.

**12a. Self-examination and the name (C4)**

- [x] T050 [US3] Add the doctor-is-the-patient factor to `ExamRules.Chance` and the rule `ExamRules.GoesFromList` in `Source/Rules/ExamRules.cs` as in data-model.md, with `Tests/Rules/RuleTests.cs`
- [x] T051 [US3] Offer the order on oneself in `Source/Examination/FloatMenuOptionProvider_ExamineAfterAlert.cs` (`CanSelfTarget`), let `JobDriver_ExamineAfterAlert` work with the doctor as patient (no forced wait), and use the self texts of contracts/player-facing.md for the order, activity, letter and message (research.md, R14)
- [x] T052 [P] [US4] Rename the options button to "Return to Default" in `Languages/English/Keyed/TheNoseKnows.xml`

**12b. The note on the health tab (C3)**

- [x] T053 [US10] Create the HediffDef `TNK_DogMedicalAlerted` in `Defs/HediffDefs/` and `Source/Examination/Hediff_DogMedicalAlerted.cs` (research.md, R13)
- [x] T054 [US10] Create `Source/Examination/AlertMarks.cs` and call it from `Source/Sniffing/SniffTracker.cs` (after an alert, and in `Update` before a record is dropped) and from `Examination.Finish`, as in the table in data-model.md
- [x] T055 [US10] Leave the note out of `Source/Options/OptionRows.cs` and `ActiveLists.Conditions`

**12c. The operation (C2)**

- [x] T056 [US9] Create the RecipeDef and its worker `Source/Examination/Recipe_ExamineAfterAlert.cs`, and give it to every flesh race at startup (research.md, R12)
- [x] T057 [US9] Create `Source/Examination/Bill_ExamineAfterAlert.cs` and `Source/Patches/Patch_CreateSurgeryBill_ExamineAfterAlert.cs`, and let `AlertMarks` remove the entry when nothing is left to identify
- [x] T058 [US9] Create the WorkGiverDef and `Source/Examination/WorkGiver_ExamineFromList.cs`, and make the job stop when its entry is removed or suspended, or a cooldown has started
- [x] T059 Add the steps the QA Analyst asks for to `Pickle/Steps/`, and what players will notice of C2 to C4 to `## Unreleased` in `CHANGELOG.md` and to `README.md`

**Checkpoint**: Rule tests; `us3-examination`, `us4-options`, the feature files of User Stories 9 and 10, and `loads-cleanly`. Then `optional-mods` in its own setup, with the two checks of R12 and R13 for Realistic Diseases & Exposure.

Then, for C1 to C4 together: both reviews, the full test run, the look check, merge, and the new test version.

---

## Dependencies

- Phases 1 → 2 → 3 → 4 → 5 in this order.
- Phase 6 (US5) needs phase 4. Phase 7 (US3) needs phase 5. The two don't need each other.
- Phase 8 (US7) needs phases 6 and 7.
- Phase 9 (US4, US6) needs phase 3 and the mockup verdict. When the verdict comes earlier, it can move up to any point after phase 5.
- Phase 12: 12a before 12c (the work giver uses the rule and the self-examination), 12b before 12c (`AlertMarks`).
- The behaviour behind US4 and US6 (lists, saving, the skill on added animals) is built in phase 3; phase 9 adds the window.

## Parallel work

- Phase 1: T003 and T004. Phase 3: T011 and T012. Phase 10: T039 and T040.
- In phases 4 to 9 the steps can be written alongside the code once its internal entry points exist.

## Strategy

Phases 1 to 5 give the smallest useful mod: dogs that warn, once. Each later phase adds one thing and leaves the mod working.

## Review of C1 to C4 (2026-12-29)

Code and security review done; findings fixed in a4c6810 and re-reviewed: approve. us9-operation 38/38, loads-cleanly 12/12, rule tests 127/127.
Follow-ups: no scenario for a fleeing or firefighting patient or for the orphan clean-up.

**Look check 2026-12-29 (C1 to C4)**: 41 look screenshots; the new states checked against the spec. One fault (the cooldown line on the operation entry was cut off), fixed in b392661 and checked again.

**Pre-merge result 2026-12-29 (C1 to C4)**: full run with DLCs on the final build; before the row-height fix also `optional-mods` 26 of 26, `loads-cleanly` with all and with each starter mod alone, and `loads-cleanly`, `us3`, `us8`, `us9`, `us10` without DLCs.
