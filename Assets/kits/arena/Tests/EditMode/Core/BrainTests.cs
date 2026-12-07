using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BrainTests
    {
        private const float _step = 1f / 60f;
        private const string _stageId = "stage.test";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly Team[] _oneOnTwo = { Team.Alpha, Team.Bravo, Team.Bravo };

        [Test]
        public void TheDefaultTreesPassTheCheck()
        {
            foreach (var tree in Brain.DefaultTrees)
            {
                Assert.DoesNotThrow(() => Brain.Check(tree), tree.Id);
            }
        }

        [Test]
        public void EveryDefaultRobotHasADefaultTree()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tree in Brain.DefaultTrees)
            {
                ids.Add(tree.Id);
            }

            Assert.That(ids, Does.Contain(Brain.DefaultTreeId));
            foreach (var robot in RobotCatalog.Default.Robots)
            {
                Assert.That(ids, Does.Contain(robot.BehaviorId), robot.Id);
            }

            Assert.That(RobotCatalog.Default.Find(RobotCatalog.BastionId).BehaviorId, Is.Not.EqualTo(RobotCatalog.Default.Find(RobotCatalog.SwiftId).BehaviorId));
        }

        [Test]
        public void UnknownKeysAndArgsAreAllListed()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(Brain.Strafe, Args(Number("height", 2f))),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("unknown condition 'seesPlayer'"));
            Assert.That(e.Message, Does.Contain("'strafe' has no arg 'height'"));
            Assert.That(e.Message, Does.Contain("unknown action 'fly'"));
        }

        [Test]
        public void TheRefusalNamesTheTreeTheRobotAndEveryKnownKey()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(Brain.Fire, Args(Text(Brain.SlotArg, "frame"))),
                BehaviorNodeSpec.Action(Brain.Cover, Args(Number(Brain.MarginArg, -1f))),
                BehaviorNodeSpec.Action(Brain.Evade, Args(Number("height", 2f))),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.StartWith(
                "behavior tree 't' cannot drive an arena robot: "
                + "unknown condition 'seesPlayer' (known: inRange, incoming, inSight); "
                + "'fire' arg 'slot' must be one of gun, bomb, pod, but is \"frame\"; "
                + "'cover' arg 'margin' must be 0 or more, but is -1; "
                + "'evade' has no arg 'height'; "
                + "unknown action 'fly' (known: approach, retreat, strafe, cover, evade, fire, hold)"));
        }

        [TestCase("frame")]
        [TestCase("Gun")]
        [TestCase("")]
        public void ASlotThatDoesNotShootIsRefused(string slot)
        {
            var root = BehaviorNodeSpec.Action(Brain.Fire, Args(Text(Brain.SlotArg, slot)));

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("must be one of gun, bomb, pod"));
        }

        [Test]
        public void ASlotWrittenAsANumberIsRefused()
        {
            var root = BehaviorNodeSpec.Condition(Brain.InRange, Args(Number(Brain.SlotArg, 1f)));

            Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));
        }

        [TestCase(Brain.InRange, Brain.FractionArg, 0f)]
        [TestCase(Brain.InRange, Brain.FractionArg, -0.5f)]
        [TestCase(Brain.Incoming, Brain.SecondsArg, 0f)]
        [TestCase(Brain.Incoming, Brain.SecondsArg, float.PositiveInfinity)]
        public void ANonPositiveNumberIsRefused(string key, string arg, float value)
        {
            var root = BehaviorNodeSpec.Condition(key, Args(Number(arg, value)));

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("must be positive"));
        }

        [Test]
        public void AMarginMayBeZeroButNotNegative()
        {
            var zero = BehaviorNodeSpec.Action(Brain.Cover, Args(Number(Brain.MarginArg, 0f)));
            var negative = BehaviorNodeSpec.Condition(Brain.Incoming, Args(Number(Brain.MarginArg, -1f)));

            Assert.DoesNotThrow(() => Brain.Check(new BehaviorTreeSpec("t", zero)));
            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", negative)));
            Assert.That(e.Message, Does.Contain("must be 0 or more"));
        }

        [Test]
        public void ABrainNeedsAGameAndOneOfItsRobots()
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);

            Assert.Throws<ArgumentNullException>(() => new Brain(null, DuelSeats.FirstId, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Brain(game, 5, 1));
            Assert.That(new Brain(game, DuelSeats.SecondId, 1).Tree.Spec.Id, Is.EqualTo(Brain.SkirmisherId), "each robot thinks with the tree its behaviorId names");
            Assert.That(new Brain(game, DuelSeats.FirstId, 1).Tree.Spec.Id, Is.EqualTo(Brain.BrawlerId));
        }

        [Test]
        public void ItTakesOnTheLockedEnemyOrElseTheNearestOneStillStanding()
        {
            // 1 機目 (Alpha) の向かいに Bravo を 2 機置く。正面の 1 機が近く、斜めの 1 機は遠い。
            var stage = new StageSpec(
                _stageId,
                null,
                30f,
                30f,
                new[] { new Vector2(0f, -5f), new Vector2(0f, 5f), new Vector2(8f, 5f) },
                spawnTeams: _oneOnTwo);
            var trees = new[]
            {
                new BehaviorTreeSpec(Brain.BrawlerId, BehaviorNodeSpec.Action(Brain.Hold)),
                new BehaviorTreeSpec(Brain.SkirmisherId, BehaviorNodeSpec.Action(Brain.Hold)),
            };
            var content = new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { stage }, trees);
            var game = new Game(
                content,
                new[]
                {
                    new Entrant(RobotCatalog.BastionId, Team.Alpha),
                    new Entrant(RobotCatalog.SwiftId, Team.Bravo),
                    new Entrant(RobotCatalog.SwiftId, Team.Bravo),
                },
                _stageId);
            game.Start();
            var brain = new Brain(game, 0, 1);
            var bravo = new Brain(game, 1, 2);

            Assert.That(brain.Opponent.Id, Is.EqualTo(1), "before a lock it takes the nearest enemy");
            Assert.That(bravo.Opponent.Id, Is.EqualTo(0), "an enemy is never an ally");

            // ロックは lockOnSeconds (0.2 秒) 見続けて付くので、歩かせる前に正面の 1 機へ付けておく。
            for (var i = 0; i < 20; i++)
            {
                game.Step(new InputFrame[3], _step);
            }

            // 斜めの 1 機を 1 機目へ歩かせ、ロックした正面の 1 機より近づける。
            var walk = new InputFrame(new Vector2(0f, 1f), false, false, false, false, false);
            for (var i = 0; i < 30; i++)
            {
                game.Step(new[] { InputFrame.None, InputFrame.None, walk }, _step);
            }

            var first = game.RobotOf(0);
            Assert.That(first.TargetId, Is.EqualTo(1));
            Assert.That(Vector3.Distance(game.RobotOf(2).Position, first.Position), Is.LessThan(Vector3.Distance(game.RobotOf(1).Position, first.Position)));
            Assert.That(brain.Opponent.Id, Is.EqualTo(1), "it keeps to the locked enemy though another is nearer");

            game.RobotOf(1).Health.TakeDamage(game.RobotOf(1).Health.Max);
            Assert.That(brain.Opponent.Id, Is.EqualTo(2), "the locked enemy is down, so it takes the nearest one still standing");

            for (var i = 0; i < 20; i++)
            {
                game.Step(new InputFrame[3], _step);
            }

            Assert.That(first.TargetId, Is.EqualTo(2), "the lock moves off the fallen enemy");
            Assert.That(brain.Opponent.Id, Is.EqualTo(2));
        }

        [Test]
        public void ItDoesNothingBeforeTheMatchStartsAndRefusesABadStep()
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            var brain = new Brain(game, DuelSeats.FirstId, 1);

            var frame = brain.Think(1f);

            Assert.That(frame.Move, Is.EqualTo(Vector2.Zero));
            Assert.That(brain.Tree.TickCount, Is.EqualTo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => brain.Think(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => brain.Think(float.NaN));
        }

        [Test]
        public void OutOfRangeItWalksStraightTowardTheOpponentAndStopsOnceItCanReach()
        {
            // 70 離すと、機体の銃の届く距離 (60.2) の外から始まる。
            var stage = new StageSpec(_stageId, null, 100f, 100f, new[] { new Vector2(0f, -35f), new Vector2(0f, 35f) });
            var root = BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[]
                {
                    BehaviorNodeSpec.Condition(Brain.InRange, Args(Text(Brain.SlotArg, "gun"))),
                    BehaviorNodeSpec.Action(Brain.Hold),
                }),
                BehaviorNodeSpec.Action(Brain.Approach),
            });
            var game = Started(stage, root);
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            var reach = ShotReach.Of(game.First().Stats.Gun, game.First().Mover.Center.Y);
            Assert.That(Distance(game), Is.GreaterThan(reach));

            Run(game, brain, null, 1f);

            Assert.That(Distance(game), Is.LessThan(65f), "it closed in at walking speed");
            Assert.That(game.First().Position.X, Is.EqualTo(0f).Within(1e-3f), "straight at the opponent");
            Assert.That(game.Second().Position.Z, Is.EqualTo(35f).Within(1e-3f), "the opponent did not move");

            Run(game, brain, null, 5f);

            Assert.That(Distance(game), Is.InRange(reach - 1f, reach), "it stopped just inside its reach");
        }

        [Test]
        public void TheDefaultTreesCloseInFromTheirSpawns()
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            game.Start();
            var start = Distance(game);

            Run(game, new Brain(game, DuelSeats.FirstId, 1), new Brain(game, DuelSeats.SecondId, 2), 1f);

            Assert.That(Distance(game), Is.LessThan(start - 4f));
        }

        [Test]
        public void ItFiresOnlyOnceLockedAndOnlyAsOftenAsTheGunIsReady()
        {
            var game = Started(TestStage(), BehaviorNodeSpec.Action(Brain.Fire, Args(Text(Brain.SlotArg, "gun"))));
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            var fired = new List<float>();

            for (var i = 0; i < 180; i++)
            {
                var frame = brain.Think(_step);
                Assert.That(frame.FireBomb || frame.FirePod, Is.False);
                if (frame.FireGun)
                {
                    Assert.That(game.First().TargetId, Is.EqualTo(DuelSeats.SecondId), "it only fires at a locked opponent");
                    fired.Add(i * _step);
                }

                game.Step(frame, InputFrame.None, _step);
            }

            var cooldown = game.First().Stats.Gun.Cooldown;
            Assert.That(fired, Has.Count.GreaterThanOrEqualTo(2));
            Assert.That(fired[0], Is.GreaterThanOrEqualTo(game.Content.Spec.LockOn.LockOnSeconds - 0.02f));
            for (var i = 1; i < fired.Count; i++)
            {
                Assert.That(fired[i] - fired[i - 1], Is.GreaterThanOrEqualTo(cooldown - 1e-3f));
            }
        }

        [Test]
        public void ItJumpsOutOfTheWayOfAShotComingAtIt()
        {
            var game = Started(TestStage(), Evader());
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            var gun = new InputFrame(Vector2.Zero, false, false, true, false, false);
            var highest = 0f;

            for (var i = 0; i < 60; i++)
            {
                game.Step(brain.Think(_step), gun, _step);
                highest = Math.Max(highest, game.First().Position.Y);
            }

            Assert.That(highest, Is.GreaterThan(1f));
        }

        [Test]
        public void ItStaysOnTheFloorWhenNothingIsComing()
        {
            var game = Started(TestStage(), Evader());
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            var highest = 0f;

            for (var i = 0; i < 60; i++)
            {
                game.Step(brain.Think(_step), InputFrame.None, _step);
                highest = Math.Max(highest, game.First().Position.Y);
            }

            Assert.That(highest, Is.LessThan(0.2f));
            Assert.That(game.First().JumpsLeft, Is.EqualTo(game.First().Stats.JumpCount));
        }

        [Test]
        public void ItGoesBehindAnObstacleOutOfTheOpponentsSight()
        {
            var game = Started(TestStage(new StageBox(new Vector3(4f, 2f, 0f), new Vector3(2f, 4f, 2f))), Coverer());
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            Assert.That(HasSight(game), Is.True);

            Run(game, brain, null, 3f);

            // 相手 (0, 5) から箱の中心 (4, 0) を通した先で、箱の面から機体の半径と margin (0.75) の分だけ離れた所。
            var away = Vector2.Normalize(new Vector2(4f, -5f));
            var spot = new Vector2(4f, 0f) + (away * (Math.Abs(away.X) + Math.Abs(away.Y) + 0.5f + 0.75f));
            var at = new Vector2(game.First().Position.X, game.First().Position.Z);
            Assert.That(Vector2.Distance(at, spot), Is.LessThan(0.6f));
            Assert.That(HasSight(game), Is.False);
        }

        [Test]
        public void WithNoObstacleToHideBehindItDoesTheNextThing()
        {
            var game = Started(TestStage(), Coverer());
            var brain = new Brain(game, DuelSeats.FirstId, 1);
            var start = Distance(game);

            Run(game, brain, null, 0.5f);

            Assert.That(Distance(game), Is.LessThan(start - 1f), "cover failed, so it approached");
        }

        [Test]
        public void TheSameSeedsMakeTheSameMatch()
        {
            var first = Trace(1, 2, StageSpec.PillarsId);
            var again = Trace(1, 2, StageSpec.PillarsId);

            Assert.That(again, Is.EqualTo(first));
        }

        [Test]
        public void OtherSeedsMakeAnotherMatch()
        {
            var first = Trace(1, 2, StageSpec.OpenId);
            var differs = false;
            for (var seed = 3; seed < 11 && !differs; seed += 2)
            {
                differs = !Equal(first, Trace(seed, seed + 1, StageSpec.OpenId));
            }

            Assert.That(differs, Is.True);
        }

        [TestCase(StageSpec.OpenId, 1)]
        [TestCase(StageSpec.OpenId, 7)]
        [TestCase(StageSpec.PillarsId, 1)]
        [TestCase(StageSpec.PillarsId, 7)]
        public void TwoBrainsFinishAMatchBeforeTheTimeRunsOut(string stageId, int seed)
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, stageId);
            game.Start();
            var first = new Brain(game, DuelSeats.FirstId, seed);
            var second = new Brain(game, DuelSeats.SecondId, seed + 1);

            Run(game, first, second, game.Content.Spec.TimeLimitSeconds + 1f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.First().Health.IsDead || game.Second().Health.IsDead, Is.True, "a robot was shot down, not saved by the clock");
            Assert.That(game.ElapsedSeconds, Is.LessThan(game.Content.Spec.TimeLimitSeconds));
            Assert.That(game.Winner, Is.Not.Null);
            Assert.That(first.Think(_step).Move, Is.EqualTo(Vector2.Zero), "nothing to do once the match is over");
        }

        private static List<float> Trace(int firstSeed, int secondSeed, string stageId)
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, stageId);
            game.Start();
            var first = new Brain(game, DuelSeats.FirstId, firstSeed);
            var second = new Brain(game, DuelSeats.SecondId, secondSeed);
            var trace = new List<float>();
            for (var i = 0; i < 600 && game.State == GameModeState.Playing; i++)
            {
                var a = first.Think(_step);
                var b = second.Think(_step);
                trace.Add(a.Move.X);
                trace.Add(a.Move.Y);
                trace.Add(b.Move.X);
                trace.Add(b.Move.Y);
                game.Step(a, b, _step);
                foreach (var robot in game.Robots)
                {
                    trace.Add(robot.Position.X);
                    trace.Add(robot.Position.Y);
                    trace.Add(robot.Position.Z);
                    trace.Add(robot.Health.Current);
                }

                trace.Add(game.Projectiles.Count);
            }

            return trace;
        }

        private static bool Equal(List<float> a, List<float> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < a.Count; i++)
            {
                if (!a[i].Equals(b[i]))
                {
                    return false;
                }
            }

            return true;
        }

        // second が null なら相手は動かない。
        private static void Run(Game game, Brain first, Brain second, float seconds)
        {
            var steps = (int)(seconds / _step);
            for (var i = 0; i < steps && game.State == GameModeState.Playing; i++)
            {
                var a = first.Think(_step);
                var b = second == null ? InputFrame.None : second.Think(_step);
                game.Step(a, b, _step);
            }
        }

        private static float Distance(Game game)
        {
            return Vector3.Distance(game.First().AimPoint, game.Second().AimPoint);
        }

        private static bool HasSight(Game game)
        {
            var from = game.First().AimPoint;
            var offset = game.Second().AimPoint - from;
            return !game.World.Raycast(from, Vector3.Normalize(offset), offset.Length(), Stage.LayerMask, out _);
        }

        private static BehaviorNodeSpec Evader()
        {
            return BehaviorNodeSpec.Sequence(new[] { BehaviorNodeSpec.Condition(Brain.Incoming), BehaviorNodeSpec.Action(Brain.Evade) });
        }

        private static BehaviorNodeSpec Coverer()
        {
            return BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Action(Brain.Cover, Args(Number(Brain.MarginArg, 0.75f))),
                BehaviorNodeSpec.Action(Brain.Approach),
            });
        }

        // 1 機目 (bastion) を root の木で動かす。2 機目の木は使わないので止まるだけにする。
        private static Game Started(StageSpec stage, BehaviorNodeSpec root)
        {
            var trees = new[]
            {
                new BehaviorTreeSpec(Brain.BrawlerId, root),
                new BehaviorTreeSpec(Brain.SkirmisherId, BehaviorNodeSpec.Action(Brain.Hold)),
            };
            var content = new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { stage }, trees);
            var game = new Game(content, RobotCatalog.BastionId, RobotCatalog.SwiftId, stage.Id);
            game.Start();
            return game;
        }

        // 10 離して向かい合わせる。
        private static StageSpec TestStage(params StageBox[] obstacles)
        {
            return new StageSpec(_stageId, null, 20f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f) }, obstacles);
        }

        private static BehaviorArgs Args(params KeyValuePair<string, BlackboardValue>[] values)
        {
            return new BehaviorArgs(values);
        }

        private static KeyValuePair<string, BlackboardValue> Number(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        private static KeyValuePair<string, BlackboardValue> Text(string name, string value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromText(value));
        }
    }
}
