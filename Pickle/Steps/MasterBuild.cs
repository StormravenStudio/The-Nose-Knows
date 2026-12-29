using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static TheNoseKnows.Steps.Harness;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// Builds the master test map from <see cref="MasterMap"/>, and the checks shared by the build, the
    /// trial load and every scenario's load. The same approach as the studio's other mods: the game's
    /// quick test path with a fixed seed, run directly on the main thread (not as a long event, which
    /// would never start with Pickle's fast mode).
    /// </summary>
    internal static class MasterBuild
    {
        private const double MenuTimeoutSeconds = 120;
        private const double GenerationTimeoutSeconds = 270;
        private const double ControlTimeoutSeconds = 30;
        private const int PawnTries = 1000;

        private static volatile string generationError;
        private static bool wildlifeOff;

        private static CellRect AreaRect => CellRect.FromLimits(
            new IntVec3(MasterMap.AreaMinX, 0, MasterMap.AreaMinZ), new IntVec3(MasterMap.AreaMaxX, 0, MasterMap.AreaMaxZ));

        private static IntVec3 BedCell => new IntVec3(MasterMap.BedX, 0, MasterMap.BedZ);

        private static CellRect Inside(TestRoom room) =>
            CellRect.FromLimits(new IntVec3(room.MinX, 0, room.MinZ), new IntVec3(room.MaxX, 0, room.MaxZ));

        /// <summary>The inside of a room and the walls around it.</summary>
        private static CellRect Outline(TestRoom room) => Inside(room).ExpandedBy(1);

        /// <summary>Every wall cell once, though two rooms share a wall.</summary>
        private static HashSet<IntVec3> WallCells()
        {
            var cells = new HashSet<IntVec3>();
            foreach (TestRoom room in MasterMap.Rooms)
            {
                CellRect inside = Inside(room);
                cells.UnionWith(Outline(room).Cells.Where(c => !inside.Contains(c)));
            }

            return cells;
        }

        private static HashSet<IntVec3> RoofedCells()
        {
            var cells = new HashSet<IntVec3>();
            foreach (TestRoom room in MasterMap.Rooms)
            {
                cells.UnionWith(Outline(room).Cells);
            }

            return cells;
        }

        public static async Task BuildMap(PickleContext ctx)
        {
            if (await OnMain(() => Current.ProgramState != ProgramState.Entry || Current.Game != null))
            {
                await OnMain(() => GenScene.GoToMainMenu());
            }

            bool atMenu = await PollUntil(ctx, () =>
                Current.ProgramState == ProgramState.Entry && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting,
                MenuTimeoutSeconds);
            ctx.Require(atMenu, "building the master: the game did not get back to the main menu in time: " + await OnMain(DescribeGameState));

            generationError = null;
            await OnMain(SetUpTestGame);

            bool playing = await PollUntil(ctx, () =>
                generationError != null
                || (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null && !LongEventHandler.AnyEventNowOrWaiting),
                GenerationTimeoutSeconds, framesBetween: 10);
            ctx.Require(generationError == null, "building the master: setting up the test game failed: " + generationError);
            ctx.Require(playing, "building the master: the test game did not start in time: " + await OnMain(DescribeGameState));

            await ctx.WaitFrames(10);
            await OnMain(() =>
            {
                ctx.Require(Find.World.info.seedString == MasterMap.WorldSeedString,
                    $"building the master: the world has seed \"{Find.World.info.seedString}\", not \"{MasterMap.WorldSeedString}\"");
            });
            await QuietWhenInControl(ctx);

            // Let the drop pods land first, so nothing arrives after the map has been shaped.
            await RunUntilColonistsLanded(ctx);

            await OnMain(() => ShapeTheMap(ctx));
            await ctx.WaitFrames(5);
            await QuietWhenInControl(ctx);
            await OnMain(() =>
            {
                List<string> problems = CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "building the master: the built map does not match the definition:\n" + string.Join("\n", problems.Take(40)));
            });
        }

        /// <summary>All in one frame, so the game never sees a colony without colonists.</summary>
        private static void ShapeTheMap(PickleContext ctx)
        {
            Map map = Find.CurrentMap;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                p.Destroy(DestroyMode.Vanish);
            }

            // Twice: removing the first lot can leave filth or dropped contents behind.
            Clear(map, AreaRect);
            Clear(map, AreaRect);

            foreach (IntVec3 cell in WallCells())
            {
                Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall, cell, map, WipeMode.Vanish);
            }

            foreach (IntVec3 cell in RoofedCells())
            {
                map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
            }

            var bed = (Building_Bed)ThingMaker.MakeThing(ThingDefOf.Bed, ThingDefOf.WoodLog);
            bed.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(bed, BedCell, map, Rot4.North, WipeMode.Vanish);
            map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
            bed.ForPrisoners = true;

            foreach (TestPawn wanted in MasterMap.Pawns)
            {
                Pawn pawn = Generate(ctx, wanted);
                GenSpawn.Spawn(pawn, new IntVec3(wanted.X, 0, wanted.Z), map, WipeMode.Vanish);
                if (wanted.Role == TestRole.Prisoner)
                {
                    pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
                }
                else if (!wanted.IsAnimal)
                {
                    pawn.workSettings.EnableAndInitialize();
                }
            }

            StripGear(map);
            Find.ResearchManager.ResetAllProgress();
            map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        }

        /// <summary>
        /// Some mods give a weapon a second biocoding comp. Both comps read the same node of a save,
        /// so the game logs "the same load ID twice" when such a weapon is loaded, and no test save
        /// holding one loads cleanly. World pawns lose all their gear (no test looks at it); anywhere
        /// else only the doubly biocodable items go.
        /// </summary>
        private static void StripGear(Map map)
        {
            foreach (Pawn pawn in Find.WorldPawns.AllPawnsAliveOrDead.ToList())
            {
                pawn.equipment?.DestroyAllEquipment();
                pawn.apparel?.DestroyAll();
                pawn.inventory?.innerContainer.ClearAndDestroyContents();
            }

            var things = new List<Thing>(map.listerThings.AllThings);
            foreach (Pawn pawn in map.mapPawns.AllPawns)
            {
                things.AddRange(pawn.equipment?.AllEquipmentListForReading ?? new List<ThingWithComps>());
                things.AddRange(pawn.apparel?.WornApparel.Cast<Thing>() ?? Enumerable.Empty<Thing>());
                things.AddRange(pawn.inventory?.innerContainer.ToList() ?? new List<Thing>());
            }

            foreach (Thing thing in things)
            {
                if (!thing.Destroyed && thing is ThingWithComps withComps && withComps.AllComps.OfType<CompBiocodable>().Count() > 1)
                {
                    thing.Destroy(DestroyMode.Vanish);
                }
            }
        }

        /// <summary>A pawn of the definition, without any health condition.</summary>
        private static Pawn Generate(PickleContext ctx, TestPawn wanted)
        {
            PawnKindDef kind = wanted.IsAnimal ? DefDatabase<PawnKindDef>.GetNamed(wanted.Kind) : PawnKindDefOf.Colonist;
            Faction faction = Faction.OfPlayer;
            if (wanted.Role == TestRole.Prisoner)
            {
                faction = Find.FactionManager.AllFactionsVisible.FirstOrDefault(f =>
                    !f.IsPlayer && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer));
                ctx.Require(faction != null, "building the master: the world has no friendly faction for the prisoner");
            }

            float age = wanted.IsAnimal
                ? (wanted.Role == TestRole.YoungAnimal ? MasterMap.YoungAnimalAge : MasterMap.GrownAnimalAge)
                : MasterMap.ColonistAge;
            // Never Newborn with another stage: the generator logs that as an error.
            DevelopmentalStage stages = wanted.Role == TestRole.YoungAnimal
                ? DevelopmentalStage.Baby | DevelopmentalStage.Child
                : DevelopmentalStage.Adult;

            for (int i = 0; i < PawnTries; i++)
            {
                var request = new PawnGenerationRequest(kind, faction,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    mustBeCapableOfViolence: !wanted.IsAnimal,
                    fixedBiologicalAge: age,
                    fixedChronologicalAge: age,
                    fixedGender: wanted.Female ? Gender.Female : Gender.Male,
                    developmentalStages: stages,
                    forcedXenotype: !wanted.IsAnimal && ModsConfig.BiotechActive ? XenotypeDefOf.Baseliner : null);
                Pawn pawn = PawnGenerator.GeneratePawn(request);
                if (pawn.health.hediffSet.hediffs.Count == 0 && FitsRole(pawn, wanted.Role))
                {
                    if (wanted.Unnamed)
                    {
                        pawn.Name = null;
                    }
                    else if (wanted.IsAnimal)
                    {
                        pawn.Name = new NameSingle(wanted.Name);
                    }
                    else
                    {
                        pawn.Name = new NameTriple(wanted.Name, wanted.Name, wanted.LastName);
                    }

                    return pawn;
                }

                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
            }

            ctx.Require(false, $"building the master: no suitable pawn for {wanted.Name} in {PawnTries} tries");
            return null;
        }

        private static bool FitsRole(Pawn pawn, TestRole role)
        {
            if (pawn.health.Downed || pawn.health.hediffSet.hediffs.Any(h => h.def.isBad))
            {
                return false;
            }

            switch (role)
            {
                case TestRole.Colonist:
                    return pawn.skills.skills.All(s => !s.TotallyDisabled)
                        && !DefDatabase<WorkTypeDef>.AllDefsListForReading.Any(pawn.WorkTypeIsDisabled);
                case TestRole.ColonistWithoutDoctorWork:
                    return pawn.WorkTypeIsDisabled(DefDatabase<WorkTypeDef>.GetNamed("Doctor"));
                case TestRole.GrownAnimal:
                    return pawn.ageTracker.CurLifeStage == pawn.RaceProps.lifeStageAges.Last().def;
                case TestRole.YoungAnimal:
                    return pawn.ageTracker.CurLifeStage != pawn.RaceProps.lifeStageAges.Last().def;
                default:
                    return true;
            }
        }

        private static async Task RunUntilColonistsLanded(PickleContext ctx)
        {
            const int MaxTicks = 5000;
            const int StableTicks = 250;
            int ran = 0;
            int lastCount = -1;
            int stableFor = 0;
            while (!await OnMain(() =>
            {
                Map map = Find.CurrentMap;
                for (int i = 0; i < 60 && ran < MaxTicks; i++)
                {
                    int count = map.mapPawns.FreeColonistsSpawnedCount;
                    bool arriving = map.listerThings.AllThings.Any(IsArrivalVehicle);
                    stableFor = count > 0 && !arriving && count == lastCount ? stableFor + 1 : 0;
                    if (stableFor >= StableTicks)
                    {
                        return true;
                    }

                    lastCount = count;
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= MaxTicks;
            }))
            {
                await ctx.WaitFrames(1);
            }
        }

        private static bool IsArrivalVehicle(Thing t)
        {
            string cls = t.def.thingClass?.Name ?? string.Empty;
            return t is Skyfaller || cls.Contains("DropPod") || cls.Contains("ActiveTransporter");
        }

        private static void SetUpTestGame()
        {
            try
            {
                Rand.PushState(MasterMap.WorldSeed);
                try
                {
                    SetupForQuickTestPlayWithSeed(MasterMap.WorldSeedString);
                    Find.GameInitData.mapSize = MasterMap.MapSize;
                    Find.GameInitData.startingSeason = Season.Summer;
                    PlanetTile tile = FindTestTile();
                    if (tile.Valid)
                    {
                        Find.GameInitData.startingTile = tile;
                    }
                }
                finally
                {
                    Rand.PopState();
                }

                PageUtility.InitGameStart();
            }
            catch (Exception ex)
            {
                generationError = ex.ToString();
                Log.Error($"{LogPrefix}setting up the test game failed: {ex}");
            }
        }

        /// <summary>RimWorld 1.7's Root_Play.SetupForQuickTestPlay with a fixed world seed.</summary>
        private static void SetupForQuickTestPlayWithSeed(string seedString)
        {
            Current.ProgramState = ProgramState.Entry;
            Game.ClearCaches();
            Current.Game = new Game();
            Current.Game.InitData = new GameInitData();
            Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
            Find.Scenario.PreConfigure();
            Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
            Current.Game.World = WorldGenerator.GenerateWorld(0.3f, seedString,
                (OverallRainfall)3, (OverallTemperature)3, (OverallPopulation)3, (LandmarkDensity)3, null, 0f);
            Find.GameInitData.ChooseRandomStartingTile();
            Find.GameInitData.mapSize = 250;
            Find.Scenario.PostIdeoChosen();
        }

        private static PlanetTile FindTestTile()
        {
            WorldGrid grid = Find.WorldGrid;
            PlanetLayer surface = grid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                Tile info = grid[tile];
                if (info.PrimaryBiome == BiomeDefOf.TemperateForest
                    && info.hilliness == Hilliness.Flat
                    && TileFinder.IsValidTileForNewSettlement(tile))
                {
                    return tile;
                }
            }

            return PlanetTile.Invalid;
        }

        /// <summary>Clears a rectangle to bare, unroofed, unfogged soil.</summary>
        private static void Clear(Map map, CellRect rect)
        {
            foreach (IntVec3 c in rect)
            {
                foreach (Thing t in c.GetThingList(map).ToList())
                {
                    if (t.Destroyed || !t.Spawned)
                    {
                        continue;
                    }

                    if (t.def.destroyable)
                    {
                        t.Destroy(DestroyMode.Vanish);
                    }
                    else
                    {
                        t.DeSpawn(DestroyMode.Vanish);
                    }
                }

                map.zoneManager.ZoneAt(c)?.RemoveCell(c);
                map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
                map.roofGrid.SetRoof(c, null);
                map.fogGrid.Unfog(c);
            }
        }

        /// <summary>
        /// Waits until the player has control, then pauses, stops incidents and wildlife, and closes
        /// dialogs. After a load the screen fades in, and until it has, the game silently ignores a
        /// pause request. The fade is queued as a long event of its own and doesn't count as fading
        /// while that event waits, so both have to be over.
        /// </summary>
        public static async Task QuietWhenInControl(PickleContext ctx)
        {
            bool quieted = await PollUntil(ctx, () =>
            {
                if (LongEventHandler.AnyEventNowOrWaiting || Current.ProgramState != ProgramState.Playing
                    || Find.CurrentMap == null || !Current.Game.PlayerHasControl)
                {
                    return false;
                }

                // In the same main-thread callback, so nothing can take control away in between.
                QuietTheGame();
                return true;
            }, ControlTimeoutSeconds, framesBetween: 2);
            if (!quieted)
            {
                ctx.Require(false, $"the game could not be paused: the player did not get control within {ControlTimeoutSeconds} seconds: "
                    + await OnMain(DescribeGameState));
            }
        }

        private static void QuietTheGame()
        {
            TurnOffWildlife();
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();
            CloseDialogs();
        }

        /// <summary>
        /// The test area must hold only what the scenarios put there, but tests run thousands of
        /// ticks: switch off the game's wild plant and animal spawners for the test session.
        /// </summary>
        private static void TurnOffWildlife()
        {
            if (wildlifeOff)
            {
                return;
            }

            var plants = AccessTools.Method(typeof(WildPlantSpawner), nameof(WildPlantSpawner.WildPlantSpawnerTick));
            var animals = AccessTools.Method(typeof(WildAnimalSpawner), nameof(WildAnimalSpawner.WildAnimalSpawnerTick));
            if (plants == null || animals == null)
            {
                throw new InvalidOperationException("the game's wild plant or animal spawner was not found");
            }

            var harmony = new Harmony("thenoseknows.pickle-steps.wildlife");
            var skip = new HarmonyMethod(typeof(MasterBuild), nameof(SkipSpawner));
            harmony.Patch(plants, prefix: skip);
            harmony.Patch(animals, prefix: skip);
            wildlifeOff = true;
        }

        private static bool SkipSpawner() => false;

        /// <summary>Everything the definition promises about the map. Empty means it matches.</summary>
        public static List<string> CheckMap(Map map)
        {
            var problems = new List<string>();
            if (map == null)
            {
                problems.Add("there is no current map");
                return problems;
            }

            if (map.Size.x != MasterMap.MapSize || map.Size.z != MasterMap.MapSize)
            {
                problems.Add($"the map is {map.Size.x} by {map.Size.z}");
                return problems;
            }

            if (!Find.TickManager.Paused)
            {
                problems.Add("the game is not paused");
            }

            CheckPawns(map, problems);
            CheckArea(map, problems);
            CheckRooms(map, problems);

            List<string> researched = DefDatabase<ResearchProjectDef>.AllDefsListForReading
                .Where(r => Find.ResearchManager.GetProgress(r) > 0f)
                .Select(r => r.defName)
                .ToList();
            if (researched.Count > 0)
            {
                problems.Add("research has been done: " + string.Join(", ", researched));
            }

            return problems;
        }

        private static void CheckPawns(Map map, List<string> problems)
        {
            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            foreach (TestPawn expected in MasterMap.Pawns)
            {
                var cell = new IntVec3(expected.X, 0, expected.Z);
                Pawn p = spawned.FirstOrDefault(c => expected.Unnamed
                    ? c.kindDef.defName == expected.Kind && (c.Name == null || c.Name.Numerical)
                    : c.Name?.ToStringShort == expected.Name);
                if (p == null || p.Position != cell)
                {
                    problems.Add($"{expected.Name} is not at ({expected.X}, {expected.Z})");
                    continue;
                }

                bool sideIsRight = expected.Role == TestRole.Prisoner
                    ? p.IsPrisonerOfColony
                    : p.Faction == Faction.OfPlayer && (expected.IsAnimal ? p.RaceProps.Animal : p.IsFreeColonist && !p.Drafted);
                if (!sideIsRight)
                {
                    problems.Add($"{expected.Name} is not the colony's {expected.Role}");
                }

                if (!FitsRole(p, expected.Role))
                {
                    problems.Add($"{expected.Name} is not a healthy {expected.Role}");
                }

                if (expected.IsAnimal && p.training != null && p.training.HasLearned(NoseDefOf.TNK_Sniffing))
                {
                    problems.Add($"{expected.Name} already knows Sniffing");
                }
            }

            if (spawned.Count != MasterMap.Pawns.Length)
            {
                problems.Add($"{spawned.Count} pawns on the map, not {MasterMap.Pawns.Length}");
            }
        }

        private static void CheckArea(Map map, List<string> problems)
        {
            HashSet<IntVec3> walls = WallCells();
            HashSet<IntVec3> roofed = RoofedCells();
            var wrong = new List<string>();
            foreach (IntVec3 c in AreaRect)
            {
                List<Thing> things = c.GetThingList(map);
                if (walls.Contains(c))
                {
                    if (!things.Any(t => t.def == ThingDefOf.Wall && t.Stuff == ThingDefOf.WoodLog))
                    {
                        wrong.Add($"{c}: no wooden wall");
                    }
                }
                else
                {
                    // Motes are passing effects, such as a chat bubble over a colonist, not
                    // things on the map. Filth comes from pawns walking about.
                    Thing extra = things.FirstOrDefault(t => !(t is Pawn) && !(t is Mote) && !(t is Filth)
                        && !(t is Building_Bed && t.Position == BedCell));
                    if (extra != null)
                    {
                        wrong.Add($"{c}: {extra.def.defName}");
                    }
                }

                if (c.GetTerrain(map) != TerrainDefOf.Soil || c.Roofed(map) != roofed.Contains(c) || c.Fogged(map) || map.zoneManager.ZoneAt(c) != null)
                {
                    wrong.Add($"{c}: wrong terrain, roof, fog or zone");
                }
            }

            if (wrong.Count > 0)
            {
                problems.Add($"{wrong.Count} problem(s) in the test area: " + string.Join("; ", wrong.Take(10)));
            }
        }

        private static void CheckRooms(Map map, List<string> problems)
        {
            map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
            var seen = new HashSet<Room>();
            foreach (TestRoom expected in MasterMap.Rooms)
            {
                Room room = new IntVec3(expected.MinX, 0, expected.MinZ).GetRoom(map);
                if (room == null || room.PsychologicallyOutdoors || room.CellCount != Inside(expected).Area || !seen.Add(room))
                {
                    problems.Add($"the {expected.Name} is not a sealed, roofed room of its own");
                }
            }

            var bed = BedCell.GetFirstThing<Building_Bed>(map);
            if (bed == null || !bed.ForPrisoners)
            {
                problems.Add($"there is no prisoner bed at {BedCell}");
            }
        }

        /// <summary>Closes dialogs that block play, leaving the test runner's own windows alone.</summary>
        public static void CloseDialogs()
        {
            foreach (Window w in Find.WindowStack.Windows.ToList())
            {
                if (!(w.GetType().Namespace ?? string.Empty).StartsWith("RimWorks", StringComparison.Ordinal)
                    && (w.layer == WindowLayer.Dialog || w is Dialog_NodeTree || w is Dialog_MessageBox))
                {
                    Find.WindowStack.TryRemove(w, false);
                }
            }
        }

        public static string DescribeGameState()
        {
            return $"program state {Current.ProgramState}, game {(Current.Game == null ? "none" : "exists")}, "
                + $"long event running or waiting {LongEventHandler.AnyEventNowOrWaiting}, screen fading {ScreenFader.IsFading()}";
        }
    }
}
