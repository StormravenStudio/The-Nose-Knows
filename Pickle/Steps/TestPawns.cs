using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static TheNoseKnows.Steps.Harness;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The pawns of the running test game by the names the feature files use. Main thread only.
    /// </summary>
    internal static class TestPawns
    {
        private static readonly ConditionalWeakTable<Game, Dictionary<string, Pawn>> Known =
            new ConditionalWeakTable<Game, Dictionary<string, Pawn>>();

        /// <summary>A pawn spawned by a scenario, or one of the master map's.</summary>
        public static Pawn Get(PickleContext ctx, string name)
        {
            RequireMap(ctx);
            Dictionary<string, Pawn> known = Known.GetValue(Current.Game, _ => new Dictionary<string, Pawn>());
            if (known.TryGetValue(name, out Pawn pawn))
            {
                return pawn;
            }

            TestPawn master = MasterMap.Pawns.FirstOrDefault(p => p.Name == name);
            List<Pawn> found = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive
                .Where(p => master != null && master.Unnamed
                    ? p.kindDef.defName == master.Kind && (p.Name == null || p.Name.Numerical)
                    : p.Name?.ToStringShort == name)
                .ToList();
            ctx.Require(found.Count == 1, $"{found.Count} pawns are called \"{name}\"");
            known[name] = found[0];
            return found[0];
        }

        public static void Remember(string name, Pawn pawn)
        {
            Known.GetValue(Current.Game, _ => new Dictionary<string, Pawn>())[name] = pawn;
        }

        public static IntVec3 Cell(PickleContext ctx, int x, int z)
        {
            var cell = new IntVec3(x, 0, z);
            ctx.Require(cell.InBounds(RequireMap(ctx)), $"({x}, {z}) is off the map");
            return cell;
        }

        public static Faction Outsiders(PickleContext ctx, bool hostile)
        {
            Faction faction = Find.FactionManager.AllFactionsVisible.FirstOrDefault(f =>
                !f.IsPlayer && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer) == hostile);
            ctx.Require(faction != null, $"there is no {(hostile ? "hostile" : "friendly or neutral")} faction");
            return faction;
        }

        /// <summary>Generates a named pawn, puts it on the map and remembers it.</summary>
        public static Pawn Spawn(PickleContext ctx, PawnGenerationRequest request, string name, int x, int z)
        {
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            if (pawn.RaceProps.Humanlike)
            {
                pawn.Name = new NameTriple(name, name, "Test");
            }
            else
            {
                pawn.Name = new NameSingle(name);
            }

            GenSpawn.Spawn(pawn, Cell(ctx, x, z), RequireMap(ctx));
            Remember(name, pawn);
            return pawn;
        }

        /// <summary>An adult human, or a grown animal, of the given kind.</summary>
        public static PawnGenerationRequest Grown(PawnKindDef kind, Faction faction)
        {
            float age = kind.RaceProps.Humanlike ? MasterMap.ColonistAge : MasterMap.GrownAnimalAge;
            return new PawnGenerationRequest(kind, faction,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                fixedBiologicalAge: age,
                fixedChronologicalAge: age,
                developmentalStages: DevelopmentalStage.Adult);
        }
    }
}
