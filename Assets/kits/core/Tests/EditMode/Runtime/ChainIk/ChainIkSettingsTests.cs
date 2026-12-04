using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class ChainIkSettingsTests
    {
        private ChainIkSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<ChainIkSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ANewAssetHoldsTheCodeDefaults()
        {
            var spec = _settings.ToChainIkSpec();

            Assert.That(spec.Iterations, Is.EqualTo(ChainIkSpec.DefaultIterations));
            Assert.That(spec.Tolerance, Is.EqualTo(ChainIkSpec.DefaultTolerance));
            Assert.That(spec.PoleWeight, Is.EqualTo(ChainIkSpec.DefaultPoleWeight));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(ChainIkSpec.DefaultWeightBlendSpeed));
        }

        [Test]
        public void TheBonePathsStartEmptyForTheUserToFillIn()
        {
            Assert.That(_settings.RootPath, Is.Empty);
            Assert.That(_settings.TipPath, Is.Empty);
        }

        [Test]
        public void TheEditedValuesAreCopiedIntoTheSpec()
        {
            _settings.Iterations = 24;
            _settings.Tolerance = 0.005f;
            _settings.PoleWeight = 0.25f;
            _settings.WeightBlendSpeed = 3f;

            var spec = _settings.ToChainIkSpec();

            Assert.That(spec.Iterations, Is.EqualTo(24));
            Assert.That(spec.Tolerance, Is.EqualTo(0.005f));
            Assert.That(spec.PoleWeight, Is.EqualTo(0.25f));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(3f));
        }

        [Test]
        public void ACopiedSpecComesBackUnchanged()
        {
            _settings.CopyFrom(new ChainIkSpec(16, 0.002f, 0.5f, 6f));

            var spec = _settings.ToChainIkSpec();

            Assert.That(spec.Iterations, Is.EqualTo(16));
            Assert.That(spec.Tolerance, Is.EqualTo(0.002f));
            Assert.That(spec.PoleWeight, Is.EqualTo(0.5f));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(6f));
        }

        [Test]
        public void InvalidValuesAreReportedWithTheAssetName()
        {
            _settings.name = "BadChain";
            _settings.Iterations = 0;

            var error = Assert.Throws<InvalidOperationException>(() => _settings.ToChainIkSpec());

            Assert.That(error.Message, Does.StartWith("chain ik settings 'BadChain' are invalid"));
            Assert.That(error.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void CopyFromRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => _settings.CopyFrom(null));
        }
    }
}
