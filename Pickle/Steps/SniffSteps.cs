using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps of User Story 1: options, pawns, scans and alert letters.</summary>
    [PickleSteps]
    public class SniffSteps
    {
        internal const float LosingRoll = 0.999f;

        /// <summary>The player's own settings and pause option while a scenario has changed them.</summary>
        private static NoseSettings ownSettings;
        private static AutomaticPauseMode? ownPauseMode;

        /// <summary>True while a scenario runs on its own settings, not the player's.</summary>
        internal static bool OptionsSwapped => ownSettings != null;

        [AfterScenario]
        public Task PutBackAfterwards(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (ownSettings != null)
                {
                    TheNoseKnowsMod.Settings = ownSettings;
                    ownSettings = null;
                    ActiveLists.Rebuild();
                }

                if (ownPauseMode.HasValue)
                {
                    Prefs.AutomaticPauseMode = ownPauseMode.Value;
                    ownPauseMode = null;
                }

                if (Current.ProgramState == ProgramState.Playing)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                }
            });
        }

        // ====================================================================================
        // Setup
        // ====================================================================================

        /// <summary>Swaps in fresh settings in memory. The settings file is never written.</summary>
        [Given("the mod's options are at their starting values")]
        public Task StartingOptions(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ownSettings = ownSettings ?? TheNoseKnowsMod.Settings;
                TheNoseKnowsMod.Settings = new NoseSettings();
                ActiveLists.Rebuild();
            });
        }

        [Given("the condition {string} is switched {word} for the dogs")]
        public Task SwitchCondition(PickleContext ctx, string defName, string state)
        {
            return OnMain(() =>
            {
                ctx.Require(state == "on" || state == "off", $"\"{state}\" is neither on nor off");
                ctx.Require(ownSettings != null, "run 'the mod's options are at their starting values' first");
                Condition(ctx, defName);
                ActiveLists.SetCondition(defName, state == "on");
            });
        }

        [Given("the pawn {string} stands at \\({int}, {int}\\)")]
        public Task StandsAt(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.Spawned, $"{name} is not on the map");
                pawn.jobs?.StopAll();
                pawn.Position = Cell(ctx, x, z);
                pawn.Notify_Teleported();
                pawn.jobs?.StopAll();
            });
        }

        [Given("{string} has the condition {string}")]
        public Task HasCondition(PickleContext ctx, string name, string defName)
        {
            return OnMain(() => { GiveCondition(ctx, name, defName); });
        }

        [Given("{string} has the condition {string} at severity {float}")]
        public Task HasConditionAt(PickleContext ctx, string name, string defName, float severity)
        {
            return OnMain(() => { GiveCondition(ctx, name, defName).Severity = severity; });
        }

        [Then("the health tab of {string} shows {string}")]
        public Task HealthTabShows(PickleContext ctx, string name, string defName)
        {
            return OnMain(() => CheckVisible(ctx, name, defName, true));
        }

        [Then("the health tab of {string} does not show {string}")]
        public Task HealthTabHides(PickleContext ctx, string name, string defName)
        {
            return OnMain(() => CheckVisible(ctx, name, defName, false));
        }

        // ====================================================================================
        // Scans
        // ====================================================================================

        /// <summary>One scan with rested dogs: no cooldown and no earlier chance holds anybody back.</summary>
        internal static void ScanRested(Map map, Func<Pawn, float> roll)
        {
            SniffTracker tracker = SniffTracker.Instance;
            tracker.RestDogs();
            tracker.Scan(map, roll);
        }

        [When("the dogs sniff once and every roll succeeds")]
        public Task SniffAll(PickleContext ctx)
        {
            return OnMain(() => ScanRested(RequireMap(ctx), dog => 0f));
        }

        [When("the dogs sniff once and only the roll of {string} succeeds")]
        public Task SniffOne(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn winner = Get(ctx, name);
                TrainingSteps.RequireCanLose(ctx, winner);
                ScanRested(RequireMap(ctx), dog => dog == winner ? 0f : LosingRoll);
            });
        }

        [When("the game runs until the number of dog alert letters is {int}, for at most {int} ticks", TimeoutSeconds = 900)]
        public async Task RunUntilLetters(PickleContext ctx, int count, int limit)
        {
            const int TicksPerChunk = 250;
            int ran = 0;
            while (!await OnMain(() =>
            {
                RequireMap(ctx);
                for (int i = 0; i < TicksPerChunk && ran < limit && AlertLetters().Count() < count; i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= limit || AlertLetters().Count() >= count;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() => ctx.Assert(AlertLetters().Count() == count,
                $"after {ran} ticks there are {AlertLetters().Count()} dog alert letters, not {count}"));
        }

        [When("the dogs sniff {int} times and every roll succeeds", TimeoutSeconds = 600)]
        public async Task SniffTimes(PickleContext ctx, int times)
        {
            const int ScansPerChunk = 200;
            int left = times;
            while (!await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                for (int i = 0; i < ScansPerChunk && left > 0; i++, left--)
                {
                    ScanRested(map, dog => 0f);
                }

                return left <= 0;
            }))
            {
                await ctx.WaitFrames(1);
            }
        }

        // ====================================================================================
        // Conditions over time
        // ====================================================================================

        [When("{string} is cured of {string}")]
        public Task Cured(PickleContext ctx, string name, string defName)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                HediffDef def = Condition(ctx, defName);
                List<Hediff> found = pawn.health.hediffSet.hediffs.Where(h => h.def == def).ToList();
                ctx.Require(found.Count > 0, $"{name} does not have {defName}");
                foreach (Hediff hediff in found)
                {
                    pawn.health.RemoveHediff(hediff);
                }

                ctx.Require(pawn.health.hediffSet.GetFirstHediffOfDef(def) == null, $"{name} still has {defName}");
            });
        }

        [Given("{string} has the condition {string} on the {string}")]
        public Task HasConditionOn(PickleContext ctx, string name, string defName, string partLabel)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                HediffDef def = Condition(ctx, defName);
                BodyPartRecord part = pawn.health.hediffSet.GetNotMissingParts()
                    .FirstOrDefault(p => p.Label == partLabel);
                ctx.Require(part != null, $"{name} has no \"{partLabel}\"");
                if (!pawn.health.hediffSet.hediffs.Any(h => h.def == def && h.Part == part))
                {
                    pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn, part), part);
                }

                ctx.Require(pawn.health.hediffSet.hediffs.Any(h => h.def == def && h.Part == part),
                    $"{name} did not get {defName} on the {partLabel}");
            });
        }

        // ====================================================================================
        // Letters and the game
        // ====================================================================================

        [Then("the number of dog alert letters is {int}")]
        public Task LetterCount(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                List<Letter> letters = AlertLetters().ToList();
                ctx.Assert(letters.Count == count, $"there are {letters.Count} dog alert letters, not {count}: "
                    + string.Join(" | ", letters.Select(Text)));
            });
        }

        /// <summary>The exact title and text of contracts/player-facing.md.</summary>
        [Then("the dog alert letter for {string} names the dog {string}")]
        public Task LetterNames(PickleContext ctx, string patientName, string dogName)
        {
            return OnMain(() =>
            {
                Pawn patient = Get(ctx, patientName);
                string shown = patient.LabelShort;
                // As the game writes it: translating capitalizes what follows a colon, and a letter's text
                // starts with a capital.
                string title = $"Dog alert: {shown.CapitalizeFirst()}";
                string text = ($"{Get(ctx, dogName).LabelShort} is alerting to an unknown health condition on {shown}."
                    + $"\n\nA doctor can examine {shown} to find out what it is.").CapitalizeFirst();
                List<Letter> letters = LettersFor(patient).ToList();
                ctx.Assert(letters.Any(l => Label(l) == title && Text(l) == text),
                    $"no dog alert letter for {patientName} reads \"{title}\" / \"{text}\"; there are: "
                    + string.Join(" | ", letters.Select(l => Label(l) + " / " + Text(l))));
            });
        }

        /// <summary>Looks through every letter and message the game has kept.</summary>
        [Then("no letter or message gives away the condition {string}")]
        public Task NothingGivenAway(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                HediffDef def = Condition(ctx, defName);
                var secrets = new List<string> { Regex.Escape(def.label) };
                if (!def.description.NullOrEmpty())
                {
                    secrets.Add(Regex.Escape(def.description));
                }

                if (def.modContentPack != null)
                {
                    // Whole words: the base game's mod is called "Core".
                    secrets.Add("\\b" + Regex.Escape(def.modContentPack.Name) + "\\b");
                }

                var texts = new List<string>();
                foreach (IArchivable item in Find.Archive.ArchivablesListForReading)
                {
                    texts.Add(item.ArchivedLabel?.StripTags());
                    texts.Add(item.ArchivedTooltip?.StripTags());
                }

                foreach (Letter letter in Find.LetterStack.LettersListForReading)
                {
                    texts.Add(Label(letter));
                    texts.Add(Text(letter));
                }

                foreach (string secret in secrets)
                {
                    string telling = texts.FirstOrDefault(t => t != null && Regex.IsMatch(t, secret, RegexOptions.IgnoreCase));
                    ctx.Assert(telling == null, $"\"{telling}\" gives away {defName} (matches {secret})");
                }
            });
        }

        [Given("the game's pause on letters is set to {string}")]
        public Task PauseOnLetters(PickleContext ctx, string mode)
        {
            return OnMain(() =>
            {
                ctx.Require(Enum.TryParse(mode, out AutomaticPauseMode wanted), $"there is no pause setting \"{mode}\"");
                ownPauseMode = ownPauseMode ?? Prefs.AutomaticPauseMode;
                Prefs.AutomaticPauseMode = wanted;
            });
        }

        [Given("the game is running at normal speed")]
        public Task NormalSpeed(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                ctx.Require(Find.TickManager.CurTimeSpeed == TimeSpeed.Normal, "the game would not run at normal speed");
            });
        }

        [Then("the game is still running")]
        public Task StillRunning(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Find.TickManager.CurTimeSpeed != TimeSpeed.Paused, "the game is paused"));
        }

        [Then("the game is paused")]
        public Task IsPaused(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Find.TickManager.CurTimeSpeed == TimeSpeed.Paused, "the game is running"));
        }

        /// <summary>The jump the letter's "jump to location" makes.</summary>
        [When("I follow the dog alert letter for {string}")]
        public async Task FollowLetter(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Letter letter = LettersFor(Get(ctx, name)).FirstOrDefault();
                ctx.Require(letter != null, $"there is no dog alert letter for {name}");
                CameraJumper.TryJumpAndSelect(letter.lookTargets.TryGetPrimaryTarget());
            });
            await CameraAtRest(ctx);
        }

        /// <summary>
        /// Waits until the camera has stopped moving, wherever that is. It may not have started yet in the
        /// first frames after a jump, so standing still only counts after a second. Gives up after a few
        /// seconds; the check that follows then says where the camera is.
        /// </summary>
        private static async Task CameraAtRest(PickleContext ctx)
        {
            const double LeastSeconds = 1;
            const double StillSeconds = 0.25;
            const double MostSeconds = 5;
            const int LeastStillFrames = 5;

            Stopwatch clock = Stopwatch.StartNew();
            Vector3 rest = await OnMain(() => Find.Camera.transform.position);
            double stillSince = 0;
            int stillFrames = 0;
            while (clock.Elapsed.TotalSeconds < MostSeconds)
            {
                await ctx.WaitFrames(1);
                Vector3 now = await OnMain(() => Find.Camera.transform.position);
                double seconds = clock.Elapsed.TotalSeconds;

                // Compared with where it came to rest, not with the last frame, so that a slow glide counts.
                if (Vector3.Distance(now, rest) > 0.001f)
                {
                    rest = now;
                    stillSince = seconds;
                    stillFrames = 0;
                }
                else if (++stillFrames >= LeastStillFrames && seconds >= LeastSeconds
                    && seconds - stillSince >= StillSeconds)
                {
                    return;
                }
            }
        }

        [Then("the camera is on {string}")]
        public Task CameraOn(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                IntVec3 at = Find.CameraDriver.MapPosition;
                IntVec3 pawn = Get(ctx, name).Position;
                ctx.Assert(at.DistanceTo(pawn) <= 1.5f, $"the camera is at {at}, {name} is at {pawn}");
            });
        }

        // ====================================================================================
        // Pawns a scenario brings in
        // ====================================================================================

        [Given("a slave {string} stands at \\({int}, {int}\\)")]
        public Task Slave(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                WorkTypeDef doctor = DefDatabase<WorkTypeDef>.GetNamed("Doctor");
                Pawn pawn = null;
                for (int i = 0; i < 100 && (pawn == null || pawn.WorkTypeIsDisabled(doctor)); i++)
                {
                    pawn?.Destroy();
                    pawn = Spawn(ctx, Grown(PawnKindDefOf.Colonist, Outsiders(ctx, false)), name, x, z);
                    pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Slave);
                }

                ctx.Require(pawn.IsSlaveOfColony, $"{name} did not become a slave of the colony");
                ctx.Require(!pawn.WorkTypeIsDisabled(doctor), $"no slave able to do doctor work for {name}");
            });
        }

        [Given("a visitor {string} stands at \\({int}, {int}\\)")]
        public Task Visitor(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => { Spawn(ctx, Grown(PawnKindDefOf.Colonist, Outsiders(ctx, false)), name, x, z); });
        }

        [Given("a raider {string} stands at \\({int}, {int}\\)")]
        public Task Raider(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => { Spawn(ctx, Grown(PawnKindDefOf.Colonist, Outsiders(ctx, true)), name, x, z); });
        }

        [Given("a child colonist {string} stands at \\({int}, {int}\\)")]
        public Task Child(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => Young(ctx, name, x, z, 8f, DevelopmentalStage.Child));
        }

        [Given("a baby colonist {string} lies at \\({int}, {int}\\)")]
        public Task Baby(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => Young(ctx, name, x, z, 0.5f, DevelopmentalStage.Baby));
        }

        [Given("a colony mechanoid {string} stands at \\({int}, {int}\\)")]
        public Task Mechanoid(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed("Mech_Lifter");
                Pawn pawn = Spawn(ctx, new PawnGenerationRequest(kind, Faction.OfPlayer, forceGenerateNewPawn: true), name, x, z);
                ctx.Require(pawn.RaceProps.IsMechanoid, $"{name} is no mechanoid");
            });
        }

        [Given("a colony ghoul {string} stands at \\({int}, {int}\\)")]
        public Task Ghoul(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamed("Ghoul");
                Pawn pawn = Spawn(ctx, Grown(kind, Faction.OfPlayer), name, x, z);
                ctx.Require(pawn.IsMutant, $"{name} is no ghoul");
            });
        }

        /// <summary>A colonist who belongs elsewhere. Not tied to a real quest.</summary>
        [Given("a temporary colonist {string} joins on a quest at \\({int}, {int}\\)")]
        public Task Lodger(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn pawn = Spawn(ctx, Grown(PawnKindDefOf.Colonist, Outsiders(ctx, false)), name, x, z);
                pawn.SetFaction(Faction.OfPlayer);
                ctx.Require(pawn.IsColonist, $"{name} did not become a colonist");
            });
        }

        [When("the temporary colonist {string} leaves")]
        public Task LodgerLeaves(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.SetFaction(Outsiders(ctx, false));
                ctx.Require(pawn.Spawned && !pawn.IsColonist, $"{name} did not stop being a colonist on the map");
            });
        }

        [Given("a wild {string} called {string} stands at \\({int}, {int}\\)")]
        public Task Wild(PickleContext ctx, string kind, string name, int x, int z)
        {
            return OnMain(() => { Spawn(ctx, Grown(Kind(ctx, kind), null), name, x, z); });
        }

        [Given("an outsider's {string} called {string} stands at \\({int}, {int}\\)")]
        public Task OutsidersAnimal(PickleContext ctx, string kind, string name, int x, int z)
        {
            return OnMain(() => { Spawn(ctx, Grown(Kind(ctx, kind), Outsiders(ctx, false)), name, x, z); });
        }

        /// <summary>Grown, untrained colony huskies on free cells close to the pawn, in its room.</summary>
        [Given("{int} more dogs stand around {string}")]
        public Task MoreDogs(PickleContext ctx, int count, string name)
        {
            return OnMain(() =>
            {
                Pawn middle = Get(ctx, name);
                Map map = RequireMap(ctx);
                Room room = middle.GetRoom();
                List<IntVec3> cells = GenRadial.RadialCellsAround(middle.Position, 3f, false)
                    .Where(c => c.InBounds(map) && c.Standable(map) && c.GetRoom(map) == room && c.GetFirstPawn(map) == null)
                    .Take(count)
                    .ToList();
                ctx.Require(cells.Count == count, $"there is no room for {count} dogs around {name}");
                for (int i = 0; i < count; i++)
                {
                    Spawn(ctx, Grown(Kind(ctx, "Husky"), Faction.OfPlayer), $"Extra{i + 1}", cells[i].x, cells[i].z);
                }
            });
        }

        // ====================================================================================
        // What happens to pawns
        // ====================================================================================

        [When("{string} is taken prisoner by the colony")]
        public Task TakenPrisoner(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
                ctx.Require(pawn.IsPrisonerOfColony, $"{name} did not become a prisoner of the colony");
            });
        }

        [When("{string} joins the colony")]
        public Task Joins(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.SetFaction(Faction.OfPlayer);
                ctx.Require(pawn.Faction == Faction.OfPlayer, $"{name} did not join the colony");
            });
        }

        /// <summary>A prisoner goes free; an animal passes to another faction. Both stay on the map.</summary>
        [When("{string} is released from the colony")]
        public Task Released(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                if (pawn.IsPrisonerOfColony)
                {
                    pawn.guest.SetGuestStatus(null);
                }
                else
                {
                    pawn.SetFaction(Outsiders(ctx, false));
                }

                ctx.Require(pawn.Spawned && !pawn.IsPrisonerOfColony && pawn.Faction != Faction.OfPlayer,
                    $"{name} was not released");
            });
        }

        [When("{string} dies")]
        public Task Dies(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.Kill(null);
                ctx.Require(pawn.Dead, $"{name} did not die");
            });
        }

        [When("{string} grows up")]
        public Task GrowsUp(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                float years = pawn.RaceProps.lifeStageAges.Last().minAge;
                pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear) + GenDate.TicksPerDay;
                ctx.Require(pawn.ageTracker.CurLifeStageIndex == pawn.RaceProps.lifeStageAges.Count - 1,
                    $"{name} did not grow up");
            });
        }

        [When("{string} falls asleep")]
        public Task FallsAsleep(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Job job = JobMaker.MakeJob(JobDefOf.LayDown, pawn.Position);
                job.forceSleep = true;
                pawn.jobs.StartJob(job, JobCondition.InterruptForced);
                ctx.Require(pawn.jobs.curDriver != null, $"{name} did not lie down");
                pawn.jobs.curDriver.asleep = true;
                ctx.Require(!RestUtility.Awake(pawn), $"{name} is still awake");
            });
        }

        [When("{string} wakes up")]
        public Task WakesUp(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.jobs.StopAll();
                ctx.Require(RestUtility.Awake(pawn), $"{name} is still asleep");
            });
        }

        /// <summary>
        /// By anaesthetic, which is on no list. Not worded "is downed": that is one of Pickle's own steps, a
        /// check, and a second definition would make it ambiguous.
        /// </summary>
        [When("{string} is knocked down")]
        public Task KnockedDown(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.health.AddHediff(HediffDefOf.Anesthetic);
                ctx.Require(pawn.Downed, $"{name} did not go down");
            });
        }

        [When("{string} gets back up")]
        public Task GetsUp(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Hediff anaesthetic = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Anesthetic);
                if (anaesthetic != null)
                {
                    pawn.health.RemoveHediff(anaesthetic);
                }

                pawn.jobs?.StopAll();
                ctx.Require(!pawn.Downed && RestUtility.Awake(pawn), $"{name} is not up and awake");
            });
        }

        [When("{string} is picked up by {string}")]
        public Task PickedUp(PickleContext ctx, string name, string carrierName)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Pawn carrier = Get(ctx, carrierName);
                // The overload with a count takes the thing off the map; the one without leaves it spawned.
                int carried = carrier.carryTracker.TryStartCarry(pawn, 1, reserve: false);
                ctx.Require(carried == 1 && !pawn.Spawned && carrier.carryTracker.CarriedThing == pawn,
                    $"{carrierName} did not pick up {name}");
            });
        }

        [When("{string} is put down")]
        public Task PutDown(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                var carrying = pawn.ParentHolder as Pawn_CarryTracker;
                ctx.Require(carrying != null, $"nobody is carrying {name}");
                carrying.TryDropCarriedThing(carrying.pawn.Position, ThingPlaceMode.Near, out Thing _);
                ctx.Require(pawn.Spawned, $"{name} was not put down");
            });
        }

        [When("{string} and {string} leave the map as a caravan")]
        public Task LeaveAsCaravan(PickleContext ctx, string first, string second)
        {
            return OnMain(() =>
            {
                PlanetTile tile = RequireMap(ctx).Tile;
                var pawns = new List<Pawn> { Get(ctx, first), Get(ctx, second) };
                foreach (Pawn pawn in pawns)
                {
                    pawn.jobs?.StopAll();
                    pawn.DeSpawn();
                }

                CaravanMaker.MakeCaravan(pawns, Faction.OfPlayer, tile, addToWorldPawnsIfNotAlready: true);
                ctx.Require(pawns.All(p => p.GetCaravan() != null), "the two did not form a caravan");
            });
        }

        [When("{string} and {string} come back from the caravan")]
        public Task ComeBack(PickleContext ctx, string first, string second)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                var pawns = new List<Pawn> { Get(ctx, first), Get(ctx, second) };
                Caravan caravan = pawns[0].GetCaravan();
                ctx.Require(caravan != null, $"{first} is not in a caravan");
                foreach (Pawn pawn in pawns)
                {
                    caravan.RemovePawn(pawn);
                    if (Find.WorldPawns.Contains(pawn))
                    {
                        Find.WorldPawns.RemovePawn(pawn);
                    }

                    GenSpawn.Spawn(pawn, map.Center, map);
                }

                if (!caravan.Destroyed)
                {
                    caravan.Destroy();
                }
            });
        }

        // ====================================================================================
        // Shared
        // ====================================================================================

        private static void Young(PickleContext ctx, string name, int x, int z, float age, DevelopmentalStage stage)
        {
            var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                fixedBiologicalAge: age,
                fixedChronologicalAge: age,
                // A baby is downed by nature; the generator refuses one otherwise.
                allowDowned: stage == DevelopmentalStage.Baby,
                developmentalStages: stage);
            Pawn pawn = Spawn(ctx, request, name, x, z);
            ctx.Require(pawn.IsColonist && pawn.DevelopmentalStage == stage, $"{name} is not a {stage} of the colony");
        }

        private static PawnKindDef Kind(PickleContext ctx, string defName)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            ctx.Require(kind != null, $"there is no pawn kind \"{defName}\"");
            return kind;
        }

        private static HediffDef Condition(PickleContext ctx, string defName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no condition \"{defName}\"");
            return def;
        }

        /// <summary>The condition of that kind the pawn has, added if it has none.</summary>
        private static Hediff GiveCondition(PickleContext ctx, string name, string defName)
        {
            Pawn pawn = Get(ctx, name);
            HediffDef def = Condition(ctx, defName);
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(hediff);
                ctx.Require(pawn.health.hediffSet.hediffs.Contains(hediff), $"{name} did not get {defName}");
            }

            return hediff;
        }

        private static void CheckVisible(PickleContext ctx, string name, string defName, bool wanted)
        {
            Hediff hediff = Get(ctx, name).health.hediffSet.GetFirstHediffOfDef(Condition(ctx, defName));
            ctx.Assert(hediff != null, $"{name} does not have {defName}");
            ctx.Assert(hediff.Visible == wanted, $"{defName} on {name} is {(hediff.Visible ? "shown" : "hidden")}");
        }

        private static IEnumerable<Letter> AlertLetters() =>
            Find.Archive.ArchivablesListForReading.OfType<Letter>().Where(l => l.def == NoseDefOf.TNK_DogAlert);

        private static IEnumerable<Letter> LettersFor(Pawn patient) =>
            AlertLetters().Where(l => l.lookTargets != null && l.lookTargets.TryGetPrimaryTarget().Thing == patient);

        private static string Label(Letter letter) => letter.Label.RawText.StripTags();

        private static string Text(Letter letter) => (letter as ChoiceLetter)?.Text.RawText.StripTags();
    }
}
