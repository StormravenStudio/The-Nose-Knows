using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using System.Xml.Linq;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// Probes P1 to P6 of specs/001-dog-health-alerts/research.md. Not acceptance tests: each makes
    /// the game do the thing and writes what happened to the log, lines starting "[PROBE Pn]", and to
    /// the report. A step fails only when it could not observe the answer. Removed again by T010.
    /// </summary>
    [PickleSteps]
    public class ProbeSteps
    {
        private const BindingFlags AllDeclared =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private const string P4Save = "TheNoseKnowsTests-probe-p4";

        /// <summary>The husky's special trainables as they were before probe P3.</summary>
        private static List<TrainableDef> huskySpecialBefore;

        private static bool huskyChanged;

        // ====================================================================================
        // Shared
        // ====================================================================================

        private sealed class Report
        {
            private readonly string probe;
            private readonly List<string> lines = new List<string>();

            public Report(string probe)
            {
                this.probe = probe;
            }

            public void Say(string text)
            {
                lines.Add(text);
                Log.ResetMessageCount();
                Log.Message($"[PROBE {probe}] {text}");
            }

            /// <summary>Runs <paramref name="what"/> and reports an exception as a finding.</summary>
            public void Try(string label, Func<object> what)
            {
                try
                {
                    Say($"{label}: {Show(what())}");
                }
                catch (Exception ex)
                {
                    Exception inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                    Say($"{label}: THREW {inner.GetType().Name}: {inner.Message}\n{inner.StackTrace}");
                }
            }

            public void Attach(PickleContext ctx, string name)
            {
                ctx.Attach(name, string.Join("\n", lines));
            }

            public void Logged(List<LogLine> logged)
            {
                Say($"errors and warnings logged meanwhile: {logged.Count}");
                foreach (LogLine line in logged.Take(15))
                {
                    Say($"  {line.Kind} ({line.Source}): {line.Text.Trim()}\n{line.StackTrace}");
                }
            }
        }

        private static string Show(object value)
        {
            switch (value)
            {
                case null: return "null";
                case string s: return s;
                case Def d: return d.defName;
                case AcceptanceReport r: return $"accepted {r.Accepted}{(string.IsNullOrEmpty(r.Reason) ? string.Empty : $" (\"{r.Reason}\")")}";
                case IEnumerable e: return "[" + string.Join(", ", e.Cast<object>().Take(20).Select(Show)) + "]";
                default: return value.ToString();
            }
        }

        private static Pawn Named(PickleContext ctx, string name)
        {
            Map map = RequireMap(ctx);
            TestPawn wanted = MasterMap.Pawns.FirstOrDefault(p => p.Name == name);
            ctx.Require(wanted != null, $"no pawn \"{name}\" on the master map");
            Pawn pawn = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => wanted.Unnamed
                ? p.kindDef.defName == wanted.Kind
                : p.Name?.ToStringShort == name);
            ctx.Require(pawn != null, $"\"{name}\" is not on the map");
            return pawn;
        }

        private static void Move(Pawn pawn, int x, int z)
        {
            pawn.Position = new IntVec3(x, 0, z);
            pawn.Notify_Teleported();
        }

        /// <summary>Runs up to <paramref name="max"/> ticks, stopping early when <paramref name="done"/>
        /// is true. Returns the ticks run.</summary>
        private static async Task<int> Ticks(PickleContext ctx, int max, Func<bool> done = null)
        {
            int ran = 0;
            while (!await OnMain(() =>
            {
                for (int i = 0; i < 60 && ran < max; i++)
                {
                    if (done != null && done())
                    {
                        return true;
                    }

                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= max;
            }))
            {
                await ctx.WaitFrames(1);
            }

            return ran;
        }

        /// <summary>Every method call in a method's body.</summary>
        private static List<string> Calls(MethodBase method)
        {
            return PatchProcessor.ReadMethodBody(method)
                .Select(pair => pair.Value)
                .OfType<MethodBase>()
                .Select(m => $"{m.DeclaringType?.Name}.{m.Name}")
                .ToList();
        }

        // ====================================================================================
        // P3: a special skill on the Training tab
        // ====================================================================================

        [When("probe P3 gives the husky the sniffing skill and asks who is offered it")]
        public async Task P3Offer(PickleContext ctx)
        {
            await OnMain(() =>
            {
                var report = new Report("P3");
                TrainableDef sniffing = NoseDefOf.TNK_Sniffing;
                Pawn rex = Named(ctx, "Rex");
                Pawn cow = Named(ctx, "Cow");
                Pawn bella = Named(ctx, "Bella");

                report.Say("active expansions: " + string.Join(", ", ModLister.AllExpansions.Where(e => e.Status == ExpansionStatus.Active).Select(e => e.defName))
                    + $"; OdysseyActive {ModsConfig.OdysseyActive}");
                report.Say("special trainables in the database: " + string.Join(", ", DefDatabase<TrainableDef>.AllDefsListForReading
                    .Where(t => t.specialTrainable).Select(t => $"{t.defName} ({t.modContentPack?.PackageId})")));
                AskAll(report, "before the husky lists it", sniffing, rex, cow, bella);

                if (!huskyChanged)
                {
                    huskySpecialBefore = rex.def.race.specialTrainables;
                    huskyChanged = true;
                }

                rex.def.race.specialTrainables = new List<TrainableDef>(huskySpecialBefore ?? new List<TrainableDef>()) { sniffing };
                TrainableUtility.Reset();
                AskAll(report, "with sniffing in the husky's specialTrainables", sniffing, rex, cow, bella);

                ReportOdysseyGates(report);
                SimulateOdysseyOff(report, sniffing, rex, cow, bella);
                report.Attach(ctx, "probe-P3");
            });
        }

        private static void AskAll(Report report, string when, TrainableDef sniffing, params Pawn[] pawns)
        {
            foreach (Pawn pawn in pawns)
            {
                report.Try($"{when}: CanAssignToTrain on {pawn.def.defName}", () =>
                {
                    AcceptanceReport answer = pawn.training.CanAssignToTrain(sniffing, out bool visible);
                    return $"{Show(answer)}, visible on the tab {visible}";
                });
            }
        }

        /// <summary>Which of the game's training code asks whether Odyssey is on.</summary>
        private static void ReportOdysseyGates(Report report)
        {
            var types = new[] { typeof(Pawn_TrainingTracker), typeof(TrainableUtility), typeof(TrainingCardUtility), typeof(TrainableDef), typeof(ITab_Pawn_Training) };
            var found = new List<string>();
            foreach (Type type in types.SelectMany(t => new[] { t }.Concat(t.GetNestedTypes(AllDeclared))))
            {
                foreach (MethodInfo method in type.GetMethods(AllDeclared))
                {
                    try
                    {
                        List<string> calls = Calls(method);
                        if (method.Name == "CanAssignToTrain")
                        {
                            report.Say($"calls made by {type.Name}.{method}: {string.Join(", ", calls)}");
                        }

                        if (calls.Any(c => c.Contains("OdysseyActive") || c.Contains("CheckOdyssey")))
                        {
                            found.Add($"{type.Name}.{method.Name}");
                        }
                    }
                    catch (Exception)
                    {
                        // Abstract or generic methods have no body to read.
                    }
                }
            }

            report.Say("training methods that check for Odyssey: " + (found.Count == 0 ? "none" : string.Join(", ", found)));
        }

        /// <summary>Flips the flag behind ModsConfig.OdysseyActive for a moment and asks again.</summary>
        private static void SimulateOdysseyOff(Report report, TrainableDef sniffing, params Pawn[] pawns)
        {
            if (!ModsConfig.OdysseyActive)
            {
                report.Say("Odyssey is not active, so the answers above are the real ones without it");
                return;
            }

            FieldInfo flag = PatchProcessor.ReadMethodBody(AccessTools.PropertyGetter(typeof(ModsConfig), nameof(ModsConfig.OdysseyActive)))
                .Select(p => p.Value)
                .OfType<FieldInfo>()
                .FirstOrDefault(f => f.IsStatic && f.FieldType == typeof(bool));
            if (flag == null)
            {
                report.Say("could not find the flag behind OdysseyActive; only the separate run without DLCs can answer");
                return;
            }

            object before = flag.GetValue(null);
            try
            {
                flag.SetValue(null, false);
                report.Say($"SIMULATION only ({flag.Name} set to false, Defs still loaded with Odyssey): OdysseyActive now {ModsConfig.OdysseyActive}");
                AskAll(report, "simulated without Odyssey", sniffing, pawns);
            }
            finally
            {
                flag.SetValue(null, before);
            }
        }

        [When("probe P3 opens the Training tab of {string}")]
        public async Task P3OpenTab(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Pawn pawn = Named(ctx, name);
                CameraJumper.TryJump(pawn);
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, false, false);
                InspectTabBase tab = InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Training));
                new Report("P3").Say($"Training tab of {pawn.def.defName} opened: {tab != null}");
            });
            await ctx.WaitFrames(10);
        }

        [When("probe P3 puts the husky's skills back")]
        public async Task P3Restore(PickleContext ctx)
        {
            await OnMain(() =>
            {
                if (huskyChanged)
                {
                    Named(ctx, "Rex").def.race.specialTrainables = huskySpecialBefore;
                    huskyChanged = false;
                    TrainableUtility.Reset();
                }

                Find.Selector.ClearSelection();
            });
        }

        // ====================================================================================
        // P4: saved training when the list of skills changes
        // ====================================================================================

        [When("probe P4 saves a trained dog without the sniffing skill and loads it with it", TimeoutSeconds = 900)]
        public async Task P4(PickleContext ctx)
        {
            var report = new Report("P4");
            MasterSave.Env env = await OnMain(() => MasterSave.Locate(ctx));
            string path = await OnMain(() => GenFilePaths.FilePathForSavedGame(P4Save));
            List<TrainableDef> original = null;
            TrainableDef later = null;
            try
            {
                await OnMain(LogCapture.Start);
                await OnMain(() =>
                {
                    ctx.Require(SkillTables().Count > 0, "Pawn_TrainingTracker has no per-skill DefMap fields; this probe can't read training");
                    report.Say("per-skill tables of the tracker: " + string.Join(", ", SkillTables().Select(f => f.Name)));
                    original = DefDatabase<TrainableDef>.AllDefsListForReading.ToList();
                    report.Say("the game's own order of skills (index defName mod): " + string.Join("; ",
                        original.Select(t => $"{t.index} {t.defName} {t.modContentPack?.PackageId}")));

                    later = new TrainableDef
                    {
                        defName = "TNK_ProbeLater",
                        label = "probe skill of a later mod",
                        steps = 3,
                        difficulty = 0.2f,
                        prerequisites = new List<TrainableDef> { TrainableDefOf.Tameness },
                        shortHash = 65000,
                        modContentPack = NoseDefOf.TNK_Sniffing.modContentPack,
                    };
                    DefDatabase<TrainableDef>.Add(later);

                    // The list as a game without our mod would have it, with the later mod's skill.
                    UseSkills(original.Where(t => t != NoseDefOf.TNK_Sniffing).Append(later));
                    report.Say("order while saving (our skill absent): " + SkillOrder());
                });

                File.Copy(env.RwsPath, path, true);
                string problem = await MasterSave.LoadSave(ctx, P4Save);
                ctx.Require(problem == null, problem);

                Dictionary<string, string> saved = null;
                await OnMain(() =>
                {
                    Pawn rex = Named(ctx, "Rex");
                    SetSkill(rex, TrainableDefOf.Obedience, 3, true);
                    SetSkill(rex, TrainableDefOf.Release, 1, false);
                    SetSkill(rex, later, 2, true);
                    saved = Skills(rex);
                    report.Say("Rex before saving: " + Describe(saved));
                    File.Delete(path);
                    GameDataSaveLoader.SaveGame(P4Save);
                });
                bool written = await PollUntil(ctx, () => File.Exists(path) && !LongEventHandler.AnyEventNowOrWaiting, MasterSave.SaveTimeoutSeconds);
                ctx.Require(written, $"the game did not write {path}");
                report.Say("Rex's training in the save file: " + TrainingXml(path));

                problem = await MasterSave.LoadSave(ctx, P4Save);
                ctx.Require(problem == null, problem);
                await OnMain(() => Compare(report, "control, loaded with the same skills as saved", saved, Skills(Named(ctx, "Rex"))));

                await OnMain(() =>
                {
                    // Our skill back where the game put it, the later mod's skill after it.
                    UseSkills(original.Append(later));
                    report.Say("order while loading (our skill added): " + SkillOrder());
                });
                problem = await MasterSave.LoadSave(ctx, P4Save);
                ctx.Require(problem == null, problem);
                await OnMain(() => Compare(report, "loaded with our skill added", saved, Skills(Named(ctx, "Rex"))));
            }
            finally
            {
                List<LogLine> logged = await OnMain(LogCapture.Stop);
                await OnMain(() =>
                {
                    report.Logged(logged);
                    if (original != null)
                    {
                        UseSkills(original);
                        var byName = AccessTools.Field(typeof(DefDatabase<TrainableDef>), "defsByName")?.GetValue(null) as IDictionary;
                        byName?.Remove("TNK_ProbeLater");
                    }

                    MasterSave.DeleteIfExists(path);
                    report.Attach(ctx, "probe-P4");
                });
            }

            // Pawns loaded above have training tables of another size: load a clean map again.
            File.Copy(env.RwsPath, path, true);
            string reload = await MasterSave.LoadSave(ctx, P4Save);
            await OnMain(() => MasterSave.DeleteIfExists(path));
            ctx.Require(reload == null, reload);
        }

        private static void UseSkills(IEnumerable<TrainableDef> skills)
        {
            List<TrainableDef> wanted = skills.ToList();
            List<TrainableDef> live = DefDatabase<TrainableDef>.AllDefsListForReading;
            live.Clear();
            live.AddRange(wanted);
            for (int i = 0; i < live.Count; i++)
            {
                live[i].index = (ushort)i;
            }

            TrainableUtility.Reset();
        }

        private static string SkillOrder() =>
            string.Join(", ", DefDatabase<TrainableDef>.AllDefsListForReading.Select(t => $"{t.index} {t.defName}"));

        /// <summary>The tracker's per-skill tables (wanted, steps, learned), by field name.</summary>
        private static List<FieldInfo> SkillTables() => typeof(Pawn_TrainingTracker).GetFields(AllDeclared)
            .Where(f => f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(DefMap<,>)
                && f.FieldType.GetGenericArguments()[0] == typeof(TrainableDef))
            .ToList();

        private static void SetSkill(Pawn pawn, TrainableDef skill, int steps, bool learned)
        {
            foreach (FieldInfo field in SkillTables())
            {
                object table = field.GetValue(pawn.training);
                PropertyInfo item = field.FieldType.GetProperty("Item", new[] { typeof(TrainableDef) });
                object value = item.PropertyType == typeof(int) ? steps
                    : field.Name.IndexOf("want", StringComparison.OrdinalIgnoreCase) >= 0 || learned;
                item.SetValue(table, value, new object[] { skill });
            }
        }

        private static Dictionary<string, string> Skills(Pawn pawn)
        {
            return DefDatabase<TrainableDef>.AllDefsListForReading.ToDictionary(
                skill => skill.defName,
                skill => string.Join(" ", SkillTables().Select(field =>
                {
                    object table = field.GetValue(pawn.training);
                    try
                    {
                        object value = field.FieldType.GetProperty("Item", new[] { typeof(TrainableDef) }).GetValue(table, new object[] { skill });
                        return $"{field.Name}={value}";
                    }
                    catch (Exception ex)
                    {
                        return $"{field.Name}=THREW {(ex.InnerException ?? ex).GetType().Name}";
                    }
                })));
        }

        /// <summary>Only the skills with something set.</summary>
        private static string Describe(Dictionary<string, string> skills)
        {
            return string.Join("; ", skills.Where(s => HasSomething(s.Value)).Select(s => $"{s.Key} [{s.Value}]"));
        }

        private static bool HasSomething(string value) =>
            value.Split(' ').Any(p => !p.EndsWith("=0", StringComparison.Ordinal) && !p.EndsWith("=False", StringComparison.Ordinal));

        private static void Compare(Report report, string what, Dictionary<string, string> saved, Dictionary<string, string> loaded)
        {
            report.Say($"{what}: Rex has {Describe(loaded)}");
            List<string> changed = loaded.Keys.Union(saved.Keys)
                .Where(k => (saved.TryGetValue(k, out string a) ? a : null) != (loaded.TryGetValue(k, out string b) ? b : null))
                .Where(k => (saved.TryGetValue(k, out string a) && HasSomething(a)) || (loaded.TryGetValue(k, out string b) && HasSomething(b)))
                .ToList();
            report.Say($"{what}: ANSWER {(changed.Count == 0 ? "every skill's training is as saved" : "training CHANGED for " + string.Join(", ", changed))}");
        }

        private static string TrainingXml(string path)
        {
            XElement rex = XDocument.Load(path).Descendants("thing").FirstOrDefault(t =>
                t.Element("def")?.Value == "Husky" && t.Element("name")?.Element("name")?.Value == "Rex");
            return rex?.Element("training")?.ToString(SaveOptions.DisableFormatting) ?? "not found";
        }

        // ====================================================================================
        // P5: our letter and the pause settings
        // ====================================================================================

        [When("probe P5 sends the dog alert letter at every pause setting", TimeoutSeconds = 120)]
        public async Task P5(PickleContext ctx)
        {
            var report = new Report("P5");
            AutomaticPauseMode before = await OnMain(() => Prefs.AutomaticPauseMode);
            try
            {
                await OnMain(() => report.Say($"our letter's pauseMode is {NoseDefOf.TNK_DogAlert.pauseMode}; the player's setting was {before}; values in order: "
                    + string.Join(", ", Enum.GetValues(typeof(AutomaticPauseMode)).Cast<AutomaticPauseMode>().Select(m => $"{m}={(int)m}"))));

                foreach (AutomaticPauseMode mode in Enum.GetValues(typeof(AutomaticPauseMode)))
                {
                    bool running = await OnMain(() =>
                    {
                        MasterBuild.CloseDialogs();
                        Prefs.AutomaticPauseMode = mode;
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                        return !Find.TickManager.Paused;
                    });
                    await ctx.WaitFrames(3);

                    Letter letter = null;
                    bool pausedAtOnce = await OnMain(() =>
                    {
                        running &= !Find.TickManager.Paused;
                        letter = LetterMaker.MakeLetter("Probe", "A probe letter.", NoseDefOf.TNK_DogAlert, new LookTargets(Named(ctx, "Ted")));
                        Find.LetterStack.ReceiveLetter(letter);
                        return Find.TickManager.Paused;
                    });
                    await ctx.WaitFrames(10);

                    await OnMain(() =>
                    {
                        report.Say($"setting {mode}: running before the letter {running}; paused right after it {pausedAtOnce}; paused 10 frames later {Find.TickManager.Paused}; "
                            + $"ANSWER the letter {(Find.TickManager.Paused ? "PAUSES" : "leaves the game running")}");
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                        Find.LetterStack.RemoveLetter(letter);
                    });
                }
            }
            finally
            {
                await OnMain(() =>
                {
                    Prefs.AutomaticPauseMode = before;
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    report.Attach(ctx, "probe-P5");
                });
            }
        }

        // ====================================================================================
        // P6: ForceWait on someone walking
        // ====================================================================================

        private sealed class Walker
        {
            public Pawn Pawn;
            public string Name;
            public IntVec3 Goal;
            public IntVec3 AtWait;
            public HashSet<IntVec3> CellsWhileWaiting = new HashSet<IntVec3>();
        }

        [When("probe P6 asks a walking colonist, prisoner and cow to wait", TimeoutSeconds = 300)]
        public async Task P6(PickleContext ctx)
        {
            const int WaitTicks = 600;
            var report = new Report("P6");
            var walkers = new List<Walker>();

            await OnMain(() =>
            {
                Move(Named(ctx, "Pim"), 90, 90);
                foreach ((string name, IntVec3 goal) in new[]
                {
                    ("Bram", new IntVec3(80, 0, 115)),
                    ("Pim", new IntVec3(93, 0, 90)),
                    ("Cow", new IntVec3(108, 0, 95)),
                })
                {
                    Pawn pawn = Named(ctx, name);
                    pawn.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, goal), JobCondition.InterruptForced);
                    walkers.Add(new Walker { Pawn = pawn, Name = name, Goal = goal });
                }
            });

            await Ticks(ctx, 30);
            await OnMain(() =>
            {
                foreach (Walker w in walkers)
                {
                    w.AtWait = w.Pawn.Position;
                    report.Say($"{w.Name} walking to {w.Goal}, at {w.AtWait}, job {Job(w.Pawn)}, moving {w.Pawn.pather.Moving}");
                    PawnUtility.ForceWait(w.Pawn, WaitTicks, null, true);
                    report.Say($"{w.Name} right after ForceWait({WaitTicks}): job {Job(w.Pawn)}, queued {Queued(w.Pawn)}");
                }
            });

            for (int t = 60; t <= WaitTicks - 60; t += 60)
            {
                await Ticks(ctx, 60);
                await OnMain(() =>
                {
                    foreach (Walker w in walkers)
                    {
                        w.CellsWhileWaiting.Add(w.Pawn.Position);
                    }
                });
            }

            await OnMain(() =>
            {
                foreach (Walker w in walkers)
                {
                    bool stood = w.CellsWhileWaiting.Count == 1;
                    report.Say($"{w.Name} during the wait: job {Job(w.Pawn)}, cells {string.Join(" ", w.CellsWhileWaiting)}; "
                        + $"ANSWER {(stood ? "STOOD STILL" : "did NOT stand still")} (was at {w.AtWait} when asked; one step may finish first)");
                    w.AtWait = w.Pawn.Position;
                }
            });

            for (int t = 0; t < 4; t++)
            {
                await Ticks(ctx, 120);
                await OnMain(() =>
                {
                    foreach (Walker w in walkers)
                    {
                        report.Say($"{w.Name} {60 + (t + 1) * 120} ticks after the last look: at {w.Pawn.Position}, job {Job(w.Pawn)}, moving {w.Pawn.pather.Moving}");
                    }
                });
            }

            await OnMain(() =>
            {
                foreach (Walker w in walkers)
                {
                    report.Say($"{w.Name}: ANSWER {(w.Pawn.Position != w.AtWait ? "moved again afterwards" : "did NOT move again")}; reached the goal or still heading there: "
                        + $"{w.Pawn.Position == w.Goal || w.Pawn.CurJob?.targetA.Cell == w.Goal}");
                }

            });

            await P6Prisoner(ctx, report, walkers.Single(w => w.Name == "Pim").Pawn, WaitTicks);
            await OnMain(() => report.Attach(ctx, "probe-P6"));
        }

        /// <summary>Why the prisoner stays in the wait: watch it long past its end, end it by hand,
        /// then try once more on a path that is certainly inside the cell room.</summary>
        private static async Task P6Prisoner(PickleContext ctx, Report report, Pawn pim, int waitTicks)
        {
            await OnMain(() => report.Say("Pim, first attempt, after the looks above: " + Details(pim)));

            // The looks above already took about 1100 ticks.
            await Ticks(ctx, 500);
            await OnMain(() =>
            {
                report.Say("Pim 500 ticks later: " + Details(pim));
                if (pim.CurJobDef == JobDefOf.Wait_MaintainPosture || pim.CurJobDef == JobDefOf.Wait)
                {
                    report.Say("Pim is still waiting: ending the job with EndCurrentJob(InterruptForced)");
                    pim.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    report.Say("Pim right after EndCurrentJob: " + Details(pim));
                }
                else
                {
                    report.Say("Pim is no longer waiting, so nothing to end");
                }
            });
            foreach (int ticks in new[] { 60, 600 })
            {
                await Ticks(ctx, ticks);
                await OnMain(() => report.Say($"Pim {ticks} more ticks on: " + Details(pim)));
            }

            var goal = new IntVec3(92, 0, 93);
            await OnMain(() =>
            {
                Move(pim, 90, 90);
                report.Say($"Pim, second attempt: from {pim.Position} to {goal}, CanReach {pim.CanReach(goal, PathEndMode.OnCell, Danger.Deadly)}, "
                    + $"same room {goal.GetRoom(pim.Map) == pim.GetRoom()}");
                pim.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, goal), JobCondition.InterruptForced);
                report.Say("Pim told to walk: " + Details(pim));
            });
            await Ticks(ctx, 15);
            IntVec3 asked = default;
            await OnMain(() =>
            {
                asked = pim.Position;
                report.Say("Pim before ForceWait: " + Details(pim));
                PawnUtility.ForceWait(pim, waitTicks, null, true);
                report.Say($"Pim right after ForceWait({waitTicks}): " + Details(pim));
            });
            int passed = 0;
            foreach (int at in new[] { 60, 300, 540, 660, 900, 1500 })
            {
                await Ticks(ctx, at - passed);
                passed = at;
                await OnMain(() => report.Say($"Pim {at} ticks after ForceWait: " + Details(pim)));
            }

            await OnMain(() => report.Say($"Pim, second attempt: ANSWER asked at {asked}, {passed} ticks later at {pim.Position} with job {Job(pim)}; "
                + $"{(pim.Position == goal ? "went on to the goal" : "did not reach the goal")}"));
        }

        private static string Details(Pawn pawn)
        {
            Verse.AI.Job job = pawn.CurJob;
            string current = job == null ? "no job"
                : $"job {Job(pawn)}, startTick {job.startTick} ({Find.TickManager.TicksGame - job.startTick} ago), expiryInterval {job.expiryInterval}, "
                    + $"checkOverrideOnExpire {job.checkOverrideOnExpire}";
            return $"tick {Find.TickManager.TicksGame}, at {pawn.Position}, {current}, queued {Queued(pawn)}, moving {pawn.pather.Moving}, "
                + $"posture {pawn.GetPosture()}, downed {pawn.Downed}, awake {pawn.Awake()}, update rate {pawn.UpdateRateTicks} ticks";
        }

        private static string Job(Pawn pawn) => pawn.CurJob == null ? "none" : $"{pawn.CurJob.def.defName} {pawn.CurJob.targetA}";

        private static string Queued(Pawn pawn) =>
            pawn.jobs.jobQueue.Count == 0 ? "nothing" : string.Join(", ", pawn.jobs.jobQueue.Select(q => q.job.def.defName));

        // ====================================================================================
        // P1: Aliens: Xenomorph's hidden conditions (Def names and reflection only)
        // ====================================================================================

        [When("probe P1 shows the xenomorph embryo and neomorph spores and asks for their removal", TimeoutSeconds = 120)]
        public async Task P1(PickleContext ctx)
        {
            await OnMain(() =>
            {
                var report = new Report("P1");
                LogCapture.Start();
                try
                {
                    Pawn surgeon = Named(ctx, "Ada");
                    surgeon.skills.GetSkill(SkillDefOf.Medicine).Level = 20;

                    bool first = true;
                    bool examReported = false;
                    foreach (string defName in new[] { "AvP_XenomorphImpregnation", "AvP_NeomorphImpregnation" })
                    {
                        foreach (float severity in new[] { 0.01f, 0.5f })
                        {
                            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                            ctx.Require(def != null, $"no HediffDef \"{defName}\": is Aliens: Xenomorph active?");

                            // SetVisible first on Ted; the mod's own examination on Nora for comparison.
                            Pawn shown = Named(ctx, "Ted");
                            Pawn examined = Named(ctx, "Nora");
                            Hediff a = Give(shown, def, severity);
                            Hediff b = Give(examined, def, severity);
                            string tag = $"{defName} at {severity}";

                            if (first)
                            {
                                ReportMembers(report, a.GetType());
                                first = false;
                            }

                            report.Say($"{tag} BEFORE SetVisible: {State(a)}");
                            ReportRemovals(report, $"{tag} before", shown, def);
                            a.SetVisible();
                            report.Say($"{tag} AFTER SetVisible: {State(a)}");
                            ReportRemovals(report, $"{tag} after SetVisible", shown, def);

                            shown.health.RemoveHediff(a);

                            RecipeDef exam = DefDatabase<RecipeDef>.GetNamedSilentFail("AvP_XenoExamination");
                            if (exam != null)
                            {
                                if (!examReported)
                                {
                                    ReportWrites(report, exam.Worker.GetType());
                                    examReported = true;
                                }

                                Dictionary<string, Member> before = Members(b);
                                report.Try($"{tag}: the mod's own examination done on a second patient", () =>
                                {
                                    exam.Worker.ApplyOnPawn(examined, null, surgeon, new List<Thing>(), null);
                                    return State(b);
                                });
                                ReportRemovals(report, $"{tag} after the mod's examination", examined, def);
                                TryFoundMembers(report, tag, shown, def, severity, before, Members(b));
                            }
                            else
                            {
                                report.Say("no RecipeDef AvP_XenoExamination");
                            }

                            if (examined.health.hediffSet.hediffs.Contains(b))
                            {
                                examined.health.RemoveHediff(b);
                            }
                        }
                    }
                }
                finally
                {
                    report.Logged(LogCapture.Stop());
                    report.Attach(ctx, "probe-P1");
                }
            });
        }

        /// <summary>A field or property the condition's own class or comp holds, and its value.</summary>
        private sealed class Member
        {
            public MemberInfo Info;
            public object Value;

            public bool PubliclyWritable =>
                Info is FieldInfo f ? f.IsPublic && !f.IsInitOnly && !f.IsLiteral : ((PropertyInfo)Info).GetSetMethod(false) != null;

            public string Signature => Info is FieldInfo f
                ? $"{(f.IsPublic ? "public" : "non-public")}{(f.IsInitOnly ? " readonly" : string.Empty)} field {f.FieldType.FullName} {f.DeclaringType.FullName}.{f.Name}"
                : $"property {((PropertyInfo)Info).PropertyType.FullName} {Info.DeclaringType.FullName}.{Info.Name} {{ public get;{(PubliclyWritable ? " public set;" : string.Empty)} }}";
        }

        /// <summary>The condition itself, then its comps, leaving out the game's own classes.</summary>
        private static IEnumerable<object> OwnParts(Hediff hediff)
        {
            yield return hediff;
            foreach (HediffComp comp in (hediff as HediffWithComps)?.comps ?? new List<HediffComp>())
            {
                if (comp.GetType().Assembly != typeof(Hediff).Assembly)
                {
                    yield return comp;
                }
            }
        }

        private static IEnumerable<Type> OwnTypes(object part)
        {
            for (Type type = part.GetType(); type != null && type.Assembly != typeof(Hediff).Assembly; type = type.BaseType)
            {
                yield return type;
            }
        }

        private static Dictionary<string, Member> Members(Hediff hediff)
        {
            var found = new Dictionary<string, Member>();
            foreach (object part in OwnParts(hediff))
            {
                foreach (Type type in OwnTypes(part))
                {
                    foreach (FieldInfo field in type.GetFields(AllDeclared).Where(f => !f.IsStatic))
                    {
                        found[$"{type.Name}.{field.Name}"] = new Member { Info = field, Value = field.GetValue(part) };
                    }

                    foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        .Where(p => p.GetGetMethod(false) != null && p.GetIndexParameters().Length == 0))
                    {
                        try
                        {
                            found[$"{type.Name}.{property.Name}"] = new Member { Info = property, Value = property.GetValue(part) };
                        }
                        catch (Exception)
                        {
                            // A getter that can't answer here tells us nothing about "found".
                        }
                    }
                }
            }

            return found;
        }

        /// <summary>Which fields the examination's code writes and what it calls, read from the method
        /// bodies of its worker and, one step further, of the mod's methods it calls.</summary>
        private static void ReportWrites(Report report, Type worker)
        {
            var seen = new HashSet<MethodBase>();
            var queue = new Queue<(MethodBase method, int depth)>(worker.GetMethods(AllDeclared).Select(m => ((MethodBase)m, 0)));
            while (queue.Count > 0)
            {
                (MethodBase method, int depth) = queue.Dequeue();
                if (!seen.Add(method))
                {
                    continue;
                }

                try
                {
                    var writes = new List<string>();
                    var calls = new List<string>();
                    foreach (KeyValuePair<OpCode, object> line in PatchProcessor.ReadMethodBody(method))
                    {
                        if ((line.Key == OpCodes.Stfld || line.Key == OpCodes.Stsfld) && line.Value is FieldInfo field)
                        {
                            writes.Add($"{(field.IsPublic ? "public" : "non-public")} {field.DeclaringType?.FullName}.{field.Name}");
                        }
                        else if (line.Value is MethodBase called)
                        {
                            calls.Add($"{called.DeclaringType?.Name}.{called.Name}");
                            if (depth < 2 && called.DeclaringType?.Assembly == worker.Assembly)
                            {
                                queue.Enqueue((called, depth + 1));
                            }
                        }
                    }

                    report.Say($"examination code {method.DeclaringType?.FullName}.{method.Name}: writes [{string.Join(", ", writes)}], calls [{string.Join(", ", calls)}]");
                }
                catch (Exception)
                {
                    // No body to read.
                }
            }
        }

        /// <summary>Sets on a fresh patient what the examination changed and is publicly settable, and
        /// calls the public parameterless methods named like "found", each alone.</summary>
        private static void TryFoundMembers(Report report, string tag, Pawn patient, HediffDef def, float severity,
            Dictionary<string, Member> before, Dictionary<string, Member> after)
        {
            List<Member> changed = after.Where(m => !before.TryGetValue(m.Key, out Member old) || Show(old.Value) != Show(m.Value.Value))
                .Select(m => m.Value).ToList();
            report.Say($"{tag}: the examination changed: " + (changed.Count == 0 ? "no member of the condition or its comp"
                : string.Join("; ", changed.Select(m => $"{m.Signature} -> {Show(m.Value)}"))));

            var attempts = new List<(string name, Action<object> run, Type owner)>();
            foreach (Member member in changed.Where(m => m.PubliclyWritable))
            {
                attempts.Add(($"set {member.Signature} = {Show(member.Value)}", part =>
                {
                    if (member.Info is FieldInfo field)
                    {
                        field.SetValue(part, member.Value);
                    }
                    else
                    {
                        ((PropertyInfo)member.Info).SetValue(part, member.Value);
                    }
                }, member.Info.DeclaringType));
            }

            Hediff sample = Give(patient, def, severity);
            foreach (object part in OwnParts(sample))
            {
                foreach (Type type in OwnTypes(part))
                {
                    report.Say($"{tag}: public members of {type.FullName}: " + string.Join("; ", type
                        .GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .Select(m => $"{m.MemberType} {m}")));
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                        .Where(m => !m.IsSpecialName && m.GetParameters().Length == 0
                            && new[] { "Found", "Discover", "Reveal", "Examin", "Detect", "Identif" }.Any(word => m.Name.Contains(word))))
                    {
                        attempts.Add(($"call public {method} on {type.FullName}", target => method.Invoke(target, null), type));
                    }
                }
            }

            patient.health.RemoveHediff(sample);
            if (attempts.Count == 0)
            {
                report.Say($"{tag}: ANSWER nothing public to set or call: the examination's changes are not publicly settable, and no public method is named for it");
            }

            foreach ((string name, Action<object> run, Type owner) in attempts)
            {
                Hediff fresh = Give(patient, def, severity);
                report.Try($"{tag}: fresh patient, {name}", () =>
                {
                    run(OwnParts(fresh).First(owner.IsInstanceOfType));
                    return $"ANSWER Visible {fresh.Visible}, label \"{fresh.LabelCap}\"";
                });
                ReportRemovals(report, $"{tag} after {name}", patient, def);
                patient.health.RemoveHediff(fresh);
            }
        }

        private static Hediff Give(Pawn pawn, HediffDef def, float severity)
        {
            Hediff hediff = HediffMaker.MakeHediff(def, pawn);
            pawn.health.AddHediff(hediff);
            hediff.Severity = severity;
            return hediff;
        }

        /// <summary>Visibility, stage and every field the condition's own classes hold. Reading only.</summary>
        private static string State(Hediff hediff)
        {
            var parts = new List<string>
            {
                $"class {hediff.GetType().FullName}",
                $"Visible {hediff.Visible}",
                $"visible field {AccessTools.Field(typeof(Hediff), "visible")?.GetValue(hediff)}",
                $"severity {hediff.Severity}",
                $"stage {hediff.CurStage?.label} (becomeVisible {hediff.CurStage?.becomeVisible})",
                $"label \"{hediff.LabelCap}\"",
            };
            for (Type type = hediff.GetType(); type != null && type != typeof(HediffWithComps) && type != typeof(Hediff); type = type.BaseType)
            {
                parts.AddRange(type.GetFields(AllDeclared).Where(f => !f.IsStatic).Select(f => $"{f.Name}={Show(f.GetValue(hediff))}"));
            }

            return string.Join(", ", parts);
        }

        private static void ReportMembers(Report report, Type type)
        {
            const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            for (; type != null && type != typeof(HediffWithComps) && type != typeof(Hediff); type = type.BaseType)
            {
                report.Say($"public members declared by {type.FullName} (base {type.BaseType?.FullName}): "
                    + string.Join("; ", type.GetMembers(Public).Select(m => $"{m.MemberType} {m}")));
            }
        }

        /// <summary>What the Health tab's operations list would be asked, for every recipe that removes the condition.</summary>
        private static void ReportRemovals(Report report, string when, Pawn patient, HediffDef condition)
        {
            List<RecipeDef> removals = DefDatabase<RecipeDef>.AllDefsListForReading.Where(r => r.removesHediff == condition).ToList();
            if (removals.Count == 0)
            {
                report.Say($"{when}: no recipe removes {condition.defName}");
            }

            foreach (RecipeDef recipe in removals)
            {
                report.Try($"{when}: {recipe.defName}", () =>
                    $"in the patient's operations {patient.def.AllRecipes.Contains(recipe)}, AvailableNow {recipe.AvailableNow}, "
                    + $"AvailableOnNow {Show(recipe.Worker.AvailableOnNow(patient, null))}, parts {recipe.Worker.GetPartsToApplyOn(patient, recipe).Count()}, "
                    + $"targetsBodyPart {recipe.targetsBodyPart}");
            }
        }

        // ====================================================================================
        // P2: an illness Realistic Diseases & Exposure hides (Def names and reflection only)
        // ====================================================================================

        [When("probe P2 shows an illness Realistic Diseases and Exposure hides and then examines it", TimeoutSeconds = 600)]
        public async Task P2(PickleContext ctx)
        {
            var report = new Report("P2");
            Pawn doctor = null, shown = null, control = null;
            Hediff shownHediff = null, controlHediff = null;
            await OnMain(LogCapture.Start);
            try
            {
                await OnMain(() =>
                {
                    doctor = Named(ctx, "Ada");
                    shown = Named(ctx, "Ted");
                    control = Named(ctx, "Bram");
                    doctor.skills.GetSkill(SkillDefOf.Medicine).Level = 20;

                    foreach (string defName in new[] { "Flu", "RDE_Pneumonia", "Plague", "Malaria", "LungRot" })
                    {
                        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                        if (def == null)
                        {
                            continue;
                        }

                        Hediff tried = Give(shown, def, 0.5f);
                        report.Say($"{defName} at 0.5: Visible {tried.Visible}");
                        if (!tried.Visible)
                        {
                            shownHediff = tried;
                            controlHediff = Give(control, def, 0.5f);
                            break;
                        }

                        shown.health.RemoveHediff(tried);
                    }

                    ctx.Require(shownHediff != null, "none of the tried illnesses is hidden; is Realistic Diseases & Exposure active with its hiding on?");
                    AskRde(report, "before SetVisible", shown, shownHediff);
                    shownHediff.SetVisible();
                    report.Say($"after SetVisible on {shownHediff.def.defName}: {State(shownHediff)}; ANSWER SetVisible {(shownHediff.Visible ? "shows it" : "does NOT show it")}");
                    AskRde(report, "after SetVisible", shown, shownHediff);
                    report.Say($"control, never shown: {State(controlHediff)}");
                    AskRde(report, "control", control, controlHediff);
                });

                await Examine(ctx, report, "patient shown with SetVisible", doctor, shown, shownHediff);
                await Examine(ctx, report, "control patient", doctor, control, controlHediff);
            }
            finally
            {
                List<LogLine> logged = await OnMain(LogCapture.Stop);
                await OnMain(() =>
                {
                    report.Logged(logged);
                    report.Attach(ctx, "probe-P2");
                });
            }
        }

        /// <summary>Offers the examination as a player sees it (right-click), takes it, and runs the
        /// job. Falls back to the mod's operation when no order is offered.</summary>
        private static async Task Examine(PickleContext ctx, Report report, string what, Pawn doctor, Pawn patient, Hediff hediff)
        {
            bool ordered = false;
            await OnMain(() =>
            {
                Move(patient, 120, 101);
                Move(doctor, 118, 101);
                RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("RDE_HeadToToeAssessment");
                if (recipe != null)
                {
                    report.Try($"{what}: operation RDE_HeadToToeAssessment", () =>
                        $"in the patient's operations {patient.def.AllRecipes.Contains(recipe)}, AvailableNow {recipe.AvailableNow}, AvailableOnNow {Show(recipe.Worker.AvailableOnNow(patient, null))}");
                }

                List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { doctor }, patient.DrawPos, out _);
                report.Say($"{what}: right-click options: " + string.Join("; ", options.Select(o => $"\"{o.Label}\"{(o.Disabled ? " (greyed)" : string.Empty)} from {OwnerOf(o)}")));
                FloatMenuOption theirs = options.FirstOrDefault(o => !o.Disabled && OwnerOf(o).IndexOf("RealisticDiseases", StringComparison.OrdinalIgnoreCase) >= 0
                    && o.Label.IndexOf("vital", StringComparison.OrdinalIgnoreCase) < 0);
                if (theirs != null)
                {
                    report.Say($"{what}: taking \"{theirs.Label}\"");
                    theirs.action();
                    ordered = true;
                    report.Say($"{what}: doctor's job now {Job(doctor)}");
                }
            });

            if (ordered)
            {
                int ran = await Ticks(ctx, 12000, () => doctor.CurJobDef?.defName.StartsWith("RDE_", StringComparison.Ordinal) != true);
                await OnMain(() => report.Say($"{what}: the job ended after {ran} ticks (12000 means it did not end): doctor's job {Job(doctor)}"));
            }
            else
            {
                await OnMain(() =>
                {
                    report.Say($"{what}: no examination order to take; applying the operation RDE_HeadToToeAssessment directly");
                    report.Try($"{what}: operation applied", () =>
                    {
                        RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("RDE_HeadToToeAssessment");
                        recipe.Worker.ApplyOnPawn(patient, null, doctor, new List<Thing>(), null);
                        return "done";
                    });
                });
            }

            await OnMain(() =>
            {
                report.Say($"{what}: AFTER the examination: {State(hediff)}; still on the patient {patient.health.hediffSet.hediffs.Contains(hediff)}");
                AskRde(report, $"{what} after the examination", patient, hediff);
            });
        }

        private static string OwnerOf(FloatMenuOption option) => option.action?.Method.DeclaringType?.FullName ?? "?";

        /// <summary>Calls the mod's own yes/no questions about a pawn or condition, found by name.</summary>
        private static void AskRde(Report report, string when, Pawn pawn, Hediff hediff)
        {
            var names = new HashSet<string> { "IsDiagnosed", "IsDiagnosable", "HasUndiagnosed", "IsHidden", "AnyHidden", "AssessmentAvailable", "AssessmentCanBeBooked" };
            foreach (Type type in GenTypes.AllTypes.Where(t => t.Namespace?.StartsWith("RealisticDiseasesExposure", StringComparison.Ordinal) == true))
            {
                foreach (MethodInfo method in type.GetMethods(AllDeclared).Where(m => m.IsStatic && !m.ContainsGenericParameters
                    && names.Contains(m.Name.StartsWith("get_", StringComparison.Ordinal) ? m.Name.Substring(4) : m.Name)))
                {
                    var args = method.GetParameters().Select(p =>
                        p.ParameterType.IsInstanceOfType(hediff) ? hediff
                        : p.ParameterType.IsInstanceOfType(pawn) ? (object)pawn
                        : p.ParameterType == typeof(HediffDef) ? hediff.def
                        : null).ToArray();
                    if (args.All(a => a != null))
                    {
                        report.Try($"{when}: {type.Name}.{method.Name}", () => method.Invoke(null, args));
                    }
                }
            }
        }
    }
}
