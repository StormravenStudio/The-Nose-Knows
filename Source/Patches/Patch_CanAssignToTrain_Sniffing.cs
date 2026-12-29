using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Keeps Sniffing to the animals on the dogs list. Without Odyssey the game ignores the race's list of
    /// special skills and offers ours to every animal; this answers for our skill and no other.
    /// </summary>
    internal static class Patch_CanAssignToTrain_Sniffing
    {
        public static void Apply(Harmony harmony)
        {
            var target = AccessTools.Method(typeof(Pawn_TrainingTracker), nameof(Pawn_TrainingTracker.CanAssignToTrain),
                new[] { typeof(TrainableDef), typeof(bool).MakeByRefType() });
            if (target == null)
            {
                Log.Warning("[The Nose Knows] Pawn_TrainingTracker.CanAssignToTrain was not found. Without Odyssey, "
                    + "Sniffing may be offered for animals that are not on the dogs list.");
                return;
            }

            harmony.Patch(target, postfix: new HarmonyMethod(typeof(Patch_CanAssignToTrain_Sniffing), nameof(Postfix)));
        }

        // Arguments by position, so that renaming them in a game update does no harm.
        private static void Postfix(Pawn_TrainingTracker __instance, TrainableDef __0, ref bool __1,
            ref AcceptanceReport __result)
        {
            if (__0 == null || __0 != ActiveLists.Sniffing || ActiveLists.Dogs.Contains(__instance.pawn.def))
            {
                return;
            }

            __1 = false;
            __result = false;
        }
    }
}
