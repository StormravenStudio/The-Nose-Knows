# Connected mods: The Nose Knows

Every other mod this one touches: needs, supports, adds content for, or was checked against. One place to look when one of them updates or a player reports a clash. Public file: never say whose game a mod came from, and never copy another author's code here.

**Last checked:** 2026-12-29, by reading each mod's Defs (and its source, where it comes with one) and starting RimWorld 1.7.5041 once with all five optional mods. No mod code of ours exists yet.

| Mod | Workshop | Needed? | What we rely on | Official? | Version checked | What was tested |
|---|---|---|---|---|---|---|
| Harmony | https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077 | Required | Patching the game | Yes, a public library | | Every test runs with it |
| Aliens: Xenomorph (`Sinet.AlienXenomorphs`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3833622650 | Optional | HediffDefs `AvP_XenomorphImpregnation`, `AvP_NeomorphImpregnation`, `AvP_ParasiteFever`. Its own examination (`AvP_XenoExamination`) must keep working beside ours | No | Download of 2026-12-23, lists 1.7 | Starts without errors on 1.7, and these Defs exist. Our mod with it: not tested yet |
| Necroa Archovirus (`Ushanka.NecroaArchovirus`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3531035748 | Optional | HediffDef `USH_Necroa` | No | Download of 2026-12-29, lists only 1.6 | As above |
| The Army Of Fetid Corpses (Continued) (`zal.taofc`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3597124120 | Optional | HediffDefs `Necronoid_Infection`, `Necronoid_InfectionOne` | No | Download of 2026-12-29, lists 1.6 and 1.7 | As above |
| Gloria A Las Plagas (`CCDevelopment.GloriaLasPlagas.0003`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3708476081 | Optional | HediffDefs `CCDevelopment_LasPlagas_Infection_Subordinate`, `_Superior`, `_Dominant`. It needs Biotech | No | Download of 2026-12-29, lists only 1.6 | As above |
| Realistic Diseases & Exposure (`Legator.RealisticDiseasesExposure`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3792494753 | Optional | Nothing: its own patient examination (order `RDE_AssessPatient`, operation `RDE_HeadToToeAssessment`) must keep working beside ours. It reserves the patient while it runs and hides illnesses until it has found them | No | 0.1.0, download of 2026-12-29, lists 1.6 and 1.7 | Starts without errors on 1.7, and both examinations exist. Our mod with it: not tested yet |

- **What we rely on:** the exact things that would break us if they changed: Def names, public classes and methods, a setting, a texture path.
- **Official?** "Yes" when the author offers it for other mods (a public API, a documented Def), "No" when we found it by reading their mod and it could change without notice.
- **What was tested:** the scenario or the look, in a few words, or "Not tested" and why.

## If one of them changes
_For each "No" above: what a player would notice, and what we do about it (nothing happens, the feature switches itself off, an error in the log)._

- **A starting condition is renamed or removed:** by design (FR-028), no error. It is skipped, so dogs stop reacting to it until the player adds the new one in the options or we update the list.
- **Aliens: Xenomorph changes how it hides embryos:** our examination would still name the condition, but it might not show on the health tab. Its Def comments and settings text say embryos stay hidden until its own examination finds them. How its code does that hasn't been read; it is tried in the running game during the build. If our examination can count as finding an embryo, we may rely on one public member of that mod for it (specs/001-dog-health-alerts/research.md, R7); this page then names it. If it went missing, that mod's own probe would be needed again, with one line in the log.

## Known clashes
_Mods that don't work well with this one, what happens, and the workaround. "None known" if so._
