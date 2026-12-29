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

        /// <summary>12 in-game hours.</summary>
        private const int UntrainedCooldownTicks = 30000;

        /// <summary>4 in-game hours.</summary>
        private const int TrainedCooldownTicks = 10000;

        /// <summary>The chance that one dog notices something on one patient near it.</summary>
        public static float NoticeChance(bool trained) => trained ? 0.75f : 0.25f;

        /// <summary>How long a dog that has noticed something notices nothing more.</summary>
        public static int CooldownTicks(bool trained) => trained ? TrainedCooldownTicks : UntrainedCooldownTicks;

        /// <param name="lastFound">The tick of the dog's last find, -1 for never.</param>
        /// <param name="trained">As the dog is now, so that learning the skill counts at once.</param>
        public static int CooldownLeft(int lastFound, int now, bool trained) =>
            lastFound < 0 ? 0 : Math.Max(0, lastFound + CooldownTicks(trained) - now);

        /// <param name="lastRoll">The tick of this dog's last chance with this patient, -1 for never.</param>
        public static bool MayRoll(int lastRoll, int now) => lastRoll < 0 || now - lastRoll >= RetryTicks;

        public static bool InReach(int squaredDistance, bool sameRoom, bool bothOutdoors) =>
            squaredDistance <= ReachTiles * ReachTiles && (sameRoom || bothOutdoors);

        public static bool CanSniff(bool onList, bool grown, bool ofColony, bool spawned, bool awake, bool downed) =>
            onList && grown && ofColony && spawned && awake && !downed;
    }
}
