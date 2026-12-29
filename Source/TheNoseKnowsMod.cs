using System.Runtime.CompilerServices;
using UnityEngine;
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

        private NoseSettingsWindow window;

        /// <summary>The state of the open options window.</summary>
        internal NoseSettingsWindow Window => window ?? (window = new NoseSettingsWindow());

        /// <summary>Forgets the search, filter and page, so that the next opening starts afresh.</summary>
        internal void ResetWindow() => window = null;

        public override string SettingsCategory() => "TNK_OptionsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect) => Window.Draw(inRect);

        /// <summary>The game calls this when the options window closes.</summary>
        public override void WriteSettings()
        {
            base.WriteSettings();
            ResetWindow();
        }
    }
}
