using RimWorld;
using Verse;

namespace TheNoseKnows
{
    [DefOf]
    public static class NoseDefOf
    {
        public static TrainableDef TNK_Sniffing;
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
