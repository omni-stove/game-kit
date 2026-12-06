using System;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    // 敵の種類ごとの体力・技・速さ・つかめるかと、残機での立ち直り。
    public sealed class FighterTraitsTests
    {
        private static readonly InputFrame _grab = new InputFrame(0f, 0f, grab: true);
        private static readonly InputFrame _walkRight = new InputFrame(1f, 0f);

        [Test]
        public void AFighterMayHaveMoreHealthThanTheTuningsMaximum()
        {
            var brawl = Fights.Make();

            var boss = brawl.Add(Fights.Enemies, 0f, 1f, -1, 200, null, 1f, true);

            Assert.That(brawl.Fighters[boss].MaxHealth, Is.EqualTo(200));
            Assert.That(brawl.Fighters[boss].Health, Is.EqualTo(200));
        }

        [Test]
        public void AFighterWithItsOwnAttackUsesItInsteadOfTheLightAttack()
        {
            var brawl = Fights.Make();
            var jab3 = MoveCatalog.Default.Find("jab3");
            var enemy = brawl.Add(Fights.Enemies, 0f, 1f, 1, 30, jab3, 1f, true);
            brawl.Add(Fights.Players, 0.8f, 1f, -1);

            var events = Fights.Run(brawl, jab3.Startup + 1, Fights.Attack, InputFrame.None);

            var hits = Fights.Of(events, BrawlEventKind.Hit);
            Assert.That(hits, Has.Count.EqualTo(1));
            Assert.That(hits[0].Actor, Is.EqualTo(enemy));
            Assert.That(hits[0].MoveId, Is.EqualTo("jab3"));
        }

        [Test]
        public void TheSpeedScaleSlowsWalking()
        {
            var brawl = Fights.Make();
            var normal = brawl.Add(Fights.Players, 0f, 1f, 1);
            var slow = brawl.Add(Fights.Enemies, 0f, 2f, 1, 30, null, 0.5f, true);

            Fights.Run(brawl, 60, _walkRight, _walkRight);

            // 60 フレーム (1 秒) 歩くと、歩く速さ 3 のままなら 3、半分なら 1.5 進む。
            Assert.That(brawl.Fighters[normal].X, Is.EqualTo(3f).Within(1e-3f));
            Assert.That(brawl.Fighters[slow].X, Is.EqualTo(1.5f).Within(1e-3f));
        }

        [Test]
        public void AFighterThatCannotBeGrabbedIsNotGrabbed()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 1f, 1);
            var boss = brawl.Add(Fights.Enemies, 0.5f, 1f, -1, 200, null, 1f, false);

            var events = Fights.Step(brawl, _grab, InputFrame.None);

            Assert.That(Fights.Of(events, BrawlEventKind.Grabbed), Is.Empty);
            Assert.That(brawl.Fighters[boss].State, Is.Not.EqualTo(FighterState.Held));
        }

        [Test]
        public void AFighterThatCanBeGrabbedIsGrabbed()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 1f, 1);
            var grunt = brawl.Add(Fights.Enemies, 0.5f, 1f, -1, 30, null, 1f, true);

            var events = Fights.Step(brawl, _grab, InputFrame.None);

            Assert.That(Fights.Of(events, BrawlEventKind.Grabbed), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[grunt].State, Is.EqualTo(FighterState.Held));
        }

        [Test]
        public void TheGrabCannotBeAFightersOwnAttack()
        {
            var brawl = Fights.Make();

            Assert.Throws<ArgumentException>(() => brawl.Add(Fights.Enemies, 0f, 1f, 1, 30, MoveCatalog.Default.Grab, 1f, true));
        }

        [Test]
        public void ReviveRestoresHealthAndStandsTheFighterUpWhereItIsPut()
        {
            var brawl = Fights.Make(tuning: new Tuning(maxHealth: 4));
            var player = brawl.Add(Fights.Players, 0.8f, 1f, -1);
            brawl.Add(Fights.Enemies, 0f, 1f, 1, 30, null, 1f, true);
            var events = Fights.Run(brawl, 30, InputFrame.None, Fights.Attack);
            Assert.That(Fights.Of(events, BrawlEventKind.Defeated), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[player].IsDefeated, Is.True);

            brawl.Revive(player, 3f, 2f);

            var fighter = brawl.Fighters[player];
            Assert.That(fighter.State, Is.EqualTo(FighterState.Idle));
            Assert.That(fighter.Health, Is.EqualTo(4));
            Assert.That(fighter.X, Is.EqualTo(3f));
            Assert.That(fighter.Y, Is.EqualTo(0f));
            Assert.That(fighter.Z, Is.EqualTo(2f));
            Assert.That(fighter.IsInvincible, Is.False);
        }
    }
}
