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

The mod isn't in the normal game's mod list, so the tests run in their own setup. If it's missing, make it with `setup-repro.ps1 -Name nose-knows -LocalMods TheNoseKnows`.

```
dotnet build Source
dotnet build Pickle/Steps
powershell -ExecutionPolicy Bypass -File E:/RimWorldDev/_studio/scripts/run-tests.ps1 -Mod TheNoseKnows -SaveDataFolder E:/RimWorldDev/_investigations/nose-knows/gamedata
```

Build both again after editing a feature file too, or the game runs the old copy.

Expected: every scenario passes, `loads-cleanly` included, except that `optional-mods` is skipped. The first run also builds the master test save. Add `-Filter <feature>` for a part, or `-Filter @looks` for the screenshots.

`optional-mods` runs in a second setup, `nose-knows-opt`, which also has the four starter mods and Realistic Diseases & Exposure: use its `gamedata` folder with `-Filter optional-mods`, then run `loads-cleanly` there too. `loads-cleanly` is also checked with each starter mod alone (see [docs/connected-mods.md](../../docs/connected-mods.md)), and `us1`, `us2`, `us5`, `us6` and `loads-cleanly` with no DLC switched on.

## By hand, with dev mode on

1. Start a colony with a husky. In the options, switch on "flu" on the Conditions page.
2. Give a colonist the flu and keep the husky within 20 tiles, in the same room or both outdoors. Usually within a day one letter names the husky and the colonist, not the flu.
3. Select a doctor, right-click the colonist and give the order "Examine {patient} after the dog's alert". After an hour there is a result, and the order is greyed out with the time left (12 hours unless changed on the Examination page).
4. Save and load: no second letter, and the same time left.
5. Open the husky's Training tab: Sniffing is there, with 7 steps. On a cow's it isn't.
