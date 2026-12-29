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
            Patch_CanAssignToTrain_Sniffing.Apply(harmony);
            Patch_TrainingPostLoad_KeepSniffing.Apply(harmony);
            XenomorphEmbryos.Find();
            SniffingLevel.Prepare();

            // Queued, so that it runs after the other mods' startup code and the skill is the last one.
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                ActiveLists.CreateSniffing();
                ActiveLists.Rebuild();
            });
        }
    }
}
