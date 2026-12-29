using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace TheNoseKnows
{
    /// <summary>
    /// A searchable list with ticks, used by the Conditions and Dogs pages. The shown rows are worked out again
    /// only when the search, the mod or the ticks change, and only the rows in sight are drawn.
    /// </summary>
    internal sealed class OptionList
    {
        private const float RowHeight = 30f;

        private readonly string description;
        private readonly Func<OptionRow, bool> isTicked;
        private readonly Func<int> tickedCount;
        private readonly Action<string, bool> setTicked;
        private readonly Action reset;
        private readonly List<string> mods;

        private Vector2 scroll;
        private string countLabel;

        public OptionList(string description, List<OptionRow> rows, Func<OptionRow, bool> isTicked,
            Func<int> tickedCount, Action<string, bool> setTicked, Action reset)
        {
            this.description = description;
            this.isTicked = isTicked;
            this.tickedCount = tickedCount;
            this.setTicked = setTicked;
            this.reset = reset;
            All = rows;
            mods = rows.Select(r => r.Mod).Distinct().OrderBy(m => m, StringComparer.OrdinalIgnoreCase).ToList();
            Refilter();
        }

        public List<OptionRow> All { get; }

        public List<OptionRow> Shown { get; } = new List<OptionRow>();

        public IReadOnlyList<string> Mods => mods;

        public string Search { get; private set; } = "";

        /// <summary>The picked mod, or null for all.</summary>
        public string Mod { get; private set; }

        public bool OnlyTicked { get; private set; } = true;

        /// <summary>Starting to search switches "only show ticked" off: what is searched for is mostly not
        /// ticked yet. The player can switch it on again.</summary>
        public void SetSearch(string text)
        {
            text = text ?? "";
            if (text == Search)
            {
                return;
            }

            if (Search.Length == 0)
            {
                OnlyTicked = false;
            }

            Search = text;
            Refilter();
        }

        /// <summary>Picking a mod switches "only show ticked" off, so that all of its entries show.</summary>
        public void SetMod(string mod)
        {
            if (mod == Mod)
            {
                return;
            }

            if (mod != null)
            {
                OnlyTicked = false;
            }

            Mod = mod;
            Refilter();
        }

        public void SetOnlyTicked(bool only)
        {
            OnlyTicked = only;
            Refilter();
        }

        public void Switch(OptionRow row, bool ticked)
        {
            setTicked(row.DefName, ticked);
            Refilter(false);
        }

        public void BackToStart()
        {
            reset();
            Refilter();
        }

        private void Refilter(bool toTop = true)
        {
            OptionRows.Filter(All, Search, Mod, OnlyTicked ? new Predicate<OptionRow>(isTicked) : null, Shown);
            countLabel = "TNK_TickedCount".Translate(tickedCount().Named("COUNT"));
            if (toTop)
            {
                scroll = Vector2.zero;
            }
        }

        public void Draw(Rect rect)
        {
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 24f), description);
            DrawFilters(new Rect(rect.x, rect.y + 34f, rect.width, 30f));

            var button = new Rect(rect.x, rect.yMax - 30f, 220f, 30f);
            DrawRows(new Rect(rect.x, rect.y + 78f, rect.width, button.y - 10f - (rect.y + 78f)));
            if (Widgets.ButtonText(button, "TNK_BackToStart".Translate()))
            {
                BackToStart();
            }
        }

        private void DrawFilters(Rect rect)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(rect.x, rect.y, 60f, rect.height), "TNK_Search".Translate());
            SetSearch(Widgets.TextField(new Rect(rect.x + 60f, rect.y, 260f, rect.height), Search));

            string modName = Mod ?? (string)"TNK_AllMods".Translate();
            var modButton = new Rect(rect.x + 336f, rect.y, 220f, rect.height);
            if (Widgets.ButtonText(modButton, "TNK_ModFilter".Translate(modName.Named("MOD")).Resolve()
                .Truncate(modButton.width - 10f)))
            {
                OpenModMenu();
            }

            var toggle = new Rect(rect.x + 576f, rect.y, 180f, rect.height);
            Widgets.DrawHighlightIfMouseover(toggle);
            DrawTick(new Rect(toggle.x, toggle.y + 3f, 24f, 24f), OnlyTicked);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(toggle.x + 32f, toggle.y, toggle.width - 32f, toggle.height),
                "TNK_OnlyTicked".Translate());
            if (Widgets.ButtonInvisible(toggle))
            {
                PlayTickSound(!OnlyTicked);
                SetOnlyTicked(!OnlyTicked);
            }

            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(rect.xMax - 100f, rect.y, 100f, rect.height), countLabel);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private void OpenModMenu()
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("TNK_AllMods".Translate(), () => SetMod(null)),
            };
            foreach (string mod in mods)
            {
                string picked = mod;
                options.Add(new FloatMenuOption(picked, () => SetMod(picked)));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void DrawRows(Rect rect)
        {
            var view = new Rect(0f, 0f, rect.width - 16f, Shown.Count * RowHeight);
            // Without a scrollbar the rows take the full width.
            if (view.height <= rect.height)
            {
                view.width = rect.width;
            }

            Widgets.BeginScrollView(rect, ref scroll, view);
            int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / RowHeight));
            int last = Mathf.Min(Shown.Count - 1, Mathf.CeilToInt((scroll.y + rect.height) / RowHeight));
            OptionRow clicked = null;
            Text.WordWrap = false;
            Text.Anchor = TextAnchor.MiddleLeft;
            for (int i = first; i <= last; i++)
            {
                OptionRow row = Shown[i];
                var line = new Rect(0f, i * RowHeight, view.width, RowHeight);
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(line);
                }

                Widgets.DrawHighlightIfMouseover(line);
                DrawTick(new Rect(line.x + 6f, line.y + 3f, 24f, 24f), isTicked(row));

                float modWidth = line.width * 0.45f;
                float nameWidth = line.width - 40f - modWidth - 20f;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(line.x + 40f, line.y, nameWidth, line.height), row.Name.Truncate(nameWidth));
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = Color.gray;
                Widgets.Label(new Rect(line.xMax - 12f - modWidth, line.y, modWidth, line.height),
                    row.Mod.Truncate(modWidth));
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(line))
                {
                    clicked = row;
                }
            }

            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            Widgets.EndScrollView();

            // After the loop: it changes what is shown.
            if (clicked != null)
            {
                bool ticked = !isTicked(clicked);
                PlayTickSound(ticked);
                Switch(clicked, ticked);
            }
        }

        private static void DrawTick(Rect rect, bool ticked) =>
            GUI.DrawTexture(rect, ticked ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);

        private static void PlayTickSound(bool ticked) =>
            (ticked ? SoundDefOf.Checkbox_TurnedOn : SoundDefOf.Checkbox_TurnedOff).PlayOneShotOnCamera();
    }
}
