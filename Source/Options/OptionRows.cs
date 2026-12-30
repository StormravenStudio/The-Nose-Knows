using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TheNoseKnows
{
    /// <summary>One condition or animal in the options.</summary>
    internal sealed class OptionRow
    {
        public readonly string DefName;
        public readonly string Name;
        public readonly string Mod;

        /// <summary>The name in lower case, so that a search doesn't work it out again for every row.</summary>
        public readonly string SearchText;

        public OptionRow(string defName, string name, string mod)
        {
            DefName = defName;
            Name = name;
            Mod = mod;
            SearchText = name.ToLowerInvariant();
        }
    }

    /// <summary>The rows of the options lists (research.md, R10).</summary>
    internal static class OptionRows
    {
        /// <summary>Every condition but our own note on the health tab.</summary>
        public static List<OptionRow> Conditions() =>
            Make(DefDatabase<HediffDef>.AllDefsListForReading.Where(d => d != NoseDefOf.TNK_DogMedicalAlerted));

        public static List<OptionRow> Animals() =>
            Make(DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.race != null && d.race.Animal));

        /// <summary>The rows of one mod (null for all) whose name holds the text, capitals or not.</summary>
        public static void Filter(List<OptionRow> all, string search, string mod, Predicate<OptionRow> wanted,
            List<OptionRow> into)
        {
            string text = search.ToLowerInvariant();
            into.Clear();
            foreach (OptionRow row in all)
            {
                if ((mod == null || row.Mod == mod)
                    && (text.Length == 0 || row.SearchText.Contains(text, StringComparison.Ordinal))
                    && (wanted == null || wanted(row)))
                {
                    into.Add(row);
                }
            }
        }

        private static List<OptionRow> Make(IEnumerable<Def> defs)
        {
            string unknown = "TNK_UnknownMod".Translate();
            return defs
                .Select(d => new OptionRow(d.defName, d.label.NullOrEmpty() ? d.defName : d.label,
                    d.modContentPack?.Name ?? unknown))
                .OrderBy(r => r.Mod, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.SearchText, StringComparer.Ordinal)
                .ToList();
        }
    }
}
