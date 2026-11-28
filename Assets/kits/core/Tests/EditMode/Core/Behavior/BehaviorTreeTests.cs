using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class BehaviorTreeTests
    {
        private const string _guardJson = @"{
  ""trees"": [
    {
      ""id"": ""guard"",
      ""ticksPerSecond"": 10,
      ""root"": {
        ""type"": ""Selector"",
        ""children"": [
          {
            ""type"": ""Sequence"",
            ""children"": [
              { ""type"": ""Condition"", ""key"": ""flag"", ""args"": { ""key"": ""sees-enemy"" } },
              { ""type"": ""Action"", ""key"": ""record"", ""args"": { ""name"": ""attack"" } }
            ]
          },
          {
            ""type"": ""Sequence"",
            ""children"": [
              { ""type"": ""Action"", ""key"": ""record"", ""args"": { ""name"": ""patrol"" } },
              { ""type"": ""Wait"", ""seconds"": 0.3 }
            ]
          }
        ]
      }
    }
  ]
}";

        private static readonly string[] _attack = { "attack" };
        private static readonly string[] _patrol = { "patrol" };
        private static readonly string[] _patrolThenAttack = { "patrol", "attack" };
        private static readonly string[] _firstSuccessAndFailure = { "a", "c" };
        private static readonly string[] _threeRecords = { "r", "r", "r" };
        private static readonly long[] _recordTicks = { 0, 1, 2 };
        private static readonly int[] _seededWaits = { 3, 7 };

        private static readonly BehaviorStatus[] _threeRunningThenSuccess =
        {
            BehaviorStatus.Running, BehaviorStatus.Running, BehaviorStatus.Running, BehaviorStatus.Success,
        };

        private static readonly BehaviorStatus[] _runningRunningSuccess = { BehaviorStatus.Running, BehaviorStatus.Running, BehaviorStatus.Success };

        [Test]
        public void TheConditionValuePicksTheBranch()
        {
            var seeing = new BehaviorTestHandlers();
            var seeingTree = seeing.Tree(_guardJson, 1);
            seeingTree.Blackboard.SetBool("sees-enemy", true);

            var blind = new BehaviorTestHandlers();
            var blindTree = blind.Tree(_guardJson, 1);
            blindTree.Blackboard.SetBool("sees-enemy", false);

            Assert.That(seeingTree.Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(seeing.Records, Is.EqualTo(_attack));

            Assert.That(blindTree.Tick(), Is.EqualTo(BehaviorStatus.Running), "the patrol branch waits");
            Assert.That(blind.Records, Is.EqualTo(_patrol));
        }

        [Test]
        public void ARunningBranchResumesAndTheNextStartSeesTheNewConditionValue()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(_guardJson, 1);

            Assert.That(BehaviorTestHandlers.Run(tree, 4), Is.EqualTo(_threeRunningThenSuccess), "0.3 seconds at 10 ticks a second is 3 running ticks");
            Assert.That(test.Records, Is.EqualTo(_patrol), "the running patrol branch is resumed, not started again");

            tree.Blackboard.SetBool("sees-enemy", true);

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(test.Records, Is.EqualTo(_patrolThenAttack));
        }

        [TestCase(10, 0.5f, 5)]
        [TestCase(20, 0.5f, 10)]
        [TestCase(10, 0.3f, 3)]
        [TestCase(10, 0.25f, 3)]
        [TestCase(30, 0.1f, 3)]
        [TestCase(10, 0f, 0)]
        public void AWaitIsRunningForExactlyTheTicksItsSecondsCoverThenSucceeds(int ticksPerSecond, float seconds, int running)
        {
            var json = "{ \"trees\": [ { \"id\": \"w\", \"ticksPerSecond\": "
                + ticksPerSecond.ToString(CultureInfo.InvariantCulture)
                + ", \"root\": { \"type\": \"Wait\", \"seconds\": "
                + seconds.ToString("R", CultureInfo.InvariantCulture)
                + " } } ] }";
            var tree = new BehaviorTestHandlers().Tree(json, 1);

            for (var i = 0; i < running; i++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Running), "tick " + i);
            }

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(BehaviorTestHandlers.RunningTicksUntilDone(tree, 100), Is.EqualTo(running), "the wait starts over after it finishes");
        }

        [Test]
        public void ARandomWaitIsTheSameForTheSameSeed()
        {
            const string json = "{ \"trees\": [ { \"id\": \"w\", \"root\": { \"type\": \"Wait\", \"seconds\": 0.2, \"randomSeconds\": 0.5 } } ] }";
            var first = new BehaviorTestHandlers().Tree(json, 1);
            var second = new BehaviorTestHandlers().Tree(json, 1);

            var waits = new int[2];
            for (var i = 0; i < waits.Length; i++)
            {
                waits[i] = BehaviorTestHandlers.RunningTicksUntilDone(first, 100);
                Assert.That(BehaviorTestHandlers.RunningTicksUntilDone(second, 100), Is.EqualTo(waits[i]), "cycle " + i);
            }

            Assert.That(waits, Is.EqualTo(_seededWaits), "2 ticks and 0 to 5 more picked by the seed-1 random");
        }

        [Test]
        public void ARandomWaitStaysBetweenItsSecondsAndItsSecondsPlusTheRandomPart()
        {
            const string json = "{ \"trees\": [ { \"id\": \"w\", \"root\": { \"type\": \"Wait\", \"seconds\": 0.2, \"randomSeconds\": 0.5 } } ] }";

            for (var seed = 0; seed < 20; seed++)
            {
                var tree = new BehaviorTestHandlers().Tree(json, seed);
                Assert.That(BehaviorTestHandlers.RunningTicksUntilDone(tree, 100), Is.InRange(2, 7), "seed " + seed);
            }
        }

        [Test]
        public void AnInvertSwapsSuccessAndFailure()
        {
            var test = new BehaviorTestHandlers();

            Assert.That(test.Tree(BehaviorNodeSpec.Invert(BehaviorNodeSpec.Condition("always"))).Tick(), Is.EqualTo(BehaviorStatus.Failure));
            Assert.That(test.Tree(BehaviorNodeSpec.Invert(Never())).Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(test.Tree(BehaviorNodeSpec.Invert(BehaviorNodeSpec.Wait(1f))).Tick(), Is.EqualTo(BehaviorStatus.Running));
        }

        [Test]
        public void ARepeatRunsItsChildCountTimesOnePerTick()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(BehaviorNodeSpec.Repeat(Record("r"), 3));

            Assert.That(BehaviorTestHandlers.Run(tree, 3), Is.EqualTo(_runningRunningSuccess));
            Assert.That(test.Records, Is.EqualTo(_threeRecords));
            Assert.That(test.Ticks, Is.EqualTo(_recordTicks), "the context carries the tick number");
        }

        [Test]
        public void ARepeatWithoutACountKeepsRunning()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(BehaviorNodeSpec.RepeatForever(Record("r")));

            Assert.That(BehaviorTestHandlers.Run(tree, 50), Has.All.EqualTo(BehaviorStatus.Running));
            Assert.That(test.Records, Has.Count.EqualTo(50));
        }

        [Test]
        public void ARepeatFailsWhenItsChildFails()
        {
            var tree = new BehaviorTestHandlers().Tree(BehaviorNodeSpec.RepeatForever(Never()));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Failure));
        }

        [Test]
        public void ASequenceStopsAtTheFirstFailureAndASelectorAtTheFirstSuccess()
        {
            var test = new BehaviorTestHandlers();

            Assert.That(test.Tree(BehaviorNodeSpec.Sequence(new[] { Record("a"), Never(), Record("b") })).Tick(), Is.EqualTo(BehaviorStatus.Failure));
            Assert.That(test.Tree(BehaviorNodeSpec.Selector(new[] { Never(), Record("c"), Record("d") })).Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(test.Tree(BehaviorNodeSpec.Selector(new[] { Never(), Never() })).Tick(), Is.EqualTo(BehaviorStatus.Failure));
            Assert.That(test.Records, Is.EqualTo(_firstSuccessAndFailure));
        }

        [Test]
        public void AParallelSucceedsWhenAllItsChildrenHaveSucceeded()
        {
            var tree = new BehaviorTestHandlers().Tree(BehaviorNodeSpec.Parallel(new[] { BehaviorNodeSpec.Condition("always"), BehaviorNodeSpec.Wait(0.2f) }));

            Assert.That(BehaviorTestHandlers.Run(tree, 3), Is.EqualTo(_runningRunningSuccess));
        }

        [Test]
        public void AParallelFailsOnTheFirstFailureAndHaltsTheRunningChildren()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(BehaviorNodeSpec.Parallel(new[] { Hold(), Never() }));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Failure));
            Assert.That(test.Halts, Is.EqualTo(1));
            Assert.That(tree.IsRunning, Is.False);
        }

        [Test]
        public void AParallelThatSucceedsOnOneHaltsTheOthers()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(BehaviorNodeSpec.Parallel(new[] { Hold(), BehaviorNodeSpec.Wait(0.1f) }, BehaviorParallelPolicy.One, BehaviorParallelPolicy.One));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Running));
            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Success));
            Assert.That(test.Holds, Is.EqualTo(2));
            Assert.That(test.Halts, Is.EqualTo(1));
        }

        [Test]
        public void AParallelPicksFailureWhenBothRulesAreMetInOneTick()
        {
            var tree = new BehaviorTestHandlers().Tree(
                BehaviorNodeSpec.Parallel(new[] { BehaviorNodeSpec.Condition("always"), Never() }, BehaviorParallelPolicy.One, BehaviorParallelPolicy.One));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Failure));
        }

        [Test]
        public void AParallelWhoseChildrenAllFinishWithoutMeetingARuleFails()
        {
            var tree = new BehaviorTestHandlers().Tree(
                BehaviorNodeSpec.Parallel(new[] { BehaviorNodeSpec.Condition("always"), Never() }, BehaviorParallelPolicy.All, BehaviorParallelPolicy.All));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Failure));
        }

        [Test]
        public void ResetHaltsTheRunningActionOnce()
        {
            var test = new BehaviorTestHandlers();
            var tree = test.Tree(BehaviorNodeSpec.Sequence(new[] { Record("a"), Hold() }));

            Assert.That(tree.Tick(), Is.EqualTo(BehaviorStatus.Running));
            Assert.That(tree.IsRunning, Is.True);

            tree.Reset();
            tree.Reset();

            Assert.That(test.Halts, Is.EqualTo(1));
            Assert.That(tree.IsRunning, Is.False);
            Assert.That(tree.LastStatus, Is.Null);

            tree.Tick();
            Assert.That(test.Records, Has.Count.EqualTo(2), "the sequence starts again from its first child");
        }

        [Test]
        public void AdvanceRunsTheFixedTicksTheSecondsCoverAndCapsALongStall()
        {
            var test = new BehaviorTestHandlers();
            var tree = new BehaviorTree(new BehaviorTreeSpec("t", BehaviorNodeSpec.RepeatForever(Record("r")), 10, 5), test.Handlers, 1);

            Assert.That(tree.Advance(0.25f), Is.EqualTo(2));
            Assert.That(tree.Advance(0.05f), Is.EqualTo(1), "the half tick left over adds up");
            Assert.That(tree.Advance(0f), Is.EqualTo(0));
            Assert.That(tree.Advance(10f), Is.EqualTo(5), "a stall runs at most maxTicksPerAdvance ticks");
            Assert.That(tree.Advance(0.05f), Is.EqualTo(0), "the ticks over the cap are dropped");
            Assert.That(tree.TickCount, Is.EqualTo(8));
            Assert.That(test.Records, Has.Count.EqualTo(8));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void AdvanceRejectsABrokenDelta(float delta)
        {
            var tree = new BehaviorTestHandlers().Tree(BehaviorNodeSpec.Wait(1f));

            Assert.Throws<ArgumentOutOfRangeException>(() => tree.Advance(delta));
        }

        [Test]
        public void ATreeWithHandlersThatAreNotAddedIsRejectedWithEveryMissingKey()
        {
            var root = BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Condition("unknown-condition"),
                BehaviorNodeSpec.Action("record"),
                BehaviorNodeSpec.Action("unknown-action"),
            });

            var e = Assert.Throws<ArgumentException>(() => new BehaviorTree(new BehaviorTreeSpec("t", root), new BehaviorTestHandlers().Handlers, 1));

            Assert.That(e.Message, Does.Contain("condition 'unknown-condition'"));
            Assert.That(e.Message, Does.Contain("action 'unknown-action'"));
            Assert.That(e.Message, Does.Not.Contain("'record'"));
        }

        [Test]
        public void AnActionThatReturnsAnUndefinedStatusIsRejected()
        {
            var tree = new BehaviorTestHandlers().Tree(BehaviorNodeSpec.Action("status"));
            tree.Blackboard.SetInt("status", 7);

            Assert.Throws<InvalidOperationException>(() => tree.Tick());
        }

        [Test]
        public void TheSameKeyCannotBeAddedTwice()
        {
            var handlers = new BehaviorHandlers();
            handlers.AddCondition("c", (context, args) => true);
            handlers.AddAction("a", (context, args) => BehaviorStatus.Success);

            Assert.Throws<ArgumentException>(() => handlers.AddCondition("c", (context, args) => false));
            Assert.Throws<ArgumentException>(() => handlers.AddAction("a", (context, args) => BehaviorStatus.Failure));
            Assert.Throws<ArgumentException>(() => handlers.AddAction(" ", (context, args) => BehaviorStatus.Failure));
            Assert.That(handlers.HasCondition("a"), Is.False, "conditions and actions are looked up separately");
        }

        private static BehaviorNodeSpec Record(string name)
        {
            return BehaviorNodeSpec.Action("record", new BehaviorArgs(new[] { new KeyValuePair<string, BlackboardValue>("name", BlackboardValue.FromText(name)) }));
        }

        private static BehaviorNodeSpec Never()
        {
            return BehaviorNodeSpec.Condition("always", new BehaviorArgs(new[] { new KeyValuePair<string, BlackboardValue>("value", BlackboardValue.FromBool(false)) }));
        }

        private static BehaviorNodeSpec Hold()
        {
            return BehaviorNodeSpec.Action("hold");
        }
    }
}
