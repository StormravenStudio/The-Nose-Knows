using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// After loading, the game erases the training of every skill an animal can't be assigned. That includes
    /// Sniffing for a kind taken off the dogs list, so what was learned of it is carried over (FR-029). The
    /// wish to be taught stays cleared, so that nobody trains an animal that is not on the list.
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

        // Arguments by position, so that renaming them in a game update does no harm.
        private static void Prefix(DefMap<TrainableDef, int> __2, DefMap<TrainableDef, bool> __3,
            out ValueTuple<int, bool> __state)
        {
            TrainableDef skill = ActiveLists.Sniffing;
            // A table that is missing from the save is null here, and holds nothing to keep.
            __state = skill == null
                ? default
                : (__2 == null ? 0 : __2[skill], __3 != null && __3[skill]);
        }

        private static void Postfix(DefMap<TrainableDef, int> __2, DefMap<TrainableDef, bool> __3,
            ValueTuple<int, bool> __state)
        {
            TrainableDef skill = ActiveLists.Sniffing;
            if (skill == null)
            {
                return;
            }

            if (__state.Item1 > 0)
            {
                __2[skill] = __state.Item1;
            }

            if (__state.Item2)
            {
                __3[skill] = true;
            }
        }
    }
}
