using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class GameTests
    {
        private const string _stage = "test";
        private const string _enemiesFile = "enemies.json";

        private static readonly InputFrame _right = new InputFrame(1f, 0f);
        private static readonly InputFrame _special = new InputFrame(0f, 0f, special: true);
        private static readonly int[] _bothSides = { -1, 1 };
        private static readonly string[] _firstOnly = { "first" };
        private static readonly string[] _firstThenLast = { "first", "last" };
        private static readonly GameEventKind[] _lifeLostThenLost = { GameEventKind.LifeLost, GameEventKind.Lost };

        // 攻める権利の数は enemies.json から読むので、そこを書き換えるとこのテストは落ちる。
        [Test]
        public void WithTwoAttackRightsOnlyTwoOfFiveEnemiesAttackAtOnce()
        {
            var enemies = EnemyJson.Parse(Fights.ShippedText(_enemiesFile), _enemiesFile);
            var stage = new StageSpec(
                _stage,
                new[]
                {
                    new SectionSpec(
                        "ring",
                        20f,
                        new[]
                        {
                            new WaveSpec(new[]
                            {
                                new SpawnSpec("grunt", 8f, 1.5f),
                                new SpawnSpec("grunt", 9f, 0.5f),
                                new SpawnSpec("grunt", 10f, 2.5f),
                                new SpawnSpec("grunt", 2f, 1f),
                                new SpawnSpec("grunt", 1f, 2f),
                            }),
                            new WaveSpec(new[] { new SpawnSpec("boss", 19f, 1.5f, true) }),
                        }),
                },
                playerX: 5f);
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, enemies, Stages(stage)), _stage);
            var events = new List<GameEvent>();
            var swung = new HashSet<int>();
            var mostSwinging = 0;

            for (var frame = 0; frame < 360; frame++)
            {
                game.Step(InputFrame.None, events);

                var holders = 0;
                var swinging = 0;
                foreach (var enemy in game.Enemies)
                {
                    if (enemy.HasAttackRight)
                    {
                        holders++;
                    }

                    if (game.Brawl.Fighters[enemy.Fighter].State == FighterState.Attacking)
                    {
                        swinging++;
                        swung.Add(enemy.Number);
                        Assert.That(enemy.HasAttackRight, Is.True, "enemy #" + enemy.Number + " swung without the right to attack");
                    }
                }

                Assert.That(holders, Is.EqualTo(2), "frame " + frame);
                Assert.That(swinging, Is.LessThanOrEqualTo(2), "frame " + frame);
                mostSwinging = Math.Max(mostSwinging, swinging);
            }

            Assert.That(game.Enemies, Has.Count.EqualTo(5));
            Assert.That(swung, Has.Count.EqualTo(2));
            Assert.That(mostSwinging, Is.GreaterThan(0));

            // 待つ敵は技の届く所 (箱の中心までの距離 + 箱と体の幅の半分) より外にいる。
            var jab = MoveCatalog.Default.Light;
            var reach = jab.BoxX + (jab.BoxWidth / 2f) + (Tuning.Default.BodyWidth / 2f);
            var player = game.PlayerFighter;
            foreach (var enemy in game.Enemies)
            {
                if (!enemy.HasAttackRight)
                {
                    Assert.That(Math.Abs(game.Brawl.Fighters[enemy.Fighter].X - player.X), Is.GreaterThan(reach), "enemy #" + enemy.Number);
                }
            }
        }

        [Test]
        public void TwoAttackersCircleToBothSidesOfThePlayer()
        {
            var stage = new StageSpec(
                _stage,
                new[]
                {
                    new SectionSpec(
                        "ring",
                        20f,
                        new[] { new WaveSpec(new[] { new SpawnSpec("grunt", 8f, 1.5f), new SpawnSpec("grunt", 9f, 1.5f), new SpawnSpec("boss", 19f, 1.5f, true) }) }),
                },
                playerX: 5f);
            var enemies = new EnemyCatalog(new[] { new EnemySpec("grunt", attackInterval: 600), new EnemySpec("boss", grabbable: false) }, attackers: 2);
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, enemies, Stages(stage)), _stage);
            var events = new List<GameEvent>();

            for (var frame = 0; frame < 600; frame++)
            {
                game.Step(InputFrame.None, events);
            }

            var sides = new List<int>();
            foreach (var enemy in game.Enemies)
            {
                if (enemy.HasAttackRight)
                {
                    sides.Add(Math.Sign(game.Brawl.Fighters[enemy.Fighter].X - game.PlayerFighter.X));
                }
            }

            Assert.That(sides, Is.EquivalentTo(_bothSides));
        }

        [Test]
        public void ThePlayerCannotPassTheRightEdgeOfASectionUntilItsEnemiesAreDefeated()
        {
            var stage = new StageSpec(
                _stage,
                new[]
                {
                    new SectionSpec("first", 6f, new[] { new WaveSpec(new[] { new SpawnSpec("grunt", 4.5f, 1.5f) }) }),
                    new SectionSpec("last", 20f, new[] { new WaveSpec(new[] { new SpawnSpec("boss", 19f, 1.5f, true) }) }),
                },
                playerX: 1f,
                playerZ: 1.5f);
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, Frail(), Stages(stage)), _stage);
            var events = new List<GameEvent>();

            var farthest = float.MinValue;
            for (var frame = 0; frame < 240; frame++)
            {
                game.Step(_right, events);
                farthest = Math.Max(farthest, game.PlayerFighter.X);
            }

            Assert.That(farthest, Is.EqualTo(6f));
            Assert.That(game.Locked, Is.True);
            Assert.That(game.Section, Is.EqualTo(0));
            Assert.That(events.FindAll(e => e.Kind == GameEventKind.SectionCleared), Is.Empty);
            Assert.That(events.FindAll(e => e.Kind == GameEventKind.SectionLocked).ConvertAll(e => e.Section), Is.EqualTo(_firstOnly));

            var grunt = game.Enemies[0];
            for (var frame = 0; frame < 600 && !events.Exists(e => e.Kind == GameEventKind.SectionCleared); frame++)
            {
                game.Step(SpecialIfInReach(game, grunt), events);
            }

            var defeated = events.FindIndex(e => e.Kind == GameEventKind.Defeated);
            var cleared = events.FindIndex(e => e.Kind == GameEventKind.SectionCleared);
            Assert.That(defeated, Is.GreaterThanOrEqualTo(0));
            Assert.That(events[defeated].Id, Is.EqualTo("grunt"));
            Assert.That(cleared, Is.GreaterThan(defeated));
            Assert.That(events[cleared].Section, Is.EqualTo("first"));
            Assert.That(game.Locked, Is.False);

            for (var frame = 0; frame < 120; frame++)
            {
                game.Step(_right, events);
            }

            Assert.That(game.PlayerFighter.X, Is.GreaterThan(6f));
            Assert.That(game.Section, Is.EqualTo(1));
            Assert.That(events.FindAll(e => e.Kind == GameEventKind.SectionLocked).ConvertAll(e => e.Section), Is.EqualTo(_firstThenLast));
        }

        [Test]
        public void TheNextWaveComesOnlyAfterTheWaveBeforeIsDefeated()
        {
            var stage = new StageSpec(
                _stage,
                new[]
                {
                    new SectionSpec(
                        "only",
                        20f,
                        new[]
                        {
                            new WaveSpec(new[] { new SpawnSpec("grunt", 2.5f, 1.5f) }),
                            new WaveSpec(new[] { new SpawnSpec("boss", 19f, 1.5f, true) }),
                        }),
                },
                playerX: 1f,
                playerZ: 1.5f);
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, Frail(), Stages(stage)), _stage);
            var events = new List<GameEvent>();

            for (var frame = 0; frame < 30; frame++)
            {
                game.Step(InputFrame.None, events);
            }

            Assert.That(game.Enemies, Has.Count.EqualTo(1));

            var grunt = game.Enemies[0];
            for (var frame = 0; frame < 600 && game.Enemies.Count == 1; frame++)
            {
                game.Step(SpecialIfInReach(game, grunt), events);
            }

            Assert.That(game.Brawl.Fighters[grunt.Fighter].IsDefeated, Is.True);
            Assert.That(game.Enemies, Has.Count.EqualTo(2));
            Assert.That(game.Enemies[1].Spec.Id, Is.EqualTo("boss"));
            Assert.That(game.Enemies[1].Boss, Is.True);
            Assert.That(game.Enemies[1].Wave, Is.EqualTo(1));
        }

        // 食べ物は決まった量だけ体力を戻し、満タンを超えた分は捨てる。点数の物は体力を戻さず点数だけ足す。
        [TestCase(5, 0, 97, 5, 0)]
        [TestCase(30, 0, 100, 8, 0)]
        [TestCase(0, 500, 92, 0, 500)]
        public void BreakingAPropDropsAnItemThatHealsOrScoresWhenPickedUp(int heal, int score, int health, int healed, int scored)
        {
            var stage = new StageSpec(
                _stage,
                new[]
                {
                    new SectionSpec("start", 10f, Array.Empty<WaveSpec>(), new[] { new PropSpec(3f, 1.5f, drop: "thing") }),
                    new SectionSpec("end", 30f, new[] { new WaveSpec(new[] { new SpawnSpec("boss", 29f, 1.5f, true) }) }),
                },
                playerX: 2f,
                playerZ: 1.5f);
            var stages = new StageCatalog(new[] { stage }, new[] { new ItemSpec("thing", heal, score) });
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, Frail(), stages), _stage);
            var events = new List<GameEvent>();

            // 特別技は体力を 8 払うので、拾う前の体力は 92。
            game.Step(_special, events);
            Assert.That(game.PlayerFighter.Health, Is.EqualTo(92));
            for (var frame = 0; frame < 40; frame++)
            {
                game.Step(InputFrame.None, events);
            }

            var broken = events.FindAll(e => e.Kind == GameEventKind.PropBroken);
            Assert.That(broken, Has.Count.EqualTo(1));
            Assert.That(broken[0].Id, Is.EqualTo("thing"));
            Assert.That(game.Props[0].IsBroken, Is.True);
            Assert.That(game.Pickups, Has.Count.EqualTo(1));

            for (var frame = 0; frame < 120 && !events.Exists(e => e.Kind == GameEventKind.PickedUp); frame++)
            {
                game.Step(_right, events);
            }

            var picked = events.FindAll(e => e.Kind == GameEventKind.PickedUp);
            Assert.That(picked, Has.Count.EqualTo(1));
            Assert.That(picked[0].Id, Is.EqualTo("thing"));
            Assert.That(picked[0].Amount, Is.EqualTo(healed));
            Assert.That(picked[0].Score, Is.EqualTo(scored));
            Assert.That(game.PlayerFighter.Health, Is.EqualTo(health));
            Assert.That(game.Score, Is.EqualTo(scored));
            Assert.That(game.Pickups[0].Taken, Is.True);
        }

        [Test]
        public void DefeatingTheBossWinsAndScoresIt()
        {
            var stage = new StageSpec(
                _stage,
                new[] { new SectionSpec("arena", 10f, new[] { new WaveSpec(new[] { new SpawnSpec("boss", 3f, 1.5f, true) }) }) },
                playerX: 1f,
                playerZ: 1.5f);
            var game = Fights.MakeGame(new Content(Tuning.Default, MoveCatalog.Default, Frail(), Stages(stage)), _stage);
            var events = new List<GameEvent>();

            for (var frame = 0; frame < 600 && !game.IsOver; frame++)
            {
                game.Step(SpecialIfInReach(game, game.Enemies.Count > 0 ? game.Enemies[0] : null), events);
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.Score, Is.EqualTo(700));
            var won = events.FindAll(e => e.Kind == GameEventKind.Won);
            Assert.That(won, Has.Count.EqualTo(1));
            Assert.That(won[0].Score, Is.EqualTo(700));
            Assert.That(events.FindIndex(e => e.Kind == GameEventKind.Defeated), Is.LessThan(events.FindIndex(e => e.Kind == GameEventKind.Won)));
        }

        [Test]
        public void RunningOutOfLivesLoses()
        {
            var stage = new StageSpec(
                _stage,
                new[] { new SectionSpec("arena", 10f, new[] { new WaveSpec(new[] { new SpawnSpec("grunt", 2f, 1.5f), new SpawnSpec("boss", 9.5f, 1.5f, true) }) }) },
                playerX: 1f,
                playerZ: 1.5f);
            var stages = new StageCatalog(new[] { stage }, Array.Empty<ItemSpec>(), lives: 1);

            // 体力 4 の自機は、弱 (4) を一度もらうと倒れる。
            var tuning = new Tuning(maxHealth: 4);
            var game = Fights.MakeGame(new Content(tuning, MoveCatalog.Default, Frail(), stages), _stage);
            var events = new List<GameEvent>();

            for (var frame = 0; frame < 2400 && !game.IsOver; frame++)
            {
                game.Step(InputFrame.None, events);
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Lives, Is.EqualTo(0));
            var ends = events.FindAll(e => e.Kind == GameEventKind.LifeLost || e.Kind == GameEventKind.Lost);
            Assert.That(ends.ConvertAll(e => e.Kind), Is.EqualTo(_lifeLostThenLost));
            Assert.That(ends[0].Amount, Is.EqualTo(0));

            var after = new List<GameEvent>();
            game.Step(_right, after);
            Assert.That(after, Is.Empty);
        }

        [Test]
        public void AFrameAfterTheStartTheFirstSectionIsLocked()
        {
            var game = Fights.MakeGame(Content.Default, "street");
            var events = new List<GameEvent>();

            game.Step(InputFrame.None, events);

            Assert.That(game.Section, Is.EqualTo(0));
            Assert.That(game.Locked, Is.True);
            Assert.That(game.MinX, Is.EqualTo(0f));
            Assert.That(game.MaxX, Is.EqualTo(12f));
            Assert.That(game.Lives, Is.EqualTo(StageCatalog.DefaultLives));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].Kind, Is.EqualTo(GameEventKind.SectionLocked));
            Assert.That(events[0].Section, Is.EqualTo("alley"));
            Assert.That(game.Enemies.Count, Is.EqualTo(2));

            // 敵は種類ごとの体力で出る (調整値の最大体力 100 ではない)。
            Assert.That(game.Brawl.Fighters[game.Enemies[0].Fighter].Health, Is.EqualTo(30));
        }

        [Test]
        public void AnUnknownStageIsRefused()
        {
            Assert.Throws<ArgumentException>(() => Fights.MakeGame(Content.Default, "nowhere"));
        }

        // 体力 1 の敵。どの技でも一度当てれば倒れる。ボスの点数は 700。
        private static EnemyCatalog Frail()
        {
            return new EnemyCatalog(new[]
            {
                new EnemySpec("grunt", 1, "jab1", 0.6f, true, 100, 60),
                new EnemySpec("boss", 1, "jab1", 0.5f, false, 700, 60),
            });
        }

        private static StageCatalog Stages(StageSpec stage)
        {
            return new StageCatalog(new[] { stage }, Array.Empty<ItemSpec>());
        }

        // 特別技は自分を中心に左右 1.2 まで届くので、敵の体がそこに掛かり、奥行きもそろったときだけ出す。
        private static InputFrame SpecialIfInReach(Game game, Enemy target)
        {
            if (target == null)
            {
                return InputFrame.None;
            }

            var player = game.PlayerFighter;
            var enemy = game.Brawl.Fighters[target.Fighter];
            var ready = player.State == FighterState.Idle || player.State == FighterState.Walking;
            var near = Math.Abs(enemy.X - player.X) < 1.4f && Tuning.Default.WithinHitDepth(enemy.Z, player.Z);
            return ready && near && !enemy.IsInvincible ? _special : InputFrame.None;
        }
    }
}
