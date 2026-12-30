# Research: Dog Health Alerts

**Date**: 2026-12-29 | **Plan**: [plan.md](./plan.md)

Sources: the game's own Def files (RimWorld 1.7), the signatures in the public `Krafs.Rimworld.Ref` 1.7 package, the Def files of the optional mods, and our other mods. Signatures show what exists, not how it behaves. What rested on behaviour we hadn't seen is marked **Probe**; it was tried in the running game in the first build phase, and the answers are in "Probes" at the end.

## R1. Where the dogs' noticing runs

**Decision**: One `GameComponent` (`SniffTracker`). Every 60 ticks it scans each map: first the patients with a listed condition nobody has alerted to yet, then, only if there are any, the dogs that have no cooldown. A dog with such a patient near it rolls once, unless it already rolled for that patient in the last 2 hours. Maps are scanned on different ticks.

**Why 60 ticks**: A short visit has to count (FR-006). A pawn walks a tile in about 13 ticks, so fetching a meal from a small kitchen takes 100 ticks or more, and a scan every 60 always sees it. The first version scanned every 250 and would have missed many of those visits.

**Rationale**: The game adds a missing GameComponent to an existing save by itself, so the mod can join a running colony. Starting from the few patients who carry something means that a healthy colony costs almost nothing. No patch and no change to any animal's Def.

**Cost**: With 100 patients of 15 conditions each, about 1,500 set lookups every 60 ticks (once a second at normal speed). With 20 dogs and 10 carriers, at most 200 distance checks more. A room is looked up only for a pair within 20 tiles that is due a roll, which is at most once in 2 hours for each pair that is in reach of each other. Dogs on cooldown cost nothing. Measured against SC-010 in the build. If it is too slow, the list of carriers can be renewed less often than the distances are checked.

**Alternatives**: A comp on every animal (runs for each dog even when nobody is ill, and has to be added to animals from other mods); a think-tree job where the dog walks over to sniff (changes animal behaviour, and the PRD says "now and then, when close").

## R2. The chance and the dog's cooldown

_Rewritten after the customer's scenario review; the first version had an average time near the patient (8 and 2 hours)._

**Decision**:
- One roll per dog and patient when they are near each other: 30% plus 10% for each Sniffing level, so 100% at level 7. At 100% every roll is a hit, whatever the dice show. The same pair rolls again 5,000 ticks (2 hours) later at the earliest.
- A hit reports the patient's first listed condition without an alert and puts the dog on cooldown: 40,000 ticks (16 hours) less 5,000 (2 hours) for each level, so 5,000 at level 7. A dog that hits doesn't look at further patients in that scan.
- Time left = the tick of the dog's last find + its present length − now, so a gained level counts at once.
- The level is the number of training steps the dog has now. The game keeps that number to itself (`Pawn_TrainingTracker`), so access to it is prepared once at startup and not searched for in every scan. If it can't be found, one log line, and a dog counts as level 7 when it has learned the skill and 0 otherwise.
- The tick of the last find is saved per dog, as plain values. The tick of a pair's last roll is kept in memory only.

**Rationale**: "Once per pair in 2 hours" covers walking past, staying and coming back with one rule, so nobody rolls again by stepping in and out of reach. With p per roll, the average wait near a patient is (1/p − 1) × 2 hours: 4.7 hours untrained, none at level 7, inside "at most a third" of FR-006. Three visits to an untrained dog: 1 − 0.7³ = 66%; one to a fully trained dog: 100% (SC-011). A lone sick colonist with a xenomorph embryo (32 hours) near an untrained dog a few times a day is found in time more often than not.

**Not saving the rolls**: After loading, each pair may roll again at once. That can only make a warning come a little sooner, and saves up to dogs × carriers values.

**Alternatives**: A roll in every scan (the chance would again depend on the time spent near, which the customer turned down); a roll only on entering the range (a patient lying in bed beside the dog would get one chance in all); a cooldown per dog and patient (the customer chose the dog's own).

## R3. Close, same room, grown, awake

**Decision**:
- Near: 20 tiles, straight-line distance.
- Same room: the same `Room`, or both rooms `PsychologicallyOutdoors`. No room for either means no.
- Grown: the last life stage of the race, or one marked `reproductive`, so animals from other mods with extra stages count too.
- Able: spawned on the map, not downed, `RestUtility.Awake`. A carried pawn isn't spawned, so it drops out by itself.
- Patient: spawned, alive, not a mechanoid, not a mutant (ghouls), and one of `IsColonist`, `IsSlaveOfColony`, `IsPrisonerOfColony`, `IsColonyAnimal`.

A doorway is a room of its own, so a pawn standing in one isn't noticed for that moment. Accepted: the next scan sees them once they are through.

## R4. One letter per condition

**Decision**: `SniffTracker` keeps a record per patient: the def names alerted to, whether each has been identified, and the tick of the last examination. Patients are keyed by the pawn's number (`thingIDNumber`), conditions by def name, both as plain values.

**Rationale**: Saved references to a pawn that is gone, or to a Def whose mod was removed, make the game log errors on loading (FR-028). Plain values can't. An alert is dropped as soon as a scan finds the condition gone from that patient. Once a day the records of pawns that no longer exist are dropped, and those of pawns away from a map are checked.

**Alternatives**: A comp on every pawn (must be added to all races); references with clean-up before saving (still breaks on removed mods).

## R5. The letter

**Decision**: Our own `LetterDef` in the look of the game's negative letter, with the game's default pause mode, sent with the patient as its target. Text from Keyed files, filled in with the dog's and the patient's `LabelShort` only. The condition never reaches the code that writes the letter.

**Rationale**: The default pause mode pauses only when the player has set the game to pause on every letter. Setting it to `Never` is a trap: it is the lowest value of the pause setting, so depending on how the game compares the two it could pause for everybody. **Probe P5:** the letter as it is (pause mode `AnyLetter`) pauses only when the player chose "any letter". No change.

## R6. Sniffing on the Training tab

**Decision**: A `TrainableDef` with `specialTrainable`, prerequisite tameness, 7 steps (the customer's 7 levels). The mod adds it to `race.specialTrainables` of every animal on the dogs list, at startup and whenever the options change, and takes it off the others.

**Rationale**: This is how the game itself gives one skill to some animals: cats have trainability "None" and can still learn Comfort. No patch is needed, and the skill also works for animals from other mods that can't learn much. What a dog has learned is stored on the dog, so removing its kind from the list doesn't erase it.

**Without Odyssey (Probe P3)**: With Odyssey, only animals that list the skill are offered it. With the base game alone, the game ignores the list: husky, cow and labrador were all offered the skill and showed it, listed or not. So a narrow Harmony postfix on `Pawn_TrainingTracker.CanAssignToTrain` that answers for our skill only is needed (T024). To check the Training tab without any DLC, use the Core-only setup in `E:\RimWorldDev\_investigations\nose-knows\gamedata-nodlc` (`run-tests.ps1 -SaveDataFolder`).

**Saved training (Probe P4)**: A dog's training is saved as lists of values by position (15 values each), in the order of the game's list of skills. A skill defined in XML sits before the skills of mods that load after ours and would shift their training. So the Def is created in code at the end of startup, last, followed by `TrainableUtility.Reset()` (T014). The evidence is the saved XML; the probe's stand-in for a later mod's skill also "changed" in its control load, so that part of the probe proved nothing. Not tried: by the same positional saving, a skill that a player adds to a running game later would sit just before ours and could take over the values saved for ours.

**Added after review**: Confirmed in the game's code: `DefMap` saves a bare list and, on loading, only pads or cuts it to the number of skills. So the tracker also saves each dog's Sniffing by pawn id, with the position the skill had. When that position has changed, the values are put back as each animal's training loads, and the old position is cleared if it still holds them. Skills of other mods that move among themselves are left to the game.

**Icon (added after the look check)**: The game draws a skill's icon only as the header of an Animals tab column, and only for skills that aren't special. So a prefix and postfix on `TrainingCardUtility.TryDrawTrainableRow` draw ours, 24 px on a pale backing (its black lines vanish on the dark panel), just after the "Sniffing" label; it is left out if a long label leaves no room before the checkbox. At 16 px between checkbox and count it was unreadable.

**Alternatives**: `trainableTags` (checked by the game's general rules too, so weakly trainable breeds would be left out); a patch from the start (principle VI).

## R7. Showing a condition, and the xenomorph embryo

**Decision**: On success, call the game's public `Hediff.SetVisible()` on every instance of each alerted condition. If `Visible` is still false afterwards, only name it (User Story 3, scenario 13).

**Embryos**: Both hidden conditions of Aliens: Xenomorph use that mod's own class. Its texts say that only a found embryo can be cut out, and there is a setting that turns the hiding off. **Probe P1:** `SetVisible()` shows neither an embryo nor spores, and they still can't be cut out. That mod's public method `AvP.HediffComp_XenoEmbryo.Reveal()` does both (embryo at severity 0.01 and 0.5, spores at 0.5: visible, and the removal operation is available). We call it by name, only when that mod is active, and skip it with one log line if it is missing (T029). No patches to that mod, and no writing to its private fields. Spores at severity 0.01 (stage "incubating") stay invisible even after that mod's own examination, so those are only named.

**Realistic Diseases & Exposure**: it hides illnesses until its own examination. **Probe P2:** `SetVisible()` does not show an illness that mod hides, and its examination still works as before. So such conditions are only named (User Story 7, scenario 8). Calling `SetVisible()` on them does no harm, so they need no special case.

## R8. The order and the examination

**Decision**: A `FloatMenuOptionProvider` (the game finds these by itself) and our own `JobDef` and `JobDriver`.
- Offered when the patient has an unidentified alert and the selected pawn isn't barred from doctor work. During the cooldown, or without a way there, the line is greyed out with the reason and the time left.
- The doctor walks over, a patient who is up is asked to wait (`PawnUtility.ForceWait`), and 2,500 ticks with a progress bar follow. The result and the cooldown come only in the last step, so an interruption leaves nothing behind.
- **Probe P6:** `ForceWait` holds a walking colonist, prisoner and cow; the walk is queued and resumes. But the wait can run hundreds of ticks past its 600-tick expiry (the prisoner was still waiting after 900 ticks and free by 1,500; in one run a colonist hadn't moved after 540). So the examination job ends the patient's `Wait_MaintainPosture` itself, both when it finishes and when it is interrupted, and doesn't count on the expiry.
- No work giver for the order, so doctors never start it on their own. Since C2 there is one for patients who have it on their Operations tab (R12).
- Success is a letter naming the conditions; failure is a message.

**Not in the way of other mods**: The patient is reserved in a `ReservationLayerDef` of our own. Two of our doctors can't examine the same patient at once, and another mod's examination, which reserves in the normal layer, is never refused because of ours.

**Alternatives**: An operation on the Health tab instead of the order (needs a bed, uses the same list as the other mods' examinations, and is offered for everybody). Added beside the order later, without those drawbacks: R12.

## R9. Options and starting lists

**Decision**: The settings save only the player's changes: def names switched on and switched off, for conditions and for animals, plus the cooldown in hours. The list in use = (starting list + on) − off. It is worked out into sets of Defs at startup and after each change.

**Rationale**: A removed starting condition stays removed (User Story 4, scenario 7), new starting entries in an update still arrive, and names whose mod is missing stay saved and do nothing. The starting list is looked up by def name, so a continued version of a starter mod that keeps its names works too.

## R10. The window

**Decision**: Built last, from the approved mockup. The list of rows is made once with lower-case names, filtered only when the search, the mod or the lists change, and only rows in sight are drawn, as in our Animal Gacha Machine.

## R11. Tests

**Decision**: Rules as static methods on plain values, checked in `Tests/Rules/`. Everything else in Pickle on a master test save that the test code builds itself, as in our other 1.7 mods, so nobody has to make a save by hand. Two internal entry points take the dice roll as a parameter (one scan of a map; finishing an examination), so tests don't have to wait for luck. Pickle's steps must do all game access on the main thread.

Tests with the optional mods run in a separate setup with only those mods. Those mods' names never become a requirement of the normal run.

## R12. The examination as an operation (C2)

Read in the game's own code. This replaces the "Alternatives" of R8, which turned an operation down because it needs a bed and is offered for everybody: both can be avoided.

**How the game treats an operation**: The Operations tab offers each recipe of the patient's race whose worker says it is available, and `HealthCardUtility.CreateSurgeryBill` makes a plain `Bill_Medical`. Everything that follows asks the bill one question, `ShouldDoNow()`: whether the patient goes to bed (`HealthAIUtility.ShouldHaveSurgeryDoneNow`), whether a doctor carries them there (`WorkGiver_TakeToBedToOperate`), whether a doctor operates (`WorkGiver_DoBill`, which also skips the doctor's own bills), and the "awaiting operation" alert. A finished operation is always deleted from the list.

**Decision**: a normal recipe for the tab, our own bill behind it, and our own work giver.
- `Bill_ExamineAfterAlert : Bill_Medical`. Its `ShouldDoNow()` is always false, so nothing of the game's own handling touches it: no bed, no carrying, no surgery, no alert, and other bills are unaffected. It overrides `BaseColor` (the game would draw it reddish), `StatusString` (the small line) and `CompletableEver` (`Examination.CanBeExamined`).
- A Harmony prefix on `HealthCardUtility.CreateSurgeryBill` answers for our recipe only: it adds our bill and skips the original, and with it the message about missing medical beds. If the method can't be found, there is one log line and the recipe is never offered; the right-click order still works.
- The recipe's worker: `AvailableOnNow` is `Examination.CanBeExamined`. `AvailableReport` gives "already on the list" as a reason when it is there. `AvailableOnNow` itself stays true then, because the game hides the whole Operations tab when no recipe is available, and some animals from other mods have no other.
- `WorkGiver_ExamineFromList`: patients on the map with our bill for whom `ExamRules.GoesFromList` holds. It checks our own reservation layer, reach at `Danger.Some`, the doctor's allowed area, and that the patient isn't hostile or in an aggressive mental state. Skipped at once when the tracker holds no records.
- The job is the existing one, with `job.bill` set. With a bill, it also fails when the bill is deleted or suspended. For both kinds it also fails once a cooldown is running, so that a second doctor on the way stops.
- "Somebody else could": another spawned humanlike of the colony, not a prisoner, with doctor work active, capable of Manipulation, not downed, not in a mental state, and able to reach the patient. Asleep counts. Asked only when the doctor is the patient.
- **Every race**: the recipe is given to each flesh race through its own `recipeUsers`, in code after all Defs have loaded, so no other mod's Def is changed. `ThingDef.AllRecipes` is a list made on first use. Where another mod has already asked for it, the recipe is added to that list as well (private field `allRecipesCached`).

**Rejected**: a patch on `Bill_Medical.ShouldDoNow` (asked for every patient all the time, and gives no status line); letting the game's own operation run (bed, a second colonist, deleted after a failure); switching the bill's `suspended` on and off by cooldown (the patient would still be sent to bed, and the player's own suspending would be lost).

**To check in the game**: with Realistic Diseases & Exposure, its operation `RDE_HeadToToeAssessment` on the same patient's list as ours: both can be added, and its one is done while ours waits.

## R13. The note on the health tab (C3)

**Decision**: a hediff without stages, comps or body part, kept in line with the alerts by the tracker (data-model.md). `isBad` false, `makesAlert` false, `makesSickThought` false, `everCurableByItem` false, `scenarioCanAdd` false, `tendable` false, `duplicationAllowed` false (a copy of a pawn has no alert), `forceRemoveOnResurrection` true. A small class of its own only to hide it on the dead until the daily look removes it.

**Rationale**: The health tab lists hediffs and nothing else, so anything other than a hediff would need a patch on its drawing. A hediff that isn't bad and has no stage changes no ability, mood or treatment, and healing items pass it by.

**Kept out of our own lists**: left out of the rows of the options, and out of `ActiveLists.Conditions` even if its name got into the settings some other way.

**To check in the game**: whether Realistic Diseases & Exposure hides it, as it does with illnesses. If so, the note is missing with that mod only; report it, no patch to that mod.

## R14. A doctor examining themselves (C4)

**Decision**: `CanSelfTarget` on the order's provider (without it the game never offers a pawn an order on themselves), and the same job with the doctor as its own target. The patient isn't asked to wait then: the forced wait would end the job. The chance gets the factor 0.7, the same as the game's own self-tending.

The game doesn't offer orders to a colonist who is down, so that limit needs no code.

## Probes (first build phase)

Answered on 2026-12-29 in the running game. P1 and P2 used the test setup with the optional mods; P3 to P6 only ours. The probe code was removed afterwards (it is in the Git history).

| # | Question | Answer | What follows |
|---|---|---|---|
| P1 | Does `SetVisible()` show a xenomorph embryo and neomorph spores, and can they then be cut out? | No | R7: call `AvP.HediffComp_XenoEmbryo.Reveal()` (T029); spores at severity 0.01 are only named |
| P2 | After `SetVisible()` on an illness Realistic Diseases & Exposure hides, does its examination still work as before? | Yes; `SetVisible()` doesn't show the illness | R7: only name such conditions |
| P3 | Is a special skill offered on the Training tab without any DLC, and only for dogs on the list? | Offered, but to every animal | R6: the postfix (T024) |
| P4 | Does adding our skill to a save leave the training of other skills as it was, also skills from a mod loaded after ours? | No: saved by position | R6: create the Def in code, last (T014) |
| P5 | Does our letter leave the game running at every pause setting except "any letter"? | Yes | Nothing |
| P6 | Does a patient who is up (a colonist, a prisoner, an animal) stand still for the examination and go on afterwards? | Yes, but the wait can overrun | R8: the job ends the wait itself (T027) |
