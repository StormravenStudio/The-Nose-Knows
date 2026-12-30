using HarmonyLib;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Adding our operation puts our own bill on the list, and skips the game's handling with its messages
    /// about missing medical beds.
    /// </summary>
    internal static class Patch_CreateSurgeryBill_ExamineAfterAlert
    {
        /// <summary>Without the patch the operation is never offered.</summary>
        public static bool Applied { get; private set; }

        public static void Apply(Harmony harmony)
        {
            var target = AccessTools.Method(typeof(HealthCardUtility), nameof(HealthCardUtility.CreateSurgeryBill));
            if (target == null)
            {
                Log.Warning("[The Nose Knows] HealthCardUtility.CreateSurgeryBill was not found. The examination "
                    + "can't be added on the Operations tab; the right-click order still works.");
                return;
            }

            harmony.Patch(target,
                prefix: new HarmonyMethod(typeof(Patch_CreateSurgeryBill_ExamineAfterAlert), nameof(Prefix)));
            Applied = true;
        }

        private static bool Prefix(Pawn medPawn, RecipeDef recipe, ref Bill_Medical __result)
        {
            if (recipe?.Worker is not Recipe_ExamineAfterAlert)
            {
                return true;
            }

            Bill_ExamineAfterAlert bill = Bill_ExamineAfterAlert.On(medPawn);
            // A menu can be older than the news: nothing is added once there is nothing left to find out, and
            // no bill is returned. The game uses the result only for other recipes.
            if (bill == null && Examination.CanBeExamined(medPawn))
            {
                bill = new Bill_ExamineAfterAlert(recipe);
                medPawn.BillStack.AddBill(bill);
            }

            __result = bill;
            return false;
        }
    }
}
