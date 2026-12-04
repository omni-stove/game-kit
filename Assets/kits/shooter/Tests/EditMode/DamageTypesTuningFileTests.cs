using GameKit.Core;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class DamageTypesTuningFileTests
    {
        private static readonly string[] _bundledTypes = { "physical", "fire" };

        private GameContent _content;

        [SetUp]
        public void SetUp()
        {
            // Resources に置いた入口の属性の一覧が、キットの同梱のファイルの代わりに読まれないようにする。
            _content = ScriptableObject.CreateInstance<GameContent>();
            GameContent.Use(_content);
            KitTuning.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            Object.DestroyImmediate(_content);
            KitTuning.Reload();
        }

        [Test]
        public void TheBundledFileKeepsPhysicalAsTheDefault()
        {
            var asset = Resources.Load<TextAsset>(DamageTypeJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/damage-types.json");

            var spec = DamageTypeJson.Parse(asset.text, "Resources/Tuning/damage-types.json");

            Assert.That(spec.DamageTypes, Is.EqualTo(_bundledTypes));
            Assert.That(spec.DefaultDamageType, Is.EqualTo(DamageTypeSpec.DefaultDamageTypeId));
            Assert.That(spec.Rounding, Is.EqualTo(DamageTypeSpec.DefaultRounding));
            Assert.That(spec.MinimumDamage, Is.EqualTo(DamageTypeSpec.DefaultMinimumDamage));
            Assert.That(spec.ReductionFirst, Is.EqualTo(DamageTypeSpec.DefaultReductionFirst));
        }

        [Test]
        public void KitTuningReadsTheBundledFileUnlessTheEntryHasOne()
        {
            Assert.That(KitTuning.DamageTypes.DamageTypes, Is.EqualTo(_bundledTypes));

            var own = new TextAsset("{\"damageTypes\": [\"kinetic\", \"plasma\"], \"defaultDamageType\": \"kinetic\"}");
            try
            {
                _content.DamageTypesTuning = own;
                KitTuning.Reload();

                Assert.That(KitTuning.DamageTypes.DefaultDamageType, Is.EqualTo("kinetic"));
                Assert.That(KitTuning.DamageTypes.Has("plasma"), Is.True);
                Assert.That(KitTuning.DamageTypes.Has("fire"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(own);
            }
        }
    }
}
