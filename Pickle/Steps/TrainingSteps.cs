using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static TheNoseKnows.Steps.Harness;
using static TheNoseKnows.Steps.TestPawns;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps of User Story 5: the Sniffing skill and teaching it.</summary>
    [PickleSteps]
    public class TrainingSteps
    {
        [Then("{string} can be trained in Sniffing")]
        public Task CanBeTrained(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                AcceptanceReport answer = Training(ctx, name).CanAssignToTrain(Sniffing(ctx), out bool visible);
                ctx.Assert(answer.Accepted && visible,
                    $"{name} is not offered Sniffing: accepted {answer.Accepted} ({answer.Reason}), shown {visible}");
            });
        }

        [Then("{string} cannot be trained in Sniffing")]
        public Task CannotBeTrained(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                AcceptanceReport answer = Training(ctx, name).CanAssignToTrain(Sniffing(ctx), out bool visible);
                ctx.Assert(!answer.Accepted && !visible,
                    $"{name} is offered Sniffing: accepted {answer.Accepted}, shown {visible}");
            });
        }

        [Given("{string} has been taught Sniffing completely")]
        public Task TaughtCompletely(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_TrainingTracker training = Training(ctx, name);
                training.Train(Sniffing(ctx), null, complete: true);
                ctx.Require(training.HasLearned(Sniffing(ctx)), $"{name} did not learn Sniffing");
            });
        }

        [Then("{string} knows Sniffing completely")]
        public Task KnowsCompletely(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(Training(ctx, name).HasLearned(Sniffing(ctx)), $"{name} does not know Sniffing"));
        }

        [Given("{string} has learned {int} steps of Sniffing")]
        public Task LearnedSteps(PickleContext ctx, string name, int steps)
        {
            return OnMain(() =>
            {
                TrainableDef skill = Sniffing(ctx);
                ctx.Require(steps > 0 && steps < skill.steps, $"{steps} is not a part of {skill.steps} steps");
                Pawn_TrainingTracker training = Training(ctx, name);
                for (int i = 0; i < steps; i++)
                {
                    training.Train(skill, null);
                }

                int learned = Steps(ctx, training, skill);
                ctx.Require(learned == steps && !training.HasLearned(skill),
                    $"{name} has {learned} steps of Sniffing, not {steps}");
            });
        }

        [When("the dogs sniff once with rolls only a trained dog can win")]
        public Task SniffTrainedOnly(PickleContext ctx)
        {
            return OnMain(() =>
            {
                float untrained = SniffRules.NoticeChance(false);
                float trained = SniffRules.NoticeChance(true);
                ctx.Require(trained > untrained, "a trained dog's chance is not above an untrained one's");
                float between = (untrained + trained) / 2f;
                SniffTracker.Instance.Scan(RequireMap(ctx), dog => between);
            });
        }

        [Given("{string} has {string} at level {int} with {int} flames")]
        public Task HasSkill(PickleContext ctx, string name, string skillName, int level, int flames)
        {
            return OnMain(() =>
            {
                SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(skillName);
                ctx.Require(def != null, $"there is no skill \"{skillName}\"");
                ctx.Require(flames >= 0 && flames <= 2, "a skill has 0 to 2 flames");
                SkillRecord skill = Get(ctx, name).skills.GetSkill(def);
                ctx.Require(!skill.TotallyDisabled, $"{name} cannot use {skillName}");
                skill.Level = level;
                skill.passion = (Passion)flames;
            });
        }

        [Given("a colony animal of kind {string} called {string} stands at \\({int}, {int}\\)")]
        public Task ColonyAnimal(PickleContext ctx, string kind, string name, int x, int z)
        {
            return OnMain(() =>
            {
                PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(kind);
                ctx.Require(def != null, $"there is no pawn kind \"{kind}\"");
                Spawn(ctx, Grown(def, Faction.OfPlayer), name, x, z);
            });
        }

        /// <summary>Animal work is all the handler does, and Sniffing all the dog is to learn.</summary>
        [Given("the handler {string} is set to teach {string} Sniffing")]
        public Task SetToTeach(PickleContext ctx, string handlerName, string name)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Pawn handler = Get(ctx, handlerName);
                WorkTypeDef handling = DefDatabase<WorkTypeDef>.GetNamed("Handling");
                ctx.Require(!handler.WorkTypeIsDisabled(handling), $"{handlerName} cannot do animal work");
                handler.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                foreach (WorkTypeDef work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                {
                    if (!handler.WorkTypeIsDisabled(work))
                    {
                        handler.workSettings.SetPriority(work, work == handling ? 1 : 0);
                    }
                }

                Pawn dog = Get(ctx, name);
                Pawn_TrainingTracker training = Training(ctx, name);
                training.Train(TrainableDefOf.Tameness, null, complete: true);
                foreach (TrainableDef other in DefDatabase<TrainableDef>.AllDefsListForReading)
                {
                    training.SetWantedRecursive(other, false);
                }

                training.SetWantedRecursive(Sniffing(ctx), true);

                Thing kibble = ThingMaker.MakeThing(ThingDefOf.Kibble);
                kibble.stackCount = kibble.def.stackLimit;
                ctx.Require(GenPlace.TryPlaceThing(kibble, dog.Position, map, ThingPlaceMode.Near),
                    "there is no room for kibble");
                handler.jobs?.StopAll();
            });
        }

        [When("the game runs until {string} has learned a step of Sniffing, for at most {int} ticks", TimeoutSeconds = 840)]
        public async Task RunUntilStep(PickleContext ctx, string name, int limit)
        {
            const int TicksPerChunk = 250;
            int ran = 0;
            while (!await OnMain(() =>
            {
                Pawn_TrainingTracker training = Training(ctx, name);
                TrainableDef skill = Sniffing(ctx);
                for (int i = 0; i < TicksPerChunk && ran < limit && Steps(ctx, training, skill) == 0; i++)
                {
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= limit || Steps(ctx, training, skill) > 0;
            }))
            {
                await ctx.WaitFrames(1);
            }

            await OnMain(() => ctx.Assert(Steps(ctx, Training(ctx, name), Sniffing(ctx)) > 0,
                $"after {ran} ticks {name} has learned no step of Sniffing"));
        }

        /// <summary>The steps learned of one skill. The game keeps them to itself, in the one table of
        /// numbers by skill.</summary>
        private static int Steps(PickleContext ctx, Pawn_TrainingTracker training, TrainableDef skill)
        {
            FieldInfo table = AccessTools.GetDeclaredFields(typeof(Pawn_TrainingTracker))
                .SingleOrDefault(f => f.FieldType == typeof(DefMap<TrainableDef, int>));
            ctx.Require(table != null, "the game's table of learned steps was not found");
            return ((DefMap<TrainableDef, int>)table.GetValue(training))[skill];
        }

        private static TrainableDef Sniffing(PickleContext ctx)
        {
            ctx.Require(ActiveLists.Sniffing != null, "the Sniffing skill was not made");
            return ActiveLists.Sniffing;
        }

        private static Pawn_TrainingTracker Training(PickleContext ctx, string name)
        {
            Pawn pawn = Get(ctx, name);
            ctx.Require(pawn.training != null, $"{name} cannot be trained at all");
            return pawn.training;
        }
    }
}
