using System.Collections.Generic;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Keeps what a pawn shows of its alerts in line with them: exactly one note on a patient with an
    /// unidentified alert, none on anybody else, and the operation the player added only as long as that
    /// holds (data-model.md). The alerts stay the one source of truth.
    /// </summary>
    internal static class AlertMarks
    {
        public static void Update(Pawn pawn) => Set(pawn, Examination.CanBeExamined(pawn));

        /// <summary>The same, for a caller that already knows the answer.</summary>
        /// <param name="wanted">Whether the pawn has an unidentified alert.</param>
        public static void Set(Pawn pawn, bool wanted)
        {
            if (!wanted)
            {
                Bill_ExamineAfterAlert bill;
                while ((bill = Bill_ExamineAfterAlert.On(pawn)) != null)
                {
                    bill.billStack.Delete(bill);
                }
            }

            List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return;
            }

            bool found = false;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                if (hediffs[i].def != NoseDefOf.TNK_DogMedicalAlerted)
                {
                    continue;
                }

                if (wanted && !found)
                {
                    found = true;
                }
                else
                {
                    pawn.health.RemoveHediff(hediffs[i]);
                }
            }

            if (wanted && !found)
            {
                pawn.health.AddHediff(NoseDefOf.TNK_DogMedicalAlerted);
            }
        }
    }
}
