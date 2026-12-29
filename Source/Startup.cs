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
            Patch_CanAssignToTrain_Sniffing.Apply(new Harmony(TheNoseKnowsMod.Instance.Content.PackageId));
            XenomorphEmbryos.Find();

            // Queued, so that it runs after the other mods' startup code and the skill is the last one.
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                ActiveLists.CreateSniffing();
                ActiveLists.Rebuild();
            });
        }
    }
}
