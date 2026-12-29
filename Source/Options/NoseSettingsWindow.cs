using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TheNoseKnows
{
    internal enum OptionsPage
    {
        Conditions,
        Dogs,
        Examination,
    }

    /// <summary>
    /// What the game's options window for this mod shows. Made when the window is first drawn and dropped when
    /// it closes, so every opening starts the same way. Changes apply at once; they are written to disk when the
    /// window closes.
    /// </summary>
    internal sealed class NoseSettingsWindow
    {
        private readonly List<TabRecord> tabs = new List<TabRecord>();

        private OptionList conditions;
        private OptionList dogs;

        public NoseSettingsWindow()
        {
            AddTab(OptionsPage.Conditions, "TNK_TabConditions");
            AddTab(OptionsPage.Dogs, "TNK_TabDogs");
            AddTab(OptionsPage.Examination, "TNK_TabExamination");
        }

        public OptionsPage Page { get; set; } = OptionsPage.Conditions;

        public OptionList Conditions => conditions ?? (conditions = new OptionList(
            "TNK_ConditionsIntro".Translate(), OptionRows.Conditions(),
            row => ActiveLists.Conditions.Contains(DefDatabase<HediffDef>.GetNamedSilentFail(row.DefName)),
            () => ActiveLists.Conditions.Count, ActiveLists.SetCondition, ActiveLists.ResetConditions));

        public OptionList Dogs => dogs ?? (dogs = new OptionList(
            "TNK_DogsIntro".Translate(), OptionRows.Animals(),
            row => ActiveLists.Dogs.Contains(DefDatabase<ThingDef>.GetNamedSilentFail(row.DefName)),
            () => ActiveLists.Dogs.Count, ActiveLists.SetDog, ActiveLists.ResetDogs));

        /// <summary>The list on the page in view, or null on the Examination page.</summary>
        public OptionList CurrentList =>
            Page == OptionsPage.Conditions ? Conditions : Page == OptionsPage.Dogs ? Dogs : null;

        /// <summary>Kept to what the slider offers.</summary>
        public void SetCooldown(int hours)
        {
            TheNoseKnowsMod.Settings.cooldownHours =
                Math.Min(ExamRules.MaxCooldownHours, Math.Max(ExamRules.MinCooldownHours, hours));
        }

        public void Draw(Rect rect)
        {
            Rect panel = rect;
            panel.yMin += TabDrawer.TabHeight;
            Widgets.DrawMenuSection(panel);
            TabDrawer.DrawTabs(panel, tabs);

            Rect inner = panel.ContractedBy(18f);
            OptionList list = CurrentList;
            if (list != null)
            {
                list.Draw(inner);
            }
            else
            {
                DrawExamination(inner);
            }
        }

        private void DrawExamination(Rect rect)
        {
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 48f), "TNK_ExaminationIntro".Translate());

            int hours = TheNoseKnowsMod.Settings.cooldownHours;
            float set = Widgets.HorizontalSlider(new Rect(rect.x, rect.y + 52f, 500f, 40f), hours,
                ExamRules.MinCooldownHours, ExamRules.MaxCooldownHours, true,
                "TNK_TimeBetween".Translate(HoursText(hours).Named("TIME")),
                "TNK_CooldownNone".Translate(), "TNK_CooldownMax".Translate(), 1f);
            int picked = Mathf.RoundToInt(set);
            if (picked != hours)
            {
                SetCooldown(picked);
            }
        }

        private static string HoursText(int hours)
        {
            if (hours == 0)
            {
                return "TNK_CooldownNone".Translate();
            }

            return hours == 1 ? "TNK_OneHour".Translate() : "TNK_Hours".Translate(hours.Named("COUNT"));
        }

        private void AddTab(OptionsPage page, string key)
        {
            tabs.Add(new TabRecord(key.Translate(), () => Page = page, () => Page == page));
        }
    }
}
