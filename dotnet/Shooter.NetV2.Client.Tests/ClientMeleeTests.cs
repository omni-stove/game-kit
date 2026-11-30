using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Core;

namespace Shooter.NetV2.Tests
{
    // 押した瞬間にサーバーの答えを待たずに振る見た目を出し、サーバーと同じ間隔でしか振り直さないことを確かめる
    public sealed class ClientMeleeTests
    {
        private const float _frame = 0.05f;

        // 振り終え 0.5 秒、そこから 0.4 秒待つ
        private static readonly MeleeSpec _spec = new MeleeSpec(
            damage: 30, reach: 2f, arcDegrees: 90f, swingSeconds: 0.5f, cooldownSeconds: 0.4f, impactSeconds: 0.2f, lungeDistance: 0f);

        private ClientMelee _melee;
        private List<MeleeSpec> _started;
        private int _cancelled;

        [SetUp]
        public void SetUp()
        {
            _melee = new ClientMelee(_spec);
            _started = new List<MeleeSpec>();
            _cancelled = 0;
            _melee.SwingStarted += _started.Add;
            _melee.SwingCancelled += () => _cancelled++;
        }

        [Test]
        public void PressingShowsASwingAtOnce()
        {
            Assert.That(_melee.Update(true, true, _frame), Is.True);

            Assert.That(_started, Has.Count.EqualTo(1));
            Assert.That(_started[0], Is.SameAs(_spec));
            Assert.That(_melee.IsSwinging, Is.True);
        }

        [Test]
        public void HoldingTheButtonSwingsOnlyOnce()
        {
            _melee.Update(true, true, _frame);
            Frames(true, true, 1.5f);

            Assert.That(_started, Has.Count.EqualTo(1));
        }

        [Test]
        public void APressBeforeTheCooldownEndsShowsNoSwing()
        {
            _melee.Update(true, true, _frame);
            _melee.Update(false, true, _frame);

            // 0.6 秒: 振り終えたが 0.9 秒まで待つ
            Frames(false, true, 0.5f);
            Assert.That(_melee.IsSwinging, Is.False);
            Assert.That(_melee.CooldownRemaining, Is.GreaterThan(0f));

            Assert.That(_melee.Update(true, true, _frame), Is.False);
            Assert.That(_started, Has.Count.EqualTo(1));
        }

        [Test]
        public void APressAfterTheCooldownSwingsAgain()
        {
            _melee.Update(true, true, _frame);
            _melee.Update(false, true, _frame);
            Frames(false, true, 1f);
            Assert.That(_melee.CooldownRemaining, Is.Zero);

            Assert.That(_melee.Update(true, true, _frame), Is.True);
            Assert.That(_started, Has.Count.EqualTo(2));
        }

        [Test]
        public void APressWhileUnableToSwingShowsNothing()
        {
            Assert.That(_melee.Update(true, false, _frame), Is.False);

            // 振れる状態に戻っても、押し続けているだけでは振らない
            Assert.That(_melee.Update(true, true, _frame), Is.False);
            Assert.That(_started, Is.Empty);
        }

        [Test]
        public void BeingUnableToSwingMidSwingCancelsTheSwing()
        {
            _melee.Update(true, true, _frame);

            _melee.Update(false, false, _frame);

            Assert.That(_melee.IsSwinging, Is.False);
            Assert.That(_cancelled, Is.EqualTo(1));
            Assert.That(_melee.CooldownRemaining, Is.GreaterThan(0f), "cancelling still waits, as the server does");
        }

        [Test]
        public void ResetDropsTheSwingAndTheCooldown()
        {
            _melee.Update(true, true, _frame);
            _melee.Update(false, true, _frame);

            _melee.Reset();

            Assert.That(_melee.IsSwinging, Is.False);
            Assert.That(_melee.CooldownRemaining, Is.Zero);
            Assert.That(_cancelled, Is.EqualTo(1));
            Assert.That(_melee.Update(true, true, _frame), Is.True);
        }

        [Test]
        public void ANewSpecIsUsedFromTheNextSwing()
        {
            var slow = new MeleeSpec(
                damage: 30, reach: 2f, arcDegrees: 90f, swingSeconds: 1f, cooldownSeconds: 0.4f, impactSeconds: 0.5f, lungeDistance: 0f);
            _melee.Update(true, true, _frame);

            _melee.Spec = slow;
            _melee.Update(false, true, _frame);
            Frames(false, true, 1f);
            _melee.Update(true, true, _frame);

            Assert.That(_started, Is.EqualTo(new[] { _spec, slow }));
        }

        [Test]
        public void WithMeleeOnAnyHeldWeaponSwings()
        {
            Assert.That(ClientMelee.IsAllowed(Melee.On, Rifle()), Is.True);
            Assert.That(ClientMelee.IsAllowed(Melee.On, Knife()), Is.True);
            Assert.That(ClientMelee.IsAllowed(Melee.On, null), Is.True);
        }

        [Test]
        public void WithMeleeOffAMeleeWeaponStillSwings()
        {
            Assert.That(ClientMelee.IsAllowed(Melee.Off, Knife()), Is.True);
        }

        [Test]
        public void WithMeleeOffAShieldWeaponStillBashesWithItsBash()
        {
            var shield = new WeaponSpec("3e7b9c41-5a2d-4f86-b1c3-9d4e7a2f6b18", "weapon.riotShield", WeaponCategory.Handgun, shield: RiotShieldSpec.Default);
            Assert.That(ClientMelee.IsAllowed(Melee.Off, shield), Is.True);

            _melee.ShieldBash = shield.ShieldBash;
            Assert.That(_melee.Update(true, true, _frame), Is.True);

            Assert.That(_started[0], Is.SameAs(RiotShieldSpec.DefaultBash), "the same bash the server swings");
            Assert.That(_melee.Spec, Is.SameAs(_spec), "the tuned swing stays for the next weapon");
        }

        [Test]
        public void WithMeleeOffAGunOrNoWeaponDoesNotSwing()
        {
            Assert.That(ClientMelee.IsAllowed(Melee.Off, Rifle()), Is.False);
            Assert.That(ClientMelee.IsAllowed(Melee.Off, null), Is.False);
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new ClientMelee(null));
            Assert.Throws<ArgumentNullException>(() => _melee.Spec = null);
            Assert.Throws<ArgumentOutOfRangeException>(() => _melee.Update(true, true, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _melee.Update(true, true, float.NaN));
            Assert.That(_started, Is.Empty);
        }

        [Test]
        public void ASwingContinuesWhenOnlyStartingIsNoLongerAllowed()
        {
            _melee.Update(true, true, true, _frame);

            _melee.Update(true, false, true, _frame);

            Assert.That(_melee.IsSwinging, Is.True);
            Assert.That(_cancelled, Is.Zero);
        }

        [Test]
        public void ASwingStopsWhenContinuingIsNotAllowed()
        {
            _melee.Update(true, true, true, _frame);

            _melee.Update(true, false, false, _frame);

            Assert.That(_melee.IsSwinging, Is.False);
            Assert.That(_cancelled, Is.EqualTo(1));
        }

        [Test]
        public void TheLungeIsPredictedWithTheSwingThatStartedUnlessTheServerPicksItOnRelease()
        {
            var knifeSwing = new MeleeSpec(40, 1.5f, 90f, 0.4f, 0.1f, 0.1f, 0.3f);
            var heavy = new MeleeSpec(70, 1.5f, 90f, 0.8f, 0.1f, 0.3f, 0.6f);
            var chargeable = new WeaponSpec("1b2c3d4e-5f6a-4b7c-8d9e-0f1a2b3c4d5e", "weapon.axe", WeaponCategory.Melee, melee: new MeleeWeaponSpec(knifeSwing, heavy));

            Assert.That(ClientMelee.LungeSpec(_spec, null), Is.SameAs(_spec));
            Assert.That(ClientMelee.LungeSpec(_spec, Rifle()), Is.SameAs(_spec), "a gun strikes with the melee tuning");
            Assert.That(ClientMelee.LungeSpec(knifeSwing, Knife()), Is.SameAs(knifeSwing));
            Assert.That(ClientMelee.LungeSpec(knifeSwing, chargeable), Is.Null, "the server picks a charged swing on the release");
        }

        [Test]
        public void AMeleeWeaponSwingsItsComboStepsInTurnLikeTheServer()
        {
            var first = new MeleeSpec(40, 1.5f, 90f, 0.3f, 0.1f, 0.1f, 0.3f, path: new MeleePath(MeleePathStyle.Horizontal, 45f, -45f));
            var second = new MeleeSpec(40, 1.5f, 90f, 0.3f, 0.1f, 0.1f, 0f, path: new MeleePath(MeleePathStyle.Horizontal, -45f, 45f));
            var weapon = new MeleeWeaponSpec(first, followUps: new[] { second }, comboResetSeconds: 0.5f);
            var started = new System.Collections.Generic.List<MeleeSpec>();
            var melee = new ClientMelee(_spec) { Weapon = weapon };
            melee.SwingStarted += started.Add;

            // 振り終え (0.3 秒) と待ち (0.1 秒) を過ぎてから押し直す
            for (var i = 0; i < 3; i++)
            {
                melee.Update(true, true, _frame);
                for (var elapsed = 0f; elapsed < 0.45f; elapsed += _frame)
                {
                    melee.Update(false, true, _frame);
                }
            }

            // 受付 (0.5 秒) を過ぎると最初の段に戻る
            for (var elapsed = 0f; elapsed < 0.6f; elapsed += _frame)
            {
                melee.Update(false, true, _frame);
            }

            melee.Update(true, true, _frame);

            Assert.That(started, Is.EqualTo(new[] { first, second, first, first }));
        }

        private static WeaponSpec Rifle() => new WeaponSpec("6c1f3b2a-8d4e-4f7a-9b0c-2e5d7a1f4c83", "weapon.rifle", WeaponCategory.AssaultRifle);

        private static WeaponSpec Knife() => new WeaponSpec("0a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d", "weapon.knife", WeaponCategory.Melee, melee: new MeleeWeaponSpec(_spec));

        private void Frames(bool held, bool canSwing, float seconds)
        {
            for (var elapsed = 0f; elapsed < seconds; elapsed += _frame)
            {
                _melee.Update(held, canSwing, _frame);
            }
        }
    }
}
