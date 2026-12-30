using Verse;

namespace TheNoseKnows
{
    /// <summary>The health tab's note of an open alert (research.md, R13).</summary>
    public class Hediff_DogMedicalAlerted : Hediff
    {
        /// <summary>Not shown on the dead, until the daily look removes it.</summary>
        public override bool Visible => !pawn.Dead && base.Visible;
    }
}
