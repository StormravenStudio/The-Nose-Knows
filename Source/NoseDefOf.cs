using RimWorld;
using Verse;

namespace TheNoseKnows
{
    [DefOf]
    public static class NoseDefOf
    {
        /// <summary>Not filled by the game: the skill is made in code at the end of startup.</summary>
        public static TrainableDef TNK_Sniffing => ActiveLists.Sniffing;

        public static HediffDef TNK_DogMedicalAlerted;
        public static JobDef TNK_ExamineAfterAlert;
        public static ReservationLayerDef TNK_Examination;
        public static LetterDef TNK_DogAlert;
        public static LetterDef TNK_Identified;

        static NoseDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(NoseDefOf));
        }
    }
}
