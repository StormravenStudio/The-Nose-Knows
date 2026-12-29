using System;

namespace TheNoseKnows
{
    /// <summary>When a dog can notice, how likely it is and how long it then rests. Plain values only.</summary>
    internal static class SniffRules
    {
        /// <summary>Often enough that a short visit to a room is seen.</summary>
        public const int ScanIntervalTicks = 60;

        public const int ReachTiles = 20;

        /// <summary>The same dog gets its next chance with the same patient after 2 in-game hours.</summary>
        public const int RetryTicks = 5000;

        /// <summary>The training steps of Sniffing. A dog's level is the number it has, 0 to this.</summary>
        public const int Levels = 7;

        /// <summary>The untrained chance, in tenths: 30%. Each level adds one tenth.</summary>
        private const int UntrainedChanceTenths = 3;

        /// <summary>16 in-game hours.</summary>
        private const int UntrainedCooldownTicks = 40000;

        /// <summary>2 in-game hours.</summary>
        private const int CooldownTicksPerLevel = 5000;

        /// <summary>The chance that one dog notices something on one patient near it.</summary>
        // Divided from whole numbers, so that the last level comes to exactly 1.
        public static float NoticeChance(int level) => (UntrainedChanceTenths + Within(level)) / 10f;

        /// <param name="roll">The dog's dice, 0 to 1.</param>
        /// <returns>Whether the roll is a hit. At a chance of 1 every roll is one, also a 1.</returns>
        public static bool Notices(float roll, int level)
        {
            float chance = NoticeChance(level);
            return roll < chance || chance >= 1f;
        }

        /// <summary>How long a dog that has noticed something notices nothing more.</summary>
        public static int CooldownTicks(int level) => UntrainedCooldownTicks - Within(level) * CooldownTicksPerLevel;

        /// <param name="lastFound">The tick of the dog's last find, -1 for never.</param>
        /// <param name="level">As the dog is now, so that a level gained or lost counts at once.</param>
        public static int CooldownLeft(int lastFound, int now, int level) =>
            lastFound < 0 ? 0 : Math.Max(0, lastFound + CooldownTicks(level) - now);

        /// <param name="lastRoll">The tick of this dog's last chance with this patient, -1 for never.</param>
        public static bool MayRoll(int lastRoll, int now) => lastRoll < 0 || now - lastRoll >= RetryTicks;

        public static bool InReach(int squaredDistance, bool sameRoom, bool bothOutdoors) =>
            squaredDistance <= ReachTiles * ReachTiles && (sameRoom || bothOutdoors);

        public static bool CanSniff(bool onList, bool grown, bool ofColony, bool spawned, bool awake, bool downed) =>
            onList && grown && ofColony && spawned && awake && !downed;

        private static int Within(int level) => Math.Max(0, Math.Min(level, Levels));
    }
}
