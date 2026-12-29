using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace TheNoseKnows.Steps
{
    internal enum TestRole
    {
        Colonist,
        ColonistWithoutDoctorWork,
        Prisoner,
        GrownAnimal,
        YoungAnimal,
    }

    /// <summary>One of the master map's pawns and where they stand.</summary>
    internal sealed class TestPawn
    {
        public readonly string Name;
        public readonly TestRole Role;
        public readonly int X;
        public readonly int Z;

        /// <summary>The PawnKindDef of an animal, or null for a human.</summary>
        public readonly string Kind;

        public readonly bool Female;
        public readonly string LastName;

        /// <summary>An animal without a given name is known to the steps by <see cref="Name"/> only.</summary>
        public readonly bool Unnamed;

        public TestPawn(string name, TestRole role, int x, int z, string kind = null, bool female = false, string lastName = null, bool unnamed = false)
        {
            Name = name;
            Role = role;
            X = x;
            Z = z;
            Kind = kind;
            Female = female;
            LastName = lastName;
            Unnamed = unnamed;
        }

        public bool IsAnimal => Kind != null;

        public override string ToString() =>
            $"{Name}: {Role} {Kind} {(Female ? "female" : "male")} {LastName}{(Unnamed ? " unnamed" : string.Empty)} ({X},{Z})";
    }

    /// <summary>A walled, roofed room without a door, given by its inside cells.</summary>
    internal sealed class TestRoom
    {
        public readonly string Name;
        public readonly int MinX, MinZ, MaxX, MaxZ;

        public TestRoom(string name, int minX, int minZ, int maxX, int maxZ)
        {
            Name = name;
            MinX = minX;
            MinZ = minZ;
            MaxX = maxX;
            MaxZ = maxZ;
        }

        public override string ToString() => $"{Name}: inside ({MinX}..{MaxX}, {MinZ}..{MaxZ})";
    }

    /// <summary>
    /// The definition of the master test map, as written in specs/001-dog-health-alerts/test-steps.md:
    /// every value the master test save is built from. Bump <see cref="DefinitionVersion"/> whenever
    /// the build code changes in a way these values don't show, so the master is rebuilt. Pure data
    /// and file helpers, safe on any thread.
    /// </summary>
    internal static class MasterMap
    {
        public const string Name = "noses-base";
        public const string PackageId = "stormravenstudio.thenoseknows";
        public const int DefinitionVersion = 3;
        public const int WorldSeed = 20261229;

        public static string WorldSeedString => WorldSeed.ToString(CultureInfo.InvariantCulture);

        public const int MapSize = 200;
        public const int AreaMinX = 70, AreaMaxX = 140, AreaMinZ = 70, AreaMaxZ = 130;

        public static readonly TestRoom Sickbay = new TestRoom("sickbay", 100, 100, 103, 103);
        public static readonly TestRoom NextRoom = new TestRoom("next room", 105, 100, 108, 103);
        public static readonly TestRoom Prison = new TestRoom("prison", 90, 90, 93, 93);
        public static readonly TestRoom[] Rooms = { Sickbay, NextRoom, Prison };

        /// <summary>The prisoner bed: head cell, facing north, so it covers this cell and the one above.</summary>
        public const int BedX = 93, BedZ = 92;

        public const int ColonistAge = 25;
        public const float GrownAnimalAge = 3f;
        public const float YoungAnimalAge = 0.05f;

        public static readonly TestPawn[] Pawns =
        {
            new TestPawn("Ada", TestRole.Colonist, 80, 80, female: true, lastName: "Ashby"),
            new TestPawn("Bram", TestRole.Colonist, 80, 88, lastName: "Birch"),
            new TestPawn("Nora", TestRole.ColonistWithoutDoctorWork, 80, 96, female: true, lastName: "Nash"),
            new TestPawn("Ted", TestRole.Colonist, 80, 112, lastName: "Thorne"),
            new TestPawn("Pim", TestRole.Prisoner, 91, 91, lastName: "Pike"),
            new TestPawn("Rex", TestRole.GrownAnimal, 120, 80, "Husky"),
            new TestPawn("Bella", TestRole.GrownAnimal, 126, 80, "LabradorRetriever", female: true),
            new TestPawn("Pepper", TestRole.GrownAnimal, 132, 80, "YorkshireTerrier", female: true),
            new TestPawn("Pup", TestRole.YoungAnimal, 138, 80, "Husky"),
            new TestPawn("Cow", TestRole.GrownAnimal, 108, 80, "Cow", female: true, unnamed: true),
        };

        public const string BuildSaveName = "TheNoseKnowsTests-master-build";
        public const string TrialSaveName = "TheNoseKnowsTests-master-trial";

        /// <summary>What the fingerprint hashes; the stamp keeps a readable copy.</summary>
        public static string CanonicalText => string.Join("\n", new[]
        {
            "name=" + Name,
            "definitionVersion=" + DefinitionVersion,
            "worldSeed=" + WorldSeedString,
            "mapSize=" + MapSize,
            "tile=first temperate forest tile, flat, that allows a settlement; summer",
            "start=Crashlanded quick test, run until the drop pods have landed",
            "storyteller=no incidents",
            "research=none done",
            $"testArea=({AreaMinX},{AreaMinZ})-({AreaMaxX},{AreaMaxZ}) bare soil, unroofed, unfogged, empty but for what follows",
            "rooms=wooden walls, constructed roof, no door: " + string.Join("; ", Rooms.Select(r => r.ToString())),
            $"prisonerBed=wooden bed at ({BedX},{BedZ}) facing north",
            $"humans=undrafted adults aged {ColonistAge} without health conditions; animals=of the colony, untrained, "
                + $"grown aged {GrownAnimalAge.ToString(CultureInfo.InvariantCulture)}, young aged {YoungAnimalAge.ToString(CultureInfo.InvariantCulture)}",
            "pawns=" + string.Join("; ", Pawns.Select(p => p.ToString())),
            "otherPawns=none",
            "paused=true",
        }) + "\n";

        public static string Fingerprint => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(CanonicalText))).ToLowerInvariant();

        public static string FileSha256(string path)
        {
            using FileStream stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }

        public static string RwsPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".rws");

        public static string TmpPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".rws.tmp");

        public static string StampPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".fingerprint.txt");

        public static bool IsUnder(string path, string dir)
        {
            string full = Path.GetFullPath(path).Replace('/', '\\').TrimEnd('\\');
            string root = Path.GetFullPath(dir).Replace('/', '\\').TrimEnd('\\');
            return full.Equals(root, StringComparison.OrdinalIgnoreCase) || full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>The stamp next to the master save, written last in a build.</summary>
    internal sealed class MasterStamp
    {
        private const string DefinitionHeader = "--- definition ---";

        public string Fingerprint;
        public string RwsSha256;
        public string GameVersion;
        public List<string> Mods = new List<string>();

        public static MasterStamp Read(string path)
        {
            var stamp = new MasterStamp();
            foreach (string line in File.ReadAllLines(path).TakeWhile(l => l != DefinitionHeader))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string value = line.Substring(eq + 1);
                switch (line.Substring(0, eq))
                {
                    case "fingerprint": stamp.Fingerprint = value; break;
                    case "rwsSha256": stamp.RwsSha256 = value; break;
                    case "gameVersion": stamp.GameVersion = value; break;
                    case "mods": stamp.Mods = value.Split(';').ToList(); break;
                }
            }

            return stamp;
        }

        public void Write(string path)
        {
            File.WriteAllText(path,
                $"fingerprint={Fingerprint}\nrwsSha256={RwsSha256}\ngameVersion={GameVersion}\nmods={string.Join(";", Mods)}\n"
                + DefinitionHeader + "\n" + MasterMap.CanonicalText,
                new UTF8Encoding(false));
        }
    }
}
