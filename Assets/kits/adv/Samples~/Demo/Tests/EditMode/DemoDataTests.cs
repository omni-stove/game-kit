using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Adv.Core;
using Adv.Runtime;
using Adv.Samples.Demo.Editor;
using GameKit.Core;
using NUnit.Framework;
using UnityEditor;

namespace Adv.Samples.Demo.Tests
{
    // サンプルは JSON だけを替えた別の事件。キットのファイルが 1 つでも混ざると、キットの文やセーブで遊ぶことになる。
    public sealed class DemoDataTests
    {
        private static readonly Regex _keyItems = new Regex("\"(?:nameKey|descriptionKey|lineKey|speakerKey|promptKey|textKey)\"\\s*:\\s*\"([^\"]+)\"");

        [Test]
        public void EveryFileIsInTheSampleResourcesFolder()
        {
            var data = DemoSceneBuilder.LoadData();

            foreach (var asset in new[] { data.Characters, data.Places, data.Evidence, data.Scripts, data.Chapters, data.InputActions, data.Strings, data.SaveSlots })
            {
                Assert.That(asset, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Contain("/Resources/" + DemoSceneBuilder.ResourcesFolder + "/"));
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Not.Contain("kits/adv/Resources"), "not the kit's own file");
            }
        }

        [Test]
        public void TheCaseIsTheSamples()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Chapters.Select(c => c.Id), Is.EqualTo(new[] { "atlas" }));
            Assert.That(content.Chapters[0].Stages.Select(s => s.Id), Is.EqualTo(new[] { "intro", "search", "trial", "verdict" }));
            Assert.That(content.Catalog.Characters.Select(c => c.Id), Is.EqualTo(new[] { "reporter", "librarian", "student" }));
            Assert.That(content.Catalog.FindPlace("archive"), Is.Not.Null);
            Assert.That(content.Catalog.HasEvidence("cutter"), Is.True);
            Assert.That(content.Catalog.FindPlace("shop"), Is.Null, "not the kit's case");
            Assert.That(content.Catalog.HasEvidence("receipt"), Is.False, "not the kit's case");
        }

        [Test]
        public void TheStringsHoldEveryKeyTheCaseAndTheScreensName()
        {
            var data = DemoSceneBuilder.LoadData();
            var table = Bootstrap.LoadStrings(data.Strings);
            Assert.That(table, Is.Not.Null);

            var keys = new HashSet<string>();
            foreach (var file in new[] { data.Characters, data.Places, data.Evidence, data.Scripts, data.Chapters })
            {
                foreach (Match match in _keyItems.Matches(file.text))
                {
                    keys.Add(match.Groups[1].Value);
                }
            }

            var screens = new ScreenKeys();
            foreach (var property in typeof(ScreenKeys).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                keys.Add((string)property.GetValue(screens));
            }

            Assert.That(keys.Where(key => !table.Contains(key)), Is.Empty);
            Assert.That(table.Get(ScreenKeys.DefaultTitle), Is.EqualTo("図書室の消えた地図"));
        }

        [Test]
        public void TheSavesAreKeptApartFromTheKits()
        {
            var data = DemoSceneBuilder.LoadData();

            var spec = StorySaveSlotJson.Parse(data.SaveSlots.text, data.SaveSlots.name);

            Assert.That(spec.SlotCount, Is.EqualTo(5));
            Assert.That(spec.SlotPrefix, Is.EqualTo("adv-demo-slot-"));
        }

        [Test]
        public void TheInputActionsLoad()
        {
            var data = DemoSceneBuilder.LoadData();

            using (var controls = Controls.Load(data.InputActions.text))
            {
                var system = controls.Find(Controls.SystemAction).bindings.Select(b => b.path).ToArray();
                Assert.That(system, Does.Contain("<Keyboard>/m"), "the kit's key still opens the list");
                Assert.That(system, Does.Contain("<Keyboard>/f1"), "the sample adds its own key");
            }
        }
    }
}
