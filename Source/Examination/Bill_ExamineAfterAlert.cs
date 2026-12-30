using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The entry on a patient's list of operations. It never says it is due, so nothing of the game's own
    /// handling touches it: no bed, no carrying, no surgery and no alert.
    /// </summary>
    public class Bill_ExamineAfterAlert : Bill_Medical
    {
        /// <summary>For loading.</summary>
        public Bill_ExamineAfterAlert()
        {
        }

        public Bill_ExamineAfterAlert(RecipeDef recipe)
            : base(recipe, null)
        {
        }

        public override bool ShouldDoNow() => false;

        public override bool CompletableEver => Examination.CanBeExamined(GiverPawn);

        /// <summary>The game draws a bill that isn't due reddish, which is left to a suspended one.</summary>
        protected override Color BaseColor => suspended ? base.BaseColor : Color.white;

        protected override string StatusString => Status;

        /// <summary>
        /// The cooldown line is wider than the list on the health tab and wraps, so it gets two lines.
        /// The other states fit on the game's own one.
        /// </summary>
        protected override float StatusLineMinHeight =>
            Examination.CooldownTicksLeft(GiverPawn) > 0
                ? Text.LineHeightOf(Text.TinyFontSupported ? GameFont.Tiny : GameFont.Small) * 2f
                : 0f;

        /// <summary>
        /// The game centres the info button in the whole row, which in a taller row puts it over the status
        /// line. It is placed as in a row without one.
        /// </summary>
        protected override void DoConfigInterface(Rect rect, Color baseColor)
        {
            rect.height = 53f;
            base.DoConfigInterface(rect, baseColor);
        }

        /// <summary>The small line below the entry.</summary>
        internal string Status
        {
            get
            {
                Pawn patient = GiverPawn;
                int cooldown = Examination.CooldownTicksLeft(patient);
                if (cooldown > 0)
                {
                    return "TNK_OperationCooldown".Translate(cooldown.ToStringTicksToPeriod().Named("TIME"));
                }

                return Examination.BeingExamined(patient)
                    ? "TNK_OperationBeingExamined".Translate()
                    : "TNK_OperationWaiting".Translate();
            }
        }

        /// <summary>The entry on the pawn's list, or null.</summary>
        internal static Bill_ExamineAfterAlert On(Pawn pawn)
        {
            List<Bill> bills = pawn.health?.surgeryBills?.Bills;
            if (bills == null)
            {
                return null;
            }

            for (int i = 0; i < bills.Count; i++)
            {
                if (bills[i] is Bill_ExamineAfterAlert found)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
