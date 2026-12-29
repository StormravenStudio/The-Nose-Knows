# Connected mods: The Nose Knows

Every other mod this one touches: needs, supports, adds content for, or was checked against. One place to look when one of them updates or a player reports a clash. Public file: never say whose game a mod came from, and never copy another author's code here.

**Last checked:** 2026-12-29, on RimWorld 1.7.5041: the mod's tests with all five optional mods together, a load check with each of the four starter mods alone, and the normal tests with none of them.

| Mod | Workshop | Needed? | What we rely on | Official? | Version checked | What was tested |
|---|---|---|---|---|---|---|
| Harmony | https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077 | Required | Patching the game | Yes, a public library | | Every test runs with it |
| Aliens: Xenomorph (`Sinet.AlienXenomorphs`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3833622650 | Optional | HediffDefs `AvP_XenomorphImpregnation`, `AvP_NeomorphImpregnation`, `AvP_ParasiteFever`. The public method `AvP.HediffComp_XenoEmbryo.Reveal()`, called by name after our successful examination. Its own examination (`AvP_XenoExamination`) must keep working beside ours | No | Download of 2026-12-23, lists 1.7 | Loads cleanly alone and with the others; dogs alert to all three conditions; its examination works after ours, failed or successful; after ours an embryo can be cut out without the probe |
| Necroa Archovirus (`Ushanka.NecroaArchovirus`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3531035748 | Optional | HediffDef `USH_Necroa` | No | Download of 2026-12-29, lists only 1.6 | Loads cleanly alone and with the others; on the starting list and dogs alert to it |
| The Army Of Fetid Corpses (Continued) (`zal.taofc`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3597124120 | Optional | HediffDefs `Necronoid_Infection`, `Necronoid_InfectionOne` | No | Download of 2026-12-29, lists 1.6 and 1.7 | Loads cleanly alone and with the others; both on the starting list and dogs alert to them |
| Gloria A Las Plagas (`CCDevelopment.GloriaLasPlagas.0003`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3708476081 | Optional | HediffDefs `CCDevelopment_LasPlagas_Infection_Subordinate`, `_Superior`, `_Dominant`. It needs Biotech | No | Download of 2026-12-29, lists only 1.6 | Loads cleanly alone and with the others (Biotech on); all three on the starting list and dogs alert to them |
| Realistic Diseases & Exposure (`Legator.RealisticDiseasesExposure`) | https://steamcommunity.com/sharedfiles/filedetails/?id=3792494753 | Optional | Nothing: its own patient examination (order `RDE_AssessPatient`, operation `RDE_HeadToToeAssessment`) must keep working beside ours. It reserves the patient while it runs and hides illnesses until it has found them | No | 0.1.0, download of 2026-12-29, lists 1.6 and 1.7 | Its examination works after ours and ours after its, and it is not refused while ours runs; ours names a hidden illness and its own examination then finds it |

- **What we rely on:** the exact things that would break us if they changed: Def names, public classes and methods, a setting, a texture path.
- **Official?** "Yes" when the author offers it for other mods (a public API, a documented Def), "No" when we found it by reading their mod and it could change without notice.
- **What was tested:** the scenario or the look, in a few words, or "Not tested" and why.

## If one of them changes
_For each "No" above: what a player would notice, and what we do about it (nothing happens, the feature switches itself off, an error in the log)._

- **A starting condition is renamed or removed:** by design (FR-028), no error. It is skipped, so dogs stop reacting to it until the player adds the new one in the options or we update the list.
- **Aliens: Xenomorph changes how it hides embryos:** our examination would still name the condition, but it might not show on the health tab, and that mod's own examination would be needed to find it. The game's own way of showing a condition doesn't work on embryos, so we call `AvP.HediffComp_XenoEmbryo.Reveal()` (specs/001-dog-health-alerts/research.md, R7). If it is renamed or removed, there is one warning in the log at startup and nothing else changes.

## Known clashes
_Mods that don't work well with this one, what happens, and the workaround. "None known" if so._
