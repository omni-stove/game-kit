using System.Collections.Generic;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    // 既定の技と調整値で、時間を遅くできる (コアではフレームを止めない) 場として進める。止めるときの動きは HitStop の節で確かめる。
    public sealed class BrawlTests
    {
        private static readonly InputFrame[] _playerAttacks = { Fights.Attack, InputFrame.None };
        private static readonly string[] _jab1Only = { "jab1" };
        private static readonly int[] _hitSteps = { 2, 16 };

        [Test]
        public void TheFirstJabLandsOnTheFrameAfterItsStartup()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 1f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 1f, -1);

            // 弱の発生は 4 フレームなので、5 フレーム目に当たる。
            var early = Fights.Run(brawl, 4, _playerAttacks);
            var landed = Fights.Step(brawl, _playerAttacks);

            Assert.That(Fights.Of(early, BrawlEventKind.Hit), Is.Empty);
            var hits = Fights.Of(landed, BrawlEventKind.Hit);
            Assert.That(hits, Has.Count.EqualTo(1));
            Assert.That(hits[0].Actor, Is.EqualTo(player));
            Assert.That(hits[0].Target, Is.EqualTo(enemy));
            Assert.That(hits[0].MoveId, Is.EqualTo("jab1"));
            Assert.That(hits[0].Amount, Is.EqualTo(4));
            Assert.That(brawl.Fighters[enemy].Health, Is.EqualTo(96));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Hitstun));
            Assert.That(brawl.Fighters[enemy].StateFrames, Is.EqualTo(18));
        }

        [Test]
        public void AnEnemyFurtherAlongTheDepthThanTheHitDepthIsNotHit()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, Tuning.Default.HitDepth + 0.05f, -1);

            var events = Fights.Run(brawl, 30, _playerAttacks);

            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Is.Empty);
            Assert.That(brawl.Fighters[enemy].Health, Is.EqualTo(100));
        }

        [Test]
        public void AnEnemyWithinTheHitDepthIsHit()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            brawl.Add(Fights.Enemies, 0.8f, Tuning.Default.HitDepth - 0.05f, -1);

            var events = Fights.Run(brawl, 5, _playerAttacks);

            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Has.Count.EqualTo(1));
        }

        [Test]
        public void AJabDoesNotReachAnEnemyJumpingOverIt()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            brawl.Add(Fights.Enemies, 0.8f, 0f, -1);

            // 敵が先に跳び、弱の持続が始まる (押してから 5 フレーム目) ときには、足元が弱の箱 (高さ 1 から 1.4) より上にいる。
            Fights.Step(brawl, InputFrame.None, new InputFrame(0f, 0f, jump: true));
            Fights.Run(brawl, 8, InputFrame.None, InputFrame.None);

            var events = Fights.Run(brawl, 5, _playerAttacks);

            Assert.That(brawl.Fighters[1].Y, Is.GreaterThan(1.4f));
            Assert.That(brawl.Fighters[0].Move.IsActiveAt(brawl.Fighters[0].MoveFrame), Is.True);
            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Is.Empty);
        }

        [Test]
        public void HittingAnEnemyBehindNeedsToFaceIt()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            brawl.Add(Fights.Enemies, -0.8f, 0f, 1);

            var events = Fights.Run(brawl, 10, _playerAttacks);

            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Is.Empty);
        }

        [Test]
        public void AJabThatMissesDoesNotChainIntoTheNextStage()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var seen = new HashSet<string>();

            for (var i = 0; i < 60; i++)
            {
                Fights.Step(brawl, Fights.Attack);
                seen.Add(brawl.Fighters[player].Move?.Id);
            }

            Assert.That(seen, Is.EquivalentTo(_jab1Only));
        }

        [Test]
        public void TheFighterStaysInTheDepthLane()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 1f, 1);

            Fights.Run(brawl, 200, new InputFrame(0f, 1f));
            Assert.That(brawl.Fighters[player].Z, Is.EqualTo(Tuning.Default.LaneDepth));

            Fights.Run(brawl, 200, new InputFrame(0f, -1f));
            Assert.That(brawl.Fighters[player].Z, Is.EqualTo(0f));
        }

        [Test]
        public void WalkingAndStrafingMoveAtTheTunedSpeeds()
        {
            var tuning = new Tuning(stepsPerSecond: 10, walkSpeed: 2f, depthSpeed: 1f, runSpeed: 4f);
            var brawl = Fights.Make(tuning: tuning);
            var player = brawl.Add(Fights.Players, 0f, 1f, 1);

            Fights.Run(brawl, 10, new InputFrame(-1f, 1f));

            Assert.That(brawl.Fighters[player].X, Is.EqualTo(-2f).Within(1e-4f));
            Assert.That(brawl.Fighters[player].Z, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(brawl.Fighters[player].Facing, Is.EqualTo(-1));
            Assert.That(brawl.Fighters[player].State, Is.EqualTo(FighterState.Walking));

            Fights.Run(brawl, 10, new InputFrame(1f, 0f, run: true));

            Assert.That(brawl.Fighters[player].X, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(brawl.Fighters[player].State, Is.EqualTo(FighterState.Running));
        }

        [Test]
        public void AJumpPeaksAtTheTunedHeight()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var tuning = brawl.Tuning;

            Fights.Step(brawl, new InputFrame(0f, 0f, jump: true));
            var peak = 0f;
            for (var i = 0; i < 120 && brawl.Fighters[player].IsAirborne; i++)
            {
                peak = System.Math.Max(peak, brawl.Fighters[player].Y);
                Fights.Step(brawl, InputFrame.None);
            }

            // 刻みの始めと終わりの速さの平均で進めるので、刻みの終わりの高さは放物線の上に乗る。刻みごとにしか見ないぶん、最高点を挟む刻みの分だけ低く見えてよい。
            Assert.That(peak, Is.LessThanOrEqualTo(tuning.JumpHeight + 1e-4f));
            Assert.That(peak, Is.EqualTo(tuning.JumpHeight).Within(tuning.Gravity * tuning.StepSeconds * tuning.StepSeconds));
            Assert.That(brawl.Fighters[player].State, Is.EqualTo(FighterState.Idle));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void AJumpPeaksAtTheTunedHeightWhateverTheStepRate(int stepsPerSecond)
        {
            var brawl = Fights.Make(tuning: new Tuning(stepsPerSecond: stepsPerSecond, jump: new JumpArc(2f, 0.5f)));
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var tuning = brawl.Tuning;

            Fights.Step(brawl, new InputFrame(0f, 0f, jump: true));
            var peak = 0f;
            for (var i = 0; i < stepsPerSecond * 2 && brawl.Fighters[player].IsAirborne; i++)
            {
                peak = System.Math.Max(peak, brawl.Fighters[player].Y);
                Fights.Step(brawl, InputFrame.None);
            }

            Assert.That(peak, Is.LessThanOrEqualTo(2f + 1e-4f));
            Assert.That(peak, Is.EqualTo(2f).Within(tuning.Gravity * tuning.StepSeconds * tuning.StepSeconds));
            Assert.That(brawl.Fighters[player].IsAirborne, Is.False, "the jump lands within twice its rise time");
        }

        [Test]
        public void AttackingInTheAirIsAJumpAttackThatCanBeUsedOncePerJump()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var fighter = brawl.Fighters[player];

            Fights.Step(brawl, new InputFrame(0f, 0f, jump: true));
            Fights.Run(brawl, 3, InputFrame.None);
            Fights.Step(brawl, Fights.Attack);

            Assert.That(fighter.Move.Id, Is.EqualTo("jumpKick"));
            Assert.That(fighter.IsAirborne, Is.True);

            // 15 フレームの技を出し切った後も宙にいて、もう一度押しても出ない。
            Fights.Run(brawl, 15, InputFrame.None);
            Assert.That(fighter.State, Is.EqualTo(FighterState.Jumping));
            Fights.Step(brawl, Fights.Attack);
            Assert.That(fighter.Move, Is.Null);

            for (var i = 0; i < 120 && fighter.IsAirborne; i++)
            {
                Fights.Step(brawl, InputFrame.None);
            }

            Assert.That(fighter.State, Is.EqualTo(FighterState.Idle));
        }

        [Test]
        public void AttackingWhileRunningIsADashAttackThatCarriesForward()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var fighter = brawl.Fighters[player];

            Fights.Step(brawl, new InputFrame(1f, 0f, run: true));
            var before = fighter.X;
            Fights.Step(brawl, Fights.Attack);

            Assert.That(fighter.Move.Id, Is.EqualTo("dashAttack"));
            Assert.That(fighter.X - before, Is.EqualTo(5f / 60f).Within(1e-5f));
        }

        [Test]
        public void AGrabbedEnemyIsThrownAndKnockedDown()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 0f, -1);
            var grab = new[] { new InputFrame(0f, 0f, grab: true), InputFrame.None };

            var grabbed = Fights.Step(brawl, grab);

            Assert.That(Fights.Of(grabbed, BrawlEventKind.Grabbed), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Held));
            Assert.That(brawl.Fighters[enemy].HeldBy, Is.EqualTo(player));

            // 投げの発生は 8 フレームなので、つかんでから 9 フレーム目に投げる。
            var holding = Fights.Run(brawl, 7, InputFrame.None, Fights.Attack);
            Assert.That(Fights.Of(holding, BrawlEventKind.Hit), Is.Empty);
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Held));

            var thrown = Fights.Step(brawl, InputFrame.None, InputFrame.None);
            var hits = Fights.Of(thrown, BrawlEventKind.Hit);
            Assert.That(hits, Has.Count.EqualTo(1));
            Assert.That(hits[0].MoveId, Is.EqualTo("throw"));
            Assert.That(brawl.Fighters[enemy].Health, Is.EqualTo(88));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Launched));

            var after = Fights.Run(brawl, 60, InputFrame.None, InputFrame.None);
            Assert.That(Fights.Of(after, BrawlEventKind.Down), Has.Count.EqualTo(1));
        }

        [Test]
        public void AnEnemyBeyondTheGrabRangeIsNotGrabbed()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, Tuning.Default.GrabRange + 0.1f, 0f, -1);

            var events = Fights.Step(brawl, new InputFrame(0f, 0f, grab: true), InputFrame.None);

            Assert.That(Fights.Of(events, BrawlEventKind.Grabbed), Is.Empty);
            Assert.That(brawl.Fighters[player].Move, Is.Null);
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Idle));
        }

        [Test]
        public void AGrabPressedOnTheFrameAJabsRecoveryEndsIsMade()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);

            // 後ろにいる敵には弱が当たらないので、弱を出し切ってからつかむ。
            var enemy = brawl.Add(Fights.Enemies, -0.5f, 0f, 1);
            var total = brawl.Moves.Light.TotalFrames;
            Fights.Step(brawl, Fights.Attack, InputFrame.None);
            Fights.Run(brawl, total - 1, InputFrame.None, InputFrame.None);
            Assert.That(brawl.Fighters[player].State, Is.EqualTo(FighterState.Attacking), "the jab ends at the head of the next frame");
            Assert.That(brawl.Fighters[player].MoveFrame, Is.EqualTo(total));

            var events = Fights.Step(brawl, new InputFrame(0f, 0f, grab: true), InputFrame.None);

            Assert.That(Fights.Of(events, BrawlEventKind.Grabbed), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[player].Move, Is.SameAs(brawl.Moves.Grab));
            Assert.That(brawl.Fighters[player].Facing, Is.EqualTo(-1));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Held));
            Assert.That(brawl.Fighters[enemy].HeldBy, Is.EqualTo(player));
        }

        [Test]
        public void AnEnemyWhoseJabEndsThisFrameCanBeGrabbed()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);

            // 敵は自機に背を向けて弱を出すので、自機には当たらない。
            var enemy = brawl.Add(Fights.Enemies, 0.5f, 0f, 1);
            var total = brawl.Moves.Light.TotalFrames;
            Fights.Step(brawl, InputFrame.None, Fights.Attack);
            Fights.Run(brawl, total - 1, InputFrame.None, InputFrame.None);
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Attacking));

            var events = Fights.Step(brawl, new InputFrame(0f, 0f, grab: true), InputFrame.None);

            Assert.That(Fights.Of(events, BrawlEventKind.Grabbed), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Held));
            Assert.That(brawl.Fighters[enemy].HeldBy, Is.EqualTo(player));
            Assert.That(brawl.Fighters[enemy].Move, Is.Null);
        }

        [Test]
        public void TheSpecialPaysHealthAndKnocksAwayEnemiesOnBothSides()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1, 50);
            var left = brawl.Add(Fights.Enemies, -0.8f, 0f, 1);
            var right = brawl.Add(Fights.Enemies, 0.8f, 0f, -1);
            var special = new[] { new InputFrame(0f, 0f, special: true), InputFrame.None, InputFrame.None };

            var paid = Fights.Step(brawl, special);

            var payments = Fights.Of(paid, BrawlEventKind.SpecialPaid);
            Assert.That(payments, Has.Count.EqualTo(1));
            Assert.That(payments[0].Amount, Is.EqualTo(8));
            Assert.That(brawl.Fighters[player].Health, Is.EqualTo(42));
            Assert.That(brawl.Fighters[player].Move.Id, Is.EqualTo("special"));

            // 発生 3 フレームなので、4 フレーム目に両側へ当たる。
            var events = Fights.Run(brawl, 3, InputFrame.None, InputFrame.None, InputFrame.None);
            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Has.Count.EqualTo(2));
            Assert.That(brawl.Fighters[left].VelocityX, Is.EqualTo(-4f));
            Assert.That(brawl.Fighters[right].VelocityX, Is.EqualTo(4f));
            Assert.That(brawl.Fighters[left].State, Is.EqualTo(FighterState.Launched));
            Assert.That(brawl.Fighters[right].State, Is.EqualTo(FighterState.Launched));
        }

        [TestCase(5)]
        [TestCase(8)]
        public void TheSpecialIsRefusedWhenTheHealthLeftDoesNotCoverItsCost(int health)
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1, health);

            var events = Fights.Step(brawl, new InputFrame(0f, 0f, special: true));

            Assert.That(Fights.Of(events, BrawlEventKind.SpecialRefused), Has.Count.EqualTo(1));
            Assert.That(Fights.Of(events, BrawlEventKind.SpecialPaid), Is.Empty);
            Assert.That(brawl.Fighters[player].Health, Is.EqualTo(health));
            Assert.That(brawl.Fighters[player].Move, Is.Null);
        }

        [Test]
        public void TheSpecialCannotBeHitWhileItsInvincibleFramesLast()
        {
            var brawl = Fights.Make();
            var player = brawl.Add(Fights.Players, 0f, 0f, 1, 50);

            Fights.Step(brawl, new InputFrame(0f, 0f, special: true));
            Assert.That(brawl.Fighters[player].IsInvincible, Is.True);

            Fights.Run(brawl, 8, InputFrame.None);
            Assert.That(brawl.Fighters[player].MoveFrame, Is.EqualTo(9));
            Assert.That(brawl.Fighters[player].IsInvincible, Is.True);

            Fights.Step(brawl, InputFrame.None);
            Assert.That(brawl.Fighters[player].IsInvincible, Is.False);
        }

        [Test]
        public void AKnockedDownFighterGoesDownThenGetsUpInvincibleThenCanBeHitAgain()
        {
            var smash = new MoveSpec("smash", 1, 1, 0, 0.5f, 0f, 1f, 2f, 1, knockdown: true);
            var hold = new MoveSpec("hold", 1, 1, 0, 0f, 0f, 1f, 1f, 1, knockdown: true, grab: true);
            var moves = new MoveCatalog(new[] { smash, hold }, "smash", "smash", "smash", "hold", "smash");
            var brawl = Fights.Make(tuning: new Tuning(downFrames: 3, getUpFrames: 10), moves: moves);
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.6f, 0f, -1);
            var states = new List<FighterState>();
            var hitSteps = new List<int>();
            var swingsWhileGettingUp = 0;

            // 2 フレームの技を押し続けるので、偶数のフレームごとに持続が来る。
            for (var step = 1; step <= 16; step++)
            {
                var events = Fights.Step(brawl, _playerAttacks);
                if (Fights.Of(events, BrawlEventKind.Hit).Count > 0)
                {
                    hitSteps.Add(step);
                }

                var target = brawl.Fighters[enemy];
                var attacker = brawl.Fighters[player];
                if (target.State == FighterState.GettingUp && attacker.Move != null && attacker.Move.IsActiveAt(attacker.MoveFrame))
                {
                    swingsWhileGettingUp++;
                }

                if (states.Count == 0 || states[states.Count - 1] != target.State)
                {
                    states.Add(target.State);
                }
            }

            // 2 で倒れ、3 で地面に着いてダウン、5 で起き上がり始め、15 で立つ。16 の持続でまた当たる。
            Assert.That(hitSteps, Is.EqualTo(_hitSteps));
            Assert.That(swingsWhileGettingUp, Is.EqualTo(5));
            Assert.That(
                states,
                Is.EqualTo(new[] { FighterState.Idle, FighterState.Launched, FighterState.Down, FighterState.GettingUp, FighterState.Idle, FighterState.Launched }));
        }

        [Test]
        public void AFighterWhoseHealthRunsOutIsDefeatedAndCannotBeHit()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 0f, -1, 4);

            var events = Fights.Run(brawl, 60, _playerAttacks);

            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Has.Count.EqualTo(1));
            Assert.That(Fights.Of(events, BrawlEventKind.Defeated), Has.Count.EqualTo(1));
            Assert.That(brawl.Fighters[enemy].Health, Is.EqualTo(0));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Defeated));
            Assert.That(brawl.Fighters[enemy].IsInvincible, Is.True);
        }

        [Test]
        public void TeammatesDoNotHitEachOther()
        {
            var brawl = Fights.Make();
            brawl.Add(Fights.Players, 0f, 0f, 1);
            brawl.Add(Fights.Players, 0.8f, 0f, -1);

            var events = Fights.Run(brawl, 30, _playerAttacks);

            Assert.That(Fights.Of(events, BrawlEventKind.Hit), Is.Empty);
        }

        [Test]
        public void WhenTimeCanBeSlowedTheHitAsksTheCoreHitStopAndTheFightersKeepStepping()
        {
            var arbitration = new TimeScaleArbitration();
            var brawl = Fights.Make(SlowMotion.On, arbitration: arbitration);
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 0f, -1);

            var events = Fights.Run(brawl, 5, _playerAttacks);

            var hit = Fights.Of(events, BrawlEventKind.Hit)[0];
            Assert.That(hit.HitStop.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(hit.HitStop.StrengthId, Is.EqualTo(HitStopSpec.LightId));
            Assert.That(arbitration.Requests, Has.Count.EqualTo(1));
            Assert.That(arbitration.Requests[0].Reason, Is.EqualTo(HitStopSpec.DefaultReason));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(HitStopSpec.DefaultLightScale));
            Assert.That(brawl.Fighters[player].HitStopFrames, Is.EqualTo(0));
            Assert.That(brawl.Fighters[enemy].HitStopFrames, Is.EqualTo(0));
        }

        [Test]
        public void WhenTimeCannotBeSlowedTheHitStopsBothFightersForTheStrengthsFrames()
        {
            var arbitration = new TimeScaleArbitration();
            var brawl = Fights.Make(SlowMotion.Off, arbitration: arbitration);
            var player = brawl.Add(Fights.Players, 0f, 0f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 0f, -1);
            var attacker = brawl.Fighters[player];
            var target = brawl.Fighters[enemy];

            Fights.Step(brawl, _playerAttacks);
            var events = Fights.Run(brawl, 4, InputFrame.None, InputFrame.None);

            // 弱い当たりは 0.04 秒なので、毎秒 60 フレームで 3 フレーム (2.4 を切り上げる) 止める。
            Assert.That(Fights.Of(events, BrawlEventKind.Hit)[0].HitStop.Outcome, Is.EqualTo(HitStopOutcome.Refused));
            Assert.That(arbitration.Requests, Is.Empty);
            Assert.That(attacker.HitStopFrames, Is.EqualTo(3));
            Assert.That(target.HitStopFrames, Is.EqualTo(3));

            var x = target.X;
            Fights.Run(brawl, 3, InputFrame.None, InputFrame.None);
            Assert.That(attacker.MoveFrame, Is.EqualTo(5));
            Assert.That(target.X, Is.EqualTo(x));
            Assert.That(target.StateFrames, Is.EqualTo(18));

            Fights.Step(brawl, InputFrame.None, InputFrame.None);
            Assert.That(attacker.MoveFrame, Is.EqualTo(6));
            Assert.That(target.X, Is.GreaterThan(x));
            Assert.That(target.StateFrames, Is.EqualTo(17));
        }
    }
}
