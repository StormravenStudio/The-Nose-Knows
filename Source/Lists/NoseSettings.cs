using System;
using System.Collections.Generic;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// The options, the same for all saves. Only the player's changes to the starting lists are kept. Change the
    /// lists through <see cref="ActiveLists"/> while the game runs, so that the change applies at once.
    /// </summary>
    internal class NoseSettings : ModSettings
    {
        public List<string> conditionsOn = new List<string>();
        public List<string> conditionsOff = new List<string>();
        public List<string> dogsOn = new List<string>();
        public List<string> dogsOff = new List<string>();
        public int cooldownHours = ExamRules.DefaultCooldownHours;

        public void SwitchCondition(string defName, bool wanted)
        {
            (conditionsOn, conditionsOff) =
                ListRules.Switch(StarterLists.Conditions, conditionsOn, conditionsOff, defName, wanted);
        }

        public void SwitchDog(string defName, bool wanted)
        {
            (dogsOn, dogsOff) = ListRules.Switch(StarterLists.Animals, dogsOn, dogsOff, defName, wanted);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref conditionsOn, "conditionsOn", LookMode.Value);
            Scribe_Collections.Look(ref conditionsOff, "conditionsOff", LookMode.Value);
            Scribe_Collections.Look(ref dogsOn, "dogsOn", LookMode.Value);
            Scribe_Collections.Look(ref dogsOff, "dogsOff", LookMode.Value);
            Scribe_Values.Look(ref cooldownHours, "cooldownHours", ExamRules.DefaultCooldownHours);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Repair();
            }
        }

        /// <summary>Puts loaded values right: missing lists, a cooldown outside the range.</summary>
        public void Repair()
        {
            conditionsOn = conditionsOn ?? new List<string>();
            conditionsOff = conditionsOff ?? new List<string>();
            dogsOn = dogsOn ?? new List<string>();
            dogsOff = dogsOff ?? new List<string>();
            cooldownHours = Math.Min(ExamRules.MaxCooldownHours, Math.Max(ExamRules.MinCooldownHours, cooldownHours));
        }
    }
}
