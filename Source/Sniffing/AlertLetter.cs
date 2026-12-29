using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The letter a dog's notice leads to. It is given only the dog and the patient, so it can't give the
    /// condition away.
    /// </summary>
    internal static class AlertLetter
    {
        public static void Send(Pawn dog, Pawn patient)
        {
            NamedArgument dogName = dog.LabelShort.Named("DOG");
            NamedArgument patientName = patient.LabelShort.Named("PATIENT");
            Find.LetterStack.ReceiveLetter(
                "TNK_DogAlertLabel".Translate(patientName),
                "TNK_DogAlertText".Translate(dogName, patientName),
                NoseDefOf.TNK_DogAlert,
                new LookTargets(patient));
        }
    }
}
