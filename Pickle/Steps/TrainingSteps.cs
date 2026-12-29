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
                int learned = Steps(ctx, training, Sniffing(ctx));
                ctx.Require(training.HasLearned(Sniffing(ctx)) && learned == SniffRules.Levels,
                    $"{name} did not learn Sniffing completely: {learned} steps");
            });
        }

        [Then("{string} knows Sniffing completely")]
        public Task KnowsCompletely(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_TrainingTracker training = Training(ctx, name);
                int learned = Steps(ctx, training, Sniffing(ctx));
                ctx.Assert(training.HasLearned(Sniffing(ctx)) && learned == SniffRules.Levels,
                    $"{name} does not know Sniffing completely: {learned} steps");
            });
        }

        /// <summary>Sets the dog to exactly that level, upwards or downwards. The game only counts up, so the
        /// tables are written to directly.</summary>
        [Given("{string} has learned {int} steps of Sniffing")]
        public Task LearnedSteps(PickleContext ctx, string name, int steps)
        {
            return OnMain(() =>
            {
                TrainableDef skill = Sniffing(ctx);
                ctx.Require(steps >= 0 && steps <= skill.steps, $"{steps} is not a level of {skill.steps} steps");
                Pawn_TrainingTracker training = Training(ctx, name);
                StepTable(ctx, training)[skill] = steps;

                FieldInfo learnedField = AccessTools.Field(typeof(Pawn_TrainingTracker), "learned");
                ctx.Require(learnedField != null, "the game's table of learned skills was not found");
                ((DefMap<TrainableDef, bool>)learnedField.GetValue(training))[skill] = steps == skill.steps;

                int now = Steps(ctx, training, skill);
                ctx.Require(now == steps && training.HasLearned(skill) == (steps == skill.steps),
                    $"{name} has {now} steps of Sniffing, not {steps}");
            });
        }

        [Given("{string} is marked to learn Sniffing")]
        public Task MarkToLearn(PickleContext ctx, string name)
        {
            return OnMain(() => Training(ctx, name).SetWantedRecursive(Sniffing(ctx), true));
        }

        [Then("{string} is still marked to learn Sniffing")]
        public Task StillMarked(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(Training(ctx, name).GetWanted(Sniffing(ctx)),
                $"{name} is no longer marked to learn Sniffing"));
        }

        [Then("{string} knows exactly {int} steps of Sniffing")]
        public Task KnowsSteps(PickleContext ctx, string name, int steps)
        {
            return OnMain(() =>
            {
                int now = Steps(ctx, Training(ctx, name), Sniffing(ctx));
                ctx.Assert(now == steps, $"{name} has {now} steps of Sniffing, not {steps}");
            });
        }

        /// <summary>What a dog held for the skill before Sniffing when it was last noted.</summary>
        private static (string name, int steps, bool wanted, bool learned)? notedBefore;

        [Given("what {string} holds for the training skill before Sniffing is noted")]
        public Task NoteBefore(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                (int steps, bool wanted, bool learned, string _) = BeforeSniffing(ctx, name);
                notedBefore = (name, steps, wanted, learned);
            });
        }

        [Then("{string} holds nothing for the training skill before Sniffing")]
        public Task NothingBefore(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                (int steps, bool wanted, bool learned, string skill) = BeforeSniffing(ctx, name);
                ctx.Assert(steps == 0 && !wanted && !learned,
                    $"{name} has {steps} steps of {skill}, wanted {wanted}, learned {learned}");
            });
        }

        [Then("{string} holds what was noted for the training skill before Sniffing")]
        public Task NotedStillBefore(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(notedBefore?.name == name, $"nothing was noted for {name}");
                (int steps, bool wanted, bool learned, string skill) = BeforeSniffing(ctx, name);
                var noted = notedBefore.Value;
                ctx.Assert(steps == noted.steps && wanted == noted.wanted && learned == noted.learned,
                    $"{name} has {steps} steps of {skill}, wanted {wanted}, learned {learned}; before the reload "
                    + $"{noted.steps} steps, wanted {noted.wanted}, learned {noted.learned}");
            });
        }

        private static (int steps, bool wanted, bool learned, string skill) BeforeSniffing(PickleContext ctx,
            string name)
        {
            Pawn_TrainingTracker training = Training(ctx, name);
            TrainableDef before = DefDatabase<TrainableDef>.AllDefsListForReading[Sniffing(ctx).index - 1];
            return (Steps(ctx, training, before), training.GetWanted(before), training.HasLearned(before),
                before.defName);
        }

        [When("the dogs sniff once with a roll only Sniffing level {int} or higher can win")]
        public Task SniffFromLevel(PickleContext ctx, int level)
        {
            return OnMain(() =>
            {
                ctx.Require(level >= 1 && level <= SniffRules.Levels, $"there is no level {level} to win from");
                float below = SniffRules.NoticeChance(level - 1);
                float at = SniffRules.NoticeChance(level);
                ctx.Require(at > below, $"level {level} has no better chance than the one below");
                float between = (below + at) / 2f;
                SniffSteps.ScanRested(RequireMap(ctx), dog => between);
            });
        }

        [When("the dogs sniff once and every roll is the worst there is")]
        public Task SniffWorstRolls(PickleContext ctx)
        {
            return OnMain(() => SniffSteps.ScanRested(RequireMap(ctx), dog => 1f));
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

        /// <summary>For a step that gives losing rolls: at the last level every roll is a hit, so no dog
        /// meant to lose may be there.</summary>
        internal static void RequireCanLose(PickleContext ctx, Pawn winner = null)
        {
            foreach (Pawn dog in RequireMap(ctx).mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (dog != winner && dog.training != null && ActiveLists.Dogs.Contains(dog.def))
                {
                    ctx.Require(Steps(ctx, dog.training, Sniffing(ctx)) < SniffRules.Levels,
                        $"{dog.LabelShort} is meant to lose, but every roll of a fully trained dog is a hit");
                }
            }
        }

        /// <summary>The steps learned of one skill, read by the tests' own way, not the mod's.</summary>
        private static int Steps(PickleContext ctx, Pawn_TrainingTracker training, TrainableDef skill) =>
            StepTable(ctx, training)[skill];

        /// <summary>The game keeps the steps to itself, in the one table of numbers by skill.</summary>
        private static DefMap<TrainableDef, int> StepTable(PickleContext ctx, Pawn_TrainingTracker training)
        {
            FieldInfo table = AccessTools.GetDeclaredFields(typeof(Pawn_TrainingTracker))
                .SingleOrDefault(f => f.FieldType == typeof(DefMap<TrainableDef, int>));
            ctx.Require(table != null, "the game's table of learned steps was not found");
            return (DefMap<TrainableDef, int>)table.GetValue(training);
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
