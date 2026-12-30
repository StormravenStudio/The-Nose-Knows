using System;
using System.Collections.Generic;
using System.Linq;
using TheNoseKnows;
using Verse;

namespace RuleTests
{
    /// <summary>One test per row of cases.md, with the row's ID.</summary>
    internal static class Cases
    {
        private static readonly string[] None = new string[0];

        // Notice chance

        [Case("R1")]
        static void ChanceAtEveryLevel()
        {
            for (int n = 0; n <= 7; n++)
            {
                Check.Near((3 + n) * 0.1, SniffRules.NoticeChance(n), 0.0001, $"NoticeChance({n})");
            }
        }

        [Case("R2")]
        static void CertainAtTheLastLevel() => Check.True(SniffRules.NoticeChance(7) == 1f,
            $"NoticeChance(7) is {SniffRules.NoticeChance(7):R}");

        [Case("R3")]
        static void TrainedAtMostAThirdOfTheTime()
        {
            float untrained = SniffRules.NoticeChance(0);
            float trained = SniffRules.NoticeChance(7);
            Check.True(3 * (1 / trained - 1) <= 1 / untrained - 1,
                $"trained {trained} takes over a third of the time of untrained {untrained}");
        }

        [Case("R4")]
        static void EveryLevelFasterOverManyTrials()
        {
            double untrained = AverageTicksToAlert(0);
            double before = untrained;
            for (int level = 1; level <= 7; level++)
            {
                double time = AverageTicksToAlert(level);
                Check.True(time < before, $"level {level} takes {time} ticks, the one below {before}");
                before = time;
            }

            Check.True(before <= untrained / 3, $"level 7 takes {before} ticks, level 0 {untrained}");
        }

        /// <summary>A dog close to a patient all the time, over 20,000 alerts. The first roll comes at once.</summary>
        static double AverageTicksToAlert(int level)
        {
            const int Trials = 20000;
            long waits = 0;
            for (int i = 0; i < Trials; i++)
            {
                while (!SniffRules.Notices(Rand.Value, level))
                {
                    waits++;
                }
            }

            return (double)waits * SniffRules.RetryTicks / Trials;
        }

        [Case("R5")]
        static void ThreeVisitsToAnUntrainedDog()
        {
            double chance = HitWithinThree();
            Check.True(chance > 0.5, $"chance {chance}");
        }

        [Case("R6")]
        static void OneVisitToAFullyTrainedDog()
        {
            foreach (float roll in new[] { 0f, 0.5f, 1f })
            {
                Hit(true, roll, 7);
            }
        }

        static double HitWithinThree() => 1 - Math.Pow(1 - SniffRules.NoticeChance(0), 3);

        static void Hit(bool expected, float roll, int level) =>
            Check.Equal(expected, SniffRules.Notices(roll, level), $"Notices({roll}, {level})");

        // Reach

        static void Reach(bool expected, int squared, bool sameRoom, bool outdoors) =>
            Check.Equal(expected, SniffRules.InReach(squared, sameRoom, outdoors),
                $"InReach({squared}, {sameRoom}, {outdoors})");

        [Case("R7")]
        static void WellInside() => Reach(true, 1, true, false);

        [Case("R8")]
        static void JustInside() => Reach(true, 399, true, false);

        [Case("R9")]
        static void ExactlyTwentyTiles()
        {
            Reach(true, 400, true, false);
            Reach(true, 400, false, true);
        }

        [Case("R10")]
        static void JustOutside() => Reach(false, 401, true, false);

        [Case("R11")]
        static void OutsideOutdoors() => Reach(false, 401, false, true);

        [Case("R12")]
        static void CloseOutdoors() => Reach(true, 4, false, true);

        [Case("R13")]
        static void CloseBehindAWall() => Reach(false, 4, false, false);

        [Case("R14")]
        static void CloseOnTheOpenMap() => Reach(true, 4, true, true);

        // Who may sniff

        static void Sniffs(bool expected, bool onList = true, bool grown = true, bool ofColony = true,
            bool spawned = true, bool awake = true, bool downed = false) =>
            Check.Equal(expected, SniffRules.CanSniff(onList, grown, ofColony, spawned, awake, downed), "CanSniff");

        [Case("R15")]
        static void DogThatMaySniff() => Sniffs(true);

        [Case("R16")]
        static void NotOnTheList() => Sniffs(false, onList: false);

        [Case("R17")]
        static void Puppy() => Sniffs(false, grown: false);

        [Case("R18")]
        static void NotOfTheColony() => Sniffs(false, ofColony: false);

        [Case("R19")]
        static void NotOnTheMap() => Sniffs(false, spawned: false);

        [Case("R20")]
        static void Asleep() => Sniffs(false, awake: false);

        [Case("R21")]
        static void Downed() => Sniffs(false, downed: true);

        // Who is a patient

        static void Patient(bool expected, bool dead = false, bool mechanoid = false, bool mutant = false,
            bool colonist = false, bool slave = false, bool prisoner = false, bool colonyAnimal = false) =>
            Check.Equal(expected,
                PatientRules.IsPatient(dead, mechanoid, mutant, colonist, slave, prisoner, colonyAnimal),
                $"IsPatient(dead {dead}, mechanoid {mechanoid}, mutant {mutant}, colonist {colonist}, " +
                $"slave {slave}, prisoner {prisoner}, colony animal {colonyAnimal})");

        [Case("R22")]
        static void Colonist() => Patient(true, colonist: true);

        [Case("R23")]
        static void Slave() => Patient(true, slave: true);

        [Case("R24")]
        static void Prisoner() => Patient(true, prisoner: true);

        [Case("R25")]
        static void ColonyAnimal() => Patient(true, colonyAnimal: true);

        [Case("R26")]
        static void Stranger() => Patient(false);

        static void NeverAPatient(bool dead = false, bool mechanoid = false, bool mutant = false)
        {
            Patient(false, dead, mechanoid, mutant, colonist: true);
            Patient(false, dead, mechanoid, mutant, slave: true);
            Patient(false, dead, mechanoid, mutant, prisoner: true);
            Patient(false, dead, mechanoid, mutant, colonyAnimal: true);
        }

        [Case("R27")]
        static void Dead() => NeverAPatient(dead: true);

        [Case("R28")]
        static void Mechanoid() => NeverAPatient(mechanoid: true);

        [Case("R29")]
        static void Ghoul() => NeverAPatient(mutant: true);

        // Examination chance and length

        static double Step() => (ExamRules.Chance(20) - ExamRules.Chance(0)) / 20.0;

        static void ChanceIs(double expected, int level) =>
            Check.Near(expected, ExamRules.Chance(level), 0.0001, $"Chance({level})");

        [Case("R30")]
        static void ChanceAtZero() => ChanceIs(0.20, 0);

        [Case("R31")]
        static void ChanceAtTwenty() => ChanceIs(0.95, 20);

        [Case("R32")]
        static void ChanceRisesEvenly()
        {
            for (int n = 0; n < 20; n++)
            {
                double rise = ExamRules.Chance(n + 1) - ExamRules.Chance(n);
                Check.True(rise > 0, $"no rise from {n}");
                Check.Near(Step(), rise, 0.0001, $"rise from {n}");
            }
        }

        [Case("R33")]
        static void LowSkill() => ChanceIs(ExamRules.Chance(0) + 3 * Step(), 3);

        [Case("R34")]
        static void HighSkill() => ChanceIs(ExamRules.Chance(0) + 15 * Step(), 15);

        [Case("R35")]
        static void FifteenAtLeastTwiceThree() =>
            Check.True(ExamRules.Chance(15) >= 2 * ExamRules.Chance(3),
                $"Chance(15) {ExamRules.Chance(15)}, Chance(3) {ExamRules.Chance(3)}");

        [Case("R36")]
        static void BelowTheLowestSkill() => ChanceIs(ExamRules.Chance(0), -1);

        [Case("R37")]
        static void AboveTheHighestSkill()
        {
            ChanceIs(ExamRules.Chance(20), 21);
            ChanceIs(ExamRules.Chance(20), 100);
        }

        [Case("R38")]
        static void ExaminationLength() => Check.Equal(2500, ExamRules.LengthTicks, "length");

        // Cooldown

        static void Left(int expected, int last, int now, int hours) =>
            Check.Equal(expected, ExamRules.TicksLeft(last, now, hours), $"TicksLeft({last}, {now}, {hours})");

        [Case("R39")]
        static void NeverExamined() => Left(0, -1, 100000, 12);

        [Case("R40")]
        static void NeverExaminedInANewGame() => Left(0, -1, 0, 120);

        [Case("R41")]
        static void ExaminedAtTheFirstTick() => Left(30000, 0, 0, 12);

        [Case("R42")]
        static void JustExamined() => Left(30000, 100000, 100000, 12);

        [Case("R43")]
        static void CooldownRunning() => Left(15000, 100000, 115000, 12);

        [Case("R44")]
        static void OneTickBeforeTheEnd() => Left(1, 100000, 129999, 12);

        [Case("R45")]
        static void ExactlyOver() => Left(0, 100000, 130000, 12);

        [Case("R46")]
        static void LongOver() => Left(0, 100000, 900000, 12);

        [Case("R47")]
        static void NoCooldown() => Left(0, 100000, 100000, 0);

        [Case("R48")]
        static void LongestCooldown() => Left(300000, 100000, 100000, 120);

        [Case("R49")]
        static void Lengthened() => Left(45000, 100000, 115000, 24);

        [Case("R50")]
        static void Shortened() => Left(0, 100000, 115000, 4);

        // Settings

        [Case("R51")]
        static void DefaultCooldown() => Check.Equal(12, new NoseSettings().cooldownHours, "cooldown");

        [Case("R52")]
        static void NoChangesAtTheStart()
        {
            var settings = new NoseSettings();
            Check.Equal(0, settings.conditionsOn.Count, "conditionsOn");
            Check.Equal(0, settings.conditionsOff.Count, "conditionsOff");
            Check.Equal(0, settings.dogsOn.Count, "dogsOn");
            Check.Equal(0, settings.dogsOff.Count, "dogsOff");
        }

        static void Repaired(int stored, int expected)
        {
            var settings = new NoseSettings { cooldownHours = stored };
            settings.Repair();
            Check.Equal(expected, settings.cooldownHours, $"stored {stored}");
        }

        [Case("R53")]
        static void CooldownBelowTheRange() => Repaired(-1, 0);

        [Case("R54")]
        static void CooldownAboveTheRange()
        {
            Repaired(121, 120);
            Repaired(100000, 120);
        }

        [Case("R55")]
        static void CooldownAtTheEdges()
        {
            foreach (int hours in new[] { 0, 1, 119, 120 })
            {
                Repaired(hours, hours);
            }
        }

        // Starting lists

        private static readonly string[] NineConditions =
        {
            "AvP_XenomorphImpregnation", "AvP_NeomorphImpregnation", "AvP_ParasiteFever", "USH_Necroa",
            "Necronoid_Infection", "Necronoid_InfectionOne", "CCDevelopment_LasPlagas_Infection_Subordinate",
            "CCDevelopment_LasPlagas_Infection_Superior", "CCDevelopment_LasPlagas_Infection_Dominant",
        };

        /// <summary>The same names, each once, in any order.</summary>
        static void Names(IEnumerable<string> actual, string what, params string[] expected) =>
            Check.Equal(string.Join(", ", expected.OrderBy(n => n, StringComparer.Ordinal)),
                string.Join(", ", actual.OrderBy(n => n, StringComparer.Ordinal)), what);

        [Case("R56")]
        static void StartingConditions() => Names(StarterLists.Conditions, "conditions", NineConditions);

        [Case("R57")]
        static void StartingDogs() =>
            Names(StarterLists.Animals, "animals", "Husky", "LabradorRetriever", "YorkshireTerrier");

        // Lists

        static string[] L(params string[] names) => names;

        [Case("R58")]
        static void Unchanged() => Names(ListRules.Effective(L("A", "B"), None, None), "in use", "A", "B");

        [Case("R59")]
        static void Empty() => Names(ListRules.Effective(None, None, None), "in use");

        [Case("R60")]
        static void Added() => Names(ListRules.Effective(L("A", "B"), L("C"), None), "in use", "A", "B", "C");

        [Case("R61")]
        static void Removed() => Names(ListRules.Effective(L("A", "B"), None, L("A")), "in use", "B");

        [Case("R62")]
        static void UpdateAddsAStartingName() =>
            Names(ListRules.Effective(L("A", "B", "D"), L("C"), L("A")), "in use", "B", "C", "D");

        [Case("R63")]
        static void AddedAndStarting() => Names(ListRules.Effective(L("A", "C"), L("C"), None), "in use", "A", "C");

        static void Switched(string[] starting, string[] on, string[] off, string name, bool wanted,
            string[] expectedOn, string[] expectedOff)
        {
            var result = ListRules.Switch(starting, on, off, name, wanted);
            Names(result.On, "on", expectedOn);
            Names(result.Off, "off", expectedOff);
        }

        [Case("R64")]
        static void RemoveStarting() => Switched(L("A"), None, None, "A", false, None, L("A"));

        [Case("R65")]
        static void SwitchBackOn() => Switched(L("A"), None, L("A"), "A", true, None, None);

        [Case("R66")]
        static void Add() => Switched(L("A"), None, None, "B", true, L("B"), None);

        [Case("R67")]
        static void RemoveAdded() => Switched(L("A"), L("B"), None, "B", false, None, None);

        [Case("R68")]
        static void AlreadySo()
        {
            Switched(L("A"), L("B"), None, "A", true, L("B"), None);
            Switched(L("A"), L("B"), None, "B", true, L("B"), None);
        }

        [Case("R69")]
        static void RemoveTwice() => Switched(L("A"), None, L("A"), "A", false, None, L("A"));

        [Case("R70")]
        static void AddedThenStarting()
        {
            var result = ListRules.Switch(L("B"), L("B"), None, "B", false);
            Check.True(!ListRules.Effective(L("B"), result.On, result.Off).Contains("B"), "B is still in use");
            Check.True(!result.On.Intersect(result.Off).Any(), "a name is in both on and off");
        }

        [Case("R71")]
        static void MissingNamesKept()
        {
            var result = ListRules.Switch(L("A"), L("GoneOn"), L("GoneOff"), "B", true);
            Check.True(result.On.Contains("GoneOn"), "GoneOn lost");
            Check.True(result.Off.Contains("GoneOff"), "GoneOff lost");
        }

        [Case("R72")]
        static void NeverBothOnAndOff()
        {
            string[] starting = L("A", "B");
            string[] names = L("A", "B", "C", "D");
            var on = new List<string>();
            var off = new List<string>();
            for (int i = 0; i < 1000; i++)
            {
                string name = names[Rand.Range(0, names.Length)];
                bool wanted = Rand.Value < 0.5f;
                (on, off) = ListRules.Switch(starting, on, off, name, wanted);
                string what = $"call {i} ({name}, {wanted})";
                Check.True(!on.Intersect(off).Any(), $"{what}: a name is in both");
                Check.Equal(on.Count, on.Distinct().Count(), $"{what}: names in on");
                Check.Equal(off.Count, off.Distinct().Count(), $"{what}: names in off");
                Check.Equal(wanted, ListRules.Effective(starting, on, off).Contains(name), $"{what}: in use");
            }
        }

        [Case("R73")]
        static void StartingListsUntouched()
        {
            string[] conditions = StarterLists.Conditions.ToArray();
            string[] animals = StarterLists.Animals.ToArray();
            string first = animals[0];
            var result = ListRules.Switch(StarterLists.Animals, None, None, first, false);
            Check.True(!ListRules.Effective(StarterLists.Animals, result.On, result.Off).Contains(first),
                $"{first} is still in use");
            Names(StarterLists.Conditions, "conditions", conditions);
            Names(StarterLists.Animals, "animals", animals);
        }

        // Patient records

        static void Kept(bool expected, int alerts, int lastExamined, int now) =>
            Check.Equal(expected, PatientRules.KeepRecord(alerts, lastExamined, now),
                $"KeepRecord({alerts}, {lastExamined}, {now})");

        [Case("R74")]
        static void AlertNeverExamined() => Kept(true, 1, -1, 100000);

        [Case("R75")]
        static void NothingToRemember()
        {
            Kept(false, 0, -1, 100000);
            Kept(false, 0, -1, 0);
        }

        [Case("R76")]
        static void KeptAfterAnExaminationAtTickZero() => Kept(true, 0, 0, 0);

        [Case("R77")]
        static void OneTickUnderFiveDays() => Kept(true, 0, 100000, 399999);

        [Case("R78")]
        static void ExactlyFiveDays() => Kept(false, 0, 100000, 400000);

        [Case("R79")]
        static void LongPastFiveDays() => Kept(false, 0, 100000, 900000);

        [Case("R80")]
        static void AlertWithOldExamination() => Kept(true, 1, 100000, 900000);

        // The dog's cooldown

        static int Cooldown(int level) => SniffRules.CooldownTicks(level);

        static void Resting(int expected, int lastFound, int now, int level) =>
            Check.Equal(expected, SniffRules.CooldownLeft(lastFound, now, level),
                $"CooldownLeft({lastFound}, {now}, {level})");

        static void AtEveryLevel(Action<int> check)
        {
            for (int level = 0; level <= 7; level++)
            {
                check(level);
            }
        }

        [Case("R81")]
        static void CooldownAtEveryLevel() =>
            AtEveryLevel(n => Check.Equal(40000 - 5000 * n, Cooldown(n), $"CooldownTicks({n})"));

        [Case("R82")]
        static void FullyTrainedDogStillRests() => Check.True(Cooldown(7) > 0, $"cooldown {Cooldown(7)}");

        [Case("R83")]
        static void EveryLevelShortensTheCooldown()
        {
            for (int n = 0; n < 7; n++)
            {
                Check.True(Cooldown(n + 1) < Cooldown(n), $"level {n + 1}: {Cooldown(n + 1)}, below: {Cooldown(n)}");
            }
        }

        [Case("R84")]
        static void NeverFoundAnything() => AtEveryLevel(n =>
        {
            Resting(0, -1, 0, n);
            Resting(0, -1, 100000, n);
        });

        [Case("R85")]
        static void JustFound() => AtEveryLevel(n => Resting(Cooldown(n), 100000, 100000, n));

        [Case("R86")]
        static void Resting4000TicksIn() => AtEveryLevel(n => Resting(Cooldown(n) - 4000, 100000, 104000, n));

        [Case("R87")]
        static void OneTickBeforeTheDogIsReady() =>
            AtEveryLevel(n => Resting(1, 100000, 100000 + Cooldown(n) - 1, n));

        [Case("R88")]
        static void DogExactlyReady() => AtEveryLevel(n => Resting(0, 100000, 100000 + Cooldown(n), n));

        [Case("R89")]
        static void DogLongReady() => AtEveryLevel(n => Resting(0, 100000, 900000, n));

        [Case("R90")]
        static void FoundAtTheFirstTick() => AtEveryLevel(n => Resting(Cooldown(n), 0, 0, n));

        [Case("R91")]
        static void LevelChangedDuringTheCooldown()
        {
            for (int n = 0; n < 7; n++)
            {
                int now = 100000 + Cooldown(n + 1);
                Check.True(Cooldown(n) - Cooldown(n + 1) > 0, $"level {n}'s cooldown should still be running");
                Resting(Cooldown(n) - Cooldown(n + 1), 100000, now, n);
                Resting(0, 100000, now, n + 1);
            }
        }

        // The time between a dog's rolls for one patient

        static void Rolls(bool expected, int lastRoll, int now) =>
            Check.Equal(expected, SniffRules.MayRoll(lastRoll, now), $"MayRoll({lastRoll}, {now})");

        [Case("R92")]
        static void NeverRolled()
        {
            Rolls(true, -1, 0);
            Rolls(true, -1, 100000);
        }

        [Case("R93")]
        static void TooSoon()
        {
            Rolls(false, 100000, 100000);
            Rolls(false, 100000, 100000 + SniffRules.RetryTicks - 1);
        }

        [Case("R94")]
        static void DueAgain()
        {
            Rolls(true, 100000, 100000 + SniffRules.RetryTicks);
            Rolls(true, 100000, 900000);
        }

        [Case("R95")]
        static void RolledAtTheFirstTick()
        {
            Rolls(false, 0, 0);
            Rolls(false, 0, SniffRules.RetryTicks - 1);
            Rolls(true, 0, SniffRules.RetryTicks);
        }

        [Case("R96")]
        static void TimeBetweenRolls() => Check.Equal(5000, SniffRules.RetryTicks, "retry");

        [Case("R97")]
        static void ScansCloseTogether() =>
            Check.True(SniffRules.ScanIntervalTicks > 0 && SniffRules.ScanIntervalTicks <= 100,
                $"scan interval {SniffRules.ScanIntervalTicks}");

        [Case("R98")]
        static void AverageHoursToAlert()
        {
            double untrained = AverageTicksToAlert(0) / ExamRules.TicksPerHour;
            double trained = AverageTicksToAlert(7) / ExamRules.TicksPerHour;
            Check.True(untrained >= 4.3 && untrained <= 5.0, $"untrained {untrained} hours");
            Check.True(trained == 0, $"level 7 {trained} hours");
        }

        [Case("R99")]
        static void ThreeVisitsToAnUntrainedDogTodaysValue()
        {
            double chance = HitWithinThree();
            Check.True(chance >= 0.6 && chance <= 0.7, $"chance {chance}");
        }

        // The chance at every level, and the hit

        [Case("R100")]
        static void EveryLevelRaisesTheChance()
        {
            AtEveryLevel(n =>
            {
                float chance = SniffRules.NoticeChance(n);
                Check.True(chance > 0 && chance <= 1, $"NoticeChance({n}) is {chance}");
                Check.True(n == 0 || chance > SniffRules.NoticeChance(n - 1), $"level {n} is no better");
            });
        }

        [Case("R101")]
        static void ChanceOfALevelOutOfRange()
        {
            foreach ((int level, int nearest) in new[] { (-100, 0), (-1, 0), (8, 7), (100, 7) })
            {
                Check.Equal(SniffRules.NoticeChance(nearest), SniffRules.NoticeChance(level), $"NoticeChance({level})");
            }
        }

        [Case("R102")]
        static void CooldownOfALevelOutOfRange()
        {
            foreach ((int level, int nearest) in new[] { (-100, 0), (-1, 0), (8, 7), (100, 7) })
            {
                Check.Equal(Cooldown(nearest), Cooldown(level), $"CooldownTicks({level})");
            }

            Resting(Cooldown(0), 100000, 100000, -1);
            Resting(Cooldown(7), 100000, 100000, 8);
        }

        [Case("R103")]
        static void BelowTheChanceIsAHit() => AtEveryLevel(n =>
        {
            Hit(true, 0, n);
            Hit(true, SniffRules.NoticeChance(n) - 0.01f, n);
        });

        [Case("R104")]
        static void AtTheChanceOrAboveIsAMiss()
        {
            for (int n = 0; n < 7; n++)
            {
                Hit(false, SniffRules.NoticeChance(n), n);
                Hit(false, SniffRules.NoticeChance(n) + 0.01f, n);
                Hit(false, 1, n);
            }
        }

        [Case("R105")]
        static void TheLastLevelAlwaysHits()
        {
            foreach (int level in new[] { 7, 8, 100 })
            {
                Hit(true, 0.999f, level);
                Hit(true, 1, level);
            }
        }

        [Case("R106")]
        static void EachLevelWinsARollTheOneBelowLoses()
        {
            for (int n = 1; n <= 7; n++)
            {
                float roll = (SniffRules.NoticeChance(n - 1) + SniffRules.NoticeChance(n)) / 2;
                Hit(true, roll, n);
                Hit(false, roll, n - 1);
            }
        }

        // Saved training

        [Case("R107")]
        static void NoSavedPosition() => Check.True(!TrainingRules.Moved(-1, 14), "moved");

        [Case("R108")]
        static void SamePosition() => Check.True(!TrainingRules.Moved(14, 14), "moved");

        [Case("R109")]
        static void SkillAddedOrRemoved()
        {
            Check.True(TrainingRules.Moved(14, 15), "added: not moved");
            Check.True(TrainingRules.Moved(14, 13), "removed: not moved");
        }

        [Case("R110")]
        static void OldPositionAnotherSkills()
        {
            Check.True(TrainingRules.OldSlotInUse(14, 15, 16), "added: not in use");
            Check.True(!TrainingRules.OldSlotInUse(14, 13, 14), "removed: in use");
            Check.True(!TrainingRules.OldSlotInUse(14, 14, 15), "not moved: in use");
        }

        [Case("R111")]
        static void StillOursAtTheOldPosition()
        {
            Check.True(TrainingRules.HoldsOurs(3, true, true, 3, true, true), "learned steps");
            Check.True(TrainingRules.HoldsOurs(0, false, true, 0, false, true), "the wish only");
            Check.True(TrainingRules.HoldsOurs(0, true, false, 0, true, false), "learned only");
        }

        [Case("R112")]
        static void AnotherSkillsValues()
        {
            Check.True(!TrainingRules.HoldsOurs(2, true, true, 3, true, true), "other steps");
            Check.True(!TrainingRules.HoldsOurs(3, false, true, 3, true, true), "other learned");
            Check.True(!TrainingRules.HoldsOurs(3, true, false, 3, true, true), "other wish");
            Check.True(!TrainingRules.HoldsOurs(0, false, false, 0, false, false), "nothing");
        }

        // Missing patients

        [Case("R113")]
        static void FoundIsNotMissing() => Check.True(!PatientRules.MissingTooLong(-1, 900000), "too long");

        [Case("R114")]
        static void MissingForFiveDays()
        {
            Check.True(!PatientRules.MissingTooLong(100000, 100000), "at once");
            Check.True(!PatientRules.MissingTooLong(100000, 399999), "one tick early");
            Check.True(PatientRules.MissingTooLong(100000, 400000), "after 5 days");
        }

        // A doctor examining themselves

        static void SelfChanceIs(double expected, int level) =>
            Check.Near(expected, ExamRules.Chance(level, self: true), 0.0001, $"Chance({level}, self)");

        [Case("R115")]
        static void SelfAtZero() => SelfChanceIs(0.14, 0);

        [Case("R116")]
        static void SelfAtTwenty() => SelfChanceIs(0.665, 20);

        [Case("R117")]
        static void SelfInTheMiddle() => SelfChanceIs(0.4025, 10);

        [Case("R118")]
        static void SelfIsSeventyPercentAtEveryLevel()
        {
            for (int n = 0; n <= 20; n++)
            {
                SelfChanceIs(0.7 * ExamRules.Chance(n, false), n);
            }
        }

        [Case("R119")]
        static void SomeoneElseGetsTheFullChance()
        {
            foreach ((int level, double expected) in new[] { (0, 0.20), (10, 0.575), (20, 0.95) })
            {
                Check.Near(expected, ExamRules.Chance(level, false), 0.0001, $"Chance({level}, other)");
            }
        }

        [Case("R120")]
        static void SelfOutOfRange()
        {
            SelfChanceIs(0.14, -1);
            SelfChanceIs(0.665, 21);
            SelfChanceIs(0.665, 100);
        }

        [Case("R121")]
        static void SelfRisesWithEveryLevel()
        {
            for (int n = 0; n < 20; n++)
            {
                Check.True(ExamRules.Chance(n + 1, true) > ExamRules.Chance(n, true), $"no rise from {n}");
            }
        }

        // Work from the list of operations

        static void Goes(bool expected, bool suspended, int ticksLeft, bool self, bool otherCould) =>
            Check.Equal(expected, ExamRules.GoesFromList(suspended, ticksLeft, self, otherCould),
                $"GoesFromList({suspended}, {ticksLeft}, {self}, {otherCould})");

        static void NeverGoes(bool suspended, int ticksLeft)
        {
            foreach (bool self in new[] { false, true })
            {
                foreach (bool otherCould in new[] { false, true })
                {
                    Goes(false, suspended, ticksLeft, self, otherCould);
                }
            }
        }

        [Case("R122")]
        static void SomeoneElseFromTheList() => Goes(true, false, 0, false, false);

        [Case("R123")]
        static void AnotherDoctorDoesntMatterForSomeoneElse() => Goes(true, false, 0, false, true);

        [Case("R124")]
        static void SuspendedNeverGoes() => NeverGoes(true, 0);

        [Case("R125")]
        static void CooldownNeverGoes()
        {
            NeverGoes(false, 1);
            NeverGoes(false, 30000);
        }

        [Case("R126")]
        static void OwnEntryWithNobodyElse() => Goes(true, false, 0, true, false);

        [Case("R127")]
        static void OwnEntryWaitsForSomebodyElse() => Goes(false, false, 0, true, true);
    }
}
