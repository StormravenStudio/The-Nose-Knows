using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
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

        // The note's hover text held open for a screenshot, beside its row on the health tab. The game only
        // shows one under the real mouse.
        private const string HoldHarmonyId = "thenoseknows.pickle-steps.note-hover";

        private static Hediff held;

        private static Pawn heldPawn;

        private static Rect? rowRect;

        [When("I hold the hover text of the dog alert note of {string} open")]
        public async Task HoldHover(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                heldPawn = Get(ctx, name);
                held = Note(ctx, name);
                rowRect = null;

                MethodInfo row = AccessTools.Method(typeof(HealthCardUtility), "DrawHediffRow");
                MethodInfo tips = AccessTools.Method(typeof(TooltipHandler), nameof(TooltipHandler.DoTooltipGUI));
                ctx.Require(row != null && tips != null, "the game's health row or tooltip drawing was not found");
                var harmony = new Harmony(HoldHarmonyId);
                harmony.Patch(row, prefix: new HarmonyMethod(typeof(NoteSteps), nameof(NoteRowStart)),
                    postfix: new HarmonyMethod(typeof(NoteSteps), nameof(NoteRowEnd)));
                harmony.Patch(tips, postfix: new HarmonyMethod(typeof(NoteSteps), nameof(DrawHeldTip)));
            });
            await ctx.WaitFrames(5);
            await OnMain(() => ctx.Require(rowRect != null,
                $"the note was not drawn; is the health tab of {name} open?"));
        }

        [AfterScenario]
        public Task LetGoOfHover(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (held != null)
                {
                    new Harmony(HoldHarmonyId).UnpatchAll(HoldHarmonyId);
                    held = null;
                    heldPawn = null;
                    rowRect = null;
                }
            });
        }

        // The fourth argument is how far down the list has got.
        private static void NoteRowStart(float __3, out float __state) => __state = __3;

        private static void NoteRowEnd(Rect __0, IEnumerable<Hediff> __2, float __3, float __state)
        {
            if (held != null && __2.Contains(held))
            {
                Vector2 at = UI.GUIToScreenPoint(new Vector2(__0.x, __state));
                rowRect = new Rect(at.x, at.y, __0.width, __3 - __state);
            }
        }

        private static void DrawHeldTip()
        {
            if (held == null || rowRect == null)
            {
                return;
            }

            Text.Font = GameFont.Small;
            var tip = new ActiveTip(new TipSignal(held.GetTooltip(heldPawn, false)));
            Rect size = tip.TipRect;
            Rect row = rowRect.Value;
            tip.DrawTooltip(new Vector2(
                Mathf.Clamp(row.x + row.width * 0.5f, 0f, UI.screenWidth - size.width),
                Mathf.Max(0f, row.y - size.height - 8f)));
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
