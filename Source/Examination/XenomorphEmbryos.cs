using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Aliens: Xenomorph hides its embryos in a way <see cref="Hediff.SetVisible"/> doesn't undo. Its own
    /// public method does, and is called by name so that the mod isn't needed.
    /// </summary>
    internal static class XenomorphEmbryos
    {
        private const string ModId = "Sinet.AlienXenomorphs";
        private const string CompName = "AvP.HediffComp_XenoEmbryo";

        private static MethodInfo reveal;

        /// <summary>Looks the method up once, at startup, when that mod is active.</summary>
        public static void Find()
        {
            if (ModLister.GetActiveModWithIdentifier(ModId, ignorePostfix: true) == null)
            {
                return;
            }

            Type comp = AccessTools.TypeByName(CompName);
            reveal = comp == null ? null : AccessTools.Method(comp, "Reveal", Type.EmptyTypes);
            if (reveal == null)
            {
                Log.Warning($"[The Nose Knows] {CompName}.Reveal was not found. An examination still names an "
                    + "Aliens: Xenomorph embryo, but it may stay hidden on the health tab.");
            }
        }

        public static void Reveal(Hediff hediff)
        {
            if (reveal == null || !(hediff is HediffWithComps withComps) || withComps.comps == null)
            {
                return;
            }

            foreach (HediffComp comp in withComps.comps)
            {
                if (!reveal.DeclaringType.IsInstanceOfType(comp))
                {
                    continue;
                }

                try
                {
                    reveal.Invoke(comp, null);
                }
                catch (Exception e)
                {
                    reveal = null;
                    Log.Warning($"[The Nose Knows] {CompName}.Reveal failed, and is not called again until the "
                        + "game restarts. An examination still names an Aliens: Xenomorph embryo, but it may stay "
                        + $"hidden on the health tab. {e.InnerException ?? e}");
                    return;
                }
            }
        }
    }
}
