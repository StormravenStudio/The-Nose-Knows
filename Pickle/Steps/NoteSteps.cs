using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps of User Story 10: the note on the health tab.</summary>
    [PickleSteps]
    public class NoteSteps
    {
        private const string Label = "Dog Medical Alerted";

        private const string Description =
            "A dog has alerted to this patient. A doctor needs to examine them to find out why.";

        private static readonly ConditionalWeakTable<Pawn, string> Noted = new ConditionalWeakTable<Pawn, string>();

        [Then("{string} has exactly one dog alert note")]
        public Task ExactlyOne(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                List<Hediff> notes = Notes(Get(ctx, name));
                ctx.Assert(notes.Count == 1 && notes[0].Visible,
                    $"{name} has {notes.Count} dog alert notes, {notes.Count(n => n.Visible)} of them shown");
            });
        }

        [Then("{string} has no dog alert note")]
        public Task None(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                List<Hediff> notes = Notes(pawn);
                ctx.Assert(!notes.Any(n => n.Visible), $"{name} shows a dog alert note");
                ctx.Assert(pawn.Dead || notes.Count == 0, $"{name} has a hidden dog alert note");
            });
        }

        [Then("the dog alert note of {string} reads as the contract says")]
        public Task Reads(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Hediff note = Note(ctx, name);
                string shown = note.LabelCap.StripTags();
                ctx.Assert(shown == Label, $"the note reads \"{shown}\", not \"{Label}\"");
                ctx.Assert(note.def.description == Description,
                    $"the note's description is \"{note.def.description}\"");
                ctx.Assert(note.Part == null, "the note is on a body part");
                ctx.Assert(note.def.stages.NullOrEmpty() && note.CurStage == null, "the note has a stage");
                ctx.Assert(note.SeverityLabel.NullOrEmpty(), $"the note shows the severity \"{note.SeverityLabel}\"");
            });
        }

        [Then("the dog alert note of {string} does not give away {string}")]
        public Task GivesNothingAway(PickleContext ctx, string name, string defName)
        {
            return OnMain(() =>
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                ctx.Require(def != null, $"there is no condition \"{defName}\"");
                Hediff note = Note(ctx, name);
                var secrets = new List<string> { Regex.Escape(def.label) };
                if (!def.description.NullOrEmpty())
                {
                    secrets.Add(Regex.Escape(def.description));
                }

                if (def.modContentPack != null)
                {
                    // Whole words: the base game's mod is called "Core".
                    secrets.Add("\\b" + Regex.Escape(def.modContentPack.Name) + "\\b");
                }

                string read = (note.LabelCap + "\n" + note.GetTooltip(Get(ctx, name), false)).StripTags();
                string told = secrets.FirstOrDefault(s => Regex.IsMatch(read, s, RegexOptions.IgnoreCase));
                ctx.Assert(told == null, $"the note gives away \"{told}\": \"{read}\"");
            });
        }

        [When("the dog alert note is taken off {string} by hand")]
        public Task TakenOff(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                pawn.health.RemoveHediff(Note(ctx, name));
                ctx.Require(Notes(pawn).Count == 0, $"{name} still has a dog alert note");
            });
        }

        [Given("the abilities, mood, pain and need of treatment of {string} are noted")]
        public Task NoteState(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Noted.Remove(pawn);
                Noted.Add(pawn, State(pawn));
            });
        }

        [Then("the abilities, mood, pain and need of treatment of {string} are as noted")]
        public Task AsNoted(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(Noted.TryGetValue(pawn, out string before), $"nothing was noted of {name}");
                string now = State(pawn);
                ctx.Assert(now == before, $"{name} was \"{before}\" and is \"{now}\"");
            });
        }

        private static string State(Pawn pawn)
        {
            IEnumerable<string> capacities = DefDatabase<PawnCapacityDef>.AllDefsListForReading
                .Select(c => $"{c.defName} {pawn.health.capacities.GetLevel(c):F4}");
            float mood = pawn.needs?.mood?.thoughts?.TotalMoodOffset() ?? 0f;
            return string.Join(", ", capacities)
                + $", mood {mood:F4}, pain {pawn.health.hediffSet.PainTotal:F4}"
                + $", to be tended {pawn.health.HasHediffsNeedingTend()}"
                + $", medical rest {HealthAIUtility.ShouldSeekMedicalRest(pawn)}";
        }

        private static List<Hediff> Notes(Pawn pawn) =>
            pawn.health.hediffSet.hediffs.Where(h => h.def == NoseDefOf.TNK_DogMedicalAlerted).ToList();

        private static Hediff Note(PickleContext ctx, string name)
        {
            List<Hediff> notes = Notes(Get(ctx, name));
            ctx.Assert(notes.Count == 1, $"{name} has {notes.Count} dog alert notes");
            return notes[0];
        }
    }
}
