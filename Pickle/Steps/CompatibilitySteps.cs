using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The steps of User Story 7 that need no optional mod: saves made without the mod, saved names whose
    /// mod is missing, and the speed measurement of SC-010.
    /// </summary>
    [PickleSteps]
    public class CompatibilitySteps
    {
        private static readonly string[] BaseGameConditions =
            { "GutWorms", "MuscleParasites", "Asthma", "FibrousMechanites", "SensoryMechanites" };

        // ====================================================================================
        // Saves made without the mod, and names that are gone
        // ====================================================================================

        /// <summary>Saves, takes our component, mod id and data out of the file, and loads it.</summary>
        [When("the game is reloaded from a save stripped of The Nose Knows", TimeoutSeconds = 300)]
        public Task ReloadStripped(PickleContext ctx)
        {
            return ReloadEdited(ctx, "stripped-save", Strip);
        }

        /// <summary>Renames a condition only in what our component saved.</summary>
        [When("the game is reloaded with the saved alert condition {string} renamed to {string}", TimeoutSeconds = 300)]
        public Task ReloadRenamed(PickleContext ctx, string from, string to)
        {
            return ReloadEdited(ctx, "renamed-alert", (context, save) =>
            {
                context.Require(DefDatabase<HediffDef>.GetNamedSilentFail(to) == null, $"\"{to}\" is not missing");
                List<XElement> names = OwnComponents(save)
                    .SelectMany(c => c.Descendants("conditionDefName"))
                    .Where(e => e.Value == from)
                    .ToList();
                context.Require(names.Count > 0, $"the save holds no alert for \"{from}\"");
                foreach (XElement name in names)
                {
                    name.Value = to;
                }
            });
        }

        /// <summary>Saves, makes the file look as if it had been written with one training skill fewer before
        /// Sniffing, and loads it: what adding a mod with such a skill does to a running colony.</summary>
        [When("the game is reloaded as if a mod with a training skill had been added", TimeoutSeconds = 300)]
        public Task ReloadSkillAdded(PickleContext ctx)
        {
            return ReloadEdited(ctx, "skill-added", (context, save) => ShiftSniffing(context, save, added: true));
        }

        /// <summary>The other way round: the file was written with one skill more before Sniffing, which holds 2
        /// steps and the wish to be taught.</summary>
        [When("the game is reloaded as if a mod with a training skill had been removed", TimeoutSeconds = 300)]
        public Task ReloadSkillRemoved(PickleContext ctx)
        {
            return ReloadEdited(ctx, "skill-removed", (context, save) => ShiftSniffing(context, save, added: false));
        }

        private static void ShiftSniffing(PickleContext ctx, XDocument save, bool added)
        {
            int skills = DefDatabase<TrainableDef>.DefCount;
            ctx.Require(ActiveLists.Sniffing != null && ActiveLists.Sniffing.index == skills - 1,
                "Sniffing is not the last skill");

            XElement recorded = OwnComponents(save).Select(c => c.Element("sniffingIndex")).FirstOrDefault(e => e != null);
            ctx.Require(recorded != null, "the save does not say where Sniffing was");
            recorded.Value = (added ? skills - 2 : skills).ToString();

            var tables = new[] { ("wantedTrainables", "True"), ("steps", "2"), ("learned", "False") };
            int changed = 0;
            foreach (XElement training in save.Descendants("training").ToList())
            {
                foreach ((string table, string foreign) in tables)
                {
                    List<XElement> values = training.Element(table)?.Element("vals")?.Elements("li").ToList();
                    if (values == null || values.Count != skills)
                    {
                        continue;
                    }

                    if (added)
                    {
                        values[skills - 2].Remove();
                    }
                    else
                    {
                        values[skills - 1].AddBeforeSelf(new XElement("li", foreign));
                    }

                    changed++;
                }
            }

            ctx.Require(changed > 0, "no animal's saved training was changed");
        }

        // ====================================================================================
        // Speed (SC-010)
        // ====================================================================================

        /// <summary>Grown colony dogs and patients packed together in the open, so that most dogs are in
        /// reach of many patients. Half of the patients are colonists and half are cows.</summary>
        [Given("the colony has {int} dogs and {int} patients with conditions of the base game", TimeoutSeconds = 900)]
        public async Task LargeColony(PickleContext ctx, int dogCount, int patientCount)
        {
            List<HediffDef> conditions = await OnMain(() =>
            {
                ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
                var found = new List<HediffDef>();
                foreach (string defName in BaseGameConditions)
                {
                    HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                    ctx.Require(def != null, $"there is no condition \"{defName}\"");
                    ActiveLists.SetCondition(defName, true);
                    found.Add(def);
                }

                return found;
            });

            // A few pawns per frame: generating them all at once would stall the game for too long.
            const int PerFrame = 5;
            for (int start = 0; start < patientCount; start += PerFrame)
            {
                int first = start;
                await OnMain(() =>
                {
                    Faction player = Faction.OfPlayer;
                    for (int i = first; i < Math.Min(first + PerFrame, patientCount); i++)
                    {
                        PawnKindDef kind = i % 2 == 0 ? PawnKindDefOf.Colonist : PawnKindDef.Named("Cow");
                        Pawn patient = Spawn(ctx, Grown(kind, player), "Patient" + i, 112 + i % 10 * 2, 92 + i / 10 * 2);
                        foreach (HediffDef def in conditions)
                        {
                            if (!patient.health.hediffSet.HasHediff(def))
                            {
                                patient.health.AddHediff(HediffMaker.MakeHediff(def, patient));
                            }
                        }
                    }
                });
                await ctx.WaitFrames(1);
            }

            await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                List<Pawn> dogs = GrownDogs(map);
                for (int i = dogs.Count; i < dogCount; i++)
                {
                    dogs.Add(Spawn(ctx, Grown(PawnKindDef.Named("Husky"), Faction.OfPlayer), "PerfDog" + i, 113, 93));
                }

                for (int i = 0; i < dogs.Count; i++)
                {
                    dogs[i].jobs?.StopAll();
                    dogs[i].Position = Cell(ctx, 113 + i % 5 * 4, 93 + i / 5 % 5 * 4);
                    dogs[i].Notify_Teleported();
                }

                int carriers = map.mapPawns.AllPawnsSpawned.Count(p => SniffTracker.IsPatient(p)
                    && p.health.hediffSet.hediffs.Any(h => ActiveLists.Conditions.Contains(h.def)));
                ctx.Require(GrownDogs(map).Count >= dogCount, $"there are only {GrownDogs(map).Count} grown dogs");
                ctx.Require(carriers >= patientCount, $"only {carriers} patients carry a listed condition");
            });
        }

        /// <summary>
        /// Times scans in which every roll fails, once with every dog and patient due a roll and once with
        /// none due, then the colony's ticks with both lists empty, on this machine in this run, and compares
        /// each scan's share of a tick with the tick itself.
        /// </summary>
        [Then("scans with every roll due and with none due each cost at most {int} percent of the colony's tick time",
            TimeoutSeconds = 1800)]
        public async Task ScanCost(PickleContext ctx, int percent)
        {
            const int Scans = 500;
            const int Ticks = 2000;
            const int TicksPerChunk = 100;

            int rolls = 0;
            int dueRolls = 0;
            int idleRolls = 0;
            double dueMs = 0;
            double idleMs = 0;
            int openAlerts = 0;
            await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                TrainingSteps.RequireCanLose(ctx);
                SniffTracker tracker = SniffTracker.Instance;
                tracker.RestDogs();

                // Every patient has one alert that stays open, which each scan looks at.
                List<Pawn> alerted = map.mapPawns.AllPawnsSpawned.Where(p => SniffTracker.IsPatient(p)
                    && p.health.hediffSet.hediffs.Any(h => ActiveLists.Conditions.Contains(h.def))).ToList();
                foreach (Pawn patient in alerted)
                {
                    tracker.Record(patient).AddAlert(patient.health.hediffSet.hediffs
                        .First(h => ActiveLists.Conditions.Contains(h.def)).def.defName);
                }

                openAlerts = alerted.Count;
                ctx.Require(openAlerts > 0, "there is no patient to give an alert to");

                // And every second one an alert whose condition is gone, for the next scan to end.
                void SeedEnding()
                {
                    for (int i = 0; i < alerted.Count; i += 2)
                    {
                        tracker.Record(alerted[i]).AddAlert("TNK_TestConditionGone");
                    }
                }
                Func<Pawn, float> fail = dog =>
                {
                    rolls++;
                    return 1f;
                };

                // Warm up first, so that compiling the code is not measured.
                for (int i = 0; i < 20; i++)
                {
                    tracker.ForgetRolls();
                    tracker.Scan(map, fail);
                }

                rolls = 0;
                var clock = new Stopwatch();
                for (int i = 0; i < Scans; i++)
                {
                    tracker.ForgetRolls();
                    SeedEnding();
                    clock.Start();
                    tracker.Scan(map, fail);
                    clock.Stop();
                }

                ctx.Require(!tracker.RecordFor(alerted[0]).HasAlert("TNK_TestConditionGone"),
                    "the scans ended no alert, so ending alerts was not measured");

                dueRolls = rolls;
                dueMs = clock.Elapsed.TotalMilliseconds / Scans;

                tracker.ForgetRolls();
                tracker.Scan(map, fail);
                rolls = 0;
                clock.Restart();
                for (int i = 0; i < Scans; i++)
                {
                    tracker.Scan(map, fail);
                }

                clock.Stop();
                idleRolls = rolls;
                idleMs = clock.Elapsed.TotalMilliseconds / Scans;

                // So that the colony's own ticks, the measure of comparison, carry none of them.
                tracker.ForgetPatients();
            });
            ctx.Require(dueRolls > 0, "the scans rolled no dice, so no dog was in reach of a patient and nothing was measured");
            ctx.Require(idleRolls == 0, $"the scans with no roll due rolled {idleRolls} times");

            NoseSettings full = await OnMain(() =>
            {
                NoseSettings current = TheNoseKnowsMod.Settings;
                var empty = new NoseSettings();
                foreach (HediffDef def in ActiveLists.Conditions)
                {
                    empty.SwitchCondition(def.defName, false);
                }

                foreach (ThingDef def in ActiveLists.Dogs)
                {
                    empty.SwitchDog(def.defName, false);
                }

                TheNoseKnowsMod.Settings = empty;
                ActiveLists.Rebuild();
                ctx.Require(ActiveLists.Conditions.Count == 0 && ActiveLists.Dogs.Count == 0, "the lists are not empty");
                return current;
            });

            var tickClock = new Stopwatch();
            try
            {
                // The first chunks are a warm-up and are not timed.
                for (int ran = -500; ran < Ticks; ran += TicksPerChunk)
                {
                    bool timed = ran >= 0;
                    await OnMain(() =>
                    {
                        if (timed)
                        {
                            tickClock.Start();
                        }

                        for (int i = 0; i < TicksPerChunk; i++)
                        {
                            Find.TickManager.DoSingleTick();
                        }

                        tickClock.Stop();
                    });
                    await ctx.WaitFrames(1);
                }
            }
            finally
            {
                await OnMain(() =>
                {
                    TheNoseKnowsMod.Settings = full;
                    ActiveLists.Rebuild();
                });
            }

            double tickMs = tickClock.Elapsed.TotalMilliseconds / Ticks;
            double dueShare = dueMs / SniffRules.ScanIntervalTicks / tickMs * 100;
            double idleShare = idleMs / SniffRules.ScanIntervalTicks / tickMs * 100;
            string measured = $"one tick of the colony {tickMs:F4} ms; {openAlerts} open alerts; "
                + $"every roll due: one scan {dueMs:F4} ms "
                + $"({dueRolls / Scans} rolls), {dueShare:F3} percent of a tick; none due: one scan {idleMs:F4} ms, "
                + $"{idleShare:F3} percent of a tick";
            ctx.Attach("sc-010", measured);
            await OnMain(() =>
            {
                Log.Message(LogPrefix + "SC-010: " + measured);
                ctx.Assert(dueShare <= percent && idleShare <= percent, measured + $", more than {percent} percent");
            });
        }

        // ====================================================================================
        // Shared
        // ====================================================================================

        private static List<Pawn> GrownDogs(Map map) => map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)
            .Where(p => ActiveLists.Dogs.Contains(p.def)
                && p.ageTracker.CurLifeStageIndex == p.RaceProps.lifeStageAges.Count - 1)
            .ToList();

        /// <summary>Saves under a scenario name, changes the file and loads it. The master is not touched.</summary>
        private static async Task ReloadEdited(PickleContext ctx, string what, Action<PickleContext, XDocument> edit)
        {
            MasterSave.Env env = await OnMain(() => MasterSave.Locate(ctx));
            string saveName = "TheNoseKnowsTests-" + what + "-" + Guid.NewGuid().ToString("N");
            string path = await OnMain(() =>
            {
                RequireMap(ctx);
                return GenFilePaths.FilePathForSavedGame(saveName);
            });
            ctx.Require(!MasterMap.IsUnder(path, env.FixturesDir), $"refusing to save a scenario into the fixtures folder: {path}");

            try
            {
                await OnMain(() => GameDataSaveLoader.SaveGame(saveName));
                bool saved = await PollUntil(ctx, () => File.Exists(path) && !LongEventHandler.AnyEventNowOrWaiting,
                    MasterSave.SaveTimeoutSeconds);
                ctx.Require(saved, $"the game did not write the scenario's save {path}");

                await OnMain(() =>
                {
                    XDocument save = XDocument.Load(path, LoadOptions.PreserveWhitespace);
                    edit(ctx, save);
                    save.Save(path, SaveOptions.DisableFormatting);
                });

                await OnMain(LogCapture.Start);
                string problem;
                List<LogLine> logged;
                try
                {
                    problem = await MasterSave.LoadSave(ctx, saveName);
                }
                finally
                {
                    logged = await OnMain(LogCapture.Stop);
                }

                ctx.Require(problem == null, $"loading the changed save failed: {problem}");
                List<string> failing = await OnMain(() => LogRule.Check(ctx, what, logged));
                ctx.Assert(failing.Count == 0, "loading the changed save logged errors or warnings:\n"
                    + string.Join("\n", failing.Take(20)));
            }
            finally
            {
                MasterSave.DeleteIfExists(path);
            }
        }

        private static IEnumerable<XElement> OwnComponents(XDocument save) => save.Descendants("li")
            .Where(e => ((string)e.Attribute("Class"))?.StartsWith("TheNoseKnows.", StringComparison.Ordinal) == true);

        /// <summary>Makes the save look as if the mod had never been in it.</summary>
        private static void Strip(PickleContext ctx, XDocument save)
        {
            XElement meta = save.Root?.Element("meta");
            List<XElement> ids = meta?.Element("modIds")?.Elements("li").ToList();
            int index = ids?.FindIndex(e => string.Equals(e.Value, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase)) ?? -1;
            ctx.Require(index >= 0, "the save does not list the mod");

            // The three lists of the header go together, by position.
            foreach (string list in new[] { "modIds", "modSteamIds", "modNames" })
            {
                meta.Element(list)?.Elements("li").ElementAtOrDefault(index)?.Remove();
            }

            List<XElement> components = OwnComponents(save).ToList();
            ctx.Require(components.Count > 0, "the save holds no component of the mod");
            foreach (XElement component in components)
            {
                component.Remove();
            }

            // The notes on health tabs.
            foreach (XElement note in save.Descendants("def")
                .Where(e => e.Value == NoseDefOf.TNK_DogMedicalAlerted.defName)
                .Select(e => e.Parent)
                .ToList())
            {
                note.Remove();
            }

            // The entries on Operations tabs.
            foreach (XElement entry in save.Descendants("li")
                .Where(e => (string)e.Attribute("Class") == typeof(Bill_ExamineAfterAlert).FullName)
                .ToList())
            {
                entry.Remove();
            }

            // An animal's training is saved by position in the list of skills; ours is the last one.
            int skills = DefDatabase<TrainableDef>.DefCount;
            ctx.Require(ActiveLists.Sniffing != null && ActiveLists.Sniffing.index == skills - 1,
                "Sniffing is not the last skill, so it can't be taken out of the saved training");
            int removed = 0;
            foreach (XElement training in save.Descendants("training").ToList())
            {
                foreach (string table in new[] { "wantedTrainables", "steps", "learned" })
                {
                    List<XElement> values = training.Element(table)?.Element("vals")?.Elements("li").ToList();
                    if (values != null && values.Count == skills)
                    {
                        values[skills - 1].Remove();
                        removed++;
                    }
                }
            }

            ctx.Require(removed > 0, "no animal's saved training held a value for Sniffing");

            string left = save.Root.DescendantNodes().OfType<XText>().Select(t => t.Value)
                .Concat(save.Descendants().Attributes("Class").Select(a => a.Value))
                .FirstOrDefault(v => v.Contains("TNK_") || v.Contains("TheNoseKnows")
                    || v.IndexOf(MasterMap.PackageId, StringComparison.OrdinalIgnoreCase) >= 0);
            ctx.Require(left == null, $"the stripped save still holds \"{left}\"");
        }
    }
}
