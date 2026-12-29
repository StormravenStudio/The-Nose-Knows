namespace TheNoseKnows
{
    /// <summary>When a dog can notice, and how likely it is. Plain values only.</summary>
    internal static class SniffRules
    {
        public const int ScanIntervalTicks = 250;

        /// <summary>8 in-game hours.</summary>
        public const int UntrainedAverageTicks = 20000;

        /// <summary>2 in-game hours.</summary>
        public const int TrainedAverageTicks = 5000;

        public const int ReachTiles = 5;

        /// <summary>The chance that one look of one dog at one condition notices it.</summary>
        public static float NoticeChance(bool trained) =>
            (float)ScanIntervalTicks / (trained ? TrainedAverageTicks : UntrainedAverageTicks);

        public static bool InReach(int squaredDistance, bool sameRoom, bool bothOutdoors) =>
            squaredDistance <= ReachTiles * ReachTiles && (sameRoom || bothOutdoors);

        public static bool CanSniff(bool onList, bool grown, bool ofColony, bool spawned, bool awake, bool downed) =>
            onList && grown && ofColony && spawned && awake && !downed;
    }
}
