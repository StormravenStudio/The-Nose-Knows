using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The dog's button: shows whether the dog is on cooldown, and on hover its level, chance and cooldown.
    /// Clicking it does nothing. One is made for each frame it is asked for, so the texts wait until they
    /// are wanted.
    /// </summary>
    [StaticConstructorOnStartup]
    internal sealed class Command_Sniffing : Command
    {
        private static readonly Texture2D Picture = ContentFinder<Texture2D>.Get("TheNoseKnows/Sniffing");

        private static string label;

        private readonly int level;

        private readonly int cooldownLeft;

        public Command_Sniffing(int level, int cooldownLeft)
        {
            this.level = level;
            this.cooldownLeft = cooldownLeft;
            defaultLabel = label ?? (label = "TNK_SniffingLabel".Translate().CapitalizeFirst());
            icon = Picture;
            // Several selected dogs each keep their own button, as each has its own cooldown.
            groupable = false;
            // No reason is given: the game would show it as a message on a click.
            Disabled = cooldownLeft > 0;
        }

        public override string TopRightLabel => cooldownLeft > 0 ? cooldownLeft.ToStringTicksToPeriod() : null;

        public override string Desc
        {
            get
            {
                try
                {
                    string state = cooldownLeft > 0
                        ? "TNK_DogButtonResting".Translate(cooldownLeft.ToStringTicksToPeriod().Named("TIME"))
                        : "TNK_DogButtonReady".Translate();
                    return string.Join("\n",
                        (string)"TNK_DogButtonLevel".Translate(level.Named("LEVEL"), SniffRules.Levels.Named("MAX")),
                        (string)"TNK_DogButtonChance".Translate(
                            SniffRules.NoticeChance(level).ToStringPercent().Named("CHANCE")),
                        (string)"TNK_DogButtonCooldown".Translate(
                            SniffRules.CooldownTicks(level).ToStringTicksToPeriod().Named("TIME")),
                        state,
                        (string)"TNK_DogButtonRetry".Translate());
                }
                catch (Exception e)
                {
                    // Thrown while drawing, it would take the whole button bar with it.
                    Log.ErrorOnce($"[The Nose Knows] The Sniffing button's text failed: {e}", 0x544E4B02);
                    return string.Empty;
                }
            }
        }

        public override bool GroupsWith(Gizmo other) => false;
    }
}
