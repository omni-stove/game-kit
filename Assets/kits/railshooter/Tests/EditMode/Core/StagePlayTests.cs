using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // 出現表・輪・ボス・スコアのあるステージを Game で遊ぶ。
    public sealed class StagePlayTests
    {
        private const float _step = 1f / 60f;

        private static readonly InputFrame _shot = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);

        private static readonly Vector3[] _longPoints = { Vector3.Zero, new Vector3(0f, 0f, 1000f) };
        private static readonly float[] _longSpeeds = { 10f };

        [Test]
        public void AnEnemyPlacedAt100AppearsInTheStepThatReaches100()
        {
            var game = LongGame(Spec.Default, Turret("rock"), new SpawnSpec(100f, "rock", 60f));
            var spawned = new List<Enemy>();
            game.EnemySpawned += spawned.Add;

            // 道筋を 1 s に 10 進むので、9 歩目で 90、10 歩目で 100 に着く。
            for (var i = 0; i < 9; i++)
            {
                game.Step(InputFrame.None, 1f);
            }

            Assert.That(game.Runner.Distance, Is.EqualTo(90f));
            Assert.That(spawned, Is.Empty);

            game.Step(InputFrame.None, 1f);

            Assert.That(game.Runner.Distance, Is.EqualTo(100f));
            Assert.That(spawned, Has.Count.EqualTo(1));
            Assert.That(spawned[0].Kind.Id, Is.EqualTo("rock"));
            Assert.That(game.Enemies, Is.EqualTo(spawned));
            Assert.That(game.Targets, Has.Member(spawned[0].Target));
            RailPathTests.AssertNear(spawned[0].Position, new Vector3(0f, 0f, 160f), 1e-3f);
        }

        [Test]
        public void SpawnsAtTheSameDistanceAppearInTheirWrittenOrder()
        {
            var game = LongGame(
                Spec.Default,
                new[] { Turret("a"), Turret("b") },
                new SpawnSpec(20f, "b", 60f, new Vector2(2f, 0f)),
                new SpawnSpec(10f, "a", 60f),
                new SpawnSpec(20f, "a", 60f, new Vector2(-2f, 0f)));
            var ids = new List<string>();
            game.EnemySpawned += e => ids.Add(e.Kind.Id + "@" + (int)e.Spawn.At);

            game.Step(InputFrame.None, 1f);
            Assert.That(ids, Is.EqualTo(new List<string> { "a@10" }));

            game.Step(InputFrame.None, 1f);
            Assert.That(ids, Is.EqualTo(new List<string> { "a@10", "b@20", "a@20" }));
        }

        [Test]
        public void TheSpawnOrderAndTheStepOfEachSpawnStayFixed()
        {
            var game = LongGame(
                Spec.Default,
                new[] { Turret("a"), Turret("b"), Turret("c") },
                new SpawnSpec(30f, "c", 60f),
                new SpawnSpec(5f, "a", 60f, new Vector2(-2f, 0f)),
                new SpawnSpec(12.5f, "a", 60f),
                new SpawnSpec(5f, "b", 60f, new Vector2(2f, 0f)));
            var seen = new List<string>();
            var step = 0;
            game.EnemySpawned += e => seen.Add(e.Kind.Id + "@" + step);

            // 1 歩で 5 進むので、5 は 1 歩目、12.5 は 3 歩目 (15)、30 は 6 歩目に着く。
            for (step = 1; step <= 7; step++)
            {
                game.Step(InputFrame.None, 0.5f);
            }

            Assert.That(seen, Is.EqualTo(new List<string> { "a@1", "b@1", "a@3", "c@6" }));
        }

        [Test]
        public void RingsArePassedInTheOrderOfTheirDistance()
        {
            var rings = new[] { new RingSpec(25f), new RingSpec(5f), new RingSpec(15f, new Vector2(5f, 0f)) };
            var game = LongGame(new Spec(health: 10, ringHeal: 3, ringRadius: 3f), Array.Empty<EnemyKind>(), rings);
            var passed = new List<float>();
            game.RingPassed += (ring, _) => passed.Add(ring.At);
            game.Ship.Health.TakeDamage(9);

            for (var i = 0; i < 3; i++)
            {
                game.Step(InputFrame.None, 1f);
            }

            Assert.That(passed, Is.EqualTo(new List<float> { 5f, 25f }), "the ring off to the side is missed for good");
            Assert.That(game.Ship.Health.Current, Is.EqualTo(7));
        }

        [Test]
        public void AFormationEnemyFliesAlongThePathAtItsSpeed()
        {
            var kind = new EnemyKind("wing", EnemyMotion.Formation, speed: 5f);
            var game = LongGame(Spec.Default, kind, new SpawnSpec(0f, "wing", 60f, new Vector2(1f, 2f)));

            game.Step(InputFrame.None, 1f);
            var enemy = game.Enemies[0];
            RailPathTests.AssertNear(enemy.Position, new Vector3(1f, 2f, 60f), 1e-3f);

            game.Step(InputFrame.None, 1f);

            Assert.That(enemy.Distance, Is.EqualTo(65f));
            RailPathTests.AssertNear(enemy.Position, new Vector3(1f, 2f, 65f), 1e-3f);
        }

        [Test]
        public void ACrossingEnemyMovesSidewaysTowardTheOtherSide()
        {
            var kind = new EnemyKind("cross", EnemyMotion.Cross, speed: 4f);
            var game = LongGame(Spec.Default, kind, new SpawnSpec(0f, "cross", 60f, new Vector2(-10f, 0f)), new SpawnSpec(0f, "cross", 60f, new Vector2(10f, 0f)));

            game.Step(InputFrame.None, 1f);
            game.Step(InputFrame.None, 1f);

            RailPathTests.AssertNear(game.Enemies[0].Position, new Vector3(-6f, 0f, 60f), 1e-3f);
            RailPathTests.AssertNear(game.Enemies[1].Position, new Vector3(6f, 0f, 60f), 1e-3f);
        }

        [Test]
        public void ATurretStaysWhereItAppeared()
        {
            var game = LongGame(Spec.Default, Turret("rock"), new SpawnSpec(0f, "rock", 60f, new Vector2(3f, -4f)));

            game.Step(InputFrame.None, 1f);
            game.Step(InputFrame.None, 1f);

            RailPathTests.AssertNear(game.Enemies[0].Position, new Vector3(3f, -4f, 60f), 1e-3f);
        }

        [Test]
        public void AnEnemyLeavesOnceTheShipHasPassedIt()
        {
            var game = LongGame(Spec.Default, Turret("rock"), new SpawnSpec(0f, "rock", 15f));
            var left = new List<Enemy>();
            game.EnemyLeft += left.Add;

            // 1 歩目で自機は 10 に、敵は 15 に出る。2 歩目で自機は 20 に進み、敵は後ろになる。
            game.Step(InputFrame.None, 1f);
            Assert.That(left, Is.Empty);

            game.Step(InputFrame.None, 1f);

            Assert.That(left, Has.Count.EqualTo(1));
            Assert.That(game.Enemies, Is.Empty);
            Assert.That(game.Targets, Is.Empty);
            Assert.That(game.Score.Kills, Is.EqualTo(0), "an enemy that leaves is not shot down");
        }

        [Test]
        public void AnEnemyLeavesWhenItsSecondsRunOut()
        {
            var kind = new EnemyKind("wing", EnemyMotion.Formation, speed: 10f, seconds: 2f);
            var game = LongGame(Spec.Default, kind, new SpawnSpec(0f, "wing", 60f));
            var left = 0;
            game.EnemyLeft += _ => left++;

            game.Step(InputFrame.None, 1f);
            game.Step(InputFrame.None, 1f);
            Assert.That(left, Is.EqualTo(0));

            game.Step(InputFrame.None, 1f);
            Assert.That(left, Is.EqualTo(1));
        }

        [Test]
        public void AnEnemyGunShootsAtTheShipEveryInterval()
        {
            var kind = new EnemyKind("rock", EnemyMotion.Turret, gun: new Gun(interval: 0.5f, speed: 20f));
            var game = LongGame(Spec.Default, kind, new SpawnSpec(0f, "rock", 60f, new Vector2(5f, 0f)));
            var fired = new List<EnemyShot>();
            game.EnemyShotFired += fired.Add;

            game.Step(InputFrame.None, 0.25f);
            game.Step(InputFrame.None, 0.25f);
            Assert.That(fired, Is.Empty, "the gun waits its interval after the enemy appears");

            game.Step(InputFrame.None, 0.25f);

            Assert.That(fired, Has.Count.EqualTo(1));
            Assert.That(fired[0].Velocity.Length(), Is.EqualTo(20f).Within(1e-3f));
            RailPathTests.AssertNear(Vector3.Normalize(fired[0].Velocity), Vector3.Normalize(game.ShipPosition - game.Enemies[0].Position));

            game.Step(InputFrame.None, 0.25f);
            Assert.That(fired, Has.Count.EqualTo(1));
            game.Step(InputFrame.None, 0.25f);
            Assert.That(fired, Has.Count.EqualTo(2));
        }

        [Test]
        public void ShootingDownAnEnemyScoresItsPointsAndTheHitRate()
        {
            var kind = new EnemyKind("rock", EnemyMotion.Turret, health: 1, score: 100);
            var spec = new Spec(accuracyBonus: 1000);
            var game = LongGame(spec, kind, new SpawnSpec(0f, "rock", 30f));
            var destroyed = new List<Enemy>();
            game.EnemyDestroyed += destroyed.Add;

            game.Step(InputFrame.None, _step);
            game.Step(_shot, _step);
            for (var i = 0; i < 60 && destroyed.Count == 0; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(destroyed, Has.Count.EqualTo(1));
            Assert.That(game.Enemies, Is.Empty);
            Assert.That(game.Score.Kills, Is.EqualTo(1));
            Assert.That(game.Score.KillPoints, Is.EqualTo(100));
            Assert.That(game.Score.ShotsFired, Is.EqualTo(1));
            Assert.That(game.Score.ShotsHit, Is.EqualTo(1));
            Assert.That(game.Score.HitRate, Is.EqualTo(1f));
            Assert.That(game.Score.AccuracyPoints, Is.EqualTo(1000));
            Assert.That(game.Score.Total, Is.EqualTo(1100));
        }

        [Test]
        public void AMissHalvesTheHitRate()
        {
            var game = GameTests.NewGame(new Spec(accuracyBonus: 1000));
            game.AddTarget(new Vector3(5f, 0f, 20f), 1f, 1);

            game.Step(_shot, _step);
            for (var i = 0; i < 30; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            game.AddTarget(game.ShipPosition + new Vector3(0f, 0f, 20f), 1f, 1);
            game.Step(_shot, _step);
            for (var i = 0; i < 30; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.Score.ShotsFired, Is.EqualTo(2));
            Assert.That(game.Score.ShotsHit, Is.EqualTo(1));
            Assert.That(game.Score.HitRate, Is.EqualTo(0.5f));
            Assert.That(game.Score.AccuracyPoints, Is.EqualTo(500));
        }

        [Test]
        public void ShootingDownSeveralMarkedTargetsAtOnceAddsTheChainBonus()
        {
            var game = GameTests.NewGame(new Spec(lockOnDelay: 0f, chainBonus: 100));
            game.AddTarget(new Vector3(0f, 0f, 20f), 0.5f, 2);
            game.AddTarget(new Vector3(1f, 0f, 30f), 0.5f, 2);
            game.AddTarget(new Vector3(-1f, 0f, 40f), 0.5f, 2);
            var chains = new List<Chain>();
            game.ChainDestroyed += chains.Add;

            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);
            for (var i = 0; i < 180 && chains.Count == 0; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(game.Targets, Is.Empty);
            Assert.That(chains, Has.Count.EqualTo(1));
            Assert.That(chains[0].Kills, Is.EqualTo(3));
            Assert.That(chains[0].Bonus, Is.EqualTo(200), "100 for each kill after the first");
            Assert.That(game.Score.ChainPoints, Is.EqualTo(200));
            Assert.That(game.Score.Kills, Is.EqualTo(3));
        }

        [Test]
        public void ShootingDownOneMarkedTargetIsNoChain()
        {
            var game = GameTests.NewGame(new Spec(lockOnDelay: 0f));
            var target = game.AddTarget(new Vector3(0f, 0f, 30f), 0.5f, 3);
            var chains = 0;
            game.ChainDestroyed += _ => chains++;

            game.Step(_shot, _step);
            game.Step(InputFrame.None, _step);
            for (var i = 0; i < 180 && target.IsAlive; i++)
            {
                game.Step(InputFrame.None, _step);
            }

            Assert.That(target.IsAlive, Is.False);
            Assert.That(chains, Is.EqualTo(0));
            Assert.That(game.Score.ChainPoints, Is.EqualTo(0));
        }

        [Test]
        public void PassingThroughARingHealsTheSetAmount()
        {
            var game = LongGame(new Spec(health: 10, ringHeal: 3, ringRadius: 3f), Array.Empty<EnemyKind>(), new[] { new RingSpec(20f) });
            var passed = new List<int>();
            game.RingPassed += (_, healed) => passed.Add(healed);
            game.Ship.Health.TakeDamage(5);

            game.Step(InputFrame.None, 1f);
            Assert.That(passed, Is.Empty);

            game.Step(InputFrame.None, 1f);

            Assert.That(passed, Is.EqualTo(new List<int> { 3 }));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(8));
        }

        [Test]
        public void MissingARingHealsNothing()
        {
            var game = LongGame(new Spec(ringRadius: 3f), Array.Empty<EnemyKind>(), new[] { new RingSpec(20f, new Vector2(5f, 0f)) });
            var passed = 0;
            game.RingPassed += (_, __) => passed++;
            game.Ship.Health.TakeDamage(5);

            game.Step(InputFrame.None, 1f);
            game.Step(InputFrame.None, 1f);

            Assert.That(passed, Is.EqualTo(0));
            Assert.That(game.Ship.Health.Current, Is.EqualTo(Spec.Default.Health - 5));
        }

        [Test]
        public void TheBossAppearsAtTheEndOfThePathAndTheFlightStops()
        {
            var game = BossGame(orbitSpeed: 0f);
            var appeared = new List<Boss>();
            game.BossAppeared += appeared.Add;

            ReachTheBoss(game);

            Assert.That(appeared, Has.Count.EqualTo(1));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None), "reaching the end does not win while the boss stands");
            RailPathTests.AssertNear(game.Boss.Center, new Vector3(0f, 0f, 50f), 1e-3f);
            Assert.That(game.Targets, Is.EquivalentTo(new[] { game.Boss.Parts[0].Target, game.Boss.Parts[1].Target }));

            var distance = game.Runner.Distance;
            for (var i = 0; i < 30; i++)
            {
                game.Step(InputFrame.None, 0.1f);
            }

            Assert.That(game.Runner.Distance, Is.EqualTo(distance), "the ship no longer moves forward");
            Assert.That(appeared, Has.Count.EqualTo(1));
        }

        [Test]
        public void TheShipCirclesTheBossFacingIt()
        {
            const float distance = 30f;
            var game = BossGame(orbitSpeed: distance * MathF.PI / 2f);
            ReachTheBoss(game);
            var start = game.Pose.Position;

            // 円の上を 1 s に 1/4 周回る。
            game.Step(InputFrame.None, 1f);

            var pose = game.Pose;
            Assert.That(Vector3.Distance(pose.Position, game.Boss.Center), Is.EqualTo(distance).Within(1e-3f));
            Assert.That(Vector3.Distance(pose.Position, start), Is.EqualTo(distance * MathF.Sqrt(2f)).Within(1e-2f));
            RailPathTests.AssertNear(pose.Forward, Vector3.Normalize(game.Boss.Center - pose.Position));
            Assert.That(pose.Position.Y, Is.EqualTo(start.Y).Within(1e-3f), "the circle stays level with the end of the path");
        }

        [Test]
        public void ABossWithTwoPartsFallsOnlyWhenTheSecondIsBroken()
        {
            var game = BossGame(orbitSpeed: 0f);
            var broken = new List<string>();
            var decided = new List<Outcome>();
            game.BossPartDestroyed += part => broken.Add(part.Kind.Id);
            game.Decided += decided.Add;
            ReachTheBoss(game);

            ShootUntil(game, () => broken.Count == 1);

            Assert.That(broken, Is.EqualTo(new List<string> { "front" }), "the nearer part on the line is hit first");
            Assert.That(game.Boss.PartsLeft, Is.EqualTo(1));
            Assert.That(game.Boss.IsDestroyed, Is.False);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(decided, Is.Empty);

            ShootUntil(game, () => broken.Count == 2);

            Assert.That(broken, Is.EqualTo(new List<string> { "front", "back" }));
            Assert.That(game.Boss.IsDestroyed, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(decided, Is.EqualTo(new List<Outcome> { Outcome.Won }));
            Assert.That(game.Score.KillPoints, Is.EqualTo(300 + 700));
        }

        [Test]
        public void LosingAllHealthDuringTheBossLosesTheGame()
        {
            var game = BossGame(orbitSpeed: 0f, health: 1);
            var decided = new List<Outcome>();
            game.Decided += decided.Add;
            ReachTheBoss(game);

            game.FireEnemyShot(game.ShipPosition + new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -30f), 0.3f, 1, 5f);
            game.Step(InputFrame.None, _step);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(decided, Is.EqualTo(new List<Outcome> { Outcome.Lost }));
        }

        [Test]
        public void TheGameEventsBecomeLogLines()
        {
            var game = BossGame(orbitSpeed: 0f);
            var lines = new List<string>();
            Log.Follow(game, lines.Add);

            ReachTheBoss(game);
            ShootUntil(game, () => game.Boss.PartsLeft == 1);
            ShootUntil(game, () => game.IsOver);

            Assert.That(lines[0], Is.EqualTo("[RailShooter] boss 'gate' appeared"));
            Assert.That(lines[1], Is.EqualTo("[RailShooter] boss 'gate' lost part 'front'; 1 part left"));
            Assert.That(lines[2], Is.EqualTo("[RailShooter] boss 'gate' lost part 'back'; 0 parts left"));
            Assert.That(lines[3], Does.StartWith("[RailShooter] Won in ").And.Contain("with 2000 points"));
            Assert.That(lines, Has.Count.EqualTo(4));
        }

        [Test]
        public void AStageThatNamesAMissingEnemyIsRefused()
        {
            var path = new RailPath("long", _longPoints, _longSpeeds);
            var stage = new StageSpec("run", "long", new[] { new SpawnSpec(10f, "ghost") }, Array.Empty<RingSpec>(), null);
            var other = new StageSpec("run", "elsewhere", Array.Empty<SpawnSpec>(), Array.Empty<RingSpec>(), null);
            var catalog = new EnemyCatalog(Array.Empty<EnemyKind>(), Array.Empty<BossKind>());

            Assert.That(Assert.Throws<ArgumentException>(() => new Game(Spec.Default, path, stage, catalog)).Message, Does.Contain("'ghost'"));
            Assert.Throws<ArgumentException>(() => new Game(Spec.Default, path, other, catalog));
        }

        private static EnemyKind Turret(string id)
        {
            return new EnemyKind(id, EnemyMotion.Turret, seconds: 1000f);
        }

        private static Game LongGame(Spec spec, EnemyKind kind, params SpawnSpec[] spawns)
        {
            return LongGame(spec, new[] { kind }, spawns);
        }

        private static Game LongGame(Spec spec, EnemyKind[] kinds, params SpawnSpec[] spawns)
        {
            var stage = new StageSpec("run", "long", spawns, Array.Empty<RingSpec>(), null);
            return new Game(spec, new RailPath("long", _longPoints, _longSpeeds), stage, new EnemyCatalog(kinds, Array.Empty<BossKind>()));
        }

        private static Game LongGame(Spec spec, EnemyKind[] kinds, RingSpec[] rings)
        {
            var stage = new StageSpec("run", "long", Array.Empty<SpawnSpec>(), rings, null);
            return new Game(spec, new RailPath("long", _longPoints, _longSpeeds), stage, new EnemyCatalog(kinds, Array.Empty<BossKind>()));
        }

        // 道筋の終わりは (0, 0, 20) で、ボスの中心はその 30 先の (0, 0, 50)。部位は自機の撃つ線の上に前後に並ぶ。
        private static Game BossGame(float orbitSpeed, int health = Spec.DefaultHealth)
        {
            var boss = new BossKind(
                "gate",
                new[]
                {
                    new BossPartKind("front", Vector3.Zero, radius: 1f, health: 1, score: 300),
                    new BossPartKind("back", new Vector3(0f, 0f, 5f), radius: 1f, health: 1, score: 700),
                },
                distance: 30f,
                orbitSpeed: orbitSpeed);
            var path = RailPathTests.Straight(20f, 10f, 10f);
            var stage = new StageSpec("run", path.Id, Array.Empty<SpawnSpec>(), Array.Empty<RingSpec>(), "gate");
            return new Game(new Spec(health: health, accuracyBonus: 1000), path, stage, new EnemyCatalog(Array.Empty<EnemyKind>(), new[] { boss }));
        }

        private static void ReachTheBoss(Game game)
        {
            for (var i = 0; i < 100 && !game.IsBossFight; i++)
            {
                game.Step(InputFrame.None, 0.1f);
            }

            Assert.That(game.IsBossFight, Is.True);
        }

        private static void ShootUntil(Game game, Func<bool> done)
        {
            for (var attempt = 0; attempt < 10 && !done(); attempt++)
            {
                game.Step(_shot, _step);
                for (var i = 0; i < 60 && !done(); i++)
                {
                    game.Step(InputFrame.None, _step);
                }
            }

            Assert.That(done(), Is.True);
        }
    }
}
