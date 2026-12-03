using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AimAlternateSpecTests
    {
        private const string _id = "39cb64db-b31c-478c-9784-9ecf8006a0f1";

        private static readonly AimAlternateSpec _steady = new AimAlternateSpec(AimMode.Steady, false, 0.5f, 0.6f, true);

        private static WeaponSpec Weapon(AimAlternateSpec alternate)
        {
            return new WeaponSpec(
                _id, "weapon.test", WeaponCategory.LightMachineGun,
                aim: new AimSpec(hipSpreadDegrees: 4f, adsSpreadDegrees: 2f, recoilPitchDegrees: 2f, alternate: alternate));
        }

        [Test]
        public void AWeaponThatDoesNotSayAimsThroughItsSightsWithNoEffects()
        {
            var alternate = new AimSpec().Alternate;

            Assert.That(alternate.IsDefault, Is.True);
            Assert.That(alternate.UsesSights, Is.True);
            Assert.That(alternate.Zoom, Is.True);
            Assert.That(alternate.MoveSpeedMultiplierFor(true), Is.EqualTo(1f));
            Assert.That(alternate.RecoilMultiplierAt(1f), Is.EqualTo(1f));
            Assert.That(alternate.PreSpinsFor(true), Is.False);
        }

        [Test]
        public void SteadyAppliesItsEffectsOnlyWhileAiming()
        {
            Assert.That(_steady.AllowsAiming, Is.True);
            Assert.That(_steady.UsesSights, Is.False);
            Assert.That(_steady.MoveSpeedMultiplierFor(true), Is.EqualTo(0.5f));
            Assert.That(_steady.MoveSpeedMultiplierFor(false), Is.EqualTo(1f));
            Assert.That(_steady.PreSpinsFor(true), Is.True);
            Assert.That(_steady.PreSpinsFor(false), Is.False);
            Assert.That(_steady.RecoilMultiplierAt(0f), Is.EqualTo(1f));
            Assert.That(_steady.RecoilMultiplierAt(0.5f), Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(_steady.RecoilMultiplierAt(2f), Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(_steady.RecoilMultiplierAt(float.NaN), Is.EqualTo(1f));
        }

        [Test]
        public void NoneIgnoresEveryEffectAndKeepsTheHipSpread()
        {
            var none = new AimAlternateSpec(AimMode.None, true, 0.5f, 0.6f, true);

            Assert.That(none.AllowsAiming, Is.False);
            Assert.That(none.MoveSpeedMultiplierFor(true), Is.EqualTo(1f));
            Assert.That(none.RecoilMultiplierAt(1f), Is.EqualTo(1f));
            Assert.That(none.PreSpinsFor(true), Is.False);
            Assert.That(SpreadPattern.ConeDegrees(Weapon(none), 1f, 0f), Is.EqualTo(4f));
            Assert.That(SpreadPattern.ConeDegrees(Weapon(_steady), 1f, 0f), Is.EqualTo(2f));
        }

        [TestCase(AimMode.Sights, AimToFire.On, false, false)]
        [TestCase(AimMode.Sights, AimToFire.On, true, true)]
        [TestCase(AimMode.Sights, AimToFire.Off, false, true)]
        [TestCase(AimMode.Steady, AimToFire.On, false, false)]
        [TestCase(AimMode.Steady, AimToFire.On, true, true)]
        [TestCase(AimMode.None, AimToFire.On, false, true)]
        public void AWeaponThatCannotAimIsNotHeldToAimToFire(AimMode mode, AimToFire rule, bool aiming, bool allowed)
        {
            Assert.That(new AimAlternateSpec(mode).AllowsFire(rule, aiming), Is.EqualTo(allowed));
        }

        [Test]
        public void RejectsUnusableValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AimAlternateSpec((AimMode)9));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AimAlternateSpec(moveSpeedMultiplier: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AimAlternateSpec(recoilMultiplier: float.NaN));
        }

        [Test]
        public void TheJsonReadsBackAndADefaultIsNotWritten()
        {
            var written = WeaponSpecJson.Write(Weapon(_steady));
            var read = WeaponSpecJson.Parse(written, "steady.json").Aim.Alternate;

            Assert.That(read.Mode, Is.EqualTo(AimMode.Steady));
            Assert.That(read.Zoom, Is.False);
            Assert.That(read.MoveSpeedMultiplier, Is.EqualTo(0.5f));
            Assert.That(read.RecoilMultiplier, Is.EqualTo(0.6f));
            Assert.That(read.PreSpin, Is.True);
            Assert.That(WeaponSpecJson.Write(Weapon(null)), Does.Not.Contain("\"alternate\""));
        }

        [TestCase("{\"mode\": \"Lean\"}", "aim.alternate.mode")]
        [TestCase("{\"moveSpeedMultiplier\": -1}", "aim.alternate.moveSpeedMultiplier")]
        [TestCase("{\"preSpin\": 1}", "aim.alternate.preSpin")]
        [TestCase("{\"brace\": true}", "aim.alternate.brace")]
        public void TheJsonPointsAtTheWrongItem(string alternate, string item)
        {
            var json = "{\"id\": \"" + _id + "\", \"category\": \"LightMachineGun\", \"aim\": {\"alternate\": " + alternate + "}}";

            var e = Assert.Throws<ServerDataJsonException>(() => WeaponSpecJson.Parse(json, "bad.json"));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void TheRecoilMultiplierScalesTheKick()
        {
            var recoil = new RecoilState();

            recoil.Kick(Weapon(null), 1, 0, 0.5f);

            Assert.That(recoil.PitchUpDegrees, Is.EqualTo(1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => recoil.Kick(Weapon(null), 1, 0, -1f));
        }
    }
}
