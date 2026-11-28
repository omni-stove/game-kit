using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MeleeComboTests
    {
        private const string _weaponId = "6c1f3b2a-8d4e-4f7a-9b0c-2e5d7a1f4c83";

        private static readonly MeleeSpec _first = new MeleeSpec(30, 2f, 90f, 0.3f, 0.1f, 0.1f, 0.3f, path: new MeleePath(MeleePathStyle.Horizontal, 45f, -45f));
        private static readonly MeleeSpec _second = new MeleeSpec(30, 2f, 90f, 0.3f, 0.1f, 0.1f, 0f, path: new MeleePath(MeleePathStyle.Horizontal, -45f, 45f));
        private static readonly MeleeSpec _third = new MeleeSpec(60, 2f, 90f, 0.5f, 0.3f, 0.2f, 0.6f, path: new MeleePath(MeleePathStyle.Vertical, 60f, -30f));

        private static MeleeWeaponSpec Weapon(float resetSeconds = 0.5f) => new MeleeWeaponSpec(_first, followUps: new[] { _second, _third }, comboResetSeconds: resetSeconds);

        [Test]
        public void AWeaponWithoutFollowUpsHasTheSwingAsItsOnlyStep()
        {
            var weapon = new MeleeWeaponSpec(_first);

            Assert.That(weapon.Combo, Is.EqualTo(new[] { _first }));
            Assert.That(weapon.HasCombo, Is.False);
            Assert.That(weapon.ComboResetSeconds, Is.EqualTo(MeleeWeaponSpec.DefaultComboResetSeconds));
            Assert.That(MeleeWeaponSpec.Default.Combo, Is.EqualTo(new[] { MeleeWeaponSpec.DefaultSwing }));
        }

        [Test]
        public void TheStepsFollowTheSwingInOrder()
        {
            var weapon = Weapon();

            Assert.That(weapon.Combo, Is.EqualTo(new[] { _first, _second, _third }));
            Assert.That(weapon.HasCombo, Is.True);
        }

        [Test]
        public void TheSpecRejectsAResetShorterThanAStepsCooldownOrAMissingStep()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Weapon(0.2f), "the third step waits 0.3s");
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeleeWeaponSpec(_third, followUps: new[] { _first }, comboResetSeconds: 0.2f), "the first step waits 0.3s");
            Assert.Throws<ArgumentNullException>(() => new MeleeWeaponSpec(_first, followUps: new MeleeSpec[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeleeWeaponSpec(_first, comboResetSeconds: -1f));
            Assert.DoesNotThrow(() => new MeleeWeaponSpec(_third, comboResetSeconds: 0f), "without follow-ups the reset is not used");
        }

        [Test]
        public void SwingingWithinTheResetTakesTheNextStepAndWrapsAround()
        {
            var weapon = Weapon();
            var combo = new MeleeCombo();
            var taken = new MeleeSpec[4];

            for (var i = 0; i < taken.Length; i++)
            {
                taken[i] = combo.Take(weapon);
                combo.Advance(0.3f, true);
                combo.Advance(0.4f, false);
            }

            Assert.That(taken, Is.EqualTo(new[] { _first, _second, _third, _first }));
            Assert.That(combo.LastStep, Is.EqualTo(0));
        }

        [Test]
        public void WaitingPastTheResetAfterTheSwingEndsStartsOver()
        {
            var weapon = Weapon();
            var combo = new MeleeCombo();
            combo.Take(weapon);

            // 振っている間は受付を数えない
            combo.Advance(2f, true);
            combo.Advance(0.5f, false);
            Assert.That(combo.Take(weapon), Is.SameAs(_second), "exactly the reset still continues");

            combo.Advance(0.51f, false);
            Assert.That(combo.Take(weapon), Is.SameAs(_first));
        }

        [Test]
        public void AnotherWeaponOrAResetStartsOver()
        {
            var weapon = Weapon();
            var other = Weapon();
            var combo = new MeleeCombo();
            Assert.That(combo.LastStep, Is.EqualTo(-1));
            combo.Take(weapon);

            Assert.That(combo.Take(other), Is.SameAs(_first));
            Assert.That(combo.Take(other), Is.SameAs(_second));
            combo.Reset();
            Assert.That(combo.LastStep, Is.EqualTo(-1));
            Assert.That(combo.Take(other), Is.SameAs(_first));
            Assert.Throws<ArgumentNullException>(() => combo.Take(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => combo.Advance(-1f, false));
        }

        [Test]
        public void TheComboIsReadWithEachStepTakingThePreviousStepsLeftOutValues()
        {
            var read = WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {"
                + "\"swing\": {\"damage\": 30, \"swingSeconds\": 0.4, \"impactSeconds\": 0.1, \"lungeDistance\": 0.3, "
                + "\"path\": {\"fromDegrees\": 45, \"toDegrees\": -45}}, "
                + "\"combo\": [{\"lungeDistance\": 0, \"path\": {\"fromDegrees\": -45, \"toDegrees\": 45}}, {\"damage\": 60}], "
                + "\"comboResetSeconds\": 0.7}}",
                "melee.json").Melee;

            Assert.That(read.Combo.Count, Is.EqualTo(3));
            Assert.That(read.ComboResetSeconds, Is.EqualTo(0.7f));
            var back = read.Combo[1];
            Assert.That(back.Damage, Is.EqualTo(30));
            Assert.That(back.SwingSeconds, Is.EqualTo(0.4f));
            Assert.That(back.LungeDistance, Is.EqualTo(0f));
            Assert.That(back.Path.FromDegrees, Is.EqualTo(-45f));
            Assert.That(back.Path.ToDegrees, Is.EqualTo(45f));
            var last = read.Combo[2];
            Assert.That(last.Damage, Is.EqualTo(60));
            Assert.That(last.LungeDistance, Is.EqualTo(0f), "a step takes the step before it, not the first");
            Assert.That(last.Path, Is.SameAs(back.Path));
        }

        [Test]
        public void TheComboIsWrittenBackAsItWasReadAndLeftOutWithoutOne()
        {
            var text = WeaponSpecJson.Write(WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {\"swing\": {\"swingSeconds\": 0.4, \"impactSeconds\": 0.1}, "
                + "\"combo\": [{\"damage\": 45}], \"comboResetSeconds\": 0.6}}",
                "melee.json"));
            var plain = WeaponSpecJson.Write(WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {\"swing\": {\"swingSeconds\": 0.4, \"impactSeconds\": 0.1}}}",
                "melee.json"));

            var again = WeaponSpecJson.Parse(text, "again.json");

            Assert.That(again.Melee.Combo.Count, Is.EqualTo(2));
            Assert.That(again.Melee.Combo[1].Damage, Is.EqualTo(45));
            Assert.That(again.Melee.ComboResetSeconds, Is.EqualTo(0.6f));
            Assert.That(WeaponSpecJson.Write(again), Is.EqualTo(text));
            Assert.That(plain, Does.Not.Contain("\"combo\""));
            Assert.That(plain, Does.Not.Contain("\"comboResetSeconds\""));
        }

        [Test]
        public void EachStepCarriesItsMotionKeyAndAStepWithoutOneTakesThePreviousOne()
        {
            var read = WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {"
                + "\"swing\": {\"motion\": \"slash.right\"}, \"heavySwing\": {\"damage\": 90, \"motion\": \"overhead\"}, "
                + "\"combo\": [{\"motion\": \"slash.left\"}, {\"damage\": 50}]}}",
                "melee.json").Melee;

            Assert.That(read.Combo[0].Motion, Is.EqualTo("slash.right"));
            Assert.That(read.Combo[1].Motion, Is.EqualTo("slash.left"));
            Assert.That(read.Combo[2].Motion, Is.EqualTo("slash.left"));
            Assert.That(read.HeavySwing.Motion, Is.EqualTo("overhead"));
            Assert.That(read.SwingFor(0.4f).Motion, Is.EqualTo("slash.right"), "a charge under half keeps the light swing's motion");
            Assert.That(read.SwingFor(0.6f).Motion, Is.EqualTo("overhead"));
        }

        [Test]
        public void AMotionKeyIsWrittenBackAndLeftOutWhenEmpty()
        {
            var text = WeaponSpecJson.Write(WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {\"swing\": {\"motion\": \"stab\"}}}",
                "melee.json"));
            var plain = WeaponSpecJson.Write(WeaponSpecJson.Parse(
                "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {\"swing\": {}}}",
                "melee.json"));

            Assert.That(WeaponSpecJson.Parse(text, "again.json").Melee.Swing.Motion, Is.EqualTo("stab"));
            Assert.That(plain, Does.Not.Contain("\"motion\""));
            Assert.That(new MeleeSpec(30, 2f, 90f, 0.3f, 0.1f, 0.1f, 0f).Motion, Is.EqualTo(string.Empty));
        }

        [TestCase("\"combo\": [{\"motion\": 3}]", "melee.combo[0].motion")]
        [TestCase("\"combo\": [{\"damage\": 0}]", "melee.combo[0].damage")]
        [TestCase("\"combo\": [{}, {\"edge\": 1}]", "melee.combo[1].edge")]
        [TestCase("\"combo\": [{}], \"comboResetSeconds\": 0.01", "melee.comboResetSeconds")]
        [TestCase("\"combo\": [{\"impactSeconds\": 0}]", "melee.combo[0].lungeDistance")]
        [TestCase("\"combo\": {}", "melee.combo")]
        public void ABadComboValueNamesItsItem(string combo, string item)
        {
            var text = "{\"id\": \"" + _weaponId + "\", \"category\": \"Melee\", \"melee\": {\"swing\": {\"cooldownSeconds\": 0.1, \"lungeDistance\": 0.3}, " + combo + "}}";

            var e = Assert.Throws<ServerDataJsonException>(() => WeaponSpecJson.Parse(text, "bad.json"));

            Assert.That(e.Item, Is.EqualTo(item));
        }
    }
}
