namespace TheNoseKnows
{
    /// <summary>Whom dogs can notice conditions on. Plain values only.</summary>
    internal static class PatientRules
    {
        /// <param name="mutant">A ghoul or other mutant.</param>
        public static bool IsPatient(bool dead, bool mechanoid, bool mutant, bool colonist, bool slave,
            bool prisoner, bool colonyAnimal) =>
            !dead && !mechanoid && !mutant && (colonist || slave || prisoner || colonyAnimal);

        /// <summary>A record stays while it holds an alert, or an examination a cooldown could still count
        /// from.</summary>
        /// <param name="lastExamined">When the last examination ended; negative for never.</param>
        public static bool KeepRecord(int alerts, int lastExamined, int now) =>
            alerts > 0
            || (lastExamined >= 0 && now - lastExamined < ExamRules.MaxCooldownHours * ExamRules.TicksPerHour);
    }
}
