namespace TheNoseKnows
{
    /// <summary>Whom dogs can notice conditions on. Plain values only.</summary>
    internal static class PatientRules
    {
        /// <param name="mutant">A ghoul or other mutant.</param>
        public static bool IsPatient(bool dead, bool mechanoid, bool mutant, bool colonist, bool slave,
            bool prisoner, bool colonyAnimal) =>
            !dead && !mechanoid && !mutant && (colonist || slave || prisoner || colonyAnimal);

        /// <summary>How long a patient may go unfound before being taken as gone: 5 days.</summary>
        public const int MissingTicksBeforeDrop = 5 * 24 * ExamRules.TicksPerHour;

        /// <param name="missingSince">When the patient was first not found; negative while found.</param>
        public static bool MissingTooLong(int missingSince, int now) =>
            missingSince >= 0 && now - missingSince >= MissingTicksBeforeDrop;

        /// <summary>A record stays while it holds an alert, or an examination a cooldown could still count
        /// from.</summary>
        /// <param name="lastExamined">When the last examination ended; negative for never.</param>
        public static bool KeepRecord(int alerts, int lastExamined, int now) =>
            alerts > 0
            || (lastExamined >= 0 && now - lastExamined < ExamRules.MaxCooldownHours * ExamRules.TicksPerHour);
    }
}
