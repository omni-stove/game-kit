using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/rts";

        [Test]
        public void TheKitFilesTheSceneReadsExist()
        {
            var files = new[]
            {
                ResourcePaths.RulesFile, ResourcePaths.FactionsFile, ResourcePaths.TerrainFile, ResourcePaths.ResourcesFile,
                ResourcePaths.UnitsFile, ResourcePaths.BuildingsFile, ResourcePaths.MapsFile, ResourcePaths.MovementFile,
                ResourcePaths.CombatFile, ResourcePaths.EconomyFile, ResourcePaths.ViewFile, ResourcePaths.InputActionsFile,
                ResourcePaths.AiFile, ResourcePaths.VoiceFile, ResourcePaths.StringsFile,
            };

            foreach (var file in files)
            {
                Assert.That(File.Exists(Path.Combine(KitFolder(), "Resources", ResourcePaths.Folder, file + ".json")), Is.True, file);
            }
        }

        [Test]
        public void TheKitFilesFillEveryDataSlot()
        {
            var kit = DataFiles.Kit;

            Assert.That(kit.Ai, Is.Not.Null);
            Assert.That(kit.Voice, Is.Not.Null);
            Assert.That(kit.Strings, Is.Not.Null);
            Assert.That(kit.Maps, Is.Not.Null);
        }

        [Test]
        public void EveryNameTheFrontierShowsHasText()
        {
            var strings = Resources.Load<TextAsset>(ResourcePaths.PathIn(ResourcePaths.Folder, ResourcePaths.StringsFile));
            Assert.That(StringTable.TryParse(strings.text, null, out var table, out var error), Is.True, error);
            var content = Content.Default;
            var voice = RtsVoiceSpec.Default;

            var keys = new List<string>();
            keys.AddRange(content.Maps.Select(m => m.NameKey));
            keys.AddRange(content.Maps.SelectMany(m => m.Landmarks).Select(l => l.NameKey));
            keys.AddRange(content.Factions.All.Select(f => f.NameKey));
            keys.AddRange(content.Resources.All.Select(r => r.NameKey));
            keys.AddRange(content.Units.All.Select(u => u.NameKey));
            keys.AddRange(content.Buildings.All.Select(b => b.NameKey));
            keys.AddRange(voice.Squads.Select(s => s.NameKey));
            foreach (var key in keys)
            {
                Assert.That(table.Contains(key), Is.True, key);
            }
        }

        [Test]
        public void EveryRefusalOfAVoiceOrderHasText()
        {
            var strings = Resources.Load<TextAsset>(ResourcePaths.PathIn(ResourcePaths.Folder, ResourcePaths.StringsFile));
            Assert.That(StringTable.TryParse(strings.text, null, out var table, out var error), Is.True, error);

            foreach (VoiceOrderRefusal refusal in System.Enum.GetValues(typeof(VoiceOrderRefusal)))
            {
                if (refusal == VoiceOrderRefusal.None)
                {
                    continue;
                }

                var key = VoiceOrderRefusals.KeyOf(refusal);
                Assert.That(table.Contains(RtsVoiceSpec.DefaultRefusedKeyPrefix + key), Is.True, refusal.ToString());
                Assert.That(table.Contains(VoiceHudKeys.DefaultRefusedKeyPrefix + key), Is.True, refusal.ToString());
            }
        }

        [Test]
        public void SpeakingIsHeldOnV()
        {
            Assert.That(VoiceCaptureSpec.DefaultPushToTalkBinding, Is.EqualTo("<Keyboard>/v"));
        }

        private static string KitFolder()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Bootstrap).Assembly);
            return package != null ? package.resolvedPath : RepositoryKit;
        }
    }
}
