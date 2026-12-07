using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using static Shmup.Core.Tests.TestContent;

namespace Shmup.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shmup.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GameTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Vector2 _start = Spec.DefaultPlayerStart;

        [Test]
        public void ThePlayerMovesAtTheMoveSpeed()
        {
            var game = Empty();

            Run(game, Move(1f, 0f), 30);

            Assert.That(game.Player.Position.X, Is.EqualTo(_start.X + (Spec.DefaultMoveSpeed / 2f)).Within(_tolerance));
            Assert.That(game.Player.Position.Y, Is.EqualTo(_start.Y).Within(_tolerance));
            Assert.That(game.Player.Focused, Is.False);
        }

        [Test]
        public void HoldingFocusSlowsThePlayerOnlyWhileHeld()
        {
            var game = Empty();

            Run(game, Move(1f, 0f, true), 30);

            Assert.That(game.Player.Position.X, Is.EqualTo(_start.X + (Spec.DefaultFocusSpeed / 2f)).Within(_tolerance));
            Assert.That(game.Player.Focused, Is.True, "the view shows the hitbox while focused");

            game.Step(Move(1f, 0f));

            Assert.That(game.Player.Focused, Is.False);
        }

        [Test]
        public void ADiagonalMovesAsFastAsAStraightLine()
        {
            var game = Empty();

            Run(game, Move(1f, 1f), 30);

            var side = Spec.DefaultMoveSpeed / 2f * MathF.Sqrt(0.5f);
            Assert.That(game.Player.Position.X, Is.EqualTo(_start.X + side).Within(_tolerance));
            Assert.That(game.Player.Position.Y, Is.EqualTo(_start.Y + side).Within(_tolerance));
        }

        [Test]
        public void ThePlayerStaysInsideTheField()
        {
            var game = Empty();

            Run(game, Move(-1f, -1f), 120);

            Assert.That(game.Player.Position, Is.EqualTo(new Vector2(Spec.DefaultPlayerEdge, Spec.DefaultPlayerEdge)));

            Run(game, Move(1f, 1f), 300);

            Assert.That(game.Player.Position, Is.EqualTo(new Vector2(Spec.DefaultFieldWidth - Spec.DefaultPlayerEdge, Spec.DefaultFieldHeight - Spec.DefaultPlayerEdge)));
        }

        [Test]
        public void TheWideShotFansOutAndRepeatsAtItsInterval()
        {
            var game = Empty();

            game.Step(Shoot(false));

            Assert.That(game.Shots.Count, Is.EqualTo(3));
            Assert.That(game.FocusShots.Count, Is.Zero);
            Assert.That(game.Shots.HeadingDegreesOf(0), Is.EqualTo(78f).Within(_tolerance));
            Assert.That(game.Shots.HeadingDegreesOf(1), Is.EqualTo(90f).Within(_tolerance));
            Assert.That(game.Shots.HeadingDegreesOf(2), Is.EqualTo(102f).Within(_tolerance));
            Assert.That(game.Shots.VisualIdOf(0), Is.EqualTo("shot.wide"));

            // 間隔 0.1 秒は 6 刻み。7 刻み目に次を撃つ。
            Run(game, Shoot(false), 5);
            Assert.That(game.Shots.Count, Is.EqualTo(3));

            game.Step(Shoot(false));
            Assert.That(game.Shots.Count, Is.EqualTo(6));
        }

        [Test]
        public void TheFocusedShotChangesShapeAndGoesStraightUp()
        {
            var game = Empty();

            game.Step(Shoot(true));

            Assert.That(game.Shots.Count, Is.Zero);
            Assert.That(game.FocusShots.Count, Is.EqualTo(2));
            Assert.That(game.FocusShots.PositionOf(0).X, Is.EqualTo(_start.X - 6f).Within(_tolerance));
            Assert.That(game.FocusShots.PositionOf(1).X, Is.EqualTo(_start.X + 6f).Within(_tolerance));
            Assert.That(game.FocusShots.PositionOf(0).Y, Is.EqualTo(_start.Y + 12f).Within(_tolerance), "720 per second is 12 per step");
            Assert.That(game.FocusShots.VisualIdOf(0), Is.EqualTo("shot.focused"));
        }

        [Test]
        public void NotHoldingShotFiresNothing()
        {
            var game = Empty();

            Run(game, InputFrame.None, 10);

            Assert.That(game.Shots.Count + game.FocusShots.Count, Is.Zero);
        }

        [Test]
        public void ABombClearsTheEnemyBulletsAndMakesThePlayerInvincibleForAWhile()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000, patternId: RingId, rest: 10f)), new Vector2(192f, 300f));
            var lines = Lines(game);
            var bombs = 0;
            game.Bombed += _ => bombs++;
            game.Step(InputFrame.None);
            Assert.That(game.EnemyBullets.Count, Is.EqualTo(8));

            game.Step(Bomb);

            Assert.That(game.EnemyBullets.Count, Is.Zero);
            Assert.That(game.Player.Bombs, Is.EqualTo(Spec.DefaultBombs - 1));
            Assert.That(game.Player.IsBombing, Is.True);
            Assert.That(game.Player.IsInvincible, Is.True);
            Assert.That(game.Player.HitInvulnerability.IsActive, Is.False, "a bomb is not a hit");
            Assert.That(lines[lines.Count - 1], Is.EqualTo("[Shmup] bomb; 2 bombs left"));
            Assert.That(bombs, Is.EqualTo(1));

            game.Step(Bomb);
            Assert.That(game.Player.Bombs, Is.EqualTo(Spec.DefaultBombs - 1), "a second bomb waits for the first to end");

            Run(game, InputFrame.None, 130);
            Assert.That(game.Player.IsBombing, Is.False);
            Assert.That(game.Player.IsInvincible, Is.False);

            game.Step(Bomb);
            Assert.That(game.Player.Bombs, Is.EqualTo(Spec.DefaultBombs - 2));
            Assert.That(bombs, Is.EqualTo(2));
        }

        [Test]
        public void WithoutBombsTheButtonDoesNothing()
        {
            var game = Empty(new Spec(bombs: 0));
            var lines = Lines(game);

            game.Step(Bomb);

            Assert.That(game.Player.IsBombing, Is.False);
            Assert.That(lines, Is.Empty);
        }

        [Test]
        public void TouchingAnEnemyCostsALifeAndGivesAWhileOfInvincibility()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000)), _start);
            var lines = Lines(game);
            var hits = 0;
            game.PlayerHit += _ => hits++;

            game.Step(InputFrame.None);

            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives - 1));
            Assert.That(game.Player.IsInvincible, Is.True);
            Assert.That(lines[lines.Count - 1], Is.EqualTo("[Shmup] hit; 2 lives left"));
            Assert.That(hits, Is.EqualTo(1));

            Run(game, InputFrame.None, 60);
            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives - 1), "no second hit while invincible");
        }

        [Test]
        public void ThePlayerBlinksAfterAHitButNotWhileBombing()
        {
            var game = Empty();
            game.Step(Bomb);
            var hidden = 0;
            while (game.Player.IsBombing)
            {
                hidden += game.Player.IsShown ? 0 : 1;
                game.Step(InputFrame.None);
            }

            Assert.That(hidden, Is.Zero, "a bomb without a hit does not blink");

            var hit = BossOnly(Kind(BossId, new PhaseSpec(health: 1000)), _start);
            hit.Step(InputFrame.None);
            Assert.That(hit.Player.HitInvulnerability.IsActive, Is.True);
            var shown = 0;
            hidden = 0;

            // ボスに重なったまま無敵が切れると次の被弾になるので、切れる前の刻みまでを数える。
            for (var i = 0; i < (Spec.DefaultHitInvincibleSeconds * Spec.DefaultStepsPerSecond) - 2; i++)
            {
                if (hit.Player.IsShown)
                {
                    shown++;
                }
                else
                {
                    hidden++;
                }

                hit.Step(InputFrame.None);
            }

            Assert.That(hidden, Is.GreaterThan(0), "the player blinks after a hit");
            Assert.That(shown, Is.GreaterThan(0));
            Assert.That(hit.Player.Lives, Is.EqualTo(Spec.DefaultLives - 1));
        }

        [Test]
        public void LosingTheLastLifeLosesTheStage()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000)), _start);
            var lines = Lines(game);
            var ended = new List<Outcome>();
            game.Ended += ended.Add;

            var steps = RunUntilOver(game, InputFrame.None, 1000);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Player.Lives, Is.Zero);
            Assert.That(ended, Has.Count.EqualTo(1));
            Assert.That(ended[0], Is.EqualTo(Outcome.Lost));
            Assert.That(lines.FindAll(line => line.StartsWith("[Shmup] hit; ", StringComparison.Ordinal)), Has.Count.EqualTo(Spec.DefaultLives));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Shmup] Lost in "));

            game.Step(InputFrame.None);
            Assert.That(game.Steps, Is.EqualTo(steps), "a finished stage does not move on");
        }

        [Test]
        public void TheEventsBecomeLogLinesInOrder()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000)), _start, new Spec(lives: 1));
            var lines = Lines(game);

            game.Step(InputFrame.None);

            Assert.That(lines, Has.Count.EqualTo(3));
            Assert.That(lines[0], Is.EqualTo("[Shmup] boss 'boss' appeared"));
            Assert.That(lines[1], Is.EqualTo("[Shmup] hit; 0 lives left"));
            Assert.That(lines[2], Is.EqualTo("[Shmup] Lost in 0.02s with 0 points"));
        }

        [Test]
        public void AHitGivesBackTheBombsAndStartsAgainFromTheStart()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000)), _start);
            game.Step(Bomb);
            Assert.That(game.Player.Bombs, Is.EqualTo(Spec.DefaultBombs - 1));
            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives), "the bomb keeps the player safe from the boss on top of it");

            // ボムの無敵が切れると、重なったままのボスに当たる。
            Run(game, InputFrame.None, 150);

            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives - 1));
            Assert.That(game.Player.Position, Is.EqualTo(_start));
            Assert.That(game.Player.Bombs, Is.EqualTo(Spec.DefaultBombs));
        }

        [Test]
        public void ABulletPassingCloseIsAGrazeAndScores()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000, patternId: DownId, rest: 10f)), new Vector2(_start.X + 10f, 200f));

            Run(game, InputFrame.None, 100);

            Assert.That(game.Grazes, Is.EqualTo(1));
            Assert.That(game.Score, Is.EqualTo(Spec.DefaultGrazeScore));
            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives));
        }

        [Test]
        public void AnInvinciblePlayerNeitherGrazesNorGetsHit()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000, patternId: DownId, rest: 0f)), _start + new Vector2(0f, 100f));
            game.Player.AlwaysInvincible = true;

            Run(game, InputFrame.None, 300);

            Assert.That(game.Grazes, Is.Zero);
            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives));
        }

        [Test]
        public void AnEnemyAppearsOnTimeFollowsItsPathAndLeavesAtTheEnd()
        {
            var grunt = Kind(GruntId, new PhaseSpec(health: 1000));
            var idle = Kind(BossId, new PhaseSpec());
            var path = new[] { new Vector2(100f, 400f), new Vector2(100f, 340f), new Vector2(100f, 280f) };
            var game = new Game(Make(new[] { Spawn(0.5f, GruntId, path) }, Spawn(Never, BossId, new Vector2(192f, 400f)), new[] { grunt, idle }));
            var appeared = new List<Enemy>();
            game.EnemyAppeared += appeared.Add;

            Run(game, InputFrame.None, 29);
            Assert.That(game.Enemies, Is.Empty);

            game.Step(InputFrame.None);
            Assert.That(game.Enemies, Has.Count.EqualTo(1));
            Assert.That(appeared, Has.Count.EqualTo(1));
            Assert.That(game.Enemies[0].Spec.Id, Is.EqualTo(GruntId));
            Assert.That(game.Enemies[0].IsBoss, Is.False);
            Assert.That(game.Enemies[0].Position.X, Is.EqualTo(100f).Within(_tolerance));
            Assert.That(game.Enemies[0].Position.Y, Is.EqualTo(399f).Within(_tolerance), "it moves one step's worth on the step it appears");

            // 60 毎秒で 101 刻み進むと、曲がり角 (340) を 1 刻み過ぎた次の線の上にいる。
            Run(game, InputFrame.None, 100);
            Assert.That(game.Enemies[0].Position.X, Is.EqualTo(100f).Within(_tolerance));
            Assert.That(game.Enemies[0].Position.Y, Is.EqualTo(299f).Within(_tolerance));

            Run(game, InputFrame.None, 30);
            Assert.That(game.Enemies, Is.Empty, "it leaves at the end of its path");
            Assert.That(game.Score, Is.Zero, "an enemy that leaves gives no points");
        }

        [Test]
        public void EnemiesWrittenOutOfOrderAppearInTimeOrderAndSameTimesTogether()
        {
            var grunt = Kind(GruntId, new PhaseSpec(health: 1000));
            var idle = Kind(BossId, new PhaseSpec());
            var path = new[] { new Vector2(100f, 400f), new Vector2(100f, 100f) };
            var late = new[] { new Vector2(200f, 400f), new Vector2(200f, 100f) };
            var game = new Game(Make(
                new[] { Spawn(1f, GruntId, late), Spawn(0.5f, GruntId, path), Spawn(0.5f, GruntId, path) },
                Spawn(Never, BossId, new Vector2(192f, 400f)),
                new[] { grunt, idle }));

            Run(game, InputFrame.None, 30);
            Assert.That(game.Enemies, Has.Count.EqualTo(2), "both enemies due at half a second come out on the same step");
            Assert.That(game.Enemies[0].Index, Is.EqualTo(0));
            Assert.That(game.Enemies[1].Index, Is.EqualTo(1));

            Run(game, InputFrame.None, 30);
            Assert.That(game.Enemies, Has.Count.EqualTo(3));
            Assert.That(game.Enemies[2].Position.X, Is.EqualTo(200f).Within(_tolerance), "the one written first comes last");
        }

        [Test]
        public void ShootingAnEnemyDownScoresItsPoints()
        {
            var grunt = new EnemySpec(GruntId, new[] { new PhaseSpec(health: 3) }, radius: 10f, speed: 60f, score: 250);
            var idle = Kind(BossId, new PhaseSpec());
            var path = new[] { new Vector2(_start.X, 200f), new Vector2(_start.X, 260f) };
            var game = new Game(Make(new[] { Spawn(0f, GruntId, path) }, Spawn(Never, BossId, new Vector2(192f, 400f)), new[] { grunt, idle }));
            var lines = Lines(game);
            var killed = new List<Enemy>();
            game.EnemyKilled += killed.Add;

            Run(game, Shoot(false), 50);

            Assert.That(game.Enemies, Is.Empty);
            Assert.That(killed, Has.Count.EqualTo(1));
            Assert.That(game.Score, Is.EqualTo(250));
            Assert.That(lines, Has.Member("[Shmup] 'grunt' killed for 250 points"));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None), "only the boss ends the stage");
        }

        [Test]
        public void AnEnemyFiresItsPatternAgainAfterItsRest()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1000, patternId: RingId, rest: 0.5f)), new Vector2(192f, 300f));

            Run(game, InputFrame.None, 30);
            Assert.That(game.EnemyBullets.Count, Is.EqualTo(8));

            // 撃ち終えた 1 刻み目から 0.5 秒 (30 刻み) 休み、31 刻み目に撃ち直す。
            game.Step(InputFrame.None);
            Assert.That(game.EnemyBullets.Count, Is.EqualTo(16));
        }

        [Test]
        public void BreakingAPhaseMovesTheBossToTheNextAndClearsTheBullets()
        {
            var boss = Kind(BossId, new PhaseSpec(health: 2, patternId: RingId, rest: 10f), new PhaseSpec(health: 1000));
            var game = BossOnly(boss, new Vector2(_start.X, 200f));
            var lines = Lines(game);
            var changed = new List<Enemy>();
            game.PhaseChanged += changed.Add;

            Run(game, Shoot(true), 30);

            Assert.That(game.Boss, Is.Not.Null);
            Assert.That(game.Boss.Phase, Is.EqualTo(1));
            Assert.That(game.Boss.IsLastPhase, Is.True);
            Assert.That(game.Boss.Health.Max, Is.EqualTo(1000), "each phase starts from its own full health");
            Assert.That(game.Boss.Health.IsDead, Is.False);
            Assert.That(changed, Has.Count.EqualTo(1));
            Assert.That(lines, Has.Member("[Shmup] 'boss' phase 2/2 after the last one was broken"));
            Assert.That(game.EnemyBullets.Count, Is.Zero);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
        }

        [Test]
        public void ThePhaseChangeCanKeepTheBullets()
        {
            var boss = Kind(BossId, new PhaseSpec(health: 2, patternId: RingId, rest: 10f), new PhaseSpec(health: 1000));
            var game = BossOnly(boss, new Vector2(_start.X, 200f), new Spec(phaseClearsBullets: false));

            Run(game, Shoot(true), 30);

            Assert.That(game.Boss.Phase, Is.EqualTo(1));
            Assert.That(game.EnemyBullets.Count, Is.EqualTo(8));
        }

        [Test]
        public void APhaseThatRunsOutOfTimeMovesOnAndTheLastOneLetsTheBossEscape()
        {
            var boss = Kind(BossId, new PhaseSpec(health: 100, seconds: 0.5f), new PhaseSpec(health: 100, seconds: 0.5f));
            var game = BossOnly(boss, new Vector2(192f, 400f));
            var lines = Lines(game);

            Run(game, InputFrame.None, 45);

            Assert.That(game.Boss.Phase, Is.EqualTo(1));
            Assert.That(lines, Has.Member("[Shmup] 'boss' phase 2/2 after the time ran out"));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));

            Run(game, InputFrame.None, 30);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Player.Lives, Is.EqualTo(Spec.DefaultLives));
            Assert.That(game.Enemies, Is.Empty);
            Assert.That(lines[lines.Count - 2], Is.EqualTo("[Shmup] boss 'boss' escaped when its last phase ran out of time"));
            Assert.That(lines[lines.Count - 1], Is.EqualTo("[Shmup] Lost in 1.00s with 0 points"));
        }

        [Test]
        public void ShootingTheBossDownWinsTheStage()
        {
            var game = BossOnly(Kind(BossId, new PhaseSpec(health: 1)), new Vector2(_start.X, 200f));
            var lines = Lines(game);
            var ended = new List<Outcome>();
            game.Ended += ended.Add;

            var steps = RunUntilOver(game, Shoot(true), 120);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(ended, Has.Count.EqualTo(1));
            Assert.That(game.Score, Is.EqualTo(100));
            Assert.That(lines[lines.Count - 2], Is.EqualTo("[Shmup] 'boss' killed for 100 points"));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Shmup] Won in ").And.EndWith("s with 100 points"));
            Assert.That(steps, Is.LessThan(120));
        }

        [Test]
        public void TheBossComesOnlyAfterTheWayIsClear()
        {
            var grunt = Kind(GruntId, new PhaseSpec(health: 1000));
            var boss = Kind(BossId, new PhaseSpec(health: 1000));
            var path = new[] { new Vector2(100f, 400f), new Vector2(100f, 340f) };
            var game = new Game(Make(new[] { Spawn(0f, GruntId, path) }, Spawn(0.5f, BossId, new Vector2(300f, 400f)), new[] { grunt, boss }));
            var lines = Lines(game);

            Run(game, InputFrame.None, 80);
            Assert.That(game.Boss, Is.Null, "the grunt leaves after a second, and the boss waits half a second more");

            Run(game, InputFrame.None, 20);
            Assert.That(game.Boss, Is.Not.Null);
            Assert.That(game.Boss.IsBoss, Is.True);
            Assert.That(game.Enemies, Has.Member(game.Boss));
            Assert.That(lines, Has.Member("[Shmup] boss 'boss' appeared"));
        }

        [Test]
        public void ContentIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Game(null));
        }

        private static List<string> Lines(Game game)
        {
            var lines = new List<string>();
            game.Logged += lines.Add;
            return lines;
        }

        private static int RunUntilOver(Game game, InputFrame input, int maxSteps)
        {
            while (!game.IsOver && game.Steps < maxSteps)
            {
                game.Step(input);
            }

            return game.Steps;
        }
    }
}
