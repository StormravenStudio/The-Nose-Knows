# Implementation Plan: Dog Health Alerts

**Branch**: `001-dog-health-alerts` | **Date**: 2026-12-29 | **Spec**: [spec.md](./spec.md)

## Summary

The whole v1 mod. A game component checks every 60 ticks whether a colony dog has a patient with a listed condition near it. The dog then rolls once, at most every 2 hours for the same patient; a hit sends one letter that doesn't name the condition and starts the dog's own cooldown. Sniffing is a special trainable with 7 levels, each raising the chance and shortening the cooldown. A right-click order sends a doctor to examine the patient; success names the condition and shows it with the game's own `Hediff.SetVisible()`. The options save only the player's changes to the starting lists. One narrow Harmony patch keeps Sniffing to listed dogs when no DLC is active (Probe P3). Since the first playtest (C1 to C4): a button on the dog, the examination as an operation, a note on the health tab, and doctors examining themselves. Details and reasons: [research.md](./research.md).

## Technical Context

**Language/Version**: C# (latest), `net10.0`

**Primary Dependencies**: `Krafs.Rimworld.Ref` 1.7 (compile time), Harmony 3.0 (hard dependency per the PRD; compile time only)

**Storage**: RimWorld saves (a GameComponent) and mod settings; see [data-model.md](./data-model.md)

**Testing**: `Tests/Rules/` for rules on plain values; Pickle for everything in the game, on a master test save built by the test code

**Target Platform**: RimWorld 1.7, no DLC required

**Project Type**: RimWorld mod, one assembly

**Performance Goals**: Game speed within 2% of the same colony without the mod, with 20 dogs and 100 patients (SC-010). Search over 5,000 conditions with no visible delay (SC-009)

**Constraints**: No errors or warnings of ours with any mix of the optional mods. Safe to add to a running colony. No code from other mods

**Scale/Scope**: 7 user stories, 30 requirements, one options window with three pages, one icon

**Unknowns**: None that block the plan. Six questions about the game's and two mods' behaviour are tried first (research.md, Probes), each with its fallback already chosen

## Constitution Check

*Checked before the research and again after the design: passes, no violations.*

| Principle | How the plan meets it |
|---|---|
| I. RimWorld 1.7 only | One target, `Assemblies/`, no version folders |
| II. Dogs report, they don't interfere | The code that writes the alert never receives the condition. The only change to a condition is `SetVisible()` after a success. The note on the health tab has no effect of its own and isn't told the condition (C3). The letter pauses only for players who set the game to pause on every letter |
| III. One letter, not a stream | One record per condition and patient, saved, ended only when the condition is gone |
| IV. Other mods keep working | Own order, cooldown and reservation layer. Our operation is invisible to the game's own surgery handling, so other operations on the same list go on as before (C2, research.md, R12). Starting entries looked up by name and skipped when missing. For the embryo, at most one public member of that mod is called, as the owner decided; no patches to other mods |
| V. Cheap in a big colony | One scan per map every 60 ticks: about 1,500 lookups with 100 patients, plus at most dogs × carriers distance checks, without the dogs on cooldown. Rows are filtered on change and drawn only in sight |
| VI. Smallest patch that works | One postfix on `Pawn_TrainingTracker.CanAssignToTrain`, answering for our skill only. Probe P3 showed it is needed: without any DLC the game offers special skills to every animal. Added later, each for one purpose: `TrainingPostLoad` (training by pawn, R6), `Pawn.GetGizmos` (the button, C1), and a prefix on `HealthCardUtility.CreateSurgeryBill` that answers for our operation only (C2, R12) |
| VII. Safe in saves | Pawns and conditions saved as plain values, so nothing can fail to resolve. Probe P4 guards other mods' training data |
| VIII. Tested before code | Rules in data-model.md become rule cases. The QA Analyst writes them and the Pickle scenarios before the build |

## Project Structure

### Documentation (this feature)

```text
specs/001-dog-health-alerts/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/player-facing.md
└── tasks.md             # next step
```

### Source Code (repository root)

```text
Source/
├── TheNoseKnows.csproj
├── TheNoseKnowsMod.cs        # Mod class, settings access
├── Startup.cs                # after Defs load: work out the lists, give dogs the skill
├── NoseDefOf.cs
├── Rules/                    # plain values only, no game state
│   ├── SniffRules.cs
│   ├── PatientRules.cs
│   ├── ExamRules.cs
│   └── ListRules.cs
├── Lists/
│   ├── StarterLists.cs
│   ├── NoseSettings.cs
│   └── ActiveLists.cs        # listed conditions and dogs as Defs; updates specialTrainables
├── Sniffing/
│   ├── SniffTracker.cs       # GameComponent: scan, records, saving
│   ├── PatientRecord.cs
│   └── AlertLetter.cs
├── Examination/
│   ├── FloatMenuOptionProvider_ExamineAfterAlert.cs
│   ├── JobDriver_ExamineAfterAlert.cs
│   ├── Examination.cs        # result, showing, telling
│   ├── AlertMarks.cs         # C2, C3: keeps the note and the operation in line with the alerts
│   ├── Hediff_DogMedicalAlerted.cs
│   ├── Recipe_ExamineAfterAlert.cs   # C2: when the Operations tab offers it; gives it to every flesh race
│   ├── Bill_ExamineAfterAlert.cs
│   └── WorkGiver_ExamineFromList.cs
└── Options/
    └── NoseSettingsWindow.cs # last, after the mockup verdict

Defs/                         # trainable, job, reservation layer, letters
Languages/English/Keyed/
Textures/TheNoseKnows/        # Sniffing icon, placeholder first
Pickle/Features/, Pickle/Steps/
Tests/Rules/
```

**Structure Decision**: One assembly, folders by part of the feature. `Rules/` stays free of game state so the rule tests can call it.

## Build order

1. **Setup and probes**: project, Defs, test steps and master save, then P1 to P6. Findings go into research.md before anything depends on them.
2. **Lists and settings** (no window): starting lists, saving, the skill on the right animals.
3. **Stories 1 and 2**: scan, letter, records. This alone is already a usable mod.
4. **Story 5**: training speed.
5. **Story 3**: order, examination, showing, cooldown.
6. **Story 7**: saves, missing mods, the setup with the optional mods, speed measurement.
7. **Stories 4 and 6, the options window**: waits for the customer's verdict on the mockup. Until then tests change the options through the settings directly.

8. **Change requests from the playtest**: C1 (the button), then C4 (small, and C2 builds on it), C3 (brings `AlertMarks`), C2, and the button's new name in the options. One test version.

## Complexity Tracking

No violations.
