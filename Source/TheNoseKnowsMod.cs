using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("RuleTests")]
[assembly: InternalsVisibleTo("TheNoseKnows.Steps")]

namespace TheNoseKnows
{
    public class TheNoseKnowsMod : Mod
    {
        internal static TheNoseKnowsMod Instance { get; private set; }

        internal static NoseSettings Settings { get; set; }

        public TheNoseKnowsMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<NoseSettings>();
        }
    }
}
