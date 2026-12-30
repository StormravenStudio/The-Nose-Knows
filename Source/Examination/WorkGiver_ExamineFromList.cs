using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheNoseKnows
{
    /// <summary>Doctors go to patients who have the examination on their list of operations.</summary>
    public class WorkGiver_ExamineFromList : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override Danger MaxPathDanger(Pawn pawn) => Danger.Some;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => !SniffTracker.Instance.HasRecords;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            var listed = new List<Thing>();
            IReadOnlyList<Pawn> spawned = pawn.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (Bill_ExamineAfterAlert.On(spawned[i]) != null)
                {
                    listed.Add(spawned[i]);
                }
            }

            return listed;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient))
            {
                return false;
            }

            Bill_ExamineAfterAlert bill = Bill_ExamineAfterAlert.On(patient);
            if (bill == null || !Examination.CanBeExamined(patient))
            {
                return false;
            }

            bool self = patient == pawn;
            int cooldown = Examination.CooldownTicksLeft(patient);
            // Whether somebody else could do it is the dearest question, so it is asked last.
            if (!ExamRules.GoesFromList(bill.suspended, cooldown, self, false)
                || patient.HostileTo(pawn)
                || patient.InAggroMentalState
                || Examination.Occupied(patient)
                || patient.IsForbidden(pawn)
                || !pawn.CanReserve(patient, 1, -1, NoseDefOf.TNK_Examination)
                || !pawn.CanReach(patient, PathEndMode.Touch, Danger.Some))
            {
                return false;
            }

            return !self || ExamRules.GoesFromList(bill.suspended, cooldown, true, SomebodyElseCould(pawn));
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Bill_ExamineAfterAlert bill = t is Pawn patient ? Bill_ExamineAfterAlert.On(patient) : null;
            if (bill == null)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(NoseDefOf.TNK_ExamineAfterAlert, t);
            job.bill = bill;
            return job;
        }

        /// <summary>Whether another of the colony is up to examining this doctor. Somebody asleep counts.</summary>
        private static bool SomebodyElseCould(Pawn patient)
        {
            List<Pawn> colony = patient.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < colony.Count; i++)
            {
                Pawn other = colony[i];
                if (other != patient
                    && other.RaceProps.Humanlike
                    && !other.IsPrisoner
                    && other.workSettings != null
                    && other.workSettings.EverWork
                    && other.workSettings.WorkIsActive(WorkTypeDefOf.Doctor)
                    && other.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
                    && !other.Downed
                    && !other.InMentalState
                    // A patient outside their allowed area is no way there. The area is asked by itself too:
                    // nothing is forbidden to a drafted pawn, who will be held to it again.
                    && patient.Position.InAllowedArea(other)
                    && !patient.IsForbidden(other)
                    && other.CanReach(patient, PathEndMode.Touch, Danger.Some))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
