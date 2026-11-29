using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class GroupHoldDefinitionTests
    {
        private GroupHoldDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<GroupHoldDefinition>();
            _definition.name = "GateHold";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        public void ANewDefinitionHoldsTheDefaults()
        {
            Assert.That(_definition.RequiredCount, Is.EqualTo(GroupHoldSpec.DefaultRequiredCount));
            Assert.That(_definition.HoldSeconds, Is.EqualTo(GroupHoldSpec.DefaultHoldSeconds));
            Assert.That(_definition.ResetOnInterrupt, Is.EqualTo(GroupHoldSpec.DefaultResetOnInterrupt));
            Assert.That(_definition.InteractActionPath, Is.EqualTo("Player/Interact"));
        }

        [Test]
        public void ToSpecReadsTheAssetValues()
        {
            _definition.RequiredCount = 4;
            _definition.HoldSeconds = 1.5f;
            _definition.ResetOnInterrupt = true;

            var spec = _definition.ToSpec();

            Assert.That(spec.RequiredCount, Is.EqualTo(4));
            Assert.That(spec.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.ResetOnInterrupt, Is.True);
        }

        [Test]
        public void ToSpecNamesTheAssetWhenAValueIsInvalid()
        {
            _definition.RequiredCount = 0;

            var error = Assert.Throws<InvalidOperationException>(() => _definition.ToSpec());
            Assert.That(error.Message, Does.Contain("'GateHold'"));
            Assert.That(error.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());

            _definition.RequiredCount = 1;
            _definition.HoldSeconds = float.NaN;
            Assert.Throws<InvalidOperationException>(() => _definition.ToSpec());
        }

        [Test]
        public void CopyFromWritesTheSpecIntoTheAsset()
        {
            _definition.CopyFrom(new GroupHoldSpec(5, 0.25f, true));

            Assert.That(_definition.RequiredCount, Is.EqualTo(5));
            Assert.That(_definition.HoldSeconds, Is.EqualTo(0.25f));
            Assert.That(_definition.ResetOnInterrupt, Is.True);
            Assert.Throws<ArgumentNullException>(() => _definition.CopyFrom(null));
        }
    }
}
