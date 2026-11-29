using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class DamageNumberCatalogTests
    {
        private DamageNumberCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<DamageNumberCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_catalog != null)
            {
                Object.DestroyImmediate(_catalog);
            }
        }

        [Test]
        public void ANewCatalogIsOffWithTheDefaultSettings()
        {
            Assert.That(_catalog.Enabled, Is.False);
            var settings = _catalog.ToSettings();
            Assert.That(settings.LifetimeSeconds, Is.EqualTo(0.8f));
            Assert.That(settings.RiseDistance, Is.EqualTo(48f));
            Assert.That(settings.FadeFraction, Is.EqualTo(0.5f));
            Assert.That(settings.MaxCount, Is.EqualTo(24));
        }

        [Test]
        public void SetSettingsIsReadBackAndResetRestoresTheDefaults()
        {
            _catalog.Enabled = true;
            _catalog.SetSettings(new DamageNumberSettings(2f, 10f, 0.25f, 4));

            var set = _catalog.ToSettings();
            Assert.That(set.LifetimeSeconds, Is.EqualTo(2f));
            Assert.That(set.RiseDistance, Is.EqualTo(10f));
            Assert.That(set.FadeFraction, Is.EqualTo(0.25f));
            Assert.That(set.MaxCount, Is.EqualTo(4));

            _catalog.ResetToDefaults();

            Assert.That(_catalog.Enabled, Is.False);
            Assert.That(_catalog.ToSettings().LifetimeSeconds, Is.EqualTo(DamageNumberSettings.DefaultLifetimeSeconds));
            Assert.That(_catalog.ToSettings().MaxCount, Is.EqualTo(DamageNumberSettings.DefaultMaxCount));
            Assert.Throws<ArgumentNullException>(() => _catalog.SetSettings(null));
        }

        [Test]
        public void ADefaultCatalogValidates()
        {
            Assert.DoesNotThrow(() => _catalog.Validate());
        }

        [Test]
        public void ACatalogWithABadValueNamesItselfWhenValidated()
        {
            _catalog.name = "BrokenNumbers";
            var serialized = new SerializedObject(_catalog);
            serialized.FindProperty("_maxCount").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var thrown = Assert.Throws<CatalogValidationException>(() => _catalog.Validate());

            Assert.That(thrown.Message, Does.StartWith("damage number catalog 'BrokenNumbers': "));
            Assert.That(thrown.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void LoadTakesTheCatalogFromTheGameContentFirst()
        {
            Assert.That(DamageNumberCatalog.Load(() => _catalog), Is.SameAs(_catalog));
        }

        [Test]
        public void LoadNeedsAWayToReadTheGameContent()
        {
            Assert.Throws<ArgumentNullException>(() => DamageNumberCatalog.Load(null));
        }
    }
}
