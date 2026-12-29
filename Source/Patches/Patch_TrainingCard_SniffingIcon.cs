using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Draws the Sniffing icon on the skill's own row of the Training tab. The game draws no skill icons there,
    /// and none at all for special skills.
    /// </summary>
    internal static class Patch_TrainingCard_SniffingIcon
    {
        private const float Size = 16f;

        /// <summary>The last frame the icon was drawn in, for the tests.</summary>
        public static int DrawnInFrame { get; private set; } = -1;

        public static void Apply(Harmony harmony)
        {
            var target = AccessTools.Method(typeof(TrainingCardUtility), "TryDrawTrainableRow");
            if (target == null)
            {
                Log.Warning("[The Nose Knows] TrainingCardUtility.TryDrawTrainableRow was not found. The Training tab "
                    + "will show Sniffing without its icon.");
                return;
            }

            harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_TrainingCard_SniffingIcon), nameof(Prefix)),
                postfix: new HarmonyMethod(typeof(Patch_TrainingCard_SniffingIcon), nameof(Postfix)));
        }

        // Arguments by position, so that renaming them in a game update does no harm.
        private static void Prefix(Listing __0, out float __state)
        {
            __state = __0.CurHeight;
        }

        private static void Postfix(Listing __0, TrainableDef __2, float __state)
        {
            // No height taken means the row is not shown for this animal.
            if (__2 == null || __2 != ActiveLists.Sniffing || __0.CurHeight <= __state)
            {
                return;
            }

            try
            {
                // The game's row ends in a 50 wide column: 17 free beside the checkbox, then "n / 7". Drawing in
                // that gap moves nothing and is clear of the label however long it is.
                var icon = new Rect(__0.ColumnWidth - 50f + 0.5f, __state + (__0.CurHeight - __state - Size) / 2f,
                    Size, Size);
                GUI.DrawTexture(icon, __2.Icon);
                if (Event.current.type == EventType.Repaint)
                {
                    DrawnInFrame = Time.frameCount;
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce($"[The Nose Knows] The Sniffing icon could not be drawn: {e}", 0x544E4B01);
            }
        }
    }
}
