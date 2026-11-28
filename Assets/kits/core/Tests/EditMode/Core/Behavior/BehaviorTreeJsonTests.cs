using System.Linq;
using System.Text;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class BehaviorTreeJsonTests
    {
        private const string _source = "behavior-trees.json";

        private static readonly string[] _ids = { "guard", "idle" };
        private static readonly string[] _treeItems = { "id", "ticksPerSecond", "maxTicksPerAdvance", "root" };
        private static readonly string[] _leafItems = { "type", "key", "args" };
        private static readonly string[] _waitItems = { "type", "seconds", "randomSeconds" };
        private static readonly string[] _conditionKeys = { "sees-enemy", "low-health" };
        private static readonly string[] _actionKeys = { "attack", "flee" };
        private static readonly string[] _argKeys = { "target", "range", "spread", "loud" };

        [Test]
        public void ParseReadsEveryTreeAndNodeKind()
        {
            const string text = @"{
  ""trees"": [
    {
      ""id"": ""guard"",
      ""ticksPerSecond"": 20,
      ""maxTicksPerAdvance"": 3,
      ""root"": {
        ""type"": ""Selector"",
        ""children"": [
          {
            ""type"": ""Parallel"",
            ""succeedOn"": ""One"",
            ""failOn"": ""All"",
            ""children"": [
              { ""type"": ""Condition"", ""key"": ""sees-enemy"" },
              { ""type"": ""Action"", ""key"": ""attack"", ""args"": { ""target"": ""player"", ""range"": 5, ""spread"": 0.25, ""loud"": true } }
            ]
          },
          {
            ""type"": ""Sequence"",
            ""children"": [
              { ""type"": ""Invert"", ""child"": { ""type"": ""Condition"", ""key"": ""low-health"" } },
              { ""type"": ""Repeat"", ""count"": 2, ""child"": { ""type"": ""Wait"", ""seconds"": 1.5, ""randomSeconds"": 0.5 } },
              { ""type"": ""Repeat"", ""child"": { ""type"": ""Action"", ""key"": ""flee"" } }
            ]
          }
        ]
      }
    },
    { ""id"": ""idle"", ""root"": { ""type"": ""Wait"", ""seconds"": 1 } }
  ]
}";

            var trees = BehaviorTreeJson.Parse(text, _source);

            Assert.That(trees.Select(t => t.Id), Is.EqualTo(_ids));

            var guard = trees[0];
            Assert.That(guard.TicksPerSecond, Is.EqualTo(20));
            Assert.That(guard.MaxTicksPerAdvance, Is.EqualTo(3));
            Assert.That(guard.ConditionKeys, Is.EqualTo(_conditionKeys));
            Assert.That(guard.ActionKeys, Is.EqualTo(_actionKeys));

            var root = guard.Root;
            Assert.That(root.Kind, Is.EqualTo(BehaviorNodeKind.Selector));
            Assert.That(root.Children, Has.Count.EqualTo(2));

            var parallel = root.Children[0];
            Assert.That(parallel.Kind, Is.EqualTo(BehaviorNodeKind.Parallel));
            Assert.That(parallel.SucceedOn, Is.EqualTo(BehaviorParallelPolicy.One));
            Assert.That(parallel.FailOn, Is.EqualTo(BehaviorParallelPolicy.All));
            Assert.That(parallel.Children[0].Kind, Is.EqualTo(BehaviorNodeKind.Condition));
            Assert.That(parallel.Children[0].Args.Keys, Is.Empty);

            var attack = parallel.Children[1];
            Assert.That(attack.Kind, Is.EqualTo(BehaviorNodeKind.Action));
            Assert.That(attack.Key, Is.EqualTo("attack"));
            Assert.That(attack.Args.Keys, Is.EqualTo(_argKeys));
            Assert.That(attack.Args.GetText("target", null), Is.EqualTo("player"));
            Assert.That(attack.Args.GetInt("range", 0), Is.EqualTo(5));
            Assert.That(attack.Args.GetFloat("range", 0f), Is.EqualTo(5f), "a whole number is read as a float too");
            Assert.That(attack.Args.GetFloat("spread", 0f), Is.EqualTo(0.25f));
            Assert.That(attack.Args.GetBool("loud", false), Is.True);

            var sequence = root.Children[1];
            Assert.That(sequence.Kind, Is.EqualTo(BehaviorNodeKind.Sequence));
            Assert.That(sequence.Children[0].Kind, Is.EqualTo(BehaviorNodeKind.Invert));
            Assert.That(sequence.Children[0].Children.Single().Key, Is.EqualTo("low-health"));

            var repeat = sequence.Children[1];
            Assert.That(repeat.Kind, Is.EqualTo(BehaviorNodeKind.Repeat));
            Assert.That(repeat.Count, Is.EqualTo(2));
            Assert.That(repeat.RepeatsForever, Is.False);
            Assert.That(repeat.Children[0].Seconds, Is.EqualTo(1.5f));
            Assert.That(repeat.Children[0].RandomSeconds, Is.EqualTo(0.5f));

            Assert.That(sequence.Children[2].RepeatsForever, Is.True, "a repeat without a count does not stop");

            var idle = trees[1];
            Assert.That(idle.TicksPerSecond, Is.EqualTo(BehaviorTreeSpec.DefaultTicksPerSecond));
            Assert.That(idle.MaxTicksPerAdvance, Is.EqualTo(BehaviorTreeSpec.DefaultMaxTicksPerAdvance));
            Assert.That(idle.Root.RandomSeconds, Is.EqualTo(0f));
            Assert.That(idle.ConditionKeys, Is.Empty);
        }

        [Test]
        public void ParallelPoliciesDefaultToSucceedOnAllAndFailOnOne()
        {
            var tree = BehaviorTreeJson.Parse(
                "{ \"trees\": [ { \"id\": \"p\", \"root\": { \"type\": \"Parallel\", \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 } ] } } ] }",
                _source)[0];

            Assert.That(tree.Root.SucceedOn, Is.EqualTo(BehaviorParallelPolicy.All));
            Assert.That(tree.Root.FailOn, Is.EqualTo(BehaviorParallelPolicy.One));
        }

        [Test]
        public void AFileWithoutTheListReadsAsNoTrees()
        {
            Assert.That(BehaviorTreeJson.Parse("{}", _source), Is.Empty);
            Assert.That(BehaviorTreeJson.Parse("{ \"trees\": [] }", _source), Is.Empty);
        }

        [Test]
        public void ADeepTreeFitsInTheNestingLimit()
        {
            const int levels = 30;
            var text = new StringBuilder("{ \"trees\": [ { \"id\": \"deep\", \"root\": ");
            for (var i = 0; i < levels; i++)
            {
                text.Append("{ \"type\": \"Invert\", \"child\": ");
            }

            text.Append("{ \"type\": \"Wait\", \"seconds\": 0 }");
            text.Append('}', levels);
            text.Append(" } ] }");

            var node = BehaviorTreeJson.Parse(text.ToString(), _source)[0].Root;
            var depth = 0;
            while (node.Kind == BehaviorNodeKind.Invert)
            {
                node = node.Children[0];
                depth++;
            }

            Assert.That(depth, Is.EqualTo(levels));
            Assert.That(node.Kind, Is.EqualTo(BehaviorNodeKind.Wait));
        }

        [Test]
        public void ATreeDeeperThanTheNestingLimitIsRejected()
        {
            var text = new StringBuilder("{ \"trees\": [ { \"id\": \"deep\", \"root\": ");
            for (var i = 0; i < BehaviorTreeJson.MaxDepth; i++)
            {
                text.Append("{ \"type\": \"Invert\", \"child\": ");
            }

            text.Append("{ \"type\": \"Wait\", \"seconds\": 0 }");
            text.Append('}', BehaviorTreeJson.MaxDepth);
            text.Append(" } ] }");

            var e = Assert.Throws<TuningJsonException>(() => BehaviorTreeJson.Parse(text.ToString(), _source));

            Assert.That(e.Message, Does.Contain("not valid JSON"));
        }

        [TestCase("{ \"tree\": [] }", "tree")]
        [TestCase("{ \"trees\": {} }", "trees")]
        [TestCase("{ \"trees\": [ { \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].id")]
        [TestCase("{ \"trees\": [ { \"id\": \" \", \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].id")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"ticksPerSecond\": 0, \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].ticksPerSecond")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"ticksPerSecond\": 2.5, \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].ticksPerSecond")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"maxTicksPerAdvance\": 0, \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].maxTicksPerAdvance")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\" } ] }", "trees[0].root")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"name\": \"T\", \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[0].name")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": [] } ] }", "trees[0].root")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": {} } ] }", "trees[0].root.type")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Loop\" } } ] }", "trees[0].root.type")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"0\" } } ] }", "trees[0].root.type")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": 0, \"label\": \"x\" } } ] }", "trees[0].root.label")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Sequence\" } } ] }", "trees[0].root.children")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Sequence\", \"children\": [] } } ] }", "trees[0].root.children")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Selector\", \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 }, {} ] } } ] }", "trees[0].root.children[1].type")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Sequence\", \"seconds\": 1, \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 } ] } } ] }", "trees[0].root.seconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Sequence\", \"succeedOn\": \"One\", \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 } ] } } ] }", "trees[0].root.succeedOn")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Parallel\", \"succeedOn\": \"Most\", \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 } ] } } ] }", "trees[0].root.succeedOn")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Parallel\", \"failOn\": 1, \"children\": [ { \"type\": \"Wait\", \"seconds\": 0 } ] } } ] }", "trees[0].root.failOn")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Condition\" } } ] }", "trees[0].root.key")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Condition\", \"key\": \" \" } } ] }", "trees[0].root.key")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": 3 } } ] }", "trees[0].root.key")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": \"a\", \"args\": [] } } ] }", "trees[0].root.args")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": \"a\", \"args\": { \"range\": { \"min\": 1 } } } } ] }", "trees[0].root.args.range")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": \"a\", \"args\": { \"range\": null } } } ] }", "trees[0].root.args.range")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": \"a\", \"args\": { \"\": 1 } } } ] }", "trees[0].root.args.")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Action\", \"key\": \"a\", \"args\": { \"range\": 1e40 } } } ] }", "trees[0].root.args.range")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\" } } ] }", "trees[0].root.seconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": -1 } } ] }", "trees[0].root.seconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": \"1\" } } ] }", "trees[0].root.seconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": 1, \"randomSeconds\": -0.5 } } ] }", "trees[0].root.randomSeconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Repeat\" } } ] }", "trees[0].root.child")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Repeat\", \"count\": 0, \"child\": { \"type\": \"Wait\", \"seconds\": 0 } } } ] }", "trees[0].root.count")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Repeat\", \"count\": null, \"child\": { \"type\": \"Wait\", \"seconds\": 0 } } } ] }", "trees[0].root.count")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Repeat\", \"count\": 1.5, \"child\": { \"type\": \"Wait\", \"seconds\": 0 } } } ] }", "trees[0].root.count")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Invert\", \"child\": { \"type\": \"Wait\", \"seconds\": -1 } } } ] }", "trees[0].root.child.seconds")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Invert\", \"count\": 1, \"child\": { \"type\": \"Wait\", \"seconds\": 0 } } } ] }", "trees[0].root.count")]
        [TestCase("{ \"trees\": [ { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": 0 } }, { \"id\": \"t\", \"root\": { \"type\": \"Wait\", \"seconds\": 0 } } ] }", "trees[1].id")]
        public void ABrokenItemIsRejectedWithItsPath(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => BehaviorTreeJson.Parse(text, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Message, Does.Contain(_source));
        }

        [Test]
        public void TextThatIsNotJsonIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => BehaviorTreeJson.Parse("{ \"trees\": [", _source));

            Assert.That(e.Message, Does.Contain("not valid JSON"));
            Assert.That(e.Item, Is.Null);
        }

        [Test]
        public void TheItemNamesMatchTheConstructorArgumentsSoErrorsPointAtTheItem()
        {
            Assert.That(BehaviorTreeJson.TreeItemNames, Is.EqualTo(_treeItems));
            Assert.That(BehaviorTreeJson.NodeItemNames(BehaviorNodeKind.Action), Is.EqualTo(_leafItems));
            Assert.That(BehaviorTreeJson.NodeItemNames(BehaviorNodeKind.Wait), Is.EqualTo(_waitItems));
        }
    }
}
