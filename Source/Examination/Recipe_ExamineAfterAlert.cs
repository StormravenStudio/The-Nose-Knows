using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The examination in a patient's list of operations to add. The game only reads this to offer it; what
    /// goes on the list is our own bill, and our own work giver does the work.
    /// </summary>
    public class Recipe_ExamineAfterAlert : RecipeWorker
    {
        /// <summary>This runs for every game loaded; the warning is wanted once.</summary>
        private static bool warnedMissingField;

        /// <summary>Stays true while it is on the list: the game hides the whole Operations tab when a pawn
        /// has no recipe available.</summary>
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null) =>
            Patch_CreateSurgeryBill_ExamineAfterAlert.Applied
            && thing is Pawn patient
            && Current.Game?.GetComponent<SniffTracker>() != null
            && Examination.CanBeExamined(patient);

        public override AcceptanceReport AvailableReport(Thing thing, BodyPartRecord part = null)
        {
            if (!AvailableOnNow(thing, part))
            {
                return false;
            }

            return Bill_ExamineAfterAlert.On((Pawn)thing) != null
                ? "TNK_OperationListed".Translate().ToString()
                : true;
        }

        /// <summary>Gives the operation to every race of flesh and blood. Our own Def lists them, so no other
        /// mod's Def is changed. Does no harm when repeated.</summary>
        internal static void GiveToRaces()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("TNK_ExamineAfterAlertOperation");
            if (recipe == null)
            {
                return;
            }

            // A race's list of operations is made on first use; where that has happened, it is added to.
            var made = AccessTools.Field(typeof(ThingDef), "allRecipesCached");
            if (made == null && !warnedMissingField)
            {
                warnedMissingField = true;
                Log.Warning("[The Nose Knows] ThingDef.allRecipesCached was not found. Some animals may not be "
                    + "offered the examination as an operation.");
            }

            if (recipe.recipeUsers == null)
            {
                recipe.recipeUsers = new List<ThingDef>();
            }

            List<ThingDef> races = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < races.Count; i++)
            {
                ThingDef race = races[i];
                if (race.race == null || !race.race.IsFlesh)
                {
                    continue;
                }

                if (!recipe.recipeUsers.Contains(race))
                {
                    recipe.recipeUsers.Add(race);
                }

                if (made?.GetValue(race) is List<RecipeDef> recipes && !recipes.Contains(recipe))
                {
                    recipes.Add(recipe);
                }
            }
        }
    }
}
