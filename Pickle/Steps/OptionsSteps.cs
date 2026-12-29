using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using Verse;
using static TheNoseKnows.Steps.Harness;

namespace TheNoseKnows.Steps
{
    /// <summary>The steps of User Stories 4 and 6: the behaviour behind the options. The window: WindowSteps.</summary>
    [PickleSteps]
    public class OptionsSteps
    {
        /// <summary>Whether the player's settings file has been put aside, and what it held (null for none).</summary>
        private static bool fileNoted;
        private static byte[] ownFile;

        [AfterScenario]
        public Task PutTheFileBack(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (!fileNoted)
                {
                    return;
                }

                string path = SettingsFile();
                if (ownFile != null)
                {
                    File.WriteAllBytes(path, ownFile);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }

                fileNoted = false;
                ownFile = null;
            });
        }

        [Given("the animal {string} is switched {word} for the dogs")]
        public Task SwitchAnimal(PickleContext ctx, string defName, string state)
        {
            return OnMain(() =>
            {
                RequireSwapped(ctx);
                ctx.Require(state == "on" || state == "off", $"\"{state}\" is neither on nor off");
                ctx.Require(DefDatabase<ThingDef>.GetNamedSilentFail(defName)?.race?.Animal == true,
                    $"there is no animal \"{defName}\"");
                ActiveLists.SetDog(defName, state == "on");
            });
        }

        [Given("the options list the missing condition {string} and the missing animal {string} switched on")]
        public Task ListMissing(PickleContext ctx, string condition, string animal)
        {
            return OnMain(() =>
            {
                RequireSwapped(ctx);
                ctx.Require(DefDatabase<HediffDef>.GetNamedSilentFail(condition) == null, $"\"{condition}\" is not missing");
                ctx.Require(DefDatabase<ThingDef>.GetNamedSilentFail(animal) == null, $"\"{animal}\" is not missing");
                ActiveLists.SetCondition(condition, true);
                ActiveLists.SetDog(animal, true);
            });
        }

        [Given("the missing mod's starting condition {string} is switched off for the dogs")]
        public Task SwitchOffMissing(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                ctx.Require(StarterLists.Conditions.Contains(defName), $"\"{defName}\" is not a starting condition");
                ctx.Require(DefDatabase<HediffDef>.GetNamedSilentFail(defName) == null, $"\"{defName}\" is not missing");
                RequireSwapped(ctx);
                ActiveLists.SetCondition(defName, false);
            });
        }

        /// <summary>
        /// Writes the settings file the way the game does and reads it back as at a start. The player's own
        /// file is put back after the scenario.
        /// </summary>
        [When("the options are written to disk and read back as at a game start")]
        public Task WriteAndRead(PickleContext ctx)
        {
            return OnMain(() =>
            {
                RequireSwapped(ctx);
                string path = SettingsFile();
                if (!fileNoted)
                {
                    ownFile = File.Exists(path) ? File.ReadAllBytes(path) : null;
                    fileNoted = true;
                }

                NoseSettings written = TheNoseKnowsMod.Settings;
                LoadedModManager.WriteModSettings(Folder, Handle, written);
                ctx.Require(File.Exists(path), $"no settings file at {path}");

                TheNoseKnowsMod.Settings = LoadedModManager.ReadModSettings<NoseSettings>(Folder, Handle);
                ctx.Require(TheNoseKnowsMod.Settings != written, "the settings were not read back");
                ActiveLists.Rebuild();
            });
        }

        /// <summary>Condition or animal: on means in use once worked out with the starting list, off means
        /// kept as taken out of it.</summary>
        [Then("the options still list {string} switched {word}")]
        public Task StillListed(PickleContext ctx, string defName, string state)
        {
            return OnMain(() =>
            {
                ctx.Require(state == "on" || state == "off", $"\"{state}\" is neither on nor off");
                NoseSettings settings = TheNoseKnowsMod.Settings;
                bool on = ListRules.Effective(StarterLists.Conditions, settings.conditionsOn, settings.conditionsOff)
                        .Contains(defName)
                    || ListRules.Effective(StarterLists.Animals, settings.dogsOn, settings.dogsOff).Contains(defName);
                bool off = settings.conditionsOff.Contains(defName) || settings.dogsOff.Contains(defName);
                ctx.Assert(state == "on" ? on && !off : off && !on,
                    $"\"{defName}\" is not listed as switched {state}: in use {on}, taken out {off}");
            });
        }

        [Then("the dogs react to no conditions")]
        public Task NoConditions(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(ActiveLists.Conditions.Count == 0,
                "the dogs react to " + string.Join(", ", ActiveLists.Conditions.Select(d => d.defName))));
        }

        [Then("the conditions the dogs react to include {string}")]
        public Task Includes(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Assert(ActiveLists.Conditions.Any(d => d.defName == defName),
                $"the dogs do not react to {defName}"));
        }

        [Then("the conditions the dogs react to do not include {string}")]
        public Task DoesNotInclude(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Assert(ActiveLists.Conditions.All(d => d.defName != defName),
                $"the dogs react to {defName}"));
        }

        [Then("the animals that count as dogs are exactly {string}")]
        public Task DogsAre(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                string wanted = string.Join(", ", names.Split(',').Select(n => n.Trim())
                    .OrderBy(n => n, StringComparer.Ordinal));
                string found = string.Join(", ", ActiveLists.Dogs.Select(d => d.defName)
                    .OrderBy(n => n, StringComparer.Ordinal));
                ctx.Assert(found == wanted, $"the dogs are \"{found}\", not \"{wanted}\"");
            });
        }

        [Then("the examination cooldown setting is {int} hours")]
        public Task CooldownSetting(PickleContext ctx, int hours)
        {
            return OnMain(() => ctx.Assert(TheNoseKnowsMod.Settings.cooldownHours == hours,
                $"the cooldown setting is {TheNoseKnowsMod.Settings.cooldownHours} hours, not {hours}"));
        }

        private static string Folder => TheNoseKnowsMod.Instance.Content.FolderName;

        private static string Handle => nameof(TheNoseKnowsMod);

        /// <summary>The file the game keeps a mod's settings in.</summary>
        private static string SettingsFile() => Path.Combine(GenFilePaths.ConfigFolderPath,
            GenText.SanitizeFilename($"Mod_{Folder}_{Handle}.xml"));

        private static void RequireSwapped(PickleContext ctx)
        {
            ctx.Require(SniffSteps.OptionsSwapped, "run 'the mod's options are at their starting values' first");
        }
    }
}
