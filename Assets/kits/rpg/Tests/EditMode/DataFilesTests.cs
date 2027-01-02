using System;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rpg.Tests
{
    public sealed class DataFilesTests
    {
        private static readonly string[] _expectedNames =
        {
            "stats", "level-curve", "members", "enemies", "skills", "items", "gear", "maps", "troops", "rules",
            "field", "field-scripts", "input", "screen-input", "menu", "strings", "save-slots", "sounds", "feedback", "touch-controls",
        };

        [Test]
        public void TheSetHoldsEveryFileTheBootstrapAndTheAdventureRead()
        {
            Assert.That(DataFiles.Names, Is.EqualTo(_expectedNames));
            Assert.That(DataFiles.Create().Names, Is.EqualTo(_expectedNames));
        }

        [Test]
        public void ThePathsAreUnderTheKitResourcesFolder()
        {
            Assert.That(DataFiles.ResourcePathOf(ContentFile.LevelCurve), Is.EqualTo("Rpg/level-curve"));
            Assert.That(DataFiles.ResourcePathOf(FieldFile.Scripts), Is.EqualTo("Rpg/field-scripts"));
            Assert.That(DataFiles.ResourcePathOf(DataFiles.InputActionsFile), Is.EqualTo("Rpg/input"));
            Assert.That(ScreenResources.InputPath, Is.EqualTo("Rpg/screen-input"));
            Assert.That(DataFiles.ResourcePathOf(DataFiles.SoundsFile), Is.EqualTo("Rpg/sounds"));
            Assert.That(DataFiles.ResourcePathOf(DataFiles.FeedbackFile), Is.EqualTo("Rpg/feedback"));
            Assert.That(DataFiles.ResourcePathOf(DataFiles.TouchControlsFile), Is.EqualTo("Rpg/touch-controls"));
        }

        [Test]
        public void TheContentAndFieldFilesAreSetByTheirEnum()
        {
            var rules = new TextAsset("{}") { name = "rules" };
            try
            {
                var data = DataFiles.Create().Set(ContentFile.Rules, rules);

                Assert.That(data.Get(ContentFile.Rules), Is.SameAs(rules));
                Assert.That(data["rules"], Is.SameAs(rules));
                Assert.That(data.Get(FieldFile.Field), Is.Null);
                Assert.That(data.Source(ContentFile.Rules).Name, Is.EqualTo("rules"));
                Assert.That(data.MenuSource().Found, Is.False);
                Assert.That(data.MenuSource().Name, Is.EqualTo("Resources/Rpg/menu.json"));
                Assert.Throws<ArgumentOutOfRangeException>(() => data.Get((ContentFile)99));
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }
    }
}
