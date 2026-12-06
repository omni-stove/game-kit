using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GameTests
    {
        // 2 の累乗の分数にするのは、秒の足し引きを丸め無しで期待値と比べるため。
        private const float _step = 0.0625f;

        private const string _stageId = "stage.test";

        private static readonly InputFrame _gun = new InputFrame(Vector2.Zero, false, false, true, false, false);

        [Test]
        public void TheRobotsStartOnTheirSpawnsFacingEachOther()
        {
            var game = Make();

            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(game.First.Id, Is.EqualTo(Game.FirstId));
            Assert.That(game.Second.Id, Is.EqualTo(Game.SecondId));
            Assert.That(game.RobotSpecOf(Game.FirstId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.RobotSpecOf(Game.SecondId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(game.First.Position, Is.EqualTo(new Vector3(0f, Game.SpawnLift, -5f)));
            Assert.That(game.Second.Position, Is.EqualTo(new Vector3(0f, Game.SpawnLift, 5f)));
            Assert.That(game.First.Facing, Is.EqualTo(new Vector3(0f, 0f, 1f)));
            Assert.That(game.Second.Facing, Is.EqualTo(new Vector3(0f, 0f, -1f)));
            Assert.That(game.First.Health.Max, Is.EqualTo(800), "the sturdy frame adds 200 to the 600 of the base stats");
            Assert.That(game.Second.Health.Max, Is.EqualTo(500), "the nimble frame takes 100 from the 600 of the base stats");
            Assert.That(game.RemainingSeconds, Is.EqualTo(Spec.DefaultTimeLimitSeconds));
            Assert.That(Game.SideOf(Game.FirstId), Is.EqualTo(Side.Alpha));
            Assert.That(Game.SideOf(Game.SecondId), Is.EqualTo(Side.Bravo));
        }

        [Test]
        public void NothingMovesBeforeTheMatchStarts()
        {
            var game = Make();

            game.Step(_gun, _gun, _step);

            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(game.Projectiles, Is.Empty);
            Assert.That(game.EmitterOf(Game.FirstId, PartSlot.Gun).IsReady, Is.True);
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
            Assert.That(hits[0].OwnerId, Is.EqualTo(Game.FirstId));
            Assert.That(hits[0].TargetId, Is.EqualTo(Game.SecondId));
            Assert.That(hits[0].Damage, Is.EqualTo(30));
            Assert.That(downs[0], Is.EqualTo(DownHit.Taken));
            Assert.That(game.Second.Health.Current, Is.EqualTo(470));
            Assert.That(game.DownOf(Game.SecondId).Value, Is.GreaterThan(0f));
            Assert.That(game.First.Health.Current, Is.EqualTo(game.First.Health.Max), "a robot is not hit by its own shots");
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
            Assert.That(game.Second.Health.IsDead, Is.True);
            Assert.That(game.First.Health.Current, Is.EqualTo(game.First.Health.Max));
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
            var position = game.First.Position;

            game.Step(new InputFrame(new Vector2(0f, 1f), false, false, true, false, false), InputFrame.None, _step);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.First.Position, Is.EqualTo(position));
            Assert.That(game.Projectiles, Is.Empty);
        }

        [Test]
        public void AtTheTimeLimitTheRobotWithMoreOfItsHealthLeftWins()
        {
            var game = Started(new Spec(timeLimitSeconds: 1f));

            Run(game, _gun, InputFrame.None, 2f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(game.Second.Health.IsDead, Is.False);
            Assert.That(game.Second.Health.Current, Is.LessThan(game.Second.Health.Max));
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

            var win = new DuelWin(Side.Alpha, first, Side.Bravo, second);

            var outcome = win.CheckTimeUp(null);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.EqualTo(Side.Bravo));
            Assert.That(win.ScoreLimit, Is.Null);
            Assert.That(win.CheckStanding(null).IsDecided, Is.False);
        }

        [Test]
        public void TheSameShareOfHealthAtTheTimeLimitIsADraw()
        {
            var first = new Health(800);
            var second = new Health(400);
            first.TakeDamage(400);
            second.TakeDamage(200);

            var outcome = new DuelWin(Side.Alpha, first, Side.Bravo, second).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void ARobotAtZeroHealthLosesAndBothAtZeroIsADraw()
        {
            var first = new Health(100);
            var second = new Health(100);
            var win = new DuelWin(Side.Alpha, first, Side.Bravo, second);

            second.TakeDamage(100);
            Assert.That(win.CheckStanding(null).Winner, Is.EqualTo(Side.Alpha));

            first.TakeDamage(100);
            var both = win.CheckStanding(null);
            Assert.That(both.IsDecided, Is.True);
            Assert.That(both.Winner, Is.Null);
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
            Assert.That(game.Second.Health.Current, Is.EqualTo(game.Second.Health.Max));
            Assert.That(blocked, Has.Count.GreaterThanOrEqualTo(3), "every shot of the first volley hit the obstacle");
            foreach (var shot in blocked)
            {
                Assert.That(shot.IsAlive, Is.False);
                Assert.That(shot.OwnerId, Is.EqualTo(Game.FirstId));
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
            Assert.That(game.Second.Health.Current, Is.LessThan(game.Second.Health.Max));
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
            Assert.That(game.DownOf(Game.SecondId).IsDowned, Is.True);
            var x = game.Second.Position.X;

            var moveAndShoot = new InputFrame(new Vector2(1f, 0f), false, false, true, false, false);
            Run(game, InputFrame.None, moveAndShoot, 0.5f);

            Assert.That(game.DownOf(Game.SecondId).IsDowned, Is.True);
            Assert.That(game.Second.Position.X, Is.EqualTo(x).Within(1e-4f));
            Assert.That(game.EmitterOf(Game.SecondId, PartSlot.Gun).IsReady, Is.True, "the trigger was not taken while down");
            Assert.That(game.Projectiles, Has.None.Matches<Projectile>(p => p.OwnerId == Game.SecondId));
            Assert.That(game.First.Health.Current, Is.EqualTo(game.First.Health.Max));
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
        public void TheDuelLayoutPutsOnePlayerOnEachSide()
        {
            var layout = DuelLayout.Default;
            var counts = new Dictionary<Side, int> { { Side.Alpha, 0 }, { Side.Bravo, 0 } };

            Assert.That(layout.FixedSides, Is.EqualTo(new[] { Side.Alpha, Side.Bravo }));
            Assert.That(layout.Capacity, Is.EqualTo(1));
            Assert.That(layout.Contains(Side.Alpha), Is.True);
            Assert.That(layout.Contains(Side.Bravo), Is.True);
            Assert.That(layout.Contains(new Side(2)), Is.False);
            Assert.That(layout.Assign(0, s => counts[s]), Is.EqualTo(Side.Alpha));
            counts[Side.Alpha] = 1;
            Assert.That(layout.Assign(1, s => counts[s]), Is.EqualTo(Side.Bravo));
            counts[Side.Bravo] = 1;
            Assert.That(layout.Assign(2, s => counts[s]), Is.Null);
            Assert.Throws<ArgumentNullException>(() => layout.Assign(0, null));
            Assert.Throws<ArgumentException>(() => new DuelLayout(Side.Alpha, Side.Alpha));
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
            Assert.Throws<ArgumentOutOfRangeException>(() => game.EmitterOf(Game.FirstId, PartSlot.Frame));
            Assert.Throws<ArgumentOutOfRangeException>(() => Game.SideOf(-1));
            Assert.Throws<InvalidOperationException>(() => game.Start());
            Assert.Throws<ArgumentNullException>(() => new DuelWin(Side.Alpha, null, Side.Bravo, new Health(1)));
            Assert.Throws<ArgumentException>(() => new DuelWin(Side.Alpha, new Health(1), Side.Alpha, new Health(1)));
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
                    new Vector2(((i / 16) % 3) - 1, 1 - ((i / 24) % 3)), i % 40 == 0, i % 40 == 6, i % 3 == 0, i % 50 < 2, i % 90 < 2);
                var second = new InputFrame(
                    new Vector2(1 - ((i / 20) % 3), ((i / 12) % 3) - 1), i % 33 == 0, i % 33 == 4, i % 4 == 1, i % 45 < 2, i % 70 < 2);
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

        private static void Run(Game game, InputFrame first, InputFrame second, float seconds)
        {
            var steps = (int)(seconds / _step);
            for (var i = 0; i < steps && game.State == GameModeState.Playing; i++)
            {
                game.Step(first, second, _step);
            }
        }

        private static Game Started(Spec spec = null, StageSpec stage = null)
        {
            var game = Make(spec, stage);
            game.Start();
            return game;
        }

        private static Game Make(Spec spec = null, StageSpec stage = null)
        {
            return new Game(TestContent(spec, stage ?? TestStage()), RobotCatalog.BastionId, RobotCatalog.SwiftId, _stageId);
        }

        private static Content TestContent(Spec spec, StageSpec stage)
        {
            return new Content(spec ?? Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { stage });
        }

        // 10 離して向かい合わせる。
        private static StageSpec TestStage(params StageBox[] obstacles)
        {
            return new StageSpec(_stageId, null, 20f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f) }, obstacles);
        }
    }
}
