using System;
using HarmonyLib;
using Verse;

namespace TheNoseKnows
{
    /// <summary>Runs once, after all Defs are loaded.</summary>
    [StaticConstructorOnStartup]
    internal static class Startup
    {
        static Startup()
        {
            var harmony = new Harmony(TheNoseKnowsMod.Instance.Content.PackageId);
            Try(harmony, Patch_CanAssignToTrain_Sniffing.Apply);
            Try(harmony, Patch_TrainingPostLoad_KeepSniffing.Apply);
            Try(harmony, Patch_Pawn_GetGizmos_SniffingButton.Apply);
            Try(harmony, Patch_CreateSurgeryBill_ExamineAfterAlert.Apply);
            XenomorphEmbryos.Find();
            SniffingLevel.Prepare();
            TrainingTables.Prepare();

            // Queued, so that it runs after the other mods' startup code and the skill is the last one.
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                ActiveLists.CreateSniffing();
                ActiveLists.Rebuild();
                Recipe_ExamineAfterAlert.GiveToRaces();
            });
        }

        /// <summary>One patch that fails must not stop the others, or the rest of the startup.</summary>
        private static void Try(Harmony harmony, Action<Harmony> patch)
        {
            try
            {
                patch(harmony);
            }
            catch (Exception e)
            {
                Log.Error($"[The Nose Knows] {patch.Method.DeclaringType?.Name} could not be applied: {e}");
            }
        }
    }
}
