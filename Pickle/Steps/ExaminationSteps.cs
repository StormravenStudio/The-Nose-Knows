using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps of User Story 3: the order, the examination, its result and the cooldown.</summary>
    [PickleSteps]
    public class ExaminationSteps
    {
        private const string NeverShown = "TestNeverShown";

        /// <summary>What "is noted" keeps for "is as noted"; one instance serves one scenario.</summary>
        private string noted;

        /// <summary>A condition that stays off the health tab even after being made visible.</summary>
        public class NeverShownHediff : Hediff
        {
            public override bool Visible => false;
        }

        // ====================================================================================
        // The order
        // ====================================================================================

        [Then("{string} can order the examination of {string}")]
        public Task CanOrder(PickleContext ctx, string doctorName, string patientName)
        {
            return OnMain(() => { Enabled(ctx, doctorName, patientName); });
        }

        [Then("{string} has no examination order for {string}")]
        public Task NoOrder(PickleContext ctx, string doctorName, string patientName)
        {
            return OnMain(() =>
            {
                FloatMenuOption option = Option(ctx, doctorName, patientName);
                ctx.Assert(option == null, $"{doctorName} is offered \"{option?.Label}\"");
            });
        }

        [Then("the examination order of {string} for {string} is greyed out with {string}")]
        public Task GreyedOut(PickleContext ctx, string doctorName, string patientName, string why)
        {
            return OnMain(() => CheckGreyedOut(ctx, doctorName, patientName, why));
        }

        /// <summary>Compared with the game's own text for that long.</summary>
        [Then("the examination order of {string} for {string} shows {int} hours left")]
        public Task ShowsHoursLeft(PickleContext ctx, string doctorName, string patientName, int hours)
        {
            return OnMain(() => CheckGreyedOut(ctx, doctorName, patientName,
                "can be examined again in " + (hours * ExamRules.TicksPerHour).ToStringTicksToPeriod().StripTags()));
        }

        [Then("the examination order of {string} for {string} does not mention {string}")]
        public Task DoesNotMention(PickleContext ctx, string doctorName, string patientName, string text)
        {
            return OnMain(() =>
            {
                string label = Required(ctx, doctorName, patientName).Label.StripTags();
                ctx.Assert(label.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0, $"\"{label}\" mentions \"{text}\"");
            });
        }

        [When("{string} is ordered to examine {string}")]
        public Task Ordered(PickleContext ctx, string doctorName, string patientName)
        {
            return OnMain(() =>
            {
                Enabled(ctx, doctorName, patientName).action();
                Pawn doctor = Get(ctx, doctorName);
                ctx.Assert(doctor.CurJobDef == NoseDefOf.TNK_ExamineAfterAlert,
                    $"{doctorName} did not take the order; the job is {doctor.CurJobDef?.defName ?? "none"}");
            });
        }

        [Given("{string} has been drafted")]
        public Task Drafted(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.drafter != null, $"{name} cannot be drafted");
                pawn.drafter.Drafted = true;
                ctx.Require(pawn.Drafted, $"{name} did not stay drafted");
            });
        }

        [Given("{string} has been undrafted")]
        public Task Undrafted(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.drafter != null, $"{name} cannot be drafted");
                pawn.drafter.Drafted = false;
                ctx.Require(!pawn.Drafted, $"{name} stayed drafted");
            });
        }

        [Given("{string} has doctor work switched off in the Work tab")]
        public Task DoctorWorkOff(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(!pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor), $"{name} is barred from doctor work");
                pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                pawn.workSettings.SetPriority(WorkTypeDefOf.Doctor, 0);
                ctx.Require(pawn.workSettings.GetPriority(WorkTypeDefOf.Doctor) == 0, $"{name} still does doctor work");
            });
        }

        // ====================================================================================
        // The work and its result
        // ====================================================================================

        /// <summary>Looks after every tick, so that the game stops on the first one of the progress bar.</summary>
        [When("the game runs until {string} starts examining {string}, for at most {int} ticks", TimeoutSeconds = 600)]
        public async Task RunUntilExamining(PickleContext ctx, string doctorName, string patientName, int limit)
        {
            const int TicksPerChunk = 60;
            int ran = 0;
            bool started = false;
            while (!await OnMain(() =>
            {
                RequireMap(ctx);
                Pawn doctor = Get(ctx, doctorName);
                Pawn patient = Get(ctx, patientName);
                for (int i = 0; i < TicksPerChunk && ran < limit && !(started = IsExamining(doctor, patient)); i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                started = IsExamining(doctor, patient);
                return started || ran >= limit;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() => ctx.Assert(started, $"after {ran} ticks {doctorName} has not started examining "
                + $"{patientName}; the job is {Get(ctx, doctorName).CurJobDef?.defName ?? "none"}"));
        }

        [Then("the activity of {string} reads {string}")]
        public Task Activity(PickleContext ctx, string name, string text)
        {
            return OnMain(() =>
            {
                string report = Get(ctx, name).jobs.curDriver?.GetReport().StripTags().TrimEnd('.') ?? "";
                ctx.Assert(string.Equals(report, text, StringComparison.OrdinalIgnoreCase),
                    $"the activity of {name} reads \"{report}\", not \"{text}\"");
            });
        }

        [When("{string} finishes examining {string} with a roll of {float}")]
        public Task Finishes(PickleContext ctx, string doctorName, string patientName, float roll)
        {
            return OnMain(() =>
            {
                Pawn patient = Get(ctx, patientName);
                ctx.Require(Examination.Unidentified(patient).Count > 0, $"{patientName} has no open alert to examine");
                Examination.Finish(Get(ctx, doctorName), patient, roll);
            });
        }

        [Then("there is a success letter for {string} by {string} naming {string}")]
        public Task SuccessLetter(PickleContext ctx, string patientName, string doctorName, string defName)
        {
            return OnMain(() =>
            {
                Pawn patient = Get(ctx, patientName);
                Pawn doctor = Get(ctx, doctorName);
                string label = Condition(ctx, defName).label;
                List<Letter> letters = SuccessLetters(patient).ToList();
                ctx.Assert(letters.Any(l => Label(l) == Title(patient) && Contains(Named(l, doctor, patient), label)),
                    $"no success letter for {patientName} by {doctorName} names \"{label}\"; there are: "
                    + string.Join(" | ", letters.Select(l => Label(l) + " / " + Text(l))));
            });
        }

        [Then("the newest success letter for {string} names {string}")]
        public Task NewestNames(PickleContext ctx, string patientName, string defName)
        {
            return OnMain(() => CheckNewest(ctx, patientName, defName, true));
        }

        [Then("the newest success letter for {string} does not name {string}")]
        public Task NewestDoesNotName(PickleContext ctx, string patientName, string defName)
        {
            return OnMain(() => CheckNewest(ctx, patientName, defName, false));
        }

        [Then("there is a failure message for {string} by {string}")]
        public Task FailureMessage(PickleContext ctx, string patientName, string doctorName)
        {
            return OnMain(() =>
            {
                Pawn patient = Get(ctx, patientName);
                string wanted = FailureText(Get(ctx, doctorName), patient).CapitalizeFirst();
                List<string> messages = Messaged().Select(m => m.text.StripTags()).ToList();
                ctx.Assert(messages.Contains(wanted), $"no message reads \"{wanted}\"; there are: " + string.Join(" | ", messages));
            });
        }

        [Then("there is an examination result for {string}")]
        public Task Result(PickleContext ctx, string patientName)
        {
            return OnMain(() => ctx.Assert(Results(Get(ctx, patientName)).Count > 0,
                $"there is no success letter or failure message for {patientName}"));
        }

        [Then("there is no examination result for {string}")]
        public Task NoResult(PickleContext ctx, string patientName)
        {
            return OnMain(() =>
            {
                List<string> results = Results(Get(ctx, patientName));
                ctx.Assert(results.Count == 0, $"there is a result for {patientName}: " + string.Join(" | ", results));
            });
        }

        // ====================================================================================
        // Cooldown and conditions
        // ====================================================================================

        [Then("{string} has {int} hours of examination cooldown left")]
        public Task HoursLeft(PickleContext ctx, string name, int hours)
        {
            return OnMain(() =>
            {
                int ticks = Examination.CooldownTicksLeft(Get(ctx, name));
                int left = (ticks + ExamRules.TicksPerHour - 1) / ExamRules.TicksPerHour;
                ctx.Assert(left == hours, $"{name} has {left} hours of cooldown left ({ticks} ticks), not {hours}");
            });
        }

        [Then("{string} has no examination cooldown")]
        public Task NoCooldown(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int ticks = Examination.CooldownTicksLeft(Get(ctx, name));
                ctx.Assert(ticks == 0, $"{name} has {ticks} ticks of cooldown left");
            });
        }

        [Given("the examination cooldown is set to {int} hours")]
        public Task SetCooldown(PickleContext ctx, int hours)
        {
            return OnMain(() =>
            {
                ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
                ctx.Require(hours >= ExamRules.MinCooldownHours && hours <= ExamRules.MaxCooldownHours,
                    $"the options don't allow a cooldown of {hours} hours");
                TheNoseKnowsMod.Settings.cooldownHours = hours;
            });
        }

        [When("the game clock moves on {int} hours without running")]
        public Task ClockMoves(PickleContext ctx, int hours)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + hours * ExamRules.TicksPerHour);
            });
        }

        [When("the condition {string} on {string} is noted")]
        public Task Note(PickleContext ctx, string defName, string name)
        {
            return OnMain(() => { noted = State(ctx, defName, name); });
        }

        [Then("the condition {string} on {string} is as noted")]
        public Task AsNoted(PickleContext ctx, string defName, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(noted != null, "nothing was noted");
                string now = State(ctx, defName, name);
                ctx.Assert(now == noted, $"{defName} on {name} was {noted} and is now {now}");
            });
        }

        [Given("{string} has a test condition that can never show, switched on for the dogs")]
        public Task NeverShownCondition(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(NeverShown);
                if (def == null)
                {
                    def = new HediffDef
                    {
                        defName = NeverShown,
                        label = NeverShown,
                        description = "A condition made by the tests.",
                        hediffClass = typeof(NeverShownHediff),
                    };
                    DefDatabase<HediffDef>.Add(def);
                }

                Pawn pawn = Get(ctx, name);
                pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn));
                ctx.Require(pawn.health.hediffSet.GetFirstHediffOfDef(def) != null, $"{name} did not get {NeverShown}");
                ActiveLists.SetCondition(NeverShown, true);
            });
        }

        // ====================================================================================
        // A doctor's own examination, and doctors left to their work
        // ====================================================================================

        /// <summary>The recipe behind the entry on the Operations tab.</summary>
        private const string Operation = "TNK_ExamineAfterAlertOperation";

        [Given("{string} has self-tend switched off")]
        public Task SelfTendOff(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(pawn.playerSettings != null, $"{name} has no player settings");
                pawn.playerSettings.selfTend = false;
                ctx.Require(!pawn.playerSettings.selfTend, $"{name} still tends themselves");
            });
        }

        /// <summary>No line that can be clicked; the pawn need not be able to take orders at all.</summary>
        [Then("{string} can't be given the self-examination order")]
        public Task NoSelfOrder(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                Pawn pawn = Get(ctx, name);
                List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, pawn.DrawPos,
                    out FloatMenuContext _);
                ctx.Assert(!options.Any(o => !o.Disabled && o.Label.StripTags() == Line(pawn, pawn)),
                    $"{name} can be ordered to examine themselves");
            });
        }

        [Given("{string} is ready to work as a doctor")]
        public Task ReadyDoctor(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = Get(ctx, name);
                ctx.Require(!pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor), $"{name} is barred from doctor work");
                pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                foreach (WorkTypeDef work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                {
                    if (!pawn.WorkTypeIsDisabled(work))
                    {
                        pawn.workSettings.SetPriority(work, work == WorkTypeDefOf.Doctor ? 1 : 0);
                    }
                }

                for (int hour = 0; pawn.timetable != null && hour < 24; hour++)
                {
                    pawn.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
                }

                foreach (Need need in pawn.needs.AllNeeds)
                {
                    need.CurLevelPercentage = 1f;
                }

                if (pawn.drafter != null)
                {
                    pawn.drafter.Drafted = false;
                }

                // Not the priority number: with manual priorities off, the game gives 3 for any work switched on.
                ctx.Require(pawn.workSettings.WorkIsActive(WorkTypeDefOf.Doctor) && !pawn.Drafted && !pawn.Downed,
                    $"{name} is not ready to work as a doctor");
            });
        }

        [Then("the Operations tab of {string} does not list the examination")]
        public Task NotListed(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int entries = Get(ctx, name).BillStack.Bills.Count(b => b.recipe.defName == Operation);
                ctx.Assert(entries == 0, $"{name} has {entries} examination entries");
            });
        }

        // ====================================================================================
        // Shared
        // ====================================================================================

        /// <summary>The order's line in the contract's words.</summary>
        internal static string Line(Pawn doctor, Pawn patient) => doctor == patient
            ? "Do a self-examination after the dog's alert"
            : $"Examine {patient.LabelShort} after the dog's alert";

        private static string FailureText(Pawn doctor, Pawn patient) => doctor == patient
            ? $"{doctor.LabelShort} did a self-examination but couldn't identify the condition."
            : $"{doctor.LabelShort} examined {patient.LabelShort} but couldn't identify the condition.";

        /// <summary>Our line in the menu the game builds for a right click on the patient, or null.</summary>
        private static FloatMenuOption Option(PickleContext ctx, string doctorName, string patientName)
        {
            RequireMap(ctx);
            Pawn doctor = Get(ctx, doctorName);
            Pawn patient = Get(ctx, patientName);
            List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { doctor },
                patient.SpawnedParentOrMe.DrawPos, out FloatMenuContext context);

            // Without these an absent line would prove nothing.
            ctx.Require(context != null && context.FirstSelectedPawn == doctor, $"{doctorName} can't be given orders");
            ctx.Require(!patient.Spawned || context.ClickedPawns.Contains(patient), $"the right click missed {patientName}");

            string line = Line(doctor, patient);
            List<FloatMenuOption> ours = options
                .Where(o => o.Label.StripTags() == line || o.Label.StripTags().StartsWith(line + ": "))
                .ToList();
            ctx.Assert(ours.Count <= 1, $"{ours.Count} lines read \"{line}\"");
            return ours.FirstOrDefault();
        }

        private static FloatMenuOption Required(PickleContext ctx, string doctorName, string patientName)
        {
            FloatMenuOption option = Option(ctx, doctorName, patientName);
            ctx.Assert(option != null, $"{doctorName} has no examination order for {patientName}");
            return option;
        }

        private static FloatMenuOption Enabled(PickleContext ctx, string doctorName, string patientName)
        {
            FloatMenuOption option = Required(ctx, doctorName, patientName);
            ctx.Assert(!option.Disabled, $"the order is greyed out: \"{option.Label}\"");
            return option;
        }

        private static void CheckGreyedOut(PickleContext ctx, string doctorName, string patientName, string why)
        {
            FloatMenuOption option = Required(ctx, doctorName, patientName);
            string label = option.Label.StripTags();
            ctx.Assert(option.Disabled, $"the order is not greyed out: \"{label}\"");
            ctx.Assert(label.Contains(why), $"the order reads \"{label}\", without \"{why}\"");
        }

        private static bool IsExamining(Pawn doctor, Pawn patient) =>
            doctor.jobs.curDriver is JobDriver_ExamineAfterAlert driver && driver.Examining
            && doctor.CurJob.targetA.Thing == patient;

        private static HediffDef Condition(PickleContext ctx, string defName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no condition \"{defName}\"");
            return def;
        }

        /// <summary>What an examination must leave alone.</summary>
        private static string State(PickleContext ctx, string defName, string name)
        {
            Pawn pawn = Get(ctx, name);
            HediffDef def = Condition(ctx, defName);
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            ctx.Assert(hediff != null, $"{name} does not have {defName}");
            HediffComp_TendDuration tend = hediff.TryGetComp<HediffComp_TendDuration>();
            return $"severity {hediff.Severity}, part {hediff.Part?.Label ?? "none"}, "
                + (tend == null ? "not tendable" : $"tended {tend.IsTended} ({tend.tendQuality}, {tend.tendTicksLeft})")
                + $", immunity {pawn.health.immunity.GetImmunity(def)}";
        }

        private static IEnumerable<Letter> SuccessLetters(Pawn patient) =>
            Find.Archive.ArchivablesListForReading.OfType<Letter>().Where(l => l.def == NoseDefOf.TNK_Identified
                && l.lookTargets != null && l.lookTargets.TryGetPrimaryTarget().Thing == patient);

        private static IEnumerable<Message> Messaged() => Find.Archive.ArchivablesListForReading.OfType<Message>();

        /// <summary>The success letters and failure messages about a patient.</summary>
        internal static List<string> Results(Pawn patient)
        {
            string failed = $" examined {patient.LabelShort} but couldn't identify the condition.";
            string selfFailed = FailureText(patient, patient).CapitalizeFirst();
            return SuccessLetters(patient).Select(Text)
                .Concat(Messaged().Select(m => m.text.StripTags())
                    .Where(t => t.EndsWith(failed) || t == selfFailed))
                .ToList();
        }

        private static string Title(Pawn patient) => $"Identified: {patient.LabelShort.CapitalizeFirst()}";

        /// <summary>The list of conditions in the contract's sentence, or null if the letter's text is another.</summary>
        private static string Named(Letter letter, Pawn doctor, Pawn patient)
        {
            string did = doctor == patient ? "did a self-examination" : $"examined {patient.LabelShort}";
            string start = $"{doctor.LabelShort} {did} and found out what the dogs were alerting to: ".CapitalizeFirst();
            string text = Text(letter);
            return text != null && text.StartsWith(start) && text.EndsWith(".")
                ? text.Substring(start.Length, text.Length - start.Length - 1)
                : null;
        }

        // Ignoring case: translating capitalizes what follows a colon.
        private static bool Contains(string list, string label) =>
            list != null && list.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void CheckNewest(PickleContext ctx, string patientName, string defName, bool wanted)
        {
            Pawn patient = Get(ctx, patientName);
            string label = Condition(ctx, defName).label;
            Letter newest = SuccessLetters(patient).OrderBy(l => l.arrivalTick).LastOrDefault();
            ctx.Assert(newest != null, $"there is no success letter for {patientName}");
            string text = Text(newest);
            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            ctx.Assert(colon >= 0, $"the letter lists no conditions: \"{text}\"");
            ctx.Assert(Contains(text.Substring(colon + 2), label) == wanted,
                $"the newest success letter {(wanted ? "does not name" : "names")} \"{label}\": \"{text}\"");
        }

        private static string Label(Letter letter) => letter.Label.RawText.StripTags();

        private static string Text(Letter letter) => (letter as ChoiceLetter)?.Text.RawText.StripTags();
    }
}
