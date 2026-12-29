using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The training steps of Sniffing a dog has now. The game keeps that number to itself, so the way to it
    /// is made once, at startup.
    /// </summary>
    internal static class SniffingLevel
    {
        private static AccessTools.FieldRef<Pawn_TrainingTracker, DefMap<TrainableDef, int>> steps;

        public static void Prepare()
        {
            var field = AccessTools.Field(typeof(Pawn_TrainingTracker), "steps");
            if (field == null || field.FieldType != typeof(DefMap<TrainableDef, int>))
            {
                Log.Warning("[The Nose Knows] The game's count of training steps was not found. A dog counts "
                    + "as fully trained in Sniffing once it has learned it, and as untrained before.");
                return;
            }

            steps = AccessTools.FieldRefAccess<Pawn_TrainingTracker, DefMap<TrainableDef, int>>(field);
        }

        public static int Of(Pawn dog)
        {
            Pawn_TrainingTracker training = dog.training;
            if (training == null)
            {
                return 0;
            }

            if (steps == null)
            {
                return training.HasLearned(ActiveLists.Sniffing) ? SniffRules.Levels : 0;
            }

            return steps(training)[ActiveLists.Sniffing];
        }
    }
}
