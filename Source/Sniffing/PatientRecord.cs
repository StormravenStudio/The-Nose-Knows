using System.Collections.Generic;
using Verse;

namespace TheNoseKnows
{
    /// <summary>One condition a dog has reported on one patient. Held by def name, a plain value.</summary>
    internal sealed class AlertRecord : IExposable
    {
        public string conditionDefName;

        /// <summary>True after a successful examination.</summary>
        public bool identified;

        public void ExposeData()
        {
            Scribe_Values.Look(ref conditionDefName, "conditionDefName");
            Scribe_Values.Look(ref identified, "identified");
        }
    }

    /// <summary>What the mod remembers about one patient, saved with the game as plain values.</summary>
    internal sealed class PatientRecord : IExposable
    {
        /// <summary>The patient's <c>thingIDNumber</c>.</summary>
        public int pawnId;

        /// <summary>At most one per condition.</summary>
        public List<AlertRecord> alerts = new List<AlertRecord>();

        /// <summary>When our last finished examination ended; -1 for never.</summary>
        public int lastExaminedTick = -1;

        /// <summary>When the daily look first did not find the patient; -1 while it is found.</summary>
        public int missingSinceTick = -1;

        public bool HasAlert(string conditionDefName)
        {
            foreach (AlertRecord alert in alerts)
            {
                if (alert.conditionDefName == conditionDefName)
                {
                    return true;
                }
            }

            return false;
        }

        public void AddAlert(string conditionDefName)
        {
            if (!HasAlert(conditionDefName))
            {
                alerts.Add(new AlertRecord { conditionDefName = conditionDefName });
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId");
            Scribe_Values.Look(ref lastExaminedTick, "lastExaminedTick", -1);
            Scribe_Values.Look(ref missingSinceTick, "missingSinceTick", -1);
            Scribe_Collections.Look(ref alerts, "alerts", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                alerts = alerts ?? new List<AlertRecord>();
                alerts.RemoveAll(alert => alert?.conditionDefName == null);
            }
        }
    }
}
