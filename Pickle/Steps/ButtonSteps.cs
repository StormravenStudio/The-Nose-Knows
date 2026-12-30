using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    /// <summary>
    /// The steps of the dog's button (change request C1). All of them read what the pawn itself offers on its
    /// button bar, and compare with the contract's wording written out here, not with the mod's translations.
    /// </summary>
    [PickleSteps]
    public class ButtonSteps
    {
        private const string Label = "Sniffing";

        [Then("{string} has one Sniffing button")]
        public Task HasOne(PickleContext ctx, string name)
        {
            return OnMain(() => { Button(ctx, name); });
        }

        [Then("{string} has no Sniffing button")]
        public Task HasNone(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int count = Buttons(Get(ctx, name)).Count;
                ctx.Assert(count == 0, $"{name} has {count} Sniffing button(s)");
            });
        }

        [Then("the Sniffing button of {string} looks ready")]
        public Task LooksReady(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Command button = Button(ctx, name);
                ctx.Assert(!button.Disabled && button.TopRightLabel.NullOrEmpty(),
                    $"the button of {name} is not ready: greyed out {button.Disabled}, "
                    + $"written on it \"{button.TopRightLabel}\"");
            });
        }

        [Then("the Sniffing button of {string} is greyed out with {int} hours left")]
        public Task GreyedOut(PickleContext ctx, string name, int hours)
        {
            return OnMain(() =>
            {
                Command button = Button(ctx, name);
                string expected = Period(hours);
                string written = button.TopRightLabel?.StripTags();
                ctx.Assert(button.Disabled && written == expected,
                    $"the button of {name}: greyed out {button.Disabled}, written on it \"{written}\", "
                    + $"not \"{expected}\"");
            });
        }

        [Then("the hover text of the Sniffing button of {string} reads level {int}, {int} percent, {int} hours cooldown, ready")]
        public Task HoverReady(PickleContext ctx, string name, int level, int percent, int cooldown)
        {
            return OnMain(() => AssertHover(ctx, name, level, percent, cooldown, "Ready."));
        }

        [Then("the hover text of the Sniffing button of {string} reads level {int}, {int} percent, {int} hours cooldown, {int} hours left")]
        public Task HoverResting(PickleContext ctx, string name, int level, int percent, int cooldown, int left)
        {
            return OnMain(() => AssertHover(ctx, name, level, percent, cooldown,
                $"On cooldown: {Period(left)} left."));
        }

        [Then("clicking the Sniffing button of {string} does nothing")]
        public Task ClickDoesNothing(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Command button = Button(ctx, name);
                FieldInfo messages = AccessTools.Field(typeof(Messages), "liveMessages");
                ctx.Require(messages != null, "the game's list of messages was not found");

                var before = Snapshot(pawn, button, messages);
                LogCapture.Start();
                List<LogLine> logged;
                try
                {
                    // As the game does it: a greyed button is not processed, and says why if it has a reason.
                    if (button.Disabled)
                    {
                        ctx.Assert(button.disabledReason.NullOrEmpty(),
                            $"a click would show a message: \"{button.disabledReason}\"");
                    }
                    else
                    {
                        button.ProcessInput(new Event { type = EventType.MouseDown, button = 0 });
                    }
                }
                finally
                {
                    logged = LogCapture.Stop();
                }

                var after = Snapshot(pawn, Button(ctx, name), messages);
                ctx.Assert(logged.Count == 0,
                    "the click logged: " + string.Join(" | ", logged.Select(l => l.Text)));
                ctx.Assert(before.SequenceEqual(after),
                    $"the click changed something: before [{string.Join(" | ", before)}], "
                    + $"after [{string.Join(" | ", after)}]");
            });
        }

        [Then("the Sniffing buttons of {string} and {string} are not merged into one")]
        public Task NotMerged(PickleContext ctx, string first, string second)
        {
            return OnMain(() =>
            {
                Command one = Button(ctx, first);
                Command other = Button(ctx, second);
                ctx.Assert(!one.GroupsWith(other) && !other.GroupsWith(one),
                    $"the buttons of {first} and {second} would be merged into one");
            });
        }

        [When("I select the pawns {string} and {string}")]
        public Task SelectTwo(PickleContext ctx, string first, string second)
        {
            return OnMain(() =>
            {
                Find.Selector.ClearSelection();
                foreach (string name in new[] { first, second })
                {
                    Pawn pawn = Get(ctx, name);
                    ctx.Require(pawn.Spawned, $"{name} is not on the map");
                    Find.Selector.Select(pawn, false, false);
                    ctx.Require(Find.Selector.IsSelected(pawn), $"{name} could not be selected");
                }
            });
        }

        // The hover text held open for a screenshot: the game's own tooltip box, drawn above the button as
        // long as the scenario lasts. The game only shows one under the real mouse.
        private const string HoldHarmonyId = "thenoseknows.pickle-steps.hover";

        private static Rect? buttonRect;

        private static string heldText;

        [When("I hold the hover text of the Sniffing button of {string} open")]
        public async Task HoldHover(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Command button = Button(ctx, name);
                ctx.Require(Find.Selector.IsSelected(Get(ctx, name)), $"{name} is not selected");
                heldText = button.Desc;
                buttonRect = null;

                MethodInfo draw = AccessTools.Method(typeof(Command), "GizmoOnGUIInt");
                MethodInfo tips = AccessTools.Method(typeof(TooltipHandler), nameof(TooltipHandler.DoTooltipGUI));
                ctx.Require(draw != null && tips != null, "the game's button or tooltip drawing was not found");
                var harmony = new Harmony(HoldHarmonyId);
                harmony.Patch(draw, postfix: new HarmonyMethod(typeof(ButtonSteps), nameof(NoteButtonRect)));
                harmony.Patch(tips, postfix: new HarmonyMethod(typeof(ButtonSteps), nameof(DrawHeldTip)));
            });
            await ctx.WaitFrames(5);
            await OnMain(() => ctx.Require(buttonRect != null, "the Sniffing button was not drawn"));
        }

        [AfterScenario]
        public Task LetGoOfHover(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (heldText != null)
                {
                    new Harmony(HoldHarmonyId).UnpatchAll(HoldHarmonyId);
                    heldText = null;
                    buttonRect = null;
                }
            });
        }

        private static void NoteButtonRect(Command __instance, Rect __0)
        {
            if (__instance.Label == Label)
            {
                buttonRect = __0;
            }
        }

        private static void DrawHeldTip()
        {
            if (heldText == null || buttonRect == null)
            {
                return;
            }

            Text.Font = GameFont.Small;
            var tip = new ActiveTip(new TipSignal(heldText));
            Rect size = tip.TipRect;
            Rect button = buttonRect.Value;
            tip.DrawTooltip(new Vector2(
                Mathf.Clamp(button.x, 0f, UI.screenWidth - size.width),
                Mathf.Max(0f, button.y - size.height - 8f)));
        }

        private static void AssertHover(PickleContext ctx, string name, int level, int percent, int cooldown,
            string state)
        {
            Command button = Button(ctx, name);
            string expected = string.Join("\n",
                $"Sniffing level {level} of 7",
                $"Chance to notice: {percent}%",
                $"Cooldown after a find: {Period(cooldown)}",
                state,
                "A dog that finds nothing waits 2 hours before trying the same patient again.");

            // What the game puts in the tooltip box.
            string shown = button.Desc;
            if (button.Disabled && !button.disabledReason.NullOrEmpty())
            {
                shown += "\n\n" + button.disabledReason;
            }

            shown = (shown + button.DescPostfix).StripTags();
            ctx.Assert(shown == expected, $"the hover text of {name}'s button is \"{shown}\", not \"{expected}\"");
        }

        private static string Period(int hours) => (hours * GenDate.TicksPerHour).ToStringTicksToPeriod().StripTags();

        private static List<Command> Buttons(Pawn pawn) =>
            pawn.GetGizmos().OfType<Command>().Where(c => c.Label == Label).ToList();

        private static Command Button(PickleContext ctx, string name)
        {
            List<Command> found = Buttons(Get(ctx, name));
            ctx.Assert(found.Count == 1, $"{name} has {found.Count} Sniffing buttons, not one");
            Texture2D picture = ContentFinder<Texture2D>.Get("TheNoseKnows/Sniffing");
            ctx.Assert(found[0].icon == picture, $"the button of {name} does not have the Sniffing picture");
            return found[0];
        }

        /// <summary>Everything a click could change.</summary>
        private static List<string> Snapshot(Pawn pawn, Command button, FieldInfo messages) => new List<string>
        {
            "messages " + ((System.Collections.ICollection)messages.GetValue(null)).Count,
            "letters " + Find.LetterStack.LettersListForReading.Count,
            // Immediate windows come and go with what is drawn each frame.
            "windows " + Find.WindowStack.Windows.Count(w => !(w is ImmediateWindow)),
            "targeting " + (Find.Targeter.IsTargeting || Find.DesignatorManager.SelectedDesignator != null),
            "job " + (pawn.CurJob?.loadID ?? -1),
            "selected " + string.Join(",", Find.Selector.SelectedObjectsListForReading.Select(o => o.ToString())),
            "greyed " + button.Disabled,
            "written " + button.TopRightLabel,
            "hover " + button.Desc,
        };
    }
}
