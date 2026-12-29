# Quickstart: checking Dog Health Alerts

**Date**: 2026-12-29 | **Plan**: [plan.md](./plan.md)

## Prerequisites

RimWorld 1.7, the Harmony mod, the .NET 10 SDK, and for the in-game tests the Pickle mod.

## Build and rule tests

```
dotnet build Source
dotnet run --project Tests/Rules -c Release
```

Expected: a clean build that publishes to the local `Mods/` folder, and every case in `Tests/Rules/cases.md` passing. This covers the odds, distances, cooldown, who counts and the list rules without opening the game.

## In-game tests

```
powershell -ExecutionPolicy Bypass -File E:/RimWorldDev/_studio/scripts/run-tests.ps1 -Mod TheNoseKnows
```

Expected: every scenario passes, `loads-cleanly` included. The first run also builds the master test save. Add `-Filter <feature>` for a part, or `-Filter @looks` for the screenshots.

The scenarios with the optional mods run in the separate test setup described in [research.md](./research.md), R11.

## By hand, with dev mode on

1. Start a colony with a husky. In the options, switch on "flu" on the Conditions page.
2. Give a colonist the flu and keep the husky within 20 tiles, in the same room or both outdoors. Usually within a day one letter names the husky and the colonist, not the flu.
3. Right-click the colonist with a doctor and give the order from [contracts/player-facing.md](./contracts/player-facing.md). After an hour there is a result, and the order is greyed out with the time left.
4. Save and load: no second letter, and the same time left.
5. Open the husky's Training tab: Sniffing is there. On a cow's it isn't.
