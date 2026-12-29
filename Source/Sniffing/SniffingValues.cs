using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>One dog's Sniffing, saved by the dog's id, beside the game's own save of it by position.</summary>
    internal sealed class SniffingValues : IExposable
    {
        /// <summary>The dog's <c>thingIDNumber</c>.</summary>
        public int pawnId;

        public int steps;

        public bool learned;

        public bool wanted;

        /// <summary>Whether there is nothing to remember.</summary>
        public bool Empty => steps == 0 && !learned && !wanted;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId");
            Scribe_Values.Look(ref steps, "steps");
            Scribe_Values.Look(ref learned, "learned");
            Scribe_Values.Look(ref wanted, "wanted");
        }
    }

    /// <summary>The game's three tables of training, which it keeps to itself.</summary>
    internal static class TrainingTables
    {
        private static AccessTools.FieldRef<Pawn_TrainingTracker, DefMap<TrainableDef, bool>> wanted;
        private static AccessTools.FieldRef<Pawn_TrainingTracker, DefMap<TrainableDef, int>> steps;
        private static AccessTools.FieldRef<Pawn_TrainingTracker, DefMap<TrainableDef, bool>> learned;

        public static void Prepare()
        {
            wanted = Table<bool>("wantedTrainables");
            steps = Table<int>("steps");
            learned = Table<bool>("learned");
            if (wanted == null || steps == null || learned == null)
            {
                Log.Warning("[The Nose Knows] The game's tables of training were not found. Adding or removing "
                    + "a mod with a training skill may change what dogs know of Sniffing.");
            }
        }

        /// <summary>The pawn's Sniffing as it is now, or null if there is nothing to remember.</summary>
        public static SniffingValues Read(Pawn pawn)
        {
            TrainableDef skill = ActiveLists.Sniffing;
            Pawn_TrainingTracker training = pawn.training;
            if (skill == null || training == null || wanted == null || steps == null || learned == null)
            {
                return null;
            }

            SniffingValues values = Read(wanted(training), steps(training), learned(training), skill.index);
            values.pawnId = pawn.thingIDNumber;
            return values.Empty ? null : values;
        }

        /// <summary>The values at one position of the tables. A table that is missing holds none.</summary>
        public static SniffingValues Read(DefMap<TrainableDef, bool> wantedTable,
            DefMap<TrainableDef, int> stepsTable, DefMap<TrainableDef, bool> learnedTable, int index) =>
            new SniffingValues
            {
                wanted = wantedTable != null && index < wantedTable.Count && wantedTable[index],
                steps = stepsTable != null && index < stepsTable.Count ? stepsTable[index] : 0,
                learned = learnedTable != null && index < learnedTable.Count && learnedTable[index],
            };

        private static AccessTools.FieldRef<Pawn_TrainingTracker, DefMap<TrainableDef, T>> Table<T>(string name)
            where T : new()
        {
            var field = AccessTools.Field(typeof(Pawn_TrainingTracker), name);
            return field == null || field.FieldType != typeof(DefMap<TrainableDef, T>)
                ? null
                : AccessTools.FieldRefAccess<Pawn_TrainingTracker, DefMap<TrainableDef, T>>(field);
        }
    }
}
