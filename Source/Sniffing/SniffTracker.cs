using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Looks over each map now and then: first for patients with a listed condition no dog has reported yet,
    /// and only when there are some, for dogs close to them.
    /// </summary>
    public class SniffTracker : GameComponent
    {
        /// <summary>Keeps the maps' scans on different ticks.</summary>
        private const int MapTickOffset = 61;

        private readonly Dictionary<int, PatientRecord> records = new Dictionary<int, PatientRecord>();

        private readonly Func<Pawn, float> randomRoll = dog => Rand.Value;

        public SniffTracker(Game game)
        {
            // The skill is made in code, so a reload of the Defs drops it. Made again here, before any pawn of
            // a save is read; both calls do no harm when repeated.
            ActiveLists.CreateSniffing();
            ActiveLists.Rebuild();
        }

        internal static SniffTracker Instance => Verse.Current.Game.GetComponent<SniffTracker>();

        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if ((tick + maps[i].uniqueID * MapTickOffset) % SniffRules.ScanIntervalTicks == 0)
                {
                    Scan(maps[i], randomRoll);
                }
            }
        }

        /// <summary>One look over a map.</summary>
        /// <param name="roll">The dice roll of a dog, 0 to 1; below the chance is a hit.</param>
        internal void Scan(Map map, Func<Pawn, float> roll)
        {
            if (ActiveLists.Conditions.Count == 0 || ActiveLists.Dogs.Count == 0)
            {
                return;
            }

            List<(Pawn patient, List<HediffDef> conditions)> carriers = null;
            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                List<HediffDef> unreported = IsPatient(spawned[i]) ? Unreported(spawned[i]) : null;
                if (unreported != null)
                {
                    carriers = carriers ?? new List<(Pawn, List<HediffDef>)>();
                    carriers.Add((spawned[i], unreported));
                }
            }

            if (carriers == null)
            {
                return;
            }

            float chance = SniffRules.NoticeChance(false);
            List<Pawn> colony = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < colony.Count; i++)
            {
                Pawn dog = colony[i];
                if (!CanSniff(dog))
                {
                    continue;
                }

                foreach ((Pawn patient, List<HediffDef> conditions) in carriers)
                {
                    if (conditions.Count == 0 || dog == patient || !InReach(dog, patient))
                    {
                        continue;
                    }

                    for (int c = 0; c < conditions.Count; c++)
                    {
                        if (roll(dog) < chance)
                        {
                            Record(patient).AddAlert(conditions[c].defName);
                            conditions.RemoveAt(c--);
                            AlertLetter.Send(dog, patient);
                        }
                    }
                }
            }
        }

        private PatientRecord Record(Pawn patient)
        {
            if (!records.TryGetValue(patient.thingIDNumber, out PatientRecord record))
            {
                record = new PatientRecord { pawnId = patient.thingIDNumber };
                records.Add(record.pawnId, record);
            }

            return record;
        }

        /// <summary>The patient's listed conditions without an alert, each once, or null.</summary>
        private List<HediffDef> Unreported(Pawn patient)
        {
            records.TryGetValue(patient.thingIDNumber, out PatientRecord record);
            List<HediffDef> found = null;
            List<Hediff> hediffs = patient.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffDef def = hediffs[i].def;
                if (!ActiveLists.Conditions.Contains(def) || (record != null && record.HasAlert(def.defName))
                    || (found != null && found.Contains(def)))
                {
                    continue;
                }

                found = found ?? new List<HediffDef>();
                found.Add(def);
            }

            return found;
        }

        private static bool IsPatient(Pawn pawn) => PatientRules.IsPatient(
            pawn.Dead,
            pawn.RaceProps.IsMechanoid,
            pawn.IsMutant,
            pawn.IsColonist,
            pawn.IsSlaveOfColony,
            pawn.IsPrisonerOfColony,
            pawn.IsColonyAnimal);

        private static bool CanSniff(Pawn pawn) => ActiveLists.Dogs.Contains(pawn.def) && SniffRules.CanSniff(
            true,
            IsGrown(pawn),
            pawn.Faction == Faction.OfPlayer,
            pawn.Spawned,
            RestUtility.Awake(pawn),
            pawn.Downed);

        /// <summary>The last life stage, or one that can breed, for animals with extra stages.</summary>
        private static bool IsGrown(Pawn pawn) =>
            pawn.ageTracker.CurLifeStageIndex == pawn.RaceProps.lifeStageAges.Count - 1
            || pawn.ageTracker.CurLifeStage.reproductive;

        private static bool InReach(Pawn dog, Pawn patient)
        {
            int distance = (dog.Position - patient.Position).LengthHorizontalSquared;

            // Rooms are only looked up for pairs that are close enough.
            if (!SniffRules.InReach(distance, true, false))
            {
                return false;
            }

            Room dogRoom = dog.GetRoom();
            Room patientRoom = patient.GetRoom();
            bool known = dogRoom != null && patientRoom != null;
            return SniffRules.InReach(
                distance,
                known && dogRoom == patientRoom,
                known && dogRoom.PsychologicallyOutdoors && patientRoom.PsychologicallyOutdoors);
        }
    }
}
