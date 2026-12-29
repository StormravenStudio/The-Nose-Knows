namespace TheNoseKnows
{
    /// <summary>Whom dogs can notice conditions on. Plain values only.</summary>
    internal static class PatientRules
    {
        /// <param name="mutant">A ghoul or other mutant.</param>
        public static bool IsPatient(bool dead, bool mechanoid, bool mutant, bool colonist, bool slave,
            bool prisoner, bool colonyAnimal) =>
            !dead && !mechanoid && !mutant && (colonist || slave || prisoner || colonyAnimal);
    }
}
