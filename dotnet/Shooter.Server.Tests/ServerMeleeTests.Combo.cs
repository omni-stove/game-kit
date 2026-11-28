using NUnit.Framework;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.Server.Tests
{
    // 近接武器のふつうの振りがコンボの段 (MeleeWeaponSpec.Combo) を順に振り、段ごとの踏み込みで動くことを確かめる
    public sealed partial class ServerMeleeTests
    {
        private const string _swordId = "3f0c5a8e-2b7d-4e91-a6c4-8d1e9b5f7a20";

        // 振り 0.3 秒・待ち 0.1 秒。1 段目は 0.3 m 踏み込み、2 段目はその場で返し、3 段目は 0.6 m 踏み込む
        private static readonly MeleeSpec _swordFirst = new MeleeSpec(
            damage: 20, reach: 2f, arcDegrees: 90f, swingSeconds: 0.3f, cooldownSeconds: 0.1f, impactSeconds: 0.1f, lungeDistance: 0.3f,
            path: new MeleePath(MeleePathStyle.Horizontal, 45f, -45f, activeSeconds: 0.1f));

        private static readonly MeleeSpec _swordBack = new MeleeSpec(
            damage: 25, reach: 2f, arcDegrees: 90f, swingSeconds: 0.3f, cooldownSeconds: 0.1f, impactSeconds: 0.1f, lungeDistance: 0f,
            path: new MeleePath(MeleePathStyle.Horizontal, -45f, 45f, activeSeconds: 0.1f));

        private static readonly MeleeSpec _swordLast = new MeleeSpec(
            damage: 40, reach: 2f, arcDegrees: 90f, swingSeconds: 0.3f, cooldownSeconds: 0.1f, impactSeconds: 0.1f, lungeDistance: 0.6f,
            path: new MeleePath(MeleePathStyle.Vertical, 60f, -30f, activeSeconds: 0.1f));

        // 振り終えて待ち終えた (0.4 秒) 後、受付 (0.5 秒) の内に押し直す tick 数
        private const int _withinResetTicks = 27;

        [Test]
        public void TapsWithinTheResetSwingTheStepsInTurnEachWithItsOwnLunge()
        {
            StartWithTwo();
            Equip(1, Sword(false), TestRules.Rifle());
            Hold(1, InputButtons.None, 30);
            var moved = new float[4];

            for (var i = 0; i < moved.Length; i++)
            {
                var before = Position(1).X;
                Press(1);
                Hold(1, InputButtons.None, _withinResetTicks);
                moved[i] = Position(1).X - before;
            }

            var log = _log.ToString();
            Assert.That(log, Does.Contain("[Melee] combo id=1 weapon=" + _swordId + " step=0"));
            Assert.That(log.IndexOf("step=1", System.StringComparison.Ordinal), Is.GreaterThan(log.IndexOf("step=0", System.StringComparison.Ordinal)));
            Assert.That(Count(log, "[Melee] combo id=1 weapon=" + _swordId + " step=0"), Is.EqualTo(2), "the fourth tap wraps to the first step");
            Assert.That(Count(log, "step=1"), Is.EqualTo(1));
            Assert.That(Count(log, "step=2"), Is.EqualTo(1));
            Assert.That(moved[0], Is.EqualTo(0.3f).Within(1e-3f), log);
            Assert.That(moved[1], Is.EqualTo(0f).Within(1e-4f), "the swing back stays in place");
            Assert.That(moved[2], Is.EqualTo(0.6f).Within(1e-3f));
            Assert.That(moved[3], Is.EqualTo(0.3f).Within(1e-3f));
        }

        [Test]
        public void WaitingPastTheResetStartsTheComboOver()
        {
            StartWithTwo();
            Equip(1, Sword(false), TestRules.Rifle());

            Press(1);
            Hold(1, InputButtons.None, _withinResetTicks);
            Press(1);
            Hold(1, InputButtons.None, 60);
            Press(1);
            Hold(1, InputButtons.None, 10);

            var log = _log.ToString();
            Assert.That(Count(log, "step=0"), Is.EqualTo(2));
            Assert.That(Count(log, "step=1"), Is.EqualTo(1));
            Assert.That(Count(log, "step=2"), Is.EqualTo(0));
        }

        [Test]
        public void TheStepsDealTheirOwnDamage()
        {
            StartWithTwo();
            Equip(1, Sword(false), TestRules.Rifle());
            Place(2, -2.5f, 0f);
            Face(1);

            Press(1);
            Hold(1, InputButtons.None, _withinResetTicks);
            Press(1);
            Hold(1, InputButtons.None, _withinResetTicks);

            var log = _log.ToString();
            Assert.That(log, Does.Contain("[Combat] dealt attacker=1 victim=2 weapon=" + _swordId + " zone=Body dmg=20"));
            Assert.That(log, Does.Contain("[Combat] dealt attacker=1 victim=2 weapon=" + _swordId + " zone=Body dmg=25"));
        }

        [Test]
        public void AChargedSwingIsNotAStepAndStartsTheNextTapOver()
        {
            StartWithTwo();
            Equip(1, Sword(true), TestRules.Rifle());

            Tap();
            Tap();

            // 0.2 秒より長く押して溜め、溜め切ってから離す
            Hold(1, InputButtons.Melee, 45);
            Hold(1, InputButtons.None, 60);
            Tap();

            var log = _log.ToString();
            Assert.That(log, Does.Contain("[Melee] weapon-swing id=1 weapon=" + _swordId + " charge=1.00"));
            Assert.That(Count(log, "step=0"), Is.EqualTo(2), log);
            Assert.That(Count(log, "step=1"), Is.EqualTo(1));
            Assert.That(Count(log, "[Melee] combo"), Is.EqualTo(3), "the charged swing has no step line");
        }

        // 溜められる武器は離した瞬間に振るので、押して次の tick に離す
        private void Tap()
        {
            Press(1);
            Hold(1, InputButtons.None, _withinResetTicks);
        }

        private static WeaponSpec Sword(bool charge)
        {
            return new WeaponSpec(
                _swordId,
                "weapon.sword",
                WeaponCategory.Melee,
                melee: new MeleeWeaponSpec(
                    _swordFirst,
                    charge ? _macheteHeavy : null,
                    chargeDelaySeconds: 0.2f,
                    chargeSeconds: 0.4f,
                    followUps: new[] { _swordBack, _swordLast },
                    comboResetSeconds: 0.5f));
        }
    }
}
