using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Looks over each map often: first for patients with a listed condition no dog has reported yet, and only
    /// when there are some, for dogs near them. A dog gets one chance with a patient, and the next one only
    /// later; a dog that notices something then rests.
    /// </summary>
    public class SniffTracker : GameComponent
    {
        /// <summary>Keeps the maps' scans on different ticks: one tick apart for each step of the map's
        /// number, as it is one more than the time between scans.</summary>
        private const int MapTickOffset = 61;

        private readonly Dictionary<int, PatientRecord> records = new Dictionary<int, PatientRecord>();

        /// <summary>The dogs that have noticed something not long ago.</summary>
        private readonly Dictionary<int, DogRecord> dogRecords = new Dictionary<int, DogRecord>();

        /// <summary>When each dog last had a chance with each patient: by dog, then by patient. Not saved.</summary>
        private readonly Dictionary<int, Dictionary<int, int>> lastRolls = new Dictionary<int, Dictionary<int, int>>();

        /// <summary>The patients a scan has found, the first <see cref="carrierCount"/> of them, and the dog it
        /// is at. Kept only to be filled again, so that a scan makes nothing new.</summary>
        private readonly List<ScanCarrier> carriers = new List<ScanCarrier>();

        private readonly ScanSpot sniffer = new ScanSpot();

        private int carrierCount;

        /// <summary>The dogs' Sniffing as the loaded save holds it. Only filled while a game loads.</summary>
        private readonly Dictionary<int, SniffingValues> savedSniffing = new Dictionary<int, SniffingValues>();

        private int savedSniffingIndex = -1;

        /// <summary>Where Sniffing was in the list of skills when the game being loaded was saved; -1 when the
        /// save does not say, or no game is loading.</summary>
        internal int SavedSniffingIndex => savedSniffingIndex;

        /// <summary>The dice of the game's own scans, 0 to 1 for a dog. Tests replace them.</summary>
        internal Func<Pawn, float> dice = dog => Rand.Value;

        public SniffTracker(Game game)
        {
            // The skill is made in code, so a reload of the Defs drops it. Made again here, before any pawn of
            // a save is read; both calls do no harm when repeated.
            ActiveLists.CreateSniffing();
            ActiveLists.Rebuild();
            Recipe_ExamineAfterAlert.GiveToRaces();
        }

        /// <summary>Whether anything is remembered about any patient.</summary>
        internal bool HasRecords => records.Count > 0;

        internal static SniffTracker Instance => Verse.Current.Game.GetComponent<SniffTracker>();

        public override void ExposeData()
        {
            List<PatientRecord> saved = Scribe.mode == LoadSaveMode.Saving
                ? new List<PatientRecord>(records.Values)
                : null;
            Scribe_Collections.Look(ref saved, "patients", LookMode.Deep);
            List<DogRecord> savedDogs = Scribe.mode == LoadSaveMode.Saving
                ? new List<DogRecord>(dogRecords.Values)
                : null;
            Scribe_Collections.Look(ref savedDogs, "dogs", LookMode.Deep);
            int sniffingIndex = -1;
            List<SniffingValues> sniffing = null;
            if (Scribe.mode == LoadSaveMode.Saving && ActiveLists.Sniffing != null)
            {
                sniffingIndex = ActiveLists.Sniffing.index;
                sniffing = SniffingOfEveryPawn();
            }

            Scribe_Values.Look(ref sniffingIndex, "sniffingIndex", -1);
            Scribe_Collections.Look(ref sniffing, "sniffing", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.LoadingVars)
            {
                return;
            }

            savedSniffingIndex = sniffingIndex;
            savedSniffing.Clear();
            foreach (SniffingValues values in sniffing ?? new List<SniffingValues>())
            {
                if (values != null)
                {
                    savedSniffing[values.pawnId] = values;
                }
            }

            lastRolls.Clear();
            records.Clear();
            foreach (PatientRecord record in saved ?? new List<PatientRecord>())
            {
                if (record != null)
                {
                    records[record.pawnId] = record;
                }
            }

            dogRecords.Clear();
            foreach (DogRecord record in savedDogs ?? new List<DogRecord>())
            {
                if (record != null)
                {
                    dogRecords[record.pawnId] = record;
                }
            }
        }

        /// <summary>What the loading save holds of one pawn's Sniffing, or null.</summary>
        internal SniffingValues SavedSniffing(Pawn pawn) =>
            savedSniffing.TryGetValue(pawn.thingIDNumber, out SniffingValues values) ? values : null;

        /// <summary>Every pawn has its training back by now.</summary>
        public override void LoadedGame()
        {
            savedSniffing.Clear();
            savedSniffingIndex = -1;
        }

        private static List<SniffingValues> SniffingOfEveryPawn()
        {
            var found = new Dictionary<int, SniffingValues>();
            foreach (Pawn pawn in EveryPawn())
            {
                SniffingValues values = TrainingTables.Read(pawn);
                if (values != null)
                {
                    found[values.pawnId] = values;
                }
            }

            return new List<SniffingValues>(found.Values);
        }

        /// <summary>Every pawn the game still has, the dead too. Some come more than once.</summary>
        private static IEnumerable<Pawn> EveryPawn()
        {
            foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            {
                yield return pawn;
            }

            foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
            {
                yield return pawn;
            }

            // The dead on a map, in the open or in a grave.
            var corpses = new List<Corpse>();
            foreach (Map map in Find.Maps)
            {
                ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Corpse), corpses);
                foreach (Corpse corpse in corpses)
                {
                    if (corpse.InnerPawn != null)
                    {
                        yield return corpse.InnerPawn;
                    }
                }
            }
        }

        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (tick % GenDate.TicksPerDay == 0)
            {
                CheckAllPatients();
                ClearOrphanMarks();
                DropPastTimes(tick);
            }

            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if ((tick + maps[i].uniqueID * MapTickOffset) % SniffRules.ScanIntervalTicks == 0)
                {
                    Scan(maps[i], dice);
                }
            }
        }

        /// <summary>As if no dog had noticed anything or had a chance yet. For tests.</summary>
        internal void RestDogs()
        {
            dogRecords.Clear();
            ForgetRolls();
        }

        /// <summary>Every dog may try every patient again. For tests.</summary>
        internal void ForgetRolls()
        {
            foreach (Dictionary<int, int> rolls in lastRolls.Values)
            {
                rolls.Clear();
            }
        }

        /// <summary>One look over a map.</summary>
        /// <param name="roll">The dice roll of a dog, 0 to 1; below the chance is a hit.</param>
        internal void Scan(Map map, Func<Pawn, float> roll)
        {
            // Before anything else: an alert ends with its condition, whatever the lists say.
            EndAlerts(map);

            if (ActiveLists.Conditions.Count == 0 || ActiveLists.Dogs.Count == 0)
            {
                return;
            }

            FindCarriers(map);
            if (carrierCount == 0)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            List<Pawn> colony = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < colony.Count; i++)
            {
                Pawn dog = colony[i];
                if (!CanSniff(dog))
                {
                    continue;
                }

                int level = SniffingLevel.Of(dog);
                if (CooldownLeft(dog, level) > 0)
                {
                    continue;
                }

                Sniff(dog, level, now, roll);
            }

            // No pawn or room is held on to between scans.
            sniffer.Set(null);
            for (int i = 0; i < carrierCount; i++)
            {
                carriers[i].Set(null);
            }
        }

        /// <summary>Fills <see cref="carriers"/> with the patients on the map who have something to report.</summary>
        private void FindCarriers(Map map)
        {
            carrierCount = 0;
            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (carrierCount == carriers.Count)
                {
                    carriers.Add(new ScanCarrier());
                }

                ScanCarrier carrier = carriers[carrierCount];
                Pawn pawn = spawned[i];
                FillUnreported(pawn, carrier.Conditions);
                // The conditions first: most pawns have none of the listed ones.
                if (carrier.Conditions.Count > 0 && IsPatient(pawn))
                {
                    carrier.Set(pawn);
                    carrierCount++;
                }
            }
        }

        /// <summary>One ready dog's chances with the carriers, until it notices something.</summary>
        private void Sniff(Pawn dog, int level, int now, Func<Pawn, float> roll)
        {
            sniffer.Set(dog);
            if (!lastRolls.TryGetValue(sniffer.Id, out Dictionary<int, int> rolls))
            {
                rolls = new Dictionary<int, int>();
                lastRolls.Add(sniffer.Id, rolls);
            }

            IntVec3 cell = sniffer.Cell;
            for (int i = 0; i < carrierCount; i++)
            {
                ScanCarrier carrier = carriers[i];
                if (carrier.Conditions.Count == 0 || dog == carrier.Pawn)
                {
                    continue;
                }

                // Cheapest first: rooms are only looked up for a pair that is near and due.
                int distance = (cell - carrier.Cell).LengthHorizontalSquared;
                if (!SniffRules.InReach(distance, true, false))
                {
                    continue;
                }

                int lastRoll = rolls.TryGetValue(carrier.Id, out int tick) ? tick : -1;
                if (!SniffRules.MayRoll(lastRoll, now) || !InReach(sniffer, carrier, distance))
                {
                    continue;
                }

                rolls[carrier.Id] = now;
                if (!SniffRules.Notices(roll(dog), level))
                {
                    continue;
                }

                // One condition of one patient, and the dog is done.
                Pawn patient = carrier.Pawn;
                Record(patient).AddAlert(carrier.Conditions[0].defName);
                carrier.Conditions.RemoveAt(0);
                dogRecords[sniffer.Id] = new DogRecord { pawnId = sniffer.Id, lastFoundTick = now };
                AlertLetter.Send(dog, patient);
                AlertMarks.Update(patient);
                break;
            }
        }

        /// <summary>The daily clear-out of rolls and finds too old to matter.</summary>
        private void DropPastTimes(int now)
        {
            var old = new List<int>();
            foreach (int dog in new List<int>(lastRolls.Keys))
            {
                Dictionary<int, int> rolls = lastRolls[dog];
                old.Clear();
                foreach (KeyValuePair<int, int> entry in rolls)
                {
                    if (SniffRules.MayRoll(entry.Value, now))
                    {
                        old.Add(entry.Key);
                    }
                }

                foreach (int patient in old)
                {
                    rolls.Remove(patient);
                }

                if (rolls.Count == 0)
                {
                    lastRolls.Remove(dog);
                }
            }

            foreach (DogRecord record in new List<DogRecord>(dogRecords.Values))
            {
                // Level 0 has the longest cooldown, and a dog may lose levels.
                if (SniffRules.CooldownLeft(record.lastFoundTick, now, 0) == 0)
                {
                    dogRecords.Remove(record.pawnId);
                }
            }
        }

        /// <summary>Brings the records of the patients on a map up to date, carried and held ones too.</summary>
        private void EndAlerts(Map map)
        {
            if (records.Count == 0)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            int recorded = records.Count;
            int found = 0;
            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (records.TryGetValue(spawned[i].thingIDNumber, out PatientRecord record))
                {
                    found++;
                    Update(record, spawned[i], now);
                }
            }

            if (found >= recorded)
            {
                return;
            }

            // Somebody is carried, held or not on this map. The list of all pawns is dear: the game searches
            // everything that can hold a pawn to make it. By position: it is filled anew on every request, and
            // a note coming or going may set off such a request.
            List<Pawn> pawns = map.mapPawns.AllPawns;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (!pawns[i].Spawned && records.TryGetValue(pawns[i].thingIDNumber, out PatientRecord record))
                {
                    Update(record, pawns[i], now);
                }
            }
        }

        /// <summary>The daily look at every record, wherever its patient is. Drops those whose pawn is gone for
        /// good, or has not been found for several days: one on the way somewhere can be out of sight.</summary>
        private void CheckAllPatients()
        {
            if (records.Count == 0)
            {
                return;
            }

            var existing = new Dictionary<int, Pawn>();
            foreach (Pawn pawn in EveryPawn())
            {
                if (records.ContainsKey(pawn.thingIDNumber))
                {
                    existing[pawn.thingIDNumber] = pawn;
                }
            }

            int now = Find.TickManager.TicksGame;
            foreach (PatientRecord record in new List<PatientRecord>(records.Values))
            {
                if (existing.TryGetValue(record.pawnId, out Pawn pawn))
                {
                    record.missingSinceTick = -1;
                    if (pawn.Discarded)
                    {
                        records.Remove(record.pawnId);
                    }
                    else
                    {
                        Update(record, pawn, now);
                    }
                }
                else if (record.missingSinceTick < 0)
                {
                    record.missingSinceTick = now;
                }
                else if (PatientRules.MissingTooLong(record.missingSinceTick, now))
                {
                    records.Remove(record.pawnId);
                }
            }
        }

        /// <summary>A pawn whose record was dropped as missing too long may come back with the note and the
        /// entry still on it. Looked for once a day, so that the scans pay nothing for it.</summary>
        private void ClearOrphanMarks()
        {
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                IReadOnlyList<Pawn> spawned = maps[i].mapPawns.AllPawnsSpawned;
                for (int j = 0; j < spawned.Count; j++)
                {
                    if (!records.ContainsKey(spawned[j].thingIDNumber))
                    {
                        AlertMarks.Set(spawned[j], false);
                    }
                }
            }
        }

        /// <summary>Ends the alerts whose condition is gone, brings the pawn's note in line with the rest and
        /// drops a record with nothing left to remember.</summary>
        private void Update(PatientRecord record, Pawn pawn, int now)
        {
            bool unidentified = false;
            for (int i = record.alerts.Count - 1; i >= 0; i--)
            {
                if (!HasCondition(pawn, record.alerts[i].conditionDefName))
                {
                    record.alerts.RemoveAt(i);
                }
                else if (!record.alerts[i].identified)
                {
                    unidentified = true;
                }
            }

            // Before the record goes, so that nothing is left behind. What Examination.CanBeExamined would
            // answer, from what is already in hand: this runs for every recorded patient on every scan.
            AlertMarks.Set(pawn, unidentified && IsPatient(pawn));
            if (!PatientRules.KeepRecord(record.alerts.Count, record.lastExaminedTick, now))
            {
                records.Remove(record.pawnId);
            }
        }

        /// <summary>What is remembered about a pawn, or null.</summary>
        internal PatientRecord RecordFor(Pawn pawn) =>
            records.TryGetValue(pawn.thingIDNumber, out PatientRecord record) ? record : null;

        internal static bool HasCondition(Pawn pawn, string conditionDefName)
        {
            List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return false;
            }

            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def.defName == conditionDefName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Forgets every alert and examination. For tests.</summary>
        internal void ForgetPatients() => records.Clear();

        /// <summary>What is remembered about a pawn, made if there is nothing yet.</summary>
        internal PatientRecord Record(Pawn patient)
        {
            if (!records.TryGetValue(patient.thingIDNumber, out PatientRecord record))
            {
                record = new PatientRecord { pawnId = patient.thingIDNumber };
                records.Add(record.pawnId, record);
            }

            return record;
        }

        /// <summary>Fills the list with the pawn's listed conditions without an alert, each once.</summary>
        private void FillUnreported(Pawn pawn, List<HediffDef> found)
        {
            found.Clear();
            HashSet<HediffDef> listed = ActiveLists.Conditions;
            PatientRecord record = null;
            bool recordLookedUp = false;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffDef def = hediffs[i].def;
                if (!listed.Contains(def))
                {
                    continue;
                }

                if (!recordLookedUp)
                {
                    records.TryGetValue(pawn.thingIDNumber, out record);
                    recordLookedUp = true;
                }

                if ((record == null || !record.HasAlert(def.defName)) && !found.Contains(def))
                {
                    found.Add(def);
                }
            }
        }

        internal static bool IsPatient(Pawn pawn)
        {
            // Each is only asked while the ones before it have said no: any one of them will do.
            bool colonist = pawn.IsColonist;
            bool slave = !colonist && pawn.IsSlaveOfColony;
            bool prisoner = !colonist && !slave && pawn.IsPrisonerOfColony;
            bool animal = !colonist && !slave && !prisoner && pawn.IsColonyAnimal;
            return PatientRules.IsPatient(
                pawn.Dead, pawn.RaceProps.IsMechanoid, pawn.IsMutant, colonist, slave, prisoner, animal);
        }

        private static bool CanSniff(Pawn pawn) => ActiveLists.Dogs.Contains(pawn.def) && SniffRules.CanSniff(
            true,
            IsGrown(pawn),
            pawn.Faction == Faction.OfPlayer,
            pawn.Spawned,
            RestUtility.Awake(pawn),
            pawn.Downed);

        /// <summary>The ticks until a dog of this level can notice something again, 0 when it is ready.</summary>
        internal int CooldownLeft(Pawn dog, int level) =>
            dogRecords.TryGetValue(dog.thingIDNumber, out DogRecord found)
                ? SniffRules.CooldownLeft(found.lastFoundTick, Find.TickManager.TicksGame, level)
                : 0;

        /// <summary>Whether this is a dog with the Sniffing button: one that could sniff, asleep or downed
        /// included.</summary>
        internal static bool HasButton(Pawn pawn) =>
            ActiveLists.Sniffing != null
            && pawn.Faction != null && pawn.Faction == Faction.OfPlayer
            && pawn.Spawned && !pawn.Dead
            && ActiveLists.Dogs.Contains(pawn.def)
            && IsGrown(pawn);

        /// <summary>The last life stage, or one that can breed, for animals with extra stages.</summary>
        private static bool IsGrown(Pawn pawn) =>
            pawn.ageTracker.CurLifeStageIndex == pawn.RaceProps.lifeStageAges.Count - 1
            || pawn.ageTracker.CurLifeStage.reproductive;

        /// <param name="distance">The squared distance between the two.</param>
        private static bool InReach(ScanSpot dog, ScanSpot patient, int distance)
        {
            Room dogRoom = dog.Room;
            Room patientRoom = patient.Room;
            bool known = dogRoom != null && patientRoom != null;
            bool same = known && dogRoom == patientRoom;
            // Whether two rooms are outdoors can take the game a long count, so only when they differ.
            return SniffRules.InReach(distance, same, known && !same && dog.Outdoors && patient.Outdoors);
        }
    }
}
