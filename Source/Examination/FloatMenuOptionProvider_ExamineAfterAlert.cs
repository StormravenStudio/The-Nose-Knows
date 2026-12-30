using RimWorld;
using Verse;
using Verse.AI;

namespace TheNoseKnows
{
    /// <summary>
    /// The order in a patient's right-click menu. The game finds this class itself. Doctors start an
    /// examination on their own only from a patient's list of operations (WorkGiver_ExamineFromList).
    /// </summary>
    public class FloatMenuOptionProvider_ExamineAfterAlert : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;

        protected override bool Undrafted => true;

        protected override bool Multiselect => false;

        protected override bool RequiresManipulation => true;

        /// <summary>Without it the game never offers a pawn an order on themselves.</summary>
        protected override bool CanSelfTarget => true;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn doctor = context.FirstSelectedPawn;
            if (doctor == null || doctor.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)
                || !Examination.CanBeExamined(clickedPawn))
            {
                return null;
            }

            string label = doctor == clickedPawn
                ? "TNK_OrderSelfExamine".Translate()
                : "TNK_OrderExamine".Translate(clickedPawn.LabelShort.Named("PATIENT"));
            string whyNot = WhyNot(doctor, clickedPawn);
            return whyNot != null
                ? new FloatMenuOption(label + ": " + whyNot, null)
                : new FloatMenuOption(label, () => doctor.jobs.TryTakeOrderedJob(
                    JobMaker.MakeJob(NoseDefOf.TNK_ExamineAfterAlert, clickedPawn), JobTag.Misc));
        }

        private static string WhyNot(Pawn doctor, Pawn patient)
        {
            int cooldown = Examination.CooldownTicksLeft(patient);
            if (cooldown > 0)
            {
                return "TNK_OrderCooldown".Translate(cooldown.ToStringTicksToPeriod().Named("TIME"));
            }

            if (!doctor.CanReach(patient, PathEndMode.Touch, Danger.Deadly))
            {
                return "TNK_OrderNoPath".Translate();
            }

            Pawn examiner = doctor.Map.reservationManager
                .FirstRespectedReserver(patient, doctor, NoseDefOf.TNK_Examination);
            return examiner != null && examiner != doctor
                ? "TNK_OrderAlreadyExamined".Translate().ToString()
                : null;
        }
    }
}
