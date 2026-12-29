# The Nose Knows

Studio rules come from `E:\RimWorldDev\CLAUDE.md` (loaded automatically). This file only adds facts about this mod.

- **Product docs:** `docs/PRD.md` (living), `docs/proposals/` (approved feature proposals), `docs/updates/` (progress reports), `docs/connected-mods.md` (every other mod we touch).
- **Specs:** `specs/NNN-<feature>/`, one per feature.
- **Version:** RimWorld 1.7 only. No `LoadFolders.xml`, no 1.6 folder; the assembly goes in `Assemblies/` (net10.0, Harmony 3.0).
- **Hard dependency:** Harmony. No DLC required.
- **Soft dependencies:** Aliens: Xenomorph, Necroa Archovirus, The Army Of Fetid Corpses (Continued), Gloria A Las Plagas. Their harmful conditions start on the list, each only when that mod is loaded. The mod must work with all, some or none of them.
- **Other mods' examinations:** ours never uses up, replaces or blocks another mod's (for example Realistic Diseases & Exposure).
- **Rule tests:** `Tests/Rules/` (numbers and decisions, run without opening RimWorld); everything else is Pickle.
- **Running Pickle:** the mod is not in the normal game's mod list, so use the isolated setup: build `Source/`, then `Pickle/Steps/`, then `run-tests.ps1 -Mod TheNoseKnows -SaveDataFolder E:/RimWorldDev/_investigations/nose-knows/gamedata`. If the setup is missing: `setup-repro.ps1 -Name nose-knows -LocalMods TheNoseKnows`.
