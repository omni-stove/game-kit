using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class BrainTests
    {
        [Test]
        public void TheDefaultTreesPassTheCheck()
        {
            foreach (var tree in Brain.DefaultTrees)
            {
                Assert.DoesNotThrow(() => Brain.Check(tree), tree.Id);
            }
        }

        [Test]
        public void EveryEnemyKindHasADefaultTree()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tree in Brain.DefaultTrees)
            {
                ids.Add(tree.Id);
            }

            foreach (var kind in EnemyCatalog.Default.Kinds)
            {
                Assert.That(ids, Does.Contain(kind.BehaviorId), kind.Id);
            }
        }

        [Test]
        public void UnknownKeysAndArgsAreAllListed()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(Brain.Patrol, Args("height", 2f)),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("unknown condition 'seesPlayer'"));
            Assert.That(e.Message, Does.Contain("'patrol' has no arg 'height'"));
            Assert.That(e.Message, Does.Contain("unknown action 'fly'"));
        }

        [Test]
        public void TheRefusalNamesTheTreeTheEnemyAndEveryKnownKey()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(Brain.Patrol, Args("height", 2f)),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.StartWith(
                "behavior tree 't' cannot drive a platformer enemy: "
                + "unknown condition 'seesPlayer' (known: targetWithin, shotReady); "
                + "'patrol' has no arg 'height' (known: speed); "
                + "unknown action 'fly' (known: patrol, chase, shoot, hold)"));
        }

        [Test]
        public void TheKeysTellConditionsFromActions()
        {
            Assert.That(Brain.IsCondition(Brain.ShotReady), Is.True);
            Assert.That(Brain.IsCondition(Brain.Patrol), Is.False);
            Assert.That(Brain.IsAction(Brain.Shoot), Is.True);
            Assert.That(Brain.IsAction(Brain.TargetWithin), Is.False);
            Assert.That(Brain.ConditionKeys, Is.EqualTo(Brain.Vocabulary.ConditionKeys));
            Assert.That(Brain.ActionKeys, Has.Count.EqualTo(4));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void ANonPositiveNumberIsRefused(float distance)
        {
            var root = BehaviorNodeSpec.Condition(Brain.TargetWithin, Args(Brain.DistanceArg, distance));

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("must be positive"));
        }

        [Test]
        public void ATextArgIsRefused()
        {
            var args = new BehaviorArgs(new[] { new KeyValuePair<string, BlackboardValue>(Brain.SpeedArg, BlackboardValue.FromText("fast")) });

            var e = Assert.Throws<ArgumentException>(() => Brain.Check(new BehaviorTreeSpec("t", BehaviorNodeSpec.Action(Brain.Chase, args))));

            Assert.That(e.Message, Does.Contain("must be a number"));
        }

        [Test]
        public void AShooterHoldsUntilThePlayerIsWithinItsDistance()
        {
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec(EnemyCatalog.ShooterId, new Spot(18, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(1, 1), TestContent.GoalId, room, TestContent.ClosedGoal())));
            var shots = 0;
            game.EnemyShot += _ => shots++;

            TestContent.Frames(game, InputFrame.None, 60);

            Assert.That(shots, Is.Zero);
            Assert.That(game.Enemies[0].Speed, Is.Zero);
        }

        [Test]
        public void HandlersNeedTheGameAndTheEnemy()
        {
            var game = new Game(Content.Default);

            Assert.Throws<ArgumentNullException>(() => Brain.Handlers(null, game.Enemies[0]));
            Assert.Throws<ArgumentNullException>(() => Brain.Handlers(game, null));
            Assert.Throws<ArgumentNullException>(() => Brain.Check(null));
        }

        private static BehaviorArgs Args(string name, float value)
        {
            return new BehaviorArgs(new[] { new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value)) });
        }
    }
}
