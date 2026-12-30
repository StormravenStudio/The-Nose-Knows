using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheNoseKnows
{
    /// <summary>
    /// The doctor walks to the patient, asks them to wait and examines them. The result comes only in the last
    /// step, so an interrupted examination leaves nothing behind. Ordered by the player, or taken up from the
    /// patient's list of operations; then the job carries the entry as its bill.
    /// </summary>
    public class JobDriver_ExamineAfterAlert : JobDriver
    {
        /// <summary>Added to the patient's wait, so that it doesn't run out before the examination does.</summary>
        private const int WaitMarginTicks = 600;

        /// <summary>The dice of an examination, 0 to 1. Tests replace them.</summary>
        internal static Func<float> Dice = () => Rand.Value;

        private bool examining;

        /// <summary>Kept apart from the job's bill: an entry deleted before a save is no longer there after
        /// loading.</summary>
        private bool fromList;

        /// <summary>The wait this job gave the patient, or -1.</summary>
        private int waitJobId = -1;

        /// <summary>True from the first tick of the progress bar.</summary>
        internal bool Examining => examining;

        private Pawn Patient => (Pawn)job.targetA.Thing;

        public override string GetReport() => Patient == pawn
            ? "TNK_SelfExaminationReport".Translate().ToString()
            : base.GetReport();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref examining, "examining");
            Scribe_Values.Look(ref fromList, "fromList");
            Scribe_Values.Look(ref waitJobId, "waitJobId", -1);
        }

        public override void Notify_Starting()
        {
            base.Notify_Starting();
            fromList = job.bill != null;
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, 1, -1, NoseDefOf.TNK_Examination, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !Examination.CanBeExamined(Patient));
            // Another doctor finished first.
            this.FailOn(() => Examination.CooldownTicksLeft(Patient) > 0);
            this.FailOn(() => fromList
                && (job.bill == null || job.bill.DeletedOrDereferenced || job.bill.suspended));
            // Only for the list: the player may order the examination of a drafted patient.
            this.FailOn(() => fromList && Examination.Occupied(Patient));
            AddFinishAction(condition => EndPatientWait());

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil examine = Toils_General.Wait(ExamRules.LengthTicks, TargetIndex.A);
            examine.AddPreInitAction(StartExamining);
            examine.WithProgressBarToilDelay(TargetIndex.A);
            examine.FailOn(() => !pawn.CanReachImmediate(TargetThingA, PathEndMode.Touch));
            yield return examine;

            yield return Toils_General.Do(() => Examination.Finish(pawn, Patient, Dice()));
        }

        /// <summary>A patient who is up is asked to stand still; one lying down is left alone, and so is one in
        /// a mental state or hostile to the doctor. A doctor examining themselves is left alone too, as the forced
        /// wait would end this job.</summary>
        private void StartExamining()
        {
            examining = true;
            Pawn patient = Patient;
            if (patient == pawn || patient.Downed || patient.InBed() || !patient.Awake()
                || patient.InMentalState || patient.HostileTo(pawn))
            {
                return;
            }

            PawnUtility.ForceWait(patient, ExamRules.LengthTicks + WaitMarginTicks, pawn, maintainPosture: true);
            waitJobId = patient.CurJobDef == JobDefOf.Wait_MaintainPosture ? patient.CurJob.loadID : -1;
        }

        /// <summary>The game's forced wait can run long past its expiry, so it is ended here.</summary>
        private void EndPatientWait()
        {
            Pawn patient = job.targetA.Thing as Pawn;
            if (waitJobId >= 0 && patient?.CurJob != null && patient.CurJob.loadID == waitJobId)
            {
                waitJobId = -1;
                patient.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }
    }
}
