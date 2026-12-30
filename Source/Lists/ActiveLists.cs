using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>The lists in use as Defs, and which animals have the Sniffing skill. Never saved.</summary>
    internal static class ActiveLists
    {
        private const string SniffingDefName = "TNK_Sniffing";

        public static HashSet<HediffDef> Conditions { get; private set; } = new HashSet<HediffDef>();

        public static HashSet<ThingDef> Dogs { get; private set; } = new HashSet<ThingDef>();

        /// <summary>The skill, once <see cref="CreateSniffing"/> has run.</summary>
        public static TrainableDef Sniffing { get; private set; }

        public static void SetCondition(string defName, bool wanted)
        {
            TheNoseKnowsMod.Settings.SwitchCondition(defName, wanted);
            Rebuild();
        }

        public static void SetDog(string defName, bool wanted)
        {
            TheNoseKnowsMod.Settings.SwitchDog(defName, wanted);
            Rebuild();
            StopTeachingOthers();
        }

        /// <summary>Back to the starting list: every change the player made to it is dropped.</summary>
        public static void ResetConditions()
        {
            TheNoseKnowsMod.Settings.conditionsOn.Clear();
            TheNoseKnowsMod.Settings.conditionsOff.Clear();
            Rebuild();
        }

        public static void ResetDogs()
        {
            TheNoseKnowsMod.Settings.dogsOn.Clear();
            TheNoseKnowsMod.Settings.dogsOff.Clear();
            Rebuild();
            StopTeachingOthers();
        }

        /// <summary>
        /// Unticks "teach Sniffing" on animals that no longer have the skill, as loading a game would. What they
        /// have learned stays.
        /// </summary>
        private static void StopTeachingOthers()
        {
            if (Sniffing == null || Current.Game == null)
            {
                return;
            }

            foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
            {
                if (pawn.training != null && !Dogs.Contains(pawn.def) && pawn.training.GetWanted(Sniffing))
                {
                    pawn.training.SetWantedRecursive(Sniffing, false);
                }
            }
        }

        /// <summary>Works the lists out from the settings. Names that don't exist now are skipped silently.</summary>
        public static void Rebuild()
        {
            NoseSettings settings = TheNoseKnowsMod.Settings;

            Conditions = new HashSet<HediffDef>(ListRules
                .Effective(StarterLists.Conditions, settings.conditionsOn, settings.conditionsOff)
                .Select(DefDatabase<HediffDef>.GetNamedSilentFail)
                // Never our own note, whatever the settings say.
                .Where(d => d != null && d != NoseDefOf.TNK_DogMedicalAlerted), ByReference<HediffDef>.Instance);

            Dogs = new HashSet<ThingDef>(ListRules
                .Effective(StarterLists.Animals, settings.dogsOn, settings.dogsOff)
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d?.race != null && d.race.Animal), ByReference<ThingDef>.Instance);

            GiveSkillToDogs();
        }

        /// <summary>
        /// Makes the skill in code, after every Def has loaded, so that it is the last one. A dog's training is
        /// saved by position in the list of skills: a skill in the middle would shift that of skills after it.
        /// </summary>
        public static void CreateSniffing()
        {
            TrainableDef skill = DefDatabase<TrainableDef>.GetNamedSilentFail(SniffingDefName);
            if (skill == null)
            {
                skill = new TrainableDef
                {
                    // The name must not change after release.
                    defName = SniffingDefName,
                    label = "TNK_SniffingLabel".Translate(),
                    description = "TNK_SniffingDescription".Translate(),
                    icon = "TheNoseKnows/Sniffing",
                    listPriority = 0,
                    difficulty = 200,
                    steps = SniffRules.Levels,
                    prerequisites = new List<TrainableDef> { TrainableDefOf.Tameness },
                    specialTrainable = true,
                    modContentPack = TheNoseKnowsMod.Instance.Content,
                    shortHash = FreeShortHash(),
                };
                skill.ResolveReferences();
                skill.PostLoad();
                DefDatabase<TrainableDef>.Add(skill);
                TrainableUtility.Reset();
            }

            Sniffing = skill;
        }

        /// <summary>The game gives short hashes out while loading, before this Def exists.</summary>
        private static ushort FreeShortHash()
        {
            var taken = new HashSet<ushort>(DefDatabase<TrainableDef>.AllDefsListForReading.Select(d => d.shortHash));
            var hash = (ushort)GenText.StableStringHash(SniffingDefName);
            while (hash == 0 || taken.Contains(hash))
            {
                hash++;
            }

            return hash;
        }

        /// <summary>Exactly the listed animals have the skill. What a dog has learned stays on the dog.</summary>
        private static void GiveSkillToDogs()
        {
            if (Sniffing == null)
            {
                return;
            }

            // Take it off first: should two animals share their race settings, a listed one then still has it.
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                def.race?.specialTrainables?.Remove(Sniffing);
            }

            foreach (ThingDef dog in Dogs)
            {
                if (dog.race.specialTrainables == null)
                {
                    dog.race.specialTrainables = new List<TrainableDef>();
                }

                if (!dog.race.specialTrainables.Contains(Sniffing))
                {
                    dog.race.specialTrainables.Add(Sniffing);
                }
            }

            TrainableUtility.Reset();
        }
    }
}
