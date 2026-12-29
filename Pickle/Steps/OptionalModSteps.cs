using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>
    /// The steps of the setup with the optional mods. Those mods are known by package id, Def name and
    /// translation key only, so this builds and loads without them.
    /// </summary>
    [PickleSteps]
    public class OptionalModSteps
    {
        /// <summary>The spec's table (Clarifications, "Reading the starter mods"), not the mod's own list.</summary>
        private static readonly Dictionary<string, string[]> Starters = new Dictionary<string, string[]>
        {
            { "Sinet.AlienXenomorphs", new[] { "AvP_XenomorphImpregnation", "AvP_NeomorphImpregnation", "AvP_ParasiteFever" } },
            { "Ushanka.NecroaArchovirus", new[] { "USH_Necroa" } },
            { "zal.taofc", new[] { "Necronoid_Infection", "Necronoid_InfectionOne" } },
            {
                "CCDevelopment.GloriaLasPlagas.0003", new[]
                {
                    "CCDevelopment_LasPlagas_Infection_Subordinate",
                    "CCDevelopment_LasPlagas_Infection_Superior",
                    "CCDevelopment_LasPlagas_Infection_Dominant",
                }
            },
        };

        /// <summary>The translation key of the right-click order that starts another mod's examination job.</summary>
        private static readonly Dictionary<string, string> Orders = new Dictionary<string, string>
        {
            { "RDE_AssessPatient", "RDE.Order.Assess" },
        };

        /// <summary>Illnesses to try for one the disease mod keeps hidden, all visible in the base game at 0.5.</summary>
        private static readonly string[] Illnesses = { "Flu", "RDE_Pneumonia", "Plague", "Malaria" };

        private static bool jobWatchPatched;
        private static Pawn watchedDoctor;
        private static JobDef watchedJob;
        private static JobCondition? watchedEnd;

        /// <summary>The illness picked for the running scenario; one instance serves one scenario.</summary>
        private HediffDef hidden;

        // ====================================================================================
        // The starting list
        // ====================================================================================

        [Then("the conditions list holds exactly the starting conditions of the active starter mods")]
        public Task StartingList(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<string> active = Starters.Keys.Where(id => ModsConfig.IsActive(id)).ToList();
                ctx.Require(active.Count > 0, "none of the starter mods is active");
                string wanted = Sorted(active.SelectMany(id => Starters[id]));
                string found = Sorted(ActiveLists.Conditions.Select(d => d.defName));
                ctx.Assert(found == wanted,
                    $"with {string.Join(", ", active)} the conditions list holds \"{found}\", not \"{wanted}\"");
            });
        }

        // ====================================================================================
        // Another mod's examination: a right-click job, or an operation
        // ====================================================================================

        [Then("{string} can do another mod's examination {string} on {string}")]
        public Task CanDo(PickleContext ctx, string doctorName, string defName, string patientName)
        {
            return OnMain(() =>
            {
                Pawn doctor = Get(ctx, doctorName);
                Pawn patient = Get(ctx, patientName);
                JobDef job = DefDatabase<JobDef>.GetNamedSilentFail(defName);
                if (job != null)
                {
                    Order(ctx, doctor, patient, job);
                }
                else
                {
                    Operation(ctx, doctor, patient, defName);
                }
            });
        }

        /// <summary>A job is ordered and run until it ends, and must end successfully. An operation is carried
        /// out the way it ends, without the walk to a bed.</summary>
        [When("{string} does another mod's examination {string} on {string}", TimeoutSeconds = 600)]
        public async Task Does(PickleContext ctx, string doctorName, string defName, string patientName)
        {
            const int Limit = 12000;
            const int TicksPerChunk = 60;

            JobDef job = await OnMain(() =>
            {
                Pawn doctor = Get(ctx, doctorName);
                Pawn patient = Get(ctx, patientName);
                JobDef def = DefDatabase<JobDef>.GetNamedSilentFail(defName);
                if (def == null)
                {
                    RecipeDef operation = Operation(ctx, doctor, patient, defName);
                    operation.Worker.ApplyOnPawn(patient, null, doctor, new List<Thing>(), null);
                    return null;
                }

                FloatMenuOption order = Order(ctx, doctor, patient, def);
                Watch(doctor, def);
                order.action();
                ctx.Assert(doctor.CurJobDef == def,
                    $"{doctorName} did not take the order; the job is {doctor.CurJobDef?.defName ?? "none"}");
                return def;
            });

            if (job == null)
            {
                return;
            }

            try
            {
                int ran = 0;
                while (!await OnMain(() =>
                {
                    for (int i = 0; i < TicksPerChunk && ran < Limit && watchedEnd == null; i++, ran++)
                    {
                        Find.TickManager.DoSingleTick();
                    }

                    return watchedEnd != null || ran >= Limit;
                }))
                {
                    await ctx.WaitFrames(1);
                }

                await OnMain(() => ctx.Assert(watchedEnd == JobCondition.Succeeded,
                    watchedEnd == null
                        ? $"{defName} had not ended after {ran} ticks"
                        : $"{defName} ended as {watchedEnd} after {ran} ticks, not as succeeded"));
            }
            finally
            {
                await OnMain(() => { watchedDoctor = null; });
            }
        }

        // ====================================================================================
        // An illness the disease mod keeps hidden
        // ====================================================================================

        [Given("{string} has an illness that the disease mod keeps hidden, switched on for the dogs")]
        public Task HiddenIllness(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
                Pawn pawn = Get(ctx, name);
                foreach (string defName in Illnesses)
                {
                    HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                    if (def == null || pawn.health.hediffSet.HasHediff(def))
                    {
                        continue;
                    }

                    Hediff hediff = HediffMaker.MakeHediff(def, pawn);
                    pawn.health.AddHediff(hediff);
                    hediff.Severity = 0.5f;
                    if (!hediff.Visible)
                    {
                        hidden = def;
                        ActiveLists.SetCondition(defName, true);
                        ctx.Attach("hidden-illness", defName);
                        return;
                    }

                    pawn.health.RemoveHediff(hediff);
                }

                ctx.Require(false, $"none of {string.Join(", ", Illnesses)} is hidden; is the disease mod active "
                    + "with its hiding on?");
            });
        }

        [Then("there is a success letter for {string} by {string} naming the hidden illness")]
        public Task LetterNamesHidden(PickleContext ctx, string patientName, string doctorName)
        {
            return new ExaminationSteps().SuccessLetter(ctx, patientName, doctorName, Picked(ctx).defName);
        }

        [Then("the health tab of {string} does not show the hidden illness")]
        public Task HealthTabHidesHidden(PickleContext ctx, string name)
        {
            return new SniffSteps().HealthTabHides(ctx, name, Picked(ctx).defName);
        }

        [Then("the disease mod has found the hidden illness of {string} through its own examination")]
        public Task Found(PickleContext ctx, string name)
        {
            HediffDef def = Picked(ctx);
            return new SniffSteps().HealthTabShows(ctx, name, def.defName);
        }

        // ====================================================================================
        // Cutting out without the probe
        // ====================================================================================

        /// <summary>The operation that removes the condition is offered on the patient now.</summary>
        [Then("{string} of {string} can be cut out without the probe")]
        public Task CanBeCutOut(PickleContext ctx, string defName, string patientName)
        {
            return OnMain(() =>
            {
                Pawn patient = Get(ctx, patientName);
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                ctx.Require(def != null, $"there is no condition \"{defName}\"");
                List<RecipeDef> removals = DefDatabase<RecipeDef>.AllDefsListForReading
                    .Where(r => r.removesHediff == def).ToList();
                ctx.Require(removals.Count > 0, $"no operation removes {defName}");

                List<string> reasons = removals.Select(r => WhyNot(patient, r)).ToList();
                ctx.Assert(reasons.Any(r => r == null),
                    $"{defName} of {patientName} can't be cut out: " + string.Join("; ", reasons));
            });
        }

        // ====================================================================================
        // Shared
        // ====================================================================================

        private HediffDef Picked(PickleContext ctx)
        {
            ctx.Require(hidden != null, "no hidden illness was picked in this scenario");
            return hidden;
        }

        private static string Sorted(IEnumerable<string> names) =>
            string.Join(", ", names.OrderBy(n => n, StringComparer.Ordinal));

        /// <summary>The enabled right-click order of the job's own mod, as the game builds the menu.</summary>
        private static FloatMenuOption Order(PickleContext ctx, Pawn doctor, Pawn patient, JobDef job)
        {
            ctx.Require(Orders.TryGetValue(job.defName, out string key), $"the steps don't know the order for {job.defName}");
            ctx.Require(key.CanTranslate(), $"there is no text \"{key}\"");

            // The text up to the patient's name.
            string start = key.Translate().RawText.Split('{')[0].Trim();
            ctx.Require(start.Length > 0, $"the text \"{key}\" starts with the name");

            List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { doctor },
                patient.DrawPos, out FloatMenuContext context);
            ctx.Require(context != null && context.FirstSelectedPawn == doctor, $"{doctor.LabelShort} can't be given orders");

            FloatMenuOption order = options.FirstOrDefault(o => !o.Disabled
                && o.action?.Method.DeclaringType?.Assembly == job.driverClass.Assembly
                && o.Label.StripTags().StartsWith(start, StringComparison.OrdinalIgnoreCase));
            ctx.Assert(order != null, $"{doctor.LabelShort} has no order \"{start}\" for {patient.LabelShort}; the menu has: "
                + string.Join(" | ", options.Select(o => o.Label.StripTags() + (o.Disabled ? " (greyed)" : ""))));
            return order;
        }

        /// <summary>
        /// The operation, offered on this patient and possible for this doctor. Its research is finished
        /// first: how far the colony has researched is not what is tested.
        /// </summary>
        private static RecipeDef Operation(PickleContext ctx, Pawn doctor, Pawn patient, string defName)
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(defName);
            ctx.Require(recipe != null, $"there is no job or operation \"{defName}\"");
            string why = WhyNot(patient, recipe);
            ctx.Assert(why == null, why);
            ctx.Assert(!doctor.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && recipe.PawnSatisfiesSkillRequirements(doctor),
                $"{doctor.LabelShort} can't do {defName}");
            ctx.Assert(doctor.CanReserve(patient), $"{doctor.LabelShort} can't reserve {patient.LabelShort}");
            return recipe;
        }

        /// <summary>Null when the patient's operations offer it now, otherwise the reason.</summary>
        private static string WhyNot(Pawn patient, RecipeDef recipe)
        {
            var research = new List<ResearchProjectDef>(recipe.researchPrerequisites ?? new List<ResearchProjectDef>());
            if (recipe.researchPrerequisite != null)
            {
                research.Add(recipe.researchPrerequisite);
            }

            foreach (ResearchProjectDef project in research.Where(p => !p.IsFinished))
            {
                Find.ResearchManager.FinishProject(project, false, null, false);
            }

            if (!patient.def.AllRecipes.Contains(recipe))
            {
                return $"{recipe.defName} is not among the operations of {patient.LabelShort}";
            }

            if (!recipe.AvailableNow || !recipe.Worker.AvailableOnNow(patient, null))
            {
                return $"{recipe.defName} is not available on {patient.LabelShort}";
            }

            return recipe.targetsBodyPart && !recipe.Worker.GetPartsToApplyOn(patient, recipe).Any()
                ? $"{recipe.defName} has no body part to work on"
                : null;
        }

        /// <summary>Notes how the doctor's job ends.</summary>
        private static void Watch(Pawn doctor, JobDef job)
        {
            if (!jobWatchPatched)
            {
                new Harmony("thenoseknows.pickle-steps.jobs").Patch(
                    AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.EndCurrentJob)),
                    prefix: new HarmonyMethod(typeof(OptionalModSteps), nameof(EndingJob)));
                jobWatchPatched = true;
            }

            watchedDoctor = doctor;
            watchedJob = job;
            watchedEnd = null;
        }

        // The condition by position, so that a renamed argument does no harm.
        private static void EndingJob(Pawn_JobTracker __instance, Pawn ___pawn, JobCondition __0)
        {
            if (watchedDoctor != null && ___pawn == watchedDoctor && __instance.curJob?.def == watchedJob && watchedEnd == null)
            {
                watchedEnd = __0;
            }
        }
    }
}
