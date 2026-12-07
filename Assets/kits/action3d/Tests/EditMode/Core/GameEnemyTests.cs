using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class GameEnemyTests
    {
        private static readonly Vector3 _enemyAt = new Vector3(0f, 0f, 5f);
        private static readonly int[] _oneLifeLost = { 1 };
        private static readonly string[] _stompedEnemy = { "a.enemy" };
        private static readonly string[] _hurtByDummy = { "dummy:1" };
        private static readonly string[] _fellAtFlag = { "a/a.flag" };

        // 扉 0 から入るステージ a の (0, 0, 5) に、kind の動かない敵を 1 体置く。
        private static Game InStageWith(string kind, List<string> lines = null)
        {
            var content = TestWorld.With(
                null,
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { TestWorld.Star("a.1", 20f, 20f) }, enemies: new[] { new PlacedEnemySpec("a.enemy", kind, _enemyAt) }));
            var game = new Game(content, log: lines == null ? null : (System.Action<string>)lines.Add);
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            Assert.That(game.Current.Id, Is.EqualTo("a"));
            return game;
        }

        [Test]
        public void StompingAnEnemyFromAboveDefeatsItAndBouncesThePlayer()
        {
            var lines = new List<string>();
            var game = InStageWith(TestWorld.DummyId, lines);
            var stomped = new List<string>();
            game.EnemyStomped += enemy => stomped.Add(enemy.Id);
            var enemy = game.Enemies[0];

            // 敵の頭 (高さ 1) より上に置いて落とす。
            game.Player.Place(new Vector3(0f, 3f, 5f));
            TestWorld.Until(game, g => stomped.Count > 0, InputFrame.None, 120);

            Assert.That(enemy.Defeated, Is.True);
            Assert.That(enemy.Active, Is.False);
            Assert.That(stomped, Is.EqualTo(_stompedEnemy));
            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.MaxHealth));
            Assert.That(game.Player.VerticalSpeed, Is.EqualTo(Spec.Default.StompBounceSpeed).Within(1e-4f));
            Assert.That(lines, Does.Contain("[Action3D] stomped 'a.enemy' (dummy) in stage 'a'"));

            // 倒れた敵には触れても何も起きない。
            TestWorld.Frames(game, InputFrame.None, 120);
            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.MaxHealth));
        }

        [Test]
        public void TouchingAnEnemyFromTheSideLosesOneHealthAndKnocksThePlayerBack()
        {
            var lines = new List<string>();
            var game = InStageWith(TestWorld.DummyId, lines);
            var hurt = new List<string>();
            game.PlayerHurt += (damage, source) => hurt.Add(source + ":" + damage);
            var enemy = game.Enemies[0];

            game.Player.Place(new Vector3(0f, 0f, 2f));
            TestWorld.Until(game, g => hurt.Count > 0, PlayerRunTests.Move(0f, 1f), 120);

            Assert.That(hurt, Is.EqualTo(_hurtByDummy));
            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.MaxHealth - 1));
            Assert.That(enemy.Defeated, Is.False);
            Assert.That(game.IsInvulnerable, Is.True);
            Assert.That(game.Invulnerability.BlinkSeconds, Is.EqualTo(Spec.Default.BlinkSeconds));
            Assert.That(game.InvulnerableSeconds, Is.EqualTo(game.Invulnerability.RemainingSeconds).And.GreaterThan(0f));
            Assert.That(game.Player.Velocity.Z, Is.LessThan(0f), "knocked back away from the enemy");
            Assert.That(game.Player.VerticalSpeed, Is.GreaterThan(0f));
            Assert.That(lines, Does.Contain("[Action3D] hurt by 'dummy' for 1 (2 left)"));

            // はじかれた後も前へ押し続けるが、無敵の間は触れても体力は減らない。
            TestWorld.Frames(game, PlayerRunTests.Move(0f, 1f), (int)(Spec.Default.InvulnerableSeconds * Spec.Default.StepsPerSecond) - 5);
            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.MaxHealth - 1));
        }

        [Test]
        public void StompingAnEnemyThatCannotBeStompedHurtsInstead()
        {
            var game = InStageWith(TestWorld.SpikyId);
            var stomped = 0;
            game.EnemyStomped += _ => stomped++;
            var enemy = game.Enemies[0];

            game.Player.Place(new Vector3(0f, 3f, 5f));
            TestWorld.Until(game, g => g.Health.Current < Spec.Default.MaxHealth, InputFrame.None, 120);

            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.MaxHealth - 1));
            Assert.That(enemy.Defeated, Is.False);
            Assert.That(stomped, Is.EqualTo(0));
        }

        [Test]
        public void RunningOutOfHealthDropsTheCoinsAndGoesBackToTheHubWithALifeLess()
        {
            var content = TestWorld.With(
                new Spec(maxHealth: 1, lives: 2),
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level(
                    "a",
                    new[] { TestWorld.Star("a.1", 20f, 20f) },
                    new[] { new PickupSpec("a.coin", new Vector3(-5f, 1f, 5f)) },
                    new[] { new PlacedEnemySpec("a.enemy", TestWorld.DummyId, _enemyAt) }));
            var lines = new List<string>();
            var game = new Game(content, log: lines.Add);
            var lost = new List<int>();
            game.LifeLost += lost.Add;
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            TestWorld.PlaceAndStep(game, new Vector3(-5f, 0f, 5f));
            Assert.That(game.Coins, Is.EqualTo(1));

            game.Player.Place(new Vector3(0f, 0f, 2f));
            TestWorld.Until(game, g => lost.Count > 0, PlayerRunTests.Move(0f, 1f), 120);

            Assert.That(lost, Is.EqualTo(_oneLifeLost));
            Assert.That(game.Lives, Is.EqualTo(1));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(game.Coins, Is.EqualTo(0));
            Assert.That(game.Health.Current, Is.EqualTo(1));
            Assert.That(game.BestCoins("a"), Is.EqualTo(0));
            Assert.That(lines, Does.Contain("[Action3D] ran out of health in stage 'a'; dropped 1 coins, 1 lives left"));

            // 入り直すとコインはまた取れる。
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            Assert.That(game.IsCoinTaken("a.coin"), Is.False);
        }

        [Test]
        public void LosingTheLastLifeLoses()
        {
            var content = TestWorld.With(
                new Spec(maxHealth: 1, lives: 1),
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { TestWorld.Star("a.1", 20f, 20f) }, enemies: new[] { new PlacedEnemySpec("a.enemy", TestWorld.DummyId, _enemyAt) }));
            var lines = new List<string>();
            var game = new Game(content, log: lines.Add);
            var ended = new List<Outcome>();
            game.Ended += ended.Add;
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));

            game.Player.Place(new Vector3(0f, 0f, 2f));
            TestWorld.Until(game, g => false, PlayerRunTests.Move(0f, 1f), 120);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(ended, Is.EqualTo(new[] { Outcome.Lost }));
            Assert.That(game.Lives, Is.EqualTo(0));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Action3D] Lost in "));

            // 遊び直すと残機が戻り、ハブから始まる。
            game.Restart();
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(game.Lives, Is.EqualTo(1));
            Assert.That(game.Health.Current, Is.EqualTo(1));
            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
        }

        [Test]
        public void FallingIsReportedAndCostsTheConfiguredHealth()
        {
            var checkpoint = new Checkpoint("a.flag", Stages.Box(-1f, 0f, 3f, 1f, 2f, 4f), new Vector3(0f, 0f, 3.5f));
            var content = TestWorld.With(
                new Spec(fallDamage: 2, maxHealth: 3),
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0))),
                TestWorld.Level("a", new[] { TestWorld.Star("a.1", 20f, 20f) }, checkpoints: new[] { checkpoint }));
            var lines = new List<string>();
            var game = new Game(content, log: lines.Add);
            var fell = new List<string>();
            game.Fell += (stage, at) => fell.Add(stage.Id + "/" + (at == null ? "start" : at.Id));
            TestWorld.PlaceAndStep(game, TestWorld.InsideDoor(0));
            TestWorld.PlaceAndStep(game, new Vector3(0f, 0f, 3.5f));
            Assert.That(game.Player.LastCheckpoint, Is.SameAs(checkpoint));

            // 床 (端は x = 30) の外の空中に置いて落とす。
            game.Player.Place(new Vector3(40f, 0f, 0f));
            TestWorld.Until(game, g => fell.Count > 0, InputFrame.None, 600);

            Assert.That(fell, Is.EqualTo(_fellAtFlag));
            Assert.That(game.Health.Current, Is.EqualTo(1));
            Assert.That(game.Player.Feet.Z, Is.EqualTo(3.5f).Within(1e-3f));
            Assert.That(lines, Does.Contain("[Action3D] fell in stage 'a'; back at checkpoint 'a.flag'"));
            Assert.That(lines, Does.Contain("[Action3D] hurt by 'fall' for 2 (1 left)"));
        }

        [Test]
        public void AnEnemyPatrolsAndChasesThePlayerWhoComesNear()
        {
            var kind = new EnemySpec("guard", patrolSpeed: 2f, chaseSpeed: 4f, sightRange: 3f);
            var enemy = new Enemy(new PlacedEnemySpec("g", "guard", Vector3.Zero, new[] { new Vector3(4f, 0f, 0f) }), kind);
            var stage = Stages.Floor();
            var far = new Vector3(0f, 0f, 40f);

            // 1 秒で巡回の速さ 2 だけ +X へ進む。
            for (var i = 0; i < 60; i++)
            {
                enemy.Step(stage, far, Spec.Default);
            }

            Assert.That(enemy.Chasing, Is.False);
            Assert.That(enemy.Feet.X, Is.EqualTo(2f).Within(1e-3f));
            Assert.That(enemy.Feet.Y, Is.EqualTo(0f).Within(1e-3f));

            // さらに 1.5 秒で端 (x = 4) に着き、折り返して x = 3 まで戻る。
            for (var i = 0; i < 90; i++)
            {
                enemy.Step(stage, far, Spec.Default);
            }

            Assert.That(enemy.Feet.X, Is.EqualTo(3f).Within(1e-2f));

            // 2 だけ離れた所に自機が来ると、追う速さ 4 で向かう。
            var near = new Vector3(3f, 0f, 2f);
            enemy.Step(stage, near, Spec.Default);
            Assert.That(enemy.Chasing, Is.True);
            Assert.That(enemy.Feet.Z, Is.EqualTo(4f / 60f).Within(1e-3f));
            Assert.That(enemy.Facing, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void AChasingEnemyStopsAtTheEdgeOfItsFloor()
        {
            var kind = new EnemySpec("guard", radius: 0.5f, patrolSpeed: 0f, chaseSpeed: 4f, sightRange: 10f);
            var enemy = new Enemy(new PlacedEnemySpec("g", "guard", new Vector3(-3f, 0f, 0f)), kind);
            var stage = Stages.Of(new[] { Stages.Ledge });

            for (var i = 0; i < 180; i++)
            {
                enemy.Step(stage, new Vector3(5f, 0f, 0f), Spec.Default);
            }

            Assert.That(enemy.Chasing, Is.True);
            Assert.That(enemy.Fell, Is.False);
            Assert.That(enemy.Feet.Y, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(enemy.Feet.X, Is.LessThanOrEqualTo(0.5f));
            Assert.That(enemy.Feet.X, Is.GreaterThan(0f));
        }
    }
}
