using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static TheNoseKnows.Steps.Harness;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The options window, for User Stories 4 and 6. The steps use what the window's own clicks and keys call,
    /// and read what it would draw; they say nothing about its layout.
    /// </summary>
    [PickleSteps]
    public class WindowSteps
    {
        [AfterScenario]
        public Task CloseAfterwards(PickleContext ctx)
        {
            return OnMain(Close);
        }

        [When("I open the options of The Nose Knows on the {string} page")]
        public async Task Open(PickleContext ctx, string page)
        {
            await OnMain(() =>
            {
                ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
                ctx.Require(Enum.TryParse(page, out OptionsPage wanted), $"the options have no page \"{page}\"");
                Close();
                TheNoseKnowsMod mod = TheNoseKnowsMod.Instance;
                mod.ResetWindow();
                Find.WindowStack.Add(new Dialog_ModSettings(mod));
                mod.Window.Page = wanted;
            });

            // Let it draw, so that an error in drawing shows.
            await ctx.WaitFrames(5);
            await OnMain(() => { Window(ctx); });
        }

        [Then("the options offer every condition in the game, each with its mod")]
        public Task OffersEveryCondition(PickleContext ctx)
        {
            return OnMain(() =>
            {
                OptionList list = Conditions(ctx);
                var rows = list.All.ToDictionary(r => r.DefName);
                // Our own note on the health tab is not for the dogs to react to.
                List<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading
                    .Where(d => d != NoseDefOf.TNK_DogMedicalAlerted).ToList();
                List<string> missing = defs.Where(d => !rows.ContainsKey(d.defName)).Select(d => d.defName).ToList();
                ctx.Assert(missing.Count == 0 && list.All.Count == defs.Count,
                    $"{list.All.Count} rows for {defs.Count} conditions; missing: {string.Join(", ", missing)}");
                foreach (HediffDef def in defs)
                {
                    string mod = def.modContentPack?.Name ?? "unknown mod";
                    ctx.Assert(rows[def.defName].Mod == mod,
                        $"{def.defName} is listed with \"{rows[def.defName].Mod}\", not \"{mod}\"");
                }

                // With nothing narrowing the list, all of them are on screen to scroll through.
                if (!list.OnlyTicked && list.Search.Length == 0 && list.Mod == null)
                {
                    ctx.Assert(list.Shown.Count == defs.Count, $"{list.Shown.Count} of {defs.Count} conditions are shown");
                }
            });
        }

        [Then("the options do not offer the condition {string}")]
        public Task DoesNotOffer(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                ctx.Require(DefDatabase<HediffDef>.GetNamedSilentFail(defName) != null,
                    $"there is no condition \"{defName}\"");
                ctx.Assert(Conditions(ctx).All.All(r => r.DefName != defName), $"the options offer {defName}");
            });
        }

        [When("I type {string} into the options search")]
        public async Task Type(PickleContext ctx, string text)
        {
            await OnMain(() => List(ctx).SetSearch(text));
            await ctx.WaitFrames(2);
        }

        [When("I pick the mod {string} in the options filter")]
        public async Task PickMod(PickleContext ctx, string mod)
        {
            await OnMain(() =>
            {
                OptionList list = List(ctx);
                ctx.Require(list.Mods.Contains(mod), $"the filter does not offer \"{mod}\"");
                list.SetMod(mod);
            });
            await ctx.WaitFrames(2);
        }

        [Then("every shown condition has {string} in its name")]
        public Task ConditionsHave(PickleContext ctx, string text)
        {
            return OnMain(() => EveryShownHas(ctx, Conditions(ctx), text));
        }

        [Then("every shown animal has {string} in its name")]
        public Task AnimalsHave(PickleContext ctx, string text)
        {
            return OnMain(() => EveryShownHas(ctx, Animals(ctx), text));
        }

        [Then("every shown condition is from the mod {string}")]
        public Task ConditionsFrom(PickleContext ctx, string mod)
        {
            return OnMain(() =>
            {
                OptionList list = Conditions(ctx);
                ctx.Assert(list.Shown.Count > 0, "no conditions are shown");
                List<string> others = list.Shown.Where(r => r.Mod != mod).Select(r => r.DefName).Take(10).ToList();
                ctx.Assert(others.Count == 0, $"shown from other mods: {string.Join(", ", others)}");
            });
        }

        [Then("the shown conditions include {string}")]
        public Task ConditionsInclude(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Assert(Shows(Conditions(ctx), defName), $"{defName} is not shown"));
        }

        [Then("the shown conditions do not include {string}")]
        public Task ConditionsDoNotInclude(PickleContext ctx, string defName)
        {
            return OnMain(() => CheckNotShown(ctx, Conditions(ctx), defName));
        }

        [Then("no conditions are shown")]
        public Task NoConditionsShown(PickleContext ctx)
        {
            return OnMain(() =>
            {
                int shown = Conditions(ctx).Shown.Count;
                ctx.Assert(shown == 0, $"{shown} conditions are shown");
            });
        }

        [Then("the shown animals include {string}")]
        public Task AnimalsInclude(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Assert(Shows(Animals(ctx), defName), $"{defName} is not shown"));
        }

        [Then("the shown animals do not include {string}")]
        public Task AnimalsDoNotInclude(PickleContext ctx, string defName)
        {
            return OnMain(() => CheckNotShown(ctx, Animals(ctx), defName));
        }

        /// <summary>What a click on the row does.</summary>
        [When("I switch {string} {word} in the options")]
        public async Task Switch(PickleContext ctx, string defName, string state)
        {
            await OnMain(() =>
            {
                ctx.Require(state == "on" || state == "off", $"\"{state}\" is neither on nor off");
                OptionList list = List(ctx);
                OptionRow row = list.All.FirstOrDefault(r => r.DefName == defName);
                ctx.Require(row != null, $"the page has no row for \"{defName}\"");
                list.Switch(row, state == "on");
            });
            await ctx.WaitFrames(2);
        }

        /// <summary>What the page's button does.</summary>
        [When("I go back to the starting list in the options")]
        public async Task BackToStart(PickleContext ctx)
        {
            await OnMain(() => List(ctx).BackToStart());
            await ctx.WaitFrames(2);
        }

        [Then("the options keep no change for {string}")]
        public Task KeepNoChange(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                NoseSettings settings = TheNoseKnowsMod.Settings;
                var lists = new Dictionary<string, List<string>>
                {
                    { "conditionsOn", settings.conditionsOn },
                    { "conditionsOff", settings.conditionsOff },
                    { "dogsOn", settings.dogsOn },
                    { "dogsOff", settings.dogsOff },
                };
                List<string> holding = lists.Where(l => l.Value.Contains(defName)).Select(l => l.Key).ToList();
                ctx.Assert(holding.Count == 0, $"{defName} is still in {string.Join(", ", holding)}");
            });
        }

        [When("I set the cooldown in the options to {int} hours")]
        public async Task SetCooldown(PickleContext ctx, int hours)
        {
            await OnMain(() =>
            {
                NoseSettingsWindow window = Window(ctx);
                ctx.Require(window.Page == OptionsPage.Examination, "the Examination page is not open");
                window.SetCooldown(hours);
            });
            await ctx.WaitFrames(2);
        }

        /// <summary>SC-009: types a name into a list of made-up rows and deletes it again, timing each key.</summary>
        [Then("searching {int} condition rows takes at most {int} milliseconds per keystroke")]
        public Task SearchTime(PickleContext ctx, int count, int limit)
        {
            return OnMain(() =>
            {
                List<OptionRow> rows = Enumerable.Range(0, count)
                    .Select(i => new OptionRow("TNK_Made" + i, "Made up condition " + i, "Made up mod " + i % 50))
                    .ToList();
                var list = new OptionList("", rows, row => false, () => 0, (name, ticked) => { }, () => { });

                string last = "made up condition " + (count - 1);
                var typed = new List<string>();
                for (int length = 1; length <= last.Length; length++)
                {
                    typed.Add(last.Substring(0, length));
                }

                for (int length = last.Length - 1; length >= 0; length--)
                {
                    typed.Add(last.Substring(0, length));
                }

                double slowest = 0;
                var clock = new Stopwatch();
                foreach (string text in typed)
                {
                    clock.Restart();
                    list.SetSearch(text);
                    clock.Stop();
                    slowest = Math.Max(slowest, clock.Elapsed.TotalMilliseconds);
                    if (text == last)
                    {
                        ctx.Require(list.Shown.Count == 1, $"the whole name shows {list.Shown.Count} rows, not 1");
                    }
                }

                string figure = $"slowest of {typed.Count} keystrokes over {count} rows: {slowest:F2} ms";
                ctx.Attach("search-time", figure);
                Log.Message(LogPrefix + figure);
                ctx.Assert(slowest <= limit, figure);
            });
        }

        private static void Close() => Find.WindowStack?.TryRemove(typeof(Dialog_ModSettings), false);

        private static NoseSettingsWindow Window(PickleContext ctx)
        {
            ctx.Require(Find.WindowStack.IsOpen<Dialog_ModSettings>(), "the options are not open");
            return TheNoseKnowsMod.Instance.Window;
        }

        private static OptionList List(PickleContext ctx)
        {
            OptionList list = Window(ctx).CurrentList;
            ctx.Require(list != null, "the page in view has no list");
            return list;
        }

        private static OptionList Conditions(PickleContext ctx)
        {
            ctx.Require(Window(ctx).Page == OptionsPage.Conditions, "the Conditions page is not open");
            return List(ctx);
        }

        private static OptionList Animals(PickleContext ctx)
        {
            ctx.Require(Window(ctx).Page == OptionsPage.Dogs, "the Dogs page is not open");
            return List(ctx);
        }

        private static bool Shows(OptionList list, string defName) => list.Shown.Any(r => r.DefName == defName);

        /// <summary>A name the list doesn't have at all would pass for the wrong reason.</summary>
        private static void CheckNotShown(PickleContext ctx, OptionList list, string defName)
        {
            ctx.Require(list.All.Any(r => r.DefName == defName), $"the list has no \"{defName}\"");
            ctx.Assert(!Shows(list, defName), $"{defName} is shown");
        }

        private static void EveryShownHas(PickleContext ctx, OptionList list, string text)
        {
            ctx.Assert(list.Shown.Count > 0, "nothing is shown");
            List<string> others = list.Shown
                .Where(r => r.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                .Select(r => r.Name).Take(10).ToList();
            ctx.Assert(others.Count == 0, $"shown without \"{text}\": {string.Join(", ", others)}");
        }
    }
}
