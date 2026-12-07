using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GameTests
    {
        // 2 の累乗の分数にするのは、秒の足し引きを丸め無しで期待値と比べるため。
        private const float _step = 0.0625f;

        private const string _stageId = "stage.test";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly Team[] _twoOnOne = { Team.Alpha, Team.Alpha, Team.Bravo };

        private static readonly Team[] _twoOnTwo = { Team.Alpha, Team.Alpha, Team.Bravo, Team.Bravo };

        // 既定のパーツの表では、撃つ枠の先頭 (撃つボタン 0) が銃。
        private static readonly int _gunButton = InputFrame.FireBit(0);

        private static readonly InputFrame _gun = new InputFrame(Vector2.Zero, false, false, _gunButton);

        [Test]
        public void TheRobotsStartOnTheirSpawnsFacingEachOther()
        {
            var game = Make();

            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(game.First().Id, Is.EqualTo(DuelSeats.FirstId));
            Assert.That(game.Second().Id, Is.EqualTo(DuelSeats.SecondId));
            Assert.That(game.RobotSpecOf(DuelSeats.FirstId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(game.First().Position, Is.EqualTo(new Vector3(0f, Game.SpawnLift, -5f)));
            Assert.That(game.Second().Position, Is.EqualTo(new Vector3(0f, Game.SpawnLift, 5f)));
            Assert.That(game.First().Facing, Is.EqualTo(new Vector3(0f, 0f, 1f)));
            Assert.That(game.Second().Facing, Is.EqualTo(new Vector3(0f, 0f, -1f)));
            Assert.That(game.First().Health.Max, Is.EqualTo(800), "the sturdy frame adds 200 to the 600 of the base stats");
            Assert.That(game.Second().Health.Max, Is.EqualTo(500), "the nimble frame takes 100 from the 600 of the base stats");
            Assert.That(game.RemainingSeconds, Is.EqualTo(Spec.DefaultTimeLimitSeconds));
            Assert.That(game.SideOf(DuelSeats.FirstId), Is.EqualTo(Side.Alpha));
            Assert.That(game.SideOf(DuelSeats.SecondId), Is.EqualTo(Side.Bravo));
            Assert.That(game.Robots, Has.Count.EqualTo(2));
            Assert.That(game.Entrants[0].Team, Is.EqualTo(Team.Alpha));
            Assert.That(game.Entrants[1].Team, Is.EqualTo(Team.Bravo));
            Assert.That(game.AreEnemies(DuelSeats.FirstId, DuelSeats.SecondId), Is.True);
        }

        [Test]
        public void NothingMovesBeforeTheMatchStarts()
        {
            var game = Make();

            game.Step(_gun, _gun, _step);

            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(game.Projectiles, Is.Empty);
            Assert.That(game.EmitterOf(DuelSeats.FirstId, Armory.GunSlotId).IsReady, Is.True);
            Assert.That(game.RemainingSeconds, Is.EqualTo(Spec.DefaultTimeLimitSeconds));
        }

        [Test]
        public void AShotTakesItsDamageFromTheHealthAndItsDownPowerIntoTheDownMeter()
        {
            var game = Started();
            var hits = new List<ShotHit>();
            var downs = new List<DownHit>();
            game.ShotLanded += (hit, down) =>
            {
                hits.Add(hit);
                downs.Add(down);
            };

            // 針の銃は 0.1 秒後に 3 発を 10 度に広げて出し、0.8 秒は次を撃てない。10 離れた相手には真ん中の 1 発だけが当たる。
            Run(game, _gun, InputFrame.None, 0.5f);

            Assert.That(hits, Has.Count.EqualTo(1));
            Assert.That(hits[0].OwnerId, Is.EqualTo(DuelSeats.FirstId));
            Assert.That(hits[0].TargetId, Is.EqualTo(DuelSeats.SecondId));
            Assert.That(hits[0].Damage, Is.EqualTo(30));
            Assert.That(downs[0], Is.EqualTo(DownHit.Taken));
            Assert.That(game.Second().Health.Current, Is.EqualTo(470));
            Assert.That(game.DownOf(DuelSeats.SecondId).Value, Is.GreaterThan(0f));
            Assert.That(game.First().Health.Current, Is.EqualTo(game.First().Health.Max), "a robot is not hit by its own shots");
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void TheRobotWhoseHealthRunsOutLoses()
        {
            var game = Make();
            Side? ended = Side.Bravo;
            var endings = 0;
            game.Ended += winner =>
            {
                ended = winner;
                endings++;
            };
            game.Start();

            Run(game, _gun, InputFrame.None, 60f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Second().Health.IsDead, Is.True);
            Assert.That(game.First().Health.Current, Is.EqualTo(game.First().Health.Max));
            Assert.That(game.Winner, Is.EqualTo(Side.Alpha));
            Assert.That(ended, Is.EqualTo(Side.Alpha));
            Assert.That(endings, Is.EqualTo(1));
            Assert.That(game.RemainingSeconds, Is.GreaterThan(0f), "the match ended before the time ran out");
        }

        [Test]
        public void NothingMovesAfterTheMatchEnds()
        {
            var game = Started(new Spec(timeLimitSeconds: 0.5f));
            Run(game, InputFrame.None, InputFrame.None, 1f);
            var position = game.First().Position;

            game.Step(new InputFrame(new Vector2(0f, 1f), false, false, _gunButton), InputFrame.None, _step);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.First().Position, Is.EqualTo(position));
            Assert.That(game.Projectiles, Is.Empty);
        }

        [Test]
        public void AtTheTimeLimitTheRobotWithMoreOfItsHealthLeftWins()
        {
            var game = Started(new Spec(timeLimitSeconds: 1f));

            Run(game, _gun, InputFrame.None, 2f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(game.Second().Health.IsDead, Is.False);
            Assert.That(game.Second().Health.Current, Is.LessThan(game.Second().Health.Max));
            Assert.That(game.Winner, Is.EqualTo(Side.Alpha));
        }

        [Test]
        public void AtTheTimeLimitWithNoDamageTheMatchIsADraw()
        {
            var game = Started(new Spec(timeLimitSeconds: 1f));
            var endings = 0;
            game.Ended += winner => endings++;

            Run(game, InputFrame.None, InputFrame.None, 2f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Winner, Is.Null);
            Assert.That(endings, Is.EqualTo(1));
        }

        [Test]
        public void TheTimeLimitComparesTheShareOfHealthLeftNotTheAmount()
        {
            // 1 機目は 350 残り (8 分の 3.5)、2 機目は 250 残り (8 分の 5)。量では 1 機目、割合では 2 機目が多い。
            var first = new Health(800);
            var second = new Health(400);
            first.TakeDamage(450);
            second.TakeDamage(150);

            var win = new HealthShareWin(new[] { Side.Alpha, Side.Bravo }, new[] { first, second });

            var outcome = win.CheckTimeUp(null);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.EqualTo(Side.Bravo));
            Assert.That(win.ScoreLimit, Is.Null);
            Assert.That(win.CheckStanding(null).IsDecided, Is.False, "the share only decides at the time limit");
        }

        [Test]
        public void TheSameShareOfHealthAtTheTimeLimitIsADraw()
        {
            var first = new Health(800);
            var second = new Health(400);
            first.TakeDamage(400);
            second.TakeDamage(200);

            var outcome = new HealthShareWin(new[] { Side.Alpha, Side.Bravo }, new[] { first, second }).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void AtTheTimeLimitTheTeamWithTheLargerSumOfSharesWins()
        {
            // Alpha は 1/2 + 1/4 = 3/4、Bravo は 1 機が無傷 (1) で 1 機が倒れて 0。合計で Bravo が多い。
            var alphaOne = new Health(400);
            var alphaTwo = new Health(800);
            var bravoOne = new Health(600);
            var bravoTwo = new Health(500);
            alphaOne.TakeDamage(200);
            alphaTwo.TakeDamage(600);
            bravoTwo.TakeDamage(500);

            var win = new HealthShareWin(new[] { Side.Alpha, Side.Alpha, Side.Bravo, Side.Bravo }, new[] { alphaOne, alphaTwo, bravoOne, bravoTwo });

            Assert.That(win.CheckTimeUp(null).Winner, Is.EqualTo(Side.Bravo));
            Assert.That(win.ShareOf(Side.Alpha), Is.EqualTo(0.75d));
            Assert.That(win.ShareOf(Side.Bravo), Is.EqualTo(1d));
            Assert.That(win.ShareOf(new Side(2)), Is.EqualTo(0d), "a side without robots has nothing left");
        }

        [Test]
        public void SumsOfSharesThatOnlyDifferInRoundingAreADraw()
        {
            // 1/3 + 1/3 と 2/3 は浮動小数では丸めが違いうるが、分数のまま比べれば同じ。
            var alphaOne = new Health(3);
            var alphaTwo = new Health(3);
            var bravo = new Health(3);
            alphaOne.TakeDamage(2);
            alphaTwo.TakeDamage(2);
            bravo.TakeDamage(1);

            var outcome = new HealthShareWin(new[] { Side.Alpha, Side.Alpha, Side.Bravo }, new[] { alphaOne, alphaTwo, bravo }).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void InATwoOnTwoTheShotsPassTheAlliesAndTheLastTeamStandingWins()
        {
            var game = Started(stage: TwoOnTwoStage(), entrants: TwoOnTwo());
            var hits = new List<ShotHit>();
            game.ShotLanded += (hit, down) => hits.Add(hit);
            Side? ended = null;
            game.Ended += winner => ended = winner;

            Assert.That(game.Robots, Has.Count.EqualTo(4));
            Assert.That(game.RobotOf(0).Position, Is.EqualTo(new Vector3(-2f, Game.SpawnLift, -5f)));
            Assert.That(game.RobotOf(1).Position, Is.EqualTo(new Vector3(-2f, Game.SpawnLift, 5f)), "the first Bravo robot takes the first Bravo spawn");
            Assert.That(game.RobotOf(2).Position, Is.EqualTo(new Vector3(2f, Game.SpawnLift, -5f)), "the second Alpha robot takes the second Alpha spawn");
            Assert.That(game.RobotOf(3).Position, Is.EqualTo(new Vector3(2f, Game.SpawnLift, 5f)));
            Assert.That(game.SideOf(2), Is.EqualTo(Side.Alpha));
            Assert.That(game.AreEnemies(0, 2), Is.False);
            Assert.That(game.AreEnemies(0, 3), Is.True);

            // Alpha の 2 機だけが撃つ。味方に弾が入らず、Bravo の 2 機が倒れたところで Alpha の勝ちになる。
            var inputs = new[] { _gun, InputFrame.None, _gun, InputFrame.None };
            for (var i = 0; i < 2000 && game.State == GameModeState.Playing; i++)
            {
                game.Step(inputs, _step);
            }

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Winner, Is.EqualTo(Side.Alpha));
            Assert.That(ended, Is.EqualTo(Side.Alpha));
            Assert.That(game.RobotOf(1).Health.IsDead && game.RobotOf(3).Health.IsDead, Is.True);
            Assert.That(game.RobotOf(0).Health.Current, Is.EqualTo(game.RobotOf(0).Health.Max), "the shots of the ally pass through");
            Assert.That(game.RobotOf(2).Health.Current, Is.EqualTo(game.RobotOf(2).Health.Max));
            Assert.That(hits, Has.All.Matches<ShotHit>(h => game.AreEnemies(h.OwnerId, h.TargetId)));
        }

        [Test]
        public void ARobotOnlyLocksOnToAnEnemy()
        {
            var game = Started(stage: TwoOnTwoStage(), entrants: TwoOnTwo());

            Run(game, new InputFrame[4], 1f);

            foreach (var robot in game.Robots)
            {
                Assert.That(robot.TargetId.HasValue, Is.True, "robot " + robot.Id);
                Assert.That(game.AreEnemies(robot.Id, robot.TargetId.Value), Is.True, "robot " + robot.Id);
            }
        }

        [Test]
        public void ATeamWithARobotLeftKeepsPlayingAndThenWins()
        {
            var game = Started(stage: TwoOnTwoStage(), entrants: TwoOnTwo());

            // 倒れた知らせは弾の当たりから届くので、体力を 1 だけ残し、向かいの Bravo の機体に撃ち倒させる。
            var first = game.RobotOf(0).Health;
            first.TakeDamage(first.Max - 1);
            Run(game, new[] { InputFrame.None, _gun, InputFrame.None, InputFrame.None }, 0.5f);

            Assert.That(first.IsDead, Is.True);
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing), "the ally of the robot that fell still stands");
            Assert.That(game.FocusOf(1).Id, Is.EqualTo(2), "the Bravo robot turns to the Alpha robot still standing");

            Run(game, new[] { InputFrame.None, InputFrame.None, _gun, InputFrame.None }, 120f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Winner, Is.EqualTo(Side.Alpha), "the team with a robot left wins though its first robot fell");
        }

        [TestCase(FriendlyFire.Off, false, false)]
        [TestCase(FriendlyFire.On, true, false)]
        [TestCase(FriendlyFire.Reflect, false, true)]
        public void FriendlyFireDecidesWhoTakesAShotThatTouchesAnAlly(FriendlyFire friendlyFire, bool allyHurt, bool shooterHurt)
        {
            // Alpha の 2 機を縦に並べ、後ろの機体が前の味方越しに Bravo を撃つ。
            var stage = new StageSpec(
                _stageId,
                null,
                20f,
                20f,
                new[] { new Vector2(0f, -6f), new Vector2(0f, -3f), new Vector2(0f, 6f) },
                spawnTeams: _twoOnOne);
            var entrants = new[]
            {
                new Entrant(RobotCatalog.BastionId, Team.Alpha),
                new Entrant(RobotCatalog.BastionId, Team.Alpha),
                new Entrant(RobotCatalog.SwiftId, Team.Bravo),
            };
            var game = Started(new Spec(friendlyFire: friendlyFire), stage, entrants);
            Assert.That(game.FriendlyFire, Is.EqualTo(friendlyFire));

            Run(game, new[] { _gun, InputFrame.None, InputFrame.None }, 0.5f);

            Assert.That(game.RobotOf(1).Health.Current < game.RobotOf(1).Health.Max, Is.EqualTo(allyHurt), "the ally in front");
            Assert.That(game.RobotOf(0).Health.Current < game.RobotOf(0).Health.Max, Is.EqualTo(shooterHurt), "the shooter");
            Assert.That(game.RobotOf(2).Health.Current < game.RobotOf(2).Health.Max, Is.EqualTo(friendlyFire == FriendlyFire.Off), "the enemy behind the ally");
        }

        [Test]
        public void AnObstacleStopsTheShotsBeforeTheyReachTheOtherRobot()
        {
            var wall = new StageBox(new Vector3(0f, 2f, 0f), new Vector3(8f, 4f, 1f));
            var game = Started(stage: TestStage(wall));
            var blocked = new List<Projectile>();
            var landed = 0;
            game.ShotBlocked += blocked.Add;
            game.ShotLanded += (hit, down) => landed++;

            Run(game, _gun, InputFrame.None, 2f);

            Assert.That(landed, Is.EqualTo(0));
            Assert.That(game.Second().Health.Current, Is.EqualTo(game.Second().Health.Max));
            Assert.That(blocked, Has.Count.GreaterThanOrEqualTo(3), "every shot of the first volley hit the obstacle");
            foreach (var shot in blocked)
            {
                Assert.That(shot.IsAlive, Is.False);
                Assert.That(shot.OwnerId, Is.EqualTo(DuelSeats.FirstId));
                Assert.That(shot.PreviousPosition.Z, Is.LessThanOrEqualTo(-0.5f), "the shot was stopped on the near side of the obstacle");
            }

            Assert.That(game.Projectiles, Has.None.Matches<Projectile>(p => p.Position.Z > 0.5f), "no shot is past the obstacle");

            Run(game, InputFrame.None, InputFrame.None, 0.5f);
            Assert.That(game.Projectiles, Is.Empty, "the shots that hit the obstacle are gone");
        }

        [Test]
        public void AShotWithoutAnObstacleInTheWayIsNotStopped()
        {
            var game = Started();
            var blocked = 0;
            game.ShotBlocked += p =>
            {
                if (Math.Abs(p.Direction.X) < 1e-4f)
                {
                    blocked++;
                }
            };

            Run(game, _gun, InputFrame.None, 0.5f);

            Assert.That(blocked, Is.EqualTo(0), "the middle shot went straight to the other robot");
            Assert.That(game.Second().Health.Current, Is.LessThan(game.Second().Health.Max));
        }

        // ロックの届く距離を 10 離れた相手より短くすると、撃った機体はロックできず、誘導の弾は撃った向きのまま飛ぶ。
        [TestCase(80f, true)]
        [TestCase(5f, false)]
        public void AHomingShotTurnsOnlyWhileItsShooterHoldsTheLock(float lockOnRange, bool locked)
        {
            var homing = new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 360f, lifetime: 2f, cooldown: 5f);
            var content = new Content(
                new Spec(lockOn: new LockOnSettings(0f, 60f, lockOnRange)), TestArmory.WithGun(homing), RobotCatalog.Default, new[] { TestStage() });
            var game = new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, _stageId);
            game.Start();
            var sidestep = new InputFrame(new Vector2(1f, 0f), false, false);

            game.Step(_gun, sidestep, _step);
            var shot = OnlyShotOf(game, DuelSeats.FirstId);
            var start = shot.Direction;
            Run(game, InputFrame.None, sidestep, 0.5f);

            Assert.That(shot.IsAlive, Is.True, "the shot has not reached the other robot yet");
            Assert.That(game.First().TargetId.HasValue, Is.EqualTo(locked));
            if (locked)
            {
                Assert.That(Vector3.Dot(shot.Direction, start), Is.LessThan(1f - 1e-4f), "the shot turned after the robot that stepped aside");
                var toTarget = game.Second().AimPoint - shot.Position;
                Assert.That(Math.Sign(shot.Direction.X), Is.EqualTo(Math.Sign(toTarget.X)));
            }
            else
            {
                Assert.That(shot.Direction, Is.EqualTo(start), "without a lock no target is handed to the shot");
                Assert.That(shot.Direction, Is.EqualTo(new Vector3(0f, 0f, 1f)));
            }
        }

        [Test]
        public void AKnockedDownRobotCannotMoveOrShootUntilItGetsUp()
        {
            var game = Started(new Spec(downMax: 10f));
            var downs = new List<DownHit>();
            game.ShotLanded += (hit, down) => downs.Add(down);

            for (var i = 0; i < 32 && downs.Count == 0; i++)
            {
                game.Step(i == 0 ? _gun : InputFrame.None, InputFrame.None, _step);
            }

            Assert.That(downs, Is.EqualTo(new[] { DownHit.KnockedDown }));
            Assert.That(game.DownOf(DuelSeats.SecondId).IsDowned, Is.True);
            var x = game.Second().Position.X;

            var moveAndShoot = new InputFrame(new Vector2(1f, 0f), false, false, _gunButton);
            Run(game, InputFrame.None, moveAndShoot, 0.5f);

            Assert.That(game.DownOf(DuelSeats.SecondId).IsDowned, Is.True);
            Assert.That(game.Second().Position.X, Is.EqualTo(x).Within(1e-4f));
            Assert.That(game.EmitterOf(DuelSeats.SecondId, Armory.GunSlotId).IsReady, Is.True, "the trigger was not taken while down");
            Assert.That(game.Projectiles, Has.None.Matches<Projectile>(p => p.OwnerId == DuelSeats.SecondId));
            Assert.That(game.First().Health.Current, Is.EqualTo(game.First().Health.Max));
        }

        [Test]
        public void AnEmptyFiringSlotDoesNotShoot()
        {
            var content = TestContent(null, TestStage());
            var unarmed = content.Build(new[] { new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId) });
            var game = new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, _stageId, unarmed);
            game.Start();

            Run(game, new InputFrame(Vector2.Zero, false, false, InputFrame.AllFire), InputFrame.None, 0.5f);

            Assert.That(game.FireSlotCount, Is.EqualTo(3));
            Assert.That(game.EmitterOf(DuelSeats.FirstId, Armory.GunSlotId), Is.Null);
            Assert.That(game.EmitterAt(DuelSeats.FirstId, 2), Is.Null);
            Assert.That(game.ReleaseCountOf(DuelSeats.FirstId), Is.EqualTo(0));
            Assert.That(game.Projectiles, Is.Empty);
            Assert.That(game.First().Health.Max, Is.EqualTo(800), "the frame still adds its health");
        }

        [Test]
        public void TheFireButtonFiresTheSlotWithItsNumber()
        {
            var game = Started();

            game.Step(new InputFrame(Vector2.Zero, false, false, InputFrame.FireBit(1)), InputFrame.None, _step);

            Assert.That(game.EmitterOf(DuelSeats.FirstId, Armory.BombSlotId).ReleaseCount, Is.EqualTo(1), "button 1 is the second firing slot, the bomb");
            Assert.That(game.EmitterOf(DuelSeats.FirstId, Armory.GunSlotId).ReleaseCount, Is.EqualTo(0));
            Assert.That(game.ReleaseCountOf(DuelSeats.FirstId), Is.EqualTo(1));
        }

        [TestCase(StageSpec.OpenId)]
        [TestCase(StageSpec.PillarsId)]
        public void TheSameInputsGiveTheSameMatch(string stageId)
        {
            var once = Record(stageId);
            var again = Record(stageId);

            Assert.That(again, Is.EqualTo(once));
            Assert.That(once.Count, Is.GreaterThan(0));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var content = TestContent(null, TestStage());
            Assert.Throws<ArgumentNullException>(() => new Game(null, RobotCatalog.BastionId, RobotCatalog.SwiftId, _stageId));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Game(content, "robot.none", RobotCatalog.SwiftId, _stageId));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Game(content, RobotCatalog.BastionId, "robot.none", _stageId));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, "stage.none"));
            Assert.Throws<ArgumentNullException>(() => new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, null));

            var game = Started();
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, InputFrame.None, -_step));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, InputFrame.None, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.DownOf(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.EmitterOf(DuelSeats.FirstId, Armory.FrameSlotId));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.EmitterAt(DuelSeats.FirstId, game.FireSlotCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.EmitterAt(DuelSeats.FirstId, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.SideOf(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.SideOf(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.FocusOf(2));
            Assert.Throws<ArgumentNullException>(() => game.Step(null, _step));
            Assert.Throws<ArgumentException>(() => game.Step(new[] { InputFrame.None }, _step));
            Assert.Throws<ArgumentException>(() => game.Step(new InputFrame[3], _step));
            Assert.Throws<InvalidOperationException>(() => game.Start());
            Assert.Throws<ArgumentNullException>(() => new HealthShareWin(null, Array.Empty<Health>()));
            Assert.Throws<ArgumentNullException>(() => new HealthShareWin(Array.Empty<Side>(), null));
            Assert.Throws<ArgumentException>(() => new HealthShareWin(new[] { Side.Alpha }, Array.Empty<Health>()));
            Assert.Throws<ArgumentException>(() => new HealthShareWin(new[] { Side.Alpha }, new Health[] { null }));
        }

        [Test]
        public void AMatchWithoutBothTeamsOrWithTooFewSpawnsIsRefused()
        {
            var content = TestContent(null, TestStage());
            var alphaOnly = new[] { new Entrant(RobotCatalog.BastionId, Team.Alpha), new Entrant(RobotCatalog.SwiftId, Team.Alpha) };
            var twoBravo = new[]
            {
                new Entrant(RobotCatalog.BastionId, Team.Alpha),
                new Entrant(RobotCatalog.SwiftId, Team.Bravo),
                new Entrant(RobotCatalog.SwiftId, Team.Bravo),
            };

            Assert.Throws<ArgumentNullException>(() => new Game(content, (IReadOnlyList<Entrant>)null, _stageId));
            Assert.Throws<ArgumentException>(() => new Game(content, alphaOnly, _stageId));
            Assert.Throws<ArgumentException>(() => new Game(content, new Entrant[] { null }, _stageId));
            var tooFew = Assert.Throws<ArgumentException>(() => new Game(content, twoBravo, _stageId));
            Assert.That(tooFew.Message, Does.Contain("Bravo"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Game(content, new[] { new Entrant("robot.none", Team.Alpha), twoBravo[1] }, _stageId));
            var otherParts = new Content(Spec.Default, TestArmory.WithGun(new ShotPatternSpec(ShotKind.Straight)), RobotCatalog.Default, new[] { TestStage() });
            var foreign = new Entrant(RobotCatalog.BastionId, Team.Alpha, otherParts.BuildOf(RobotCatalog.BastionId));
            Assert.Throws<ArgumentException>(() => new Game(content, new[] { foreign, twoBravo[1] }, _stageId), "the fire buttons follow the content's parts");
            Assert.Throws<ArgumentNullException>(() => new Entrant(null, Team.Alpha));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Entrant(RobotCatalog.BastionId, (Team)7));
        }

        // 両機を動かし、跳ばし、3 つのスロットをすべて撃たせて、刻みごとの位置・体力・ダウン値・弾の数を並べる。
        private static List<float> Record(string stageId)
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, stageId);
            game.Start();
            var trace = new List<float>();
            for (var i = 0; i < 480 && game.State == GameModeState.Playing; i++)
            {
                var first = new InputFrame(
                    new Vector2(((i / 16) % 3) - 1, 1 - ((i / 24) % 3)), i % 40 == 0, i % 40 == 6, Buttons(i % 3 == 0, i % 50 < 2, i % 90 < 2));
                var second = new InputFrame(
                    new Vector2(1 - ((i / 20) % 3), ((i / 12) % 3) - 1), i % 33 == 0, i % 33 == 4, Buttons(i % 4 == 1, i % 45 < 2, i % 70 < 2));
                game.Step(first, second, _step);

                foreach (var robot in game.Robots)
                {
                    trace.Add(robot.Position.X);
                    trace.Add(robot.Position.Y);
                    trace.Add(robot.Position.Z);
                    trace.Add(robot.Health.Current);
                    trace.Add(game.DownOf(robot.Id).Value);
                }

                trace.Add(game.Projectiles.Count);
                foreach (var projectile in game.Projectiles)
                {
                    trace.Add(projectile.Position.X);
                    trace.Add(projectile.Position.Y);
                    trace.Add(projectile.Position.Z);
                }
            }

            return trace;
        }

        // 既定の撃つ枠の並び (銃・ボム・子機) で押したボタン。
        private static int Buttons(bool gun, bool bomb, bool pod)
        {
            return (gun ? InputFrame.FireBit(0) : 0) | (bomb ? InputFrame.FireBit(1) : 0) | (pod ? InputFrame.FireBit(2) : 0);
        }

        private static Projectile OnlyShotOf(Game game, int ownerId)
        {
            Projectile found = null;
            foreach (var projectile in game.Projectiles)
            {
                if (projectile.OwnerId == ownerId)
                {
                    Assert.That(found, Is.Null, "the robot fired one shot");
                    found = projectile;
                }
            }

            Assert.That(found, Is.Not.Null, "the robot fired");
            return found;
        }

        private static void Run(Game game, InputFrame first, InputFrame second, float seconds)
        {
            var steps = (int)(seconds / _step);
            for (var i = 0; i < steps && game.State == GameModeState.Playing; i++)
            {
                game.Step(first, second, _step);
            }
        }

        private static void Run(Game game, InputFrame[] inputs, float seconds)
        {
            var steps = (int)(seconds / _step);
            for (var i = 0; i < steps && game.State == GameModeState.Playing; i++)
            {
                game.Step(inputs, _step);
            }
        }

        private static Game Started(Spec spec = null, StageSpec stage = null, IReadOnlyList<Entrant> entrants = null)
        {
            var game = Make(spec, stage, entrants);
            game.Start();
            return game;
        }

        private static Game Make(Spec spec = null, StageSpec stage = null, IReadOnlyList<Entrant> entrants = null)
        {
            var content = TestContent(spec, stage ?? TestStage());
            return entrants == null
                ? new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, _stageId)
                : new Game(content, entrants, _stageId);
        }

        // 陣営を交互に並べ、出る位置が陣営ごとに書いた順で割り当たるかを見られるようにする。
        private static Entrant[] TwoOnTwo()
        {
            return new[]
            {
                new Entrant(RobotCatalog.BastionId, Team.Alpha),
                new Entrant(RobotCatalog.SwiftId, Team.Bravo),
                new Entrant(RobotCatalog.BastionId, Team.Alpha),
                new Entrant(RobotCatalog.SwiftId, Team.Bravo),
            };
        }

        // 各陣営の 2 機を横に 4 離して並べ、向かいの陣営と 10 離す。
        private static StageSpec TwoOnTwoStage()
        {
            return new StageSpec(
                _stageId,
                null,
                20f,
                20f,
                new[] { new Vector2(-2f, -5f), new Vector2(2f, -5f), new Vector2(-2f, 5f), new Vector2(2f, 5f) },
                spawnTeams: _twoOnTwo);
        }

        private static Content TestContent(Spec spec, StageSpec stage)
        {
            return new Content(spec ?? Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage });
        }

        // 10 離して向かい合わせる。
        private static StageSpec TestStage(params StageBox[] obstacles)
        {
            return new StageSpec(_stageId, null, 20f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f) }, obstacles);
        }
    }
}
