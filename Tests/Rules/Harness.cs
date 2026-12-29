using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace RuleTests
{
    /// <summary>Marks a static void method as the test of one case in cases.md.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class CaseAttribute : Attribute
    {
        public CaseAttribute(string id) { Id = id; }

        public string Id { get; }
    }

    public sealed class RuleFailed : Exception
    {
        public RuleFailed(string message) : base(message) { }
    }

    /// <summary>What the tests check with. A failed check throws, and the runner reports it.</summary>
    public static class Check
    {
        public static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new RuleFailed($"{what}: expected {expected}, got {actual}");
            }
        }

        public static void Near(double expected, double actual, double tolerance, string what)
        {
            // Written so that NaN fails.
            if (!(Math.Abs(expected - actual) <= tolerance))
            {
                throw new RuleFailed($"{what}: expected {expected} within {tolerance}, got {actual}");
            }
        }

        public static void True(bool condition, string what)
        {
            if (!condition)
            {
                throw new RuleFailed(what);
            }
        }

        /// <summary>
        /// Rolls <paramref name="trials"/> times and checks the share of hits against the chance the spec gives.
        /// The seed is fixed, so a pass or fail repeats. The margin is 5 standard deviations.
        /// </summary>
        public static void Odds(double chance, int trials, Func<bool> roll, string what)
        {
            int hits = 0;
            for (int i = 0; i < trials; i++)
            {
                if (roll())
                {
                    hits++;
                }
            }

            double margin = 5 * Math.Sqrt(chance * (1 - chance) / trials);
            Near(chance, (double)hits / trials, margin, $"{what} ({trials} rolls)");
        }
    }

    public static class Program
    {
        private static string[] folders;

        public static int Main()
        {
            // Nothing in this method may name a type of the game or the mod: they load through the resolver below.
            Dictionary<string, string> paths = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .ToDictionary(a => a.Key, a => a.Value);
            folders = new[] { paths["ModDir"], paths["GameDir"], paths["HarmonyDir"] };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Console.WriteLine($"Folder not found: {folder}");
                    return 2;
                }
            }

            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            return Run(paths["CasesFile"]);
        }

        private static Assembly Resolve(object sender, ResolveEventArgs e)
        {
            string file = new AssemblyName(e.Name).Name + ".dll";
            string path = folders.Select(f => Path.Combine(f, file)).FirstOrDefault(File.Exists);
            return path == null ? null : Assembly.LoadFrom(path);
        }

        private static int Run(string casesFile)
        {
            // The first cell of each table row that looks like an ID (R1, R2a, ...).
            List<string> cases = File.ReadAllLines(casesFile)
                .Select(l => Regex.Match(l, @"^\|\s*(R\d+[a-z]?)\s*\|"))
                .Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
            var tests = typeof(Program).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Select(m => (Method: m, Case: m.GetCustomAttribute<CaseAttribute>()))
                .Where(x => x.Case != null).ToList();

            int failed = 0;
            void Fail(string id, string why)
            {
                failed++;
                Console.WriteLine($"FAIL {id}  {why}");
            }

            if (cases.Count == 0)
            {
                Fail("cases.md", "has no cases");
            }

            foreach (string id in cases.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key))
            {
                Fail(id, "is in cases.md twice");
            }

            foreach (string id in cases.Distinct().Where(c => tests.All(t => t.Case.Id != c)))
            {
                Fail(id, "is in cases.md but has no test");
            }

            foreach (var (method, attribute) in tests)
            {
                if (!cases.Contains(attribute.Id))
                {
                    Fail(attribute.Id, $"({method.Name}) has a test but isn't in cases.md");
                    continue;
                }

                try
                {
                    Seed();
                    method.Invoke(null, null);
                    Console.WriteLine($"ok   {attribute.Id}  {method.Name}");
                }
                catch (Exception ex)
                {
                    Exception real = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                    Fail(attribute.Id, $"{method.Name}: {(real is RuleFailed ? real.Message : real.ToString())}");
                }
            }

            Console.WriteLine($"Rule tests: {tests.Count} run, {failed} failed.");
            return failed == 0 ? 0 : 1;
        }

        /// <summary>The same random numbers for every test, whatever ran before it.</summary>
        private static void Seed()
        {
            Verse.Rand.Seed = 20261228;
        }
    }
}
