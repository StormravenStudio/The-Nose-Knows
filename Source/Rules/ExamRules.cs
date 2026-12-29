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

        /// <summary>The chance of success for a doctor's Medical level.</summary>
        public static float Chance(int medicalLevel) =>
            Math.Min(HighestChance, Math.Max(LowestChance, LowestChance + ChancePerLevel * medicalLevel));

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
