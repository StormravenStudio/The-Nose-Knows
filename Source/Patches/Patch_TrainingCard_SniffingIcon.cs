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
        // 24 and a margin of 1 around it: the most the 28 high row holds.
        private const float Size = 24f;

        private const float Margin = 1f;

        // Pale, so that the drawing's black lines show on the dark panel.
        private static readonly Color Backing = new Color(0.82f, 0.8f, 0.76f);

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
                // Just after the label, which the game starts at the row's indent. The checkbox is the last 24
                // before the 50 wide count column: a label too long to leave room keeps the row to itself.
                const float box = Size + Margin * 2f;
                float left = __2.indent * 10f + Text.CalcSize(__2.LabelCap).x + 4f;
                if (left + box > __0.ColumnWidth - 74f - 2f)
                {
                    return;
                }

                var backing = new Rect(left, __state + (__0.CurHeight - __state - box) / 2f, box, box);
                Widgets.DrawBoxSolid(backing, Backing);
                GUI.DrawTexture(backing.ContractedBy(Margin), __2.Icon);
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
