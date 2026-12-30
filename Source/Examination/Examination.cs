using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// What a doctor can find out about a patient the dogs have reported: which alerts are still open, the
    /// cooldown and the result of an examination.
    /// </summary>
    internal static class Examination
    {
        /// <summary>Whether an examination has anything to look for, whatever the cooldown says.</summary>
        public static bool CanBeExamined(Pawn patient) =>
            SniffTracker.IsPatient(patient) && HasUnidentified(patient);

        /// <summary>Whether the patient is drafted, fleeing or fighting a fire: no time to stand still for a
        /// doctor who was not ordered there by the player.</summary>
        public static bool Occupied(Pawn patient)
        {
            if (patient.Drafted || patient.MentalStateDef == MentalStateDefOf.PanicFlee)
            {
                return true;
            }

            JobDef job = patient.CurJobDef;
            return job != null && (job == JobDefOf.Flee || job == JobDefOf.FleeAndCower
                || job == JobDefOf.BeatFire || job == JobDefOf.ExtinguishSelf);
        }

        /// <summary>Whether <see cref="Unidentified"/> would hold anything. Makes no list, as a running
        /// examination asks every tick.</summary>
        private static bool HasUnidentified(Pawn patient)
        {
            PatientRecord record = SniffTracker.Instance.RecordFor(patient);
            if (record == null)
            {
                return false;
            }

            for (int i = 0; i < record.alerts.Count; i++)
            {
                AlertRecord alert = record.alerts[i];
                if (!alert.identified && SniffTracker.HasCondition(patient, alert.conditionDefName))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The alerts not identified yet whose condition the patient still has. The condition is
        /// looked at now, as the next scan may not have dropped the alert yet.</summary>
        public static List<AlertRecord> Unidentified(Pawn patient)
        {
            PatientRecord record = SniffTracker.Instance.RecordFor(patient);
            return record == null
                ? new List<AlertRecord>()
                : record.alerts
                    .Where(a => !a.identified && SniffTracker.HasCondition(patient, a.conditionDefName))
                    .ToList();
        }

        /// <summary>Ticks until the patient can be examined again; 0 when allowed.</summary>
        public static int CooldownTicksLeft(Pawn patient)
        {
            PatientRecord record = SniffTracker.Instance.RecordFor(patient);
            return record == null
                ? 0
                : ExamRules.TicksLeft(record.lastExaminedTick, Find.TickManager.TicksGame,
                    TheNoseKnowsMod.Settings.cooldownHours);
        }

        /// <summary>Whether a doctor has taken on our examination of the patient.</summary>
        public static bool BeingExamined(Pawn patient)
        {
            var reservations = patient.MapHeld?.reservationManager.ReservationsReadOnly;
            for (int i = 0; reservations != null && i < reservations.Count; i++)
            {
                if (reservations[i].Layer == NoseDefOf.TNK_Examination && reservations[i].Target.Thing == patient)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The end of an examination: one roll for all open alerts, the cooldown, and the news.
        /// Does nothing when there is no open alert.</summary>
        /// <param name="roll">0 to 1; below the doctor's chance is a success.</param>
        public static void Finish(Pawn doctor, Pawn patient, float roll)
        {
            List<AlertRecord> open = Unidentified(patient);
            if (open.Count == 0)
            {
                return;
            }

            SniffTracker.Instance.RecordFor(patient).lastExaminedTick = Find.TickManager.TicksGame;

            NamedArgument doctorName = doctor.LabelShort.Named("DOCTOR");
            NamedArgument patientName = patient.LabelShort.Named("PATIENT");
            int medicine = doctor.skills?.GetSkill(SkillDefOf.Medicine).Level ?? 0;
            bool self = doctor == patient;
            if (roll >= ExamRules.Chance(medicine, self))
            {
                string failed = self ? "TNK_SelfExaminationFailed" : "TNK_ExaminationFailed";
                Messages.Message(failed.Translate(doctorName, patientName), patient,
                    MessageTypeDefOf.NeutralEvent);
                return;
            }

            var found = new List<string>();
            foreach (AlertRecord alert in open)
            {
                alert.identified = true;
                List<Hediff> instances = patient.health.hediffSet.hediffs
                    .Where(h => h.def.defName == alert.conditionDefName)
                    .ToList();
                foreach (Hediff hediff in instances)
                {
                    // A condition another mod keeps hidden stays hidden; it is only named.
                    hediff.SetVisible();
                    XenomorphEmbryos.Reveal(hediff);
                }

                found.Add(instances[0].def.label);
            }

            AlertMarks.Update(patient);

            Find.LetterStack.ReceiveLetter(
                "TNK_IdentifiedLabel".Translate(patientName),
                (self ? "TNK_IdentifiedSelfText" : "TNK_IdentifiedText").Translate(doctorName, patientName,
                    found.ToCommaList(useAnd: true).Named("CONDITIONS")),
                NoseDefOf.TNK_Identified,
                new LookTargets(patient));
        }
    }
}
