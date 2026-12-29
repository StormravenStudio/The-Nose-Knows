using System.Collections.Generic;
using System.Linq;

namespace TheNoseKnows
{
    /// <summary>A starting list plus the player's changes to it. Plain names only.</summary>
    internal static class ListRules
    {
        /// <summary>The names in use: (starting + on) - off, each once.</summary>
        public static List<string> Effective(IEnumerable<string> starting, IEnumerable<string> on, IEnumerable<string> off) =>
            starting.Concat(on).Distinct().Except(off).ToList();

        /// <summary>
        /// The player's changes after asking for one name to be in use or not. Returns new lists and leaves the
        /// given ones alone. A name is never in both, and names that aren't asked about are kept.
        /// </summary>
        public static (List<string> On, List<string> Off) Switch(IEnumerable<string> starting, IEnumerable<string> on,
            IEnumerable<string> off, string name, bool wanted)
        {
            List<string> newOn = on.Distinct().Where(n => n != name).ToList();
            List<string> newOff = off.Distinct().Where(n => n != name).ToList();
            bool isStarting = starting.Contains(name);
            if (wanted && !isStarting)
            {
                newOn.Add(name);
            }
            else if (!wanted && isStarting)
            {
                newOff.Add(name);
            }

            return (newOn, newOff);
        }
    }
}
