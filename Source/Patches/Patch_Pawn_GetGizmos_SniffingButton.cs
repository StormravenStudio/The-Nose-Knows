using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace TheNoseKnows
{
    /// <summary>Adds the Sniffing button to the button bar of the colony's dogs.</summary>
    internal static class Patch_Pawn_GetGizmos_SniffingButton
    {
        public static void Apply(Harmony harmony)
        {
            var target = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
            if (target == null)
            {
                Log.Warning("[The Nose Knows] Pawn.GetGizmos was not found. Dogs will have no Sniffing button.");
                return;
            }

            harmony.Patch(target,
                postfix: new HarmonyMethod(typeof(Patch_Pawn_GetGizmos_SniffingButton), nameof(Postfix)));
        }

        // Passes the game's buttons through and puts ours after them.
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo gizmo in __result)
            {
                yield return gizmo;
            }

            Gizmo button = ButtonFor(__instance);
            if (button != null)
            {
                yield return button;
            }
        }

        private static Gizmo ButtonFor(Pawn pawn)
        {
            try
            {
                if (!SniffTracker.HasButton(pawn))
                {
                    return null;
                }

                int level = SniffingLevel.Of(pawn);
                return new Command_Sniffing(level, SniffTracker.Instance.CooldownLeft(pawn, level));
            }
            catch (Exception e)
            {
                Log.ErrorOnce($"[The Nose Knows] The Sniffing button could not be made: {e}", 0x544E4B01);
                return null;
            }
        }
    }
}
