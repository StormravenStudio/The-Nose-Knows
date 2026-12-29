using System.Collections.Generic;

namespace TheNoseKnows
{
    /// <summary>One condition a dog has reported on one patient. Held by def name, a plain value.</summary>
    internal sealed class AlertRecord
    {
        public string conditionDefName;

        /// <summary>True after a successful examination.</summary>
        public bool identified;
    }

    /// <summary>What the mod remembers about one patient. In memory only until saving is built.</summary>
    internal sealed class PatientRecord
    {
        /// <summary>The patient's <c>thingIDNumber</c>.</summary>
        public int pawnId;

        /// <summary>At most one per condition.</summary>
        public List<AlertRecord> alerts = new List<AlertRecord>();

        /// <summary>When our last finished examination ended; -1 for never.</summary>
        public int lastExaminedTick = -1;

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
    }
}
