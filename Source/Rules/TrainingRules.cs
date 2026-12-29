namespace TheNoseKnows
{
    /// <summary>
    /// What to do with a dog's saved training when Sniffing has moved in the list of skills. The game saves
    /// training by position only, so a mod with a skill of its own that comes or goes moves ours. Plain values
    /// only.
    /// </summary>
    internal static class TrainingRules
    {
        /// <param name="savedIndex">The position of Sniffing when the game was saved; negative when the save
        /// does not say.</param>
        public static bool Moved(int savedIndex, int currentIndex) =>
            savedIndex >= 0 && savedIndex != currentIndex;

        /// <summary>Whether the position Sniffing was saved at is now that of another skill.</summary>
        /// <param name="skills">The number of skills now.</param>
        public static bool OldSlotInUse(int savedIndex, int currentIndex, int skills) =>
            Moved(savedIndex, currentIndex) && savedIndex < skills;

        /// <summary>Whether the values at the old position are still the dog's Sniffing, and so not the skill's
        /// that is there now. Nothing learned and no wish to be taught leaves nothing to clear.</summary>
        public static bool HoldsOurs(int slotSteps, bool slotLearned, bool slotWanted,
            int ourSteps, bool ourLearned, bool ourWanted) =>
            (ourSteps > 0 || ourLearned || ourWanted)
            && slotSteps == ourSteps && slotLearned == ourLearned && slotWanted == ourWanted;
    }
}
