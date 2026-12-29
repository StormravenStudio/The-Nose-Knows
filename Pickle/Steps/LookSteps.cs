using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps that only the look states need: they put something on screen for a screenshot.</summary>
    [PickleSteps]
    public class LookSteps
    {
        [AfterScenario]
        public Task CloseTheMenu(PickleContext ctx)
        {
            return OnMain(() => { Find.WindowStack?.TryRemove(typeof(FloatMenu), false); });
        }

        [When("I set the camera size to {int}")]
        public async Task SetCameraSize(PickleContext ctx, int size)
        {
            await OnMain(() =>
            {
                RequireMap(ctx);
                Find.CameraDriver.SetRootSize(size);
            });
            await ctx.WaitFrames(3);
            await OnMain(() => ctx.Require(Mathf.Abs(Find.CameraDriver.RootSize - size) < 0.01f,
                $"the camera size is {Find.CameraDriver.RootSize}, not {size}"));
        }

        [When("I select the pawn {string}")]
        public Task SelectPawn(PickleContext ctx, string name)
        {
            return OnMain(() => { Select(ctx, Get(ctx, name)); });
        }

        [When("I open the newest letter titled {string}")]
        public Task OpenNewestLetter(PickleContext ctx, string title)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                List<Letter> letters = Find.LetterStack.LettersListForReading;
                Letter letter = letters.LastOrDefault(l => l.Label.ToString().StripTags() == title);
                ctx.Require(letter != null, $"no letter is titled \"{title}\"; there are: "
                    + string.Join(" | ", letters.Select(l => l.Label.ToString().StripTags())));
                letter.OpenLetter();
            });
        }

        /// <summary>The menu of the game's own options, held open wherever the mouse is.</summary>
        [When("I open the right-click menu of {string} on {string}")]
        public Task OpenRightClickMenu(PickleContext ctx, string doctorName, string patientName)
        {
            return OnMain(() =>
            {
                Pawn doctor = Get(ctx, doctorName);
                Pawn patient = Get(ctx, patientName);
                Select(ctx, doctor);
                List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { doctor },
                    patient.DrawPos, out FloatMenuContext _);
                ctx.Require(options.Any(o => o.Label.StripTags().StartsWith("Examine " + patient.LabelShort,
                    StringComparison.Ordinal)), "the menu would not hold the examination order");

                var menu = new FloatMenu(options) { vanishIfMouseDistant = false };
                Find.WindowStack.Add(menu);

                // Beside the patient rather than wherever the mouse happens to be.
                Vector2 at = patient.DrawPos.MapToUIPosition();
                menu.windowRect.x = Mathf.Clamp(at.x + 40f, 0f, UI.screenWidth - menu.windowRect.width);
                menu.windowRect.y = Mathf.Clamp(at.y, 0f, UI.screenHeight - menu.windowRect.height);
            });
        }

        [Then("the Sniffing icon is drawn on the Training tab")]
        public async Task SniffingIconIsDrawn(PickleContext ctx)
        {
            int since = 0;
            await OnMain(() => { since = Time.frameCount; });
            await ctx.WaitFrames(3);
            await OnMain(() =>
            {
                System.Reflection.PropertyInfo drawn = HarmonyLib.AccessTools.Property(
                    HarmonyLib.AccessTools.TypeByName("TheNoseKnows.Patch_TrainingCard_SniffingIcon"), "DrawnInFrame");
                ctx.Require(drawn != null, "the mod has no Sniffing icon patch");
                ctx.Require((int)drawn.GetValue(null) >= since, "the Sniffing icon was not drawn in the last frames");
            });
        }

        private static void Select(PickleContext ctx, Pawn pawn)
        {
            ctx.Require(pawn.Spawned, $"{pawn.LabelShort} is not on the map");
            Find.Selector.ClearSelection();
            Find.Selector.Select(pawn, false, false);
            ctx.Require(Find.Selector.IsSelected(pawn), $"{pawn.LabelShort} could not be selected");
        }
    }
}
