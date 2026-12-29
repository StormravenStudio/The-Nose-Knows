using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// After loading, the game erases the training of every skill an animal can't be assigned. That includes
    /// Sniffing for a kind taken off the dogs list, so what was learned of it is carried over (FR-029). The
    /// wish to be taught stays cleared, so that nobody trains an animal that is not on the list.
    /// <para>The game also loads training by position. Where Sniffing has moved since the save, each animal gets
    /// its own values back here.</para>
    /// </summary>
    internal static class Patch_TrainingPostLoad_KeepSniffing
    {
        public static void Apply(Harmony harmony)
        {
            var target = AccessTools.Method(typeof(BackCompatibility),
                nameof(BackCompatibility.PawnTrainingTrackerPostLoadInit));
            if (target == null)
            {
                Log.Warning("[The Nose Knows] BackCompatibility.PawnTrainingTrackerPostLoadInit was not found. "
                    + "Animals taken off the dogs list may forget Sniffing when a game is loaded.");
                return;
            }

            harmony.Patch(target,
                prefix: new HarmonyMethod(typeof(Patch_TrainingPostLoad_KeepSniffing), nameof(Prefix)),
                postfix: new HarmonyMethod(typeof(Patch_TrainingPostLoad_KeepSniffing), nameof(Postfix)));
        }

        private struct Before
        {
            /// <summary>What the save holds at the position Sniffing has now.</summary>
            public SniffingValues here;

            /// <summary>What it holds at the position Sniffing had, when that has changed; else null.</summary>
            public SniffingValues old;
        }

        // Arguments by position, so that renaming them in a game update does no harm.
        private static void Prefix(DefMap<TrainableDef, bool> __1, DefMap<TrainableDef, int> __2,
            DefMap<TrainableDef, bool> __3, out Before __state)
        {
            __state = default;
            TrainableDef skill = ActiveLists.Sniffing;
            if (skill == null)
            {
                return;
            }

            // A table that is missing from the save is null here, and holds nothing to keep.
            __state.here = TrainingTables.Read(__1, __2, __3, skill.index);
            int saved = Current.Game?.GetComponent<SniffTracker>()?.SavedSniffingIndex ?? -1;
            if (TrainingRules.Moved(saved, skill.index))
            {
                __state.old = TrainingTables.Read(__1, __2, __3, saved);
            }
        }

        private static void Postfix(Pawn_TrainingTracker __0, DefMap<TrainableDef, bool> __1,
            DefMap<TrainableDef, int> __2, DefMap<TrainableDef, bool> __3, Before __state)
        {
            TrainableDef skill = ActiveLists.Sniffing;
            if (skill == null)
            {
                return;
            }

            if (__state.old != null)
            {
                Restore(__0.pawn, skill, __1, __2, __3, __state.old);
                return;
            }

            if (__state.here.steps > 0)
            {
                __2[skill] = __state.here.steps;
            }

            if (__state.here.learned)
            {
                __3[skill] = true;
            }
        }

        /// <summary>Puts the animal's own Sniffing where the skill is now, and takes it from the skill that is
        /// now where it was.</summary>
        private static void Restore(Pawn pawn, TrainableDef skill, DefMap<TrainableDef, bool> wanted,
            DefMap<TrainableDef, int> steps, DefMap<TrainableDef, bool> learned, SniffingValues atOldPosition)
        {
            SniffTracker tracker = Current.Game.GetComponent<SniffTracker>();
            int saved = tracker.SavedSniffingIndex;
            // Kept by id when there was something to keep. An animal that was missed then still has its values
            // at the old position, unless that is past the end of the list now.
            SniffingValues own = tracker.SavedSniffing(pawn) ?? atOldPosition;

            // Whatever is here now came from another skill's position, so all three are written.
            steps[skill] = own.steps;
            learned[skill] = own.learned;
            wanted[skill] = own.wanted && ActiveLists.Dogs.Contains(pawn.def);

            if (TrainingRules.OldSlotInUse(saved, skill.index, DefDatabase<TrainableDef>.DefCount)
                && TrainingRules.HoldsOurs(steps[saved], learned[saved], wanted[saved],
                    own.steps, own.learned, own.wanted))
            {
                steps[saved] = 0;
                learned[saved] = false;
                wanted[saved] = false;
            }
        }
    }
}
