using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The steps of User Story 9: the examination on a patient's Operations tab, and doctors who come for it.
    /// </summary>
    [PickleSteps]
    public class OperationSteps
    {
        private const string Line = "Examine after a dog's alert";

        private const string Recipe = "TNK_ExamineAfterAlertOperation";

        [AfterScenario]
        public Task PutBack(PickleContext ctx)
        {
            return OnMain(() =>
            {
                JobDriver_ExamineAfterAlert.Dice = () => Rand.Value;
                OperationsPage()?.SetValue(null, false);
            });
        }

        // ====================================================================================
        // The list of operations to add
        // ====================================================================================

        [Then("the operations to add for {string} include the examination")]
        public Task Offered(PickleContext ctx, string name)
        {
            return OnMain(() => { Addable(ctx, Get(ctx, name)); });
        }

        [Then("the operations to add for {string} do not include the examination")]
        public Task NotOffered(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                List<FloatMenuOption> ours = Ours(ctx, Get(ctx, name));
                ctx.Assert(ours.Count == 0,
                    $"the operations to add for {name} hold: " + string.Join(" | ", ours.Select(o => o.Label)));
            });
        }

        [Then("the operations to add for {string} show the examination greyed out with {string}")]
        public Task OfferedGreyedOut(PickleContext ctx, string name, string why)
        {
            return OnMain(() =>
            {
                FloatMenuOption option = One(ctx, Get(ctx, name));
                string label = option.Label.StripTags();
                ctx.Assert(option.Disabled && label.Contains(why),
                    $"the operation reads \"{label}\", greyed out {option.Disabled}, not greyed out with \"{why}\"");
            });
        }

        /// <summary>Runs the line the game offers behind "Add bill".</summary>
        [When("the examination is added on the Operations tab of {string}")]
        public Task Added(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Addable(ctx, pawn).action();
                int entries = Entries(pawn).Count;
                ctx.Assert(entries == 1, $"{name} has {entries} examination entries after adding it");
            });
        }

        // ====================================================================================
        // The entry
        // ====================================================================================

        [Then("the Operations tab of {string} lists the examination")]
        public Task Listed(PickleContext ctx, string name)
        {
            return OnMain(() => { Entry(ctx, name); });
        }

        [Then("the examination entry of {string} reads {string}")]
        public Task EntryReads(PickleContext ctx, string name, string text)
        {
            return OnMain(() =>
            {
                string shown = Entry(ctx, name).Status.StripTags();
                ctx.Assert(shown == text, $"the entry of {name} reads \"{shown}\", not \"{text}\"");
            });
        }

        [Then("the examination entry of {string} shows {int} hours left")]
        public Task EntryShowsHours(PickleContext ctx, string name, int hours)
        {
            return OnMain(() =>
            {
                string wanted = "Can be examined again in "
                    + (hours * ExamRules.TicksPerHour).ToStringTicksToPeriod().StripTags();
                string shown = Entry(ctx, name).Status.StripTags();
                ctx.Assert(shown == wanted, $"the entry of {name} reads \"{shown}\", not \"{wanted}\"");
            });
        }

        /// <summary>What the entry's own buttons do.</summary>
        [When("the examination entry of {string} is {word}")]
        public Task EntryButton(PickleContext ctx, string name, string done)
        {
            return OnMain(() =>
            {
                Bill_ExamineAfterAlert entry = Entry(ctx, name);
                switch (done)
                {
                    case "removed":
                        entry.billStack.Delete(entry);
                        break;
                    case "suspended":
                        ctx.Require(!entry.suspended, $"the entry of {name} is suspended already");
                        entry.suspended = true;
                        break;
                    case "resumed":
                        ctx.Require(entry.suspended, $"the entry of {name} is not suspended");
                        entry.suspended = false;
                        break;
                    default:
                        ctx.Require(false, $"\"{done}\" is neither removed, suspended nor resumed");
                        break;
                }
            });
        }

        /// <summary>The game's messages about missing beds are not kept in the archive, so the ones on screen
        /// are read.</summary>
        [Then("no message about a missing medical bed was shown")]
        public Task NoBedMessage(PickleContext ctx)
        {
            return OnMain(() =>
            {
                FieldInfo field = AccessTools.Field(typeof(Messages), "liveMessages");
                ctx.Require(field != null, "the game's list of messages was not found");
                string[] beds = { "MessageNoMedicalBeds".Translate(), "MessageNoAnimalBeds".Translate() };
                List<string> shown = ((IEnumerable)field.GetValue(null)).Cast<Message>()
                    .Select(m => m.text.StripTags())
                    .ToList();
                ctx.Assert(!shown.Any(t => beds.Any(b => t == b.StripTags())),
                    "a message about a missing bed is shown: " + string.Join(" | ", shown));
            });
        }

        [When("the game's operation {string} is added for {string}")]
        public Task GameOperation(PickleContext ctx, string defName, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(defName);
                ctx.Require(recipe != null, $"there is no operation \"{defName}\"");
                HealthCardUtility.CreateSurgeryBill(pawn, recipe, null, sendMessages: false);
                ctx.Require(pawn.BillStack.Bills.Any(b => b.recipe == recipe), $"{defName} was not added for {name}");
            });
        }

        [Then("the operation {string} of {string} is still listed and due")]
        public Task StillDue(PickleContext ctx, string defName, string name)
        {
            return OnMain(() =>
            {
                List<Bill> found = Get(ctx, name).BillStack.Bills.Where(b => b.recipe.defName == defName).ToList();
                ctx.Assert(found.Count == 1 && found[0].ShouldDoNow(),
                    $"{name} has {found.Count} of {defName}, {found.Count(b => b.ShouldDoNow())} of them due");
            });
        }

        [Then("the game counts {string} as waiting for surgery")]
        public Task WaitingForSurgery(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(HealthAIUtility.ShouldHaveSurgeryDoneNow(Get(ctx, name)),
                $"the game does not count {name} as waiting for surgery"));
        }

        [Then("the game does not count {string} as waiting for surgery")]
        public Task NotWaitingForSurgery(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(!HealthAIUtility.ShouldHaveSurgeryDoneNow(Get(ctx, name)),
                $"the game counts {name} as waiting for surgery"));
        }

        // ====================================================================================
        // Doctors at work
        // ====================================================================================

        [Given("the examinations doctors carry out roll {float}")]
        public Task DoctorsRoll(PickleContext ctx, float roll)
        {
            return OnMain(() => { JobDriver_ExamineAfterAlert.Dice = () => roll; });
        }

        [When("the game runs until {string} has {int} examination results, for at most {int} ticks",
            TimeoutSeconds = 600)]
        public async Task RunUntilResults(PickleContext ctx, string name, int count, int limit)
        {
            const int TicksPerChunk = 60;
            int ran = 0;
            int found = 0;
            while (!await OnMain(() =>
            {
                RequireMap(ctx);
                Pawn patient = Get(ctx, name);
                found = ExaminationSteps.Results(patient).Count;
                for (int i = 0; i < TicksPerChunk && ran < limit && found < count; i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                    found = ExaminationSteps.Results(patient).Count;
                }

                return found >= count || ran >= limit;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() => ctx.Assert(found == count,
                $"after {ran} ticks there are {found} examination results for {name}, not {count}"));
        }

        [When("the game runs for {int} ticks and no doctor goes to examine {string}", TimeoutSeconds = 600)]
        public Task NobodyGoes(PickleContext ctx, int ticks, string name)
        {
            return RunAndWatch(ctx, ticks, null, name);
        }

        [Then("the game runs for {int} ticks and {string} does not go to examine {string}", TimeoutSeconds = 600)]
        public Task DoesNotGo(PickleContext ctx, int ticks, string doctorName, string name)
        {
            return RunAndWatch(ctx, ticks, doctorName, name);
        }

        [When("{string} goes into the mental state {string}")]
        public Task MentalState(PickleContext ctx, string name, string defName)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                MentalStateDef def = DefDatabase<MentalStateDef>.GetNamedSilentFail(defName);
                ctx.Require(def != null, $"there is no mental state \"{defName}\"");
                pawn.mindState.mentalStateHandler.TryStartMentalState(def, forced: true);
                ctx.Require(pawn.MentalStateDef == def, $"{name} did not go into {defName}");
            });
        }

        [Given("{string} is only allowed in the area from \\({int}, {int}\\) to \\({int}, {int}\\)")]
        public Task AllowedArea(PickleContext ctx, string name, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Pawn pawn = Get(ctx, name);
                ctx.Require(map.areaManager.TryMakeNewAllowed(out Area_Allowed area), "no new area could be made");
                foreach (IntVec3 cell in CellRect.FromLimits(x1, z1, x2, z2))
                {
                    area[cell] = true;
                }

                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                ctx.Require(pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap == area,
                    $"{name} was not restricted to the area");
            });
        }

        [Given("a medical bed stands at \\({int}, {int}\\)")]
        public Task MedicalBed(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 at = Cell(ctx, x, z);
                ThingDef def = ThingDefOf.Bed;
                // Whichever way it fits into the room.
                Rot4? facing = Enumerable.Range(0, 4)
                    .Select(i => new Rot4(i))
                    .Where(r => GenAdj.OccupiedRect(at, r, def.Size).Cells
                        .All(c => c.InBounds(map) && c.Standable(map) && c.GetEdifice(map) == null
                            && c.GetFirstPawn(map) == null))
                    .Select(r => (Rot4?)r)
                    .FirstOrDefault();
                ctx.Require(facing.HasValue, $"there is no room for a bed at ({x}, {z})");

                var bed = (Building_Bed)ThingMaker.MakeThing(def, ThingDefOf.WoodLog);
                bed.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(bed, at, map, facing.Value);
                bed.Medical = true;
                ctx.Require(bed.Spawned && bed.Medical, "the bed is not a medical one");
            });
        }

        [Then("{string} is neither in bed nor on the way to one")]
        public Task NotInBed(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                Job job = pawn.CurJob;
                ctx.Assert(pawn.Spawned && !pawn.InBed()
                    && !(job?.targetA.Thing is Building_Bed) && !(job?.targetB.Thing is Building_Bed),
                    $"{name} is in bed, carried or on the way there; the job is {job?.def.defName ?? "none"}");
            });
        }

        [Then("the examination from the list comes after tending, feeding, operating on and rescuing people, "
            + "and before tending animals")]
        public Task PlaceInWork(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<string> order = WorkTypeDefOf.Doctor.workGiversByPriority.Select(w => w.defName).ToList();
                int ours = order.IndexOf("TNK_ExamineFromList");
                ctx.Assert(ours >= 0, "the examination is not doctor work");
                foreach (string before in new[]
                {
                    "DoctorTendToHumanlikes", "DoctorFeedHumanlikes", "DoBillsMedicalHumanOperation", "DoctorRescue",
                })
                {
                    int at = order.IndexOf(before);
                    ctx.Assert(at >= 0 && at < ours, $"{before} does not come before it: " + string.Join(", ", order));
                }

                int animals = order.IndexOf("DoctorTendToAnimals");
                ctx.Assert(animals > ours, "tending animals does not come after it: " + string.Join(", ", order));
            });
        }

        [Then("the examination from the list is not work for mechanoids")]
        public Task NotForMechanoids(PickleContext ctx)
        {
            return OnMain(() =>
            {
                WorkGiverDef def = DefDatabase<WorkGiverDef>.GetNamedSilentFail("TNK_ExamineFromList");
                ctx.Assert(def != null && !def.canBeDoneByMechs, "mechanoids could do the examination");
            });
        }

        // ====================================================================================
        // Looks
        // ====================================================================================

        [When("I open the Operations page of the health tab of {string}")]
        public Task OperationsPageOf(PickleContext ctx, string name)
        {
            return OpenHealthPage(ctx, name, true);
        }

        [When("I open the Overview page of the health tab of {string}")]
        public Task OverviewPageOf(PickleContext ctx, string name)
        {
            return OpenHealthPage(ctx, name, false);
        }

        /// <summary>The menu behind "Add bill", held open wherever the mouse is, over the Operations page.</summary>
        [When("I open the operations to add for {string}")]
        public async Task OpenAddList(PickleContext ctx, string name)
        {
            await OpenHealthPage(ctx, name, true);
            await OnMain(() =>
            {
                var menu = new FloatMenu(Options(ctx, Get(ctx, name))) { vanishIfMouseDistant = false };
                Find.WindowStack.Add(menu);

                // Beside the health tab rather than wherever the mouse happens to be.
                menu.windowRect.x = Mathf.Clamp(660f, 0f, UI.screenWidth - menu.windowRect.width);
                menu.windowRect.y = Mathf.Max(0f, UI.screenHeight - 500f - menu.windowRect.height / 2f);
            });
        }

        // ====================================================================================
        // Shared
        // ====================================================================================

        private static FieldInfo OperationsPage() => AccessTools.Field(typeof(HealthCardUtility), "onOperationTab");

        private static async Task OpenHealthPage(PickleContext ctx, string name, bool operations)
        {
            await OnMain(() =>
            {
                RequireMap(ctx);
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.Spawned, $"{name} is not on the map");
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, false, false);
                ctx.Require(Find.Selector.IsSelected(pawn), $"{name} could not be selected");
            });
            await ctx.WaitFrames(3);
            await OnMain(() =>
            {
                FieldInfo page = OperationsPage();
                ctx.Require(page != null, "the health tab's page was not found");
                ctx.Require(InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Health)) != null,
                    $"the health tab of {name} could not be opened");
                page.SetValue(null, operations);
            });
            await ctx.WaitFrames(3);
            await OnMain(() => ctx.Require((bool)OperationsPage().GetValue(null) == operations,
                $"the health tab of {name} does not show the wanted page"));
        }

        private static async Task RunAndWatch(PickleContext ctx, int ticks, string doctorName, string name)
        {
            const int TicksPerChunk = 60;
            int ran = 0;
            string went = null;
            while (!await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Pawn patient = Get(ctx, name);
                Pawn doctor = doctorName == null ? null : Get(ctx, doctorName);
                for (int i = 0; i < TicksPerChunk && ran < ticks && went == null; i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                    Pawn going = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p =>
                        (doctor == null || p == doctor)
                        && p.CurJobDef == NoseDefOf.TNK_ExamineAfterAlert
                        && p.CurJob.targetA.Thing == patient);
                    went = going?.LabelShort;
                }

                return went != null || ran >= ticks;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() => ctx.Assert(went == null, $"after {ran} ticks {went} goes to examine {name}"));
        }

        /// <summary>The options the game builds behind "Add bill", made the way its Operations tab makes
        /// them.</summary>
        private static List<FloatMenuOption> Options(PickleContext ctx, Pawn pawn)
        {
            MethodInfo generate = AccessTools.Method(typeof(HealthCardUtility), "GenerateSurgeryOption");
            ctx.Require(generate != null, "the game's maker of operation options was not found");
            var options = new List<FloatMenuOption>();
            foreach (RecipeDef recipe in pawn.def.AllRecipes)
            {
                if (!recipe.AvailableNow)
                {
                    continue;
                }

                AcceptanceReport report = recipe.Worker.AvailableReport(pawn);
                if (!report.Accepted && report.Reason.NullOrEmpty())
                {
                    continue;
                }

                IEnumerable<ThingDef> missing = recipe.PotentiallyMissingIngredients(null, pawn.MapHeld);
                if (missing.Any(x => x.isTechHediff) || missing.Any(x => x.IsDrug)
                    || (missing.Any() && recipe.dontShowIfAnyIngredientMissing))
                {
                    continue;
                }

                if (recipe.targetsBodyPart)
                {
                    foreach (BodyPartRecord part in recipe.Worker.GetPartsToApplyOn(pawn, recipe))
                    {
                        if (recipe.AvailableOnNow(pawn, part))
                        {
                            options.Add(Option(generate, pawn, recipe, missing, report, options.Count, part));
                        }
                    }
                }
                else if (!pawn.health.hediffSet.HasHediff(recipe.addsHediff))
                {
                    options.Add(Option(generate, pawn, recipe, missing, report, options.Count, null));
                }
            }

            return options;
        }

        private static FloatMenuOption Option(MethodInfo generate, Pawn pawn, RecipeDef recipe,
            IEnumerable<ThingDef> missing, AcceptanceReport report, int index, BodyPartRecord part) =>
            (FloatMenuOption)generate.Invoke(null,
                new object[] { pawn, pawn, recipe, missing, report, index, part });

        private static List<FloatMenuOption> Ours(PickleContext ctx, Pawn pawn) => Options(ctx, pawn)
            .Where(o => o.Label.StripTags() == Line || o.Label.StripTags().StartsWith(Line + " (",
                StringComparison.Ordinal))
            .ToList();

        private static FloatMenuOption One(PickleContext ctx, Pawn pawn)
        {
            List<FloatMenuOption> ours = Ours(ctx, pawn);
            ctx.Assert(ours.Count == 1, $"the operations to add for {pawn.LabelShort} hold the examination "
                + $"{ours.Count} times");
            return ours[0];
        }

        private static FloatMenuOption Addable(PickleContext ctx, Pawn pawn)
        {
            FloatMenuOption option = One(ctx, pawn);
            ctx.Assert(!option.Disabled, $"the operation is greyed out: \"{option.Label}\"");
            return option;
        }

        private static List<Bill> Entries(Pawn pawn) =>
            pawn.BillStack.Bills.Where(b => b.recipe.defName == Recipe).ToList();

        private static Bill_ExamineAfterAlert Entry(PickleContext ctx, string name)
        {
            List<Bill> entries = Entries(Get(ctx, name));
            ctx.Assert(entries.Count == 1, $"{name} has {entries.Count} examination entries");
            var entry = entries[0] as Bill_ExamineAfterAlert;
            ctx.Assert(entry != null, $"the entry of {name} is a plain {entries[0].GetType().Name}");
            return entry;
        }
    }
}
