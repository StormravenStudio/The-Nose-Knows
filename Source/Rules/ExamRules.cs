using System;

namespace TheNoseKnows
{
    /// <summary>The examination's odds, length and cooldown. Plain values only.</summary>
    internal static class ExamRules
    {
        public const int TicksPerHour = 2500;
        public const int LengthTicks = TicksPerHour;

        public const int DefaultCooldownHours = 12;
        public const int MinCooldownHours = 0;
        public const int MaxCooldownHours = 120;

        private const float LowestChance = 0.20f;
        private const float ChancePerLevel = 0.0375f;
        private const float HighestChance = 0.95f;

        /// <summary>The share of the chance left on oneself, the same as the game's own self-tending.</summary>
        private const float SelfFactor = 0.7f;

        /// <summary>The chance of success for a doctor's Medical level.</summary>
        /// <param name="self">Whether the doctor is the patient.</param>
        public static float Chance(int medicalLevel, bool self = false) =>
            Math.Min(HighestChance, Math.Max(LowestChance, LowestChance + ChancePerLevel * medicalLevel))
            * (self ? SelfFactor : 1f);

        /// <summary>Whether a doctor may take up an examination from the patient's list of operations. A doctor's
        /// own entry waits while somebody else could do it.</summary>
        /// <param name="self">Whether the doctor is the patient.</param>
        /// <param name="otherCould">Whether somebody else could do it.</param>
        public static bool GoesFromList(bool suspended, int ticksLeft, bool self, bool otherCould) =>
            !suspended && ticksLeft <= 0 && (!self || !otherCould);

        /// <summary>Ticks until the patient can be examined again; 0 when allowed.</summary>
        /// <param name="lastExamined">When the last examination ended; negative for never.</param>
        public static int TicksLeft(int lastExamined, int now, int cooldownHours)
        {
            if (lastExamined < 0)
            {
                return 0;
            }

            return Math.Max(0, lastExamined + cooldownHours * TicksPerHour - now);
        }
    }
}
