using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageKindsTests
    {
        // 列挙 DamageKind だった頃の名前と数の順。ログの kind= は名前で、数で送る・保存するときはこの順の番号で種類を持つ
        private static readonly string[] _oldNames =
        {
            "Other", "Bullet", "Explosion", "Melee", "Environment", "Charge", "StatusEffect", "Vehicle", "Drowning",
        };

        [Test]
        public void TheKeysAreTheOldEnumNamesInTheOldOrder()
        {
            Assert.That(DamageKinds.Names, Is.EqualTo(_oldNames));
        }

        [TestCase(DamageKinds.Other, 0)]
        [TestCase(DamageKinds.Bullet, 1)]
        [TestCase(DamageKinds.Explosion, 2)]
        [TestCase(DamageKinds.Melee, 3)]
        [TestCase(DamageKinds.Environment, 4)]
        [TestCase(DamageKinds.Charge, 5)]
        [TestCase(DamageKinds.StatusEffect, 6)]
        [TestCase(DamageKinds.Vehicle, 7)]
        [TestCase(DamageKinds.Drowning, 8)]
        public void TheNumberOfEachKeyIsTheOldEnumValue(string kind, int number)
        {
            Assert.That(DamageKinds.NumberOf(kind), Is.EqualTo(number));
            Assert.That(DamageKinds.FromNumber(number), Is.EqualTo(kind));
        }

        [Test]
        public void AnUnknownNumberIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageKinds.FromNumber(9));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageKinds.FromNumber(-1));
        }

        [Test]
        public void AKeyTheGameAddedHasNoNumberButIsAccepted()
        {
            Assert.That(DamageKinds.NumberOf("poison-dart"), Is.EqualTo(-1));
            Assert.That(DamageKinds.IsKnown("poison-dart"), Is.False);
            Assert.That(DamageKinds.Require("poison-dart", "kind"), Is.EqualTo("poison-dart"));
        }

        [Test]
        public void KeysAreComparedExactly()
        {
            Assert.That(DamageKinds.IsKnown("melee"), Is.False);
            Assert.That(DamageKinds.Is(DamageKinds.Melee, "Melee"), Is.True);
            Assert.That(DamageKinds.Is(DamageKinds.Melee, "melee"), Is.False);
            Assert.That(DamageKinds.Is(null, DamageKinds.Melee), Is.False);
            Assert.That(DamageKinds.IsKnown(null), Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void AnEmptyKeyIsRefused(string kind)
        {
            Assert.Throws<ArgumentException>(() => DamageKinds.Require(kind, nameof(kind)));
        }
    }
}
