using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecGuardScalarTests
    {
        private static readonly string[] _combatOnly = { "combat" };

        [TestCase(0f)]
        [TestCase(-3.5f)]
        [TestCase(float.MaxValue)]
        public void FiniteReturnsAFiniteNumber(float value)
        {
            Assert.That(SpecGuard.Finite(value, "offset"), Is.EqualTo(value));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void FiniteRejectsANonFiniteNumber(float value)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "offset"));

            Assert.That(e.ParamName, Is.EqualTo("offset"));
            Assert.That(e.Message, Does.StartWith("offset must be finite"));
        }

        [TestCase("dash", "dash")]
        [TestCase("  dash ", "dash")]
        public void RequiredReferenceIdTrimsLikeReferenceId(string id, string expected)
        {
            Assert.That(SpecGuard.RequiredReferenceId(id, nameof(id)), Is.EqualTo(expected));
            Assert.That(SpecGuard.RequiredReferenceId(id, nameof(id)), Is.EqualTo(SpecGuard.ReferenceId(id)));
            Assert.That(SpecGuard.IsReferenceId(id), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void RequiredReferenceIdRejectsWhatReferenceIdLeavesEmpty(string id)
        {
            var e = Assert.Throws<ArgumentException>(() => SpecGuard.RequiredReferenceId(id, "reasonId"));

            Assert.That(e.ParamName, Is.EqualTo("reasonId"));
            Assert.That(e.Message, Does.StartWith("reasonId must not be empty"));
            Assert.That(SpecGuard.ReferenceId(id), Is.Empty);
            Assert.That(SpecGuard.IsReferenceId(id), Is.False);
        }

        [Test]
        public void TheRequiredIdsOfTheKitShareTheReferenceIdRule()
        {
            var timer = new AutosaveTimer(AutosaveSpec.Default);
            timer.Hold("  combat ");

            Assert.That(timer.ActiveReasons, Is.EquivalentTo(_combatOnly));
            Assert.That(Assert.Throws<ArgumentException>(() => timer.Hold(" ")).ParamName, Is.EqualTo("reasonId"));
            Assert.That(PlayerProfile.Empty.WithAchievement(" first ").HasAchievement("first"), Is.True);
            Assert.That(Assert.Throws<ArgumentException>(() => PlayerProfile.Empty.WithAchievement(" ")).ParamName, Is.EqualTo("id"));
            Assert.That(WorldStateLedger.IsValidId(" "), Is.False);
            Assert.That(Assert.Throws<ArgumentException>(() => new WorldStateLedger().Set(" ", "door", "open")).ParamName, Is.EqualTo("sceneId"));
            Assert.Throws<ArgumentNullException>(() => new WorldStateLedger().Set(null, "door", "open"));
        }
    }
}
