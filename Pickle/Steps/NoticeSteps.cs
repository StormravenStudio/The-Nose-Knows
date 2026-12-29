using System;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The steps for a dog's chances and cooldown, and for walking past with the game's own scans
    /// (test-steps.md, "Phase 8b").
    /// </summary>
    [PickleSteps]
    public class NoticeSteps
    {
        private const int StayTicks = 100000;

        /// <summary>The tracker whose dice a scenario has replaced, and its own.</summary>
        private static SniffTracker rigged;
        private static Func<Pawn, float> ownDice;

        [AfterScenario]
        public Task PutBackTheDice(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (rigged != null)
                {
                    rigged.dice = ownDice;
                    rigged = null;
                    ownDice = null;
                }
            });
        }

        [When("without resting the dogs, a scan runs where every roll succeeds")]
        public Task ScanAllSucceed(PickleContext ctx)
        {
            return OnMain(() => SniffTracker.Instance.Scan(RequireMap(ctx), dog => 0f));
        }

        [When("without resting the dogs, a scan runs where every roll fails")]
        public Task ScanAllFail(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TrainingSteps.RequireCanLose(ctx);
                SniffTracker.Instance.Scan(RequireMap(ctx), dog => SniffSteps.LosingRoll);
            });
        }

        [Given("the game's own rolls succeed for {string} only")]
        public Task OwnRollsSucceedFor(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                Pawn winner = Get(ctx, name);
                TrainingSteps.RequireCanLose(ctx, winner);
                SniffTracker tracker = SniffTracker.Instance;
                if (rigged != tracker)
                {
                    rigged = tracker;
                    ownDice = tracker.dice;
                }

                tracker.dice = dog => dog == winner ? 0f : SniffSteps.LosingRoll;
            });
        }

        [Given("a door stands in the wall at \\({int}, {int}\\)")]
        public Task DoorInWall(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = Cell(ctx, x, z);
                Thing wall = cell.GetThingList(map).FirstOrDefault(t => t.def == ThingDefOf.Wall);
                ctx.Require(wall != null, $"there is no wall at ({x}, {z})");
                wall.Destroy(DestroyMode.Vanish);

                var door = (Building_Door)ThingMaker.MakeThing(ThingDefOf.Door, ThingDefOf.WoodLog);
                door.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(door, cell, map, WipeMode.Vanish);
                door.SetForbidden(false, false);
                map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
                ctx.Require(!door.IsForbidden(Faction.OfPlayer) && !door.HoldOpen, "the door is forbidden or held open");

                bool room = GenAdj.CardinalDirections.Select(d => cell + d)
                    .Where(c => c.InBounds(map))
                    .Select(c => c.GetRoom(map))
                    .Any(r => r != null && !r.IsDoorway && !r.PsychologicallyOutdoors && r.Cells.All(c => c.Roofed(map)));
                ctx.Require(room, $"behind the door at ({x}, {z}) there is no roofed room of its own");
            });
        }

        /// <summary>A wait long enough to outlast the scenario. The pawn stays awake.</summary>
        [Given("{string} is told to stay put")]
        public Task StayPut(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.Spawned && pawn.jobs != null, $"{name} cannot be told anything");
                Job job = JobMaker.MakeJob(JobDefOf.Wait);
                job.expiryInterval = StayTicks;
                job.playerForced = true;
                pawn.jobs.StartJob(job, JobCondition.InterruptForced);
                ctx.Require(pawn.CurJobDef == JobDefOf.Wait && RestUtility.Awake(pawn), $"{name} does not stay put");
            });
        }

        [When("{string} goes on foot to \\({int}, {int}\\) and straight back to \\({int}, {int}\\), within {int} ticks",
            TimeoutSeconds = 600)]
        public Task WalkThereAndBack(PickleContext ctx, string name, int x, int z, int backX, int backZ, int limit)
        {
            return Walk(ctx, name, limit, new IntVec2(x, z), new IntVec2(backX, backZ));
        }

        [When("{string} goes on foot to \\({int}, {int}\\), within {int} ticks", TimeoutSeconds = 600)]
        public Task WalkThere(PickleContext ctx, string name, int x, int z, int limit)
        {
            return Walk(ctx, name, limit, new IntVec2(x, z));
        }

        /// <summary>
        /// Runs the game tick by tick while the pawn walks to one cell after the other. It must have been in
        /// the first cell's room long enough for a scan to see it.
        /// </summary>
        private static async Task Walk(PickleContext ctx, string name, int limit, params IntVec2[] stops)
        {
            const int TicksPerChunk = 100;
            IntVec3[] cells = await OnMain(() =>
            {
                RequireMap(ctx);
                IntVec3[] found = stops.Select(s => Cell(ctx, s.x, s.z)).ToArray();
                GoTo(ctx, name, found[0]);
                return found;
            });

            int ran = 0;
            int next = 0;
            int inRoom = 0;
            while (!await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Pawn pawn = Get(ctx, name);
                for (int i = 0; i < TicksPerChunk && ran < limit && next < cells.Length; i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                    if (pawn.Spawned && pawn.GetRoom() == cells[0].GetRoom(map))
                    {
                        inRoom++;
                    }

                    if (pawn.Position == cells[next] && ++next < cells.Length)
                    {
                        GoTo(ctx, name, cells[next]);
                    }
                }

                return ran >= limit || next >= cells.Length;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Assert(next >= cells.Length, $"after {ran} ticks {name} is at {pawn.Position}, on the way to "
                    + $"{cells[Math.Min(next, cells.Length - 1)]}, doing {pawn.CurJobDef?.defName ?? "nothing"}");
                ctx.Require(inRoom >= SniffRules.ScanIntervalTicks,
                    $"{name} was only {inRoom} ticks in the room of {cells[0]}, too short to count");
            });
        }

        private static void GoTo(PickleContext ctx, string name, IntVec3 cell)
        {
            Pawn pawn = Get(ctx, name);
            ctx.Require(pawn.Spawned && !pawn.Downed, $"{name} cannot walk");
            ctx.Require(pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly), $"{name} cannot reach {cell}");
            Job job = JobMaker.MakeJob(JobDefOf.Goto, cell);
            job.playerForced = true;
            job.locomotionUrgency = LocomotionUrgency.Jog;
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            ctx.Require(pawn.CurJobDef == JobDefOf.Goto, $"{name} does not set off to {cell}");
        }
    }
}
