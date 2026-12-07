using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class BehaviorVocabularyTests
    {
        private const string _subject = "a test guard";

        private static readonly string[] _conditionKeys = { "near", "hurt" };
        private static readonly string[] _actionKeys = { "walk", "aim", "idle" };
        private static readonly string[] _walkArgs = { "speed", "margin" };
        private static readonly string[] _hands = { "left", "right" };
        private static readonly string[] _repeatedHand = { "left", "left" };
        private static readonly string[] _nullHand = { "left", null };

        [Test]
        public void TheKeysKeepTheirOrderAndAreMatchedCaseByCase()
        {
            var vocabulary = Guard();

            Assert.That(vocabulary.Subject, Is.EqualTo(_subject));
            Assert.That(vocabulary.ConditionKeys, Is.EqualTo(_conditionKeys));
            Assert.That(vocabulary.ActionKeys, Is.EqualTo(_actionKeys));
            Assert.That(vocabulary.IsCondition("near"), Is.True);
            Assert.That(vocabulary.IsCondition("walk"), Is.False);
            Assert.That(vocabulary.IsAction("walk"), Is.True);
            Assert.That(vocabulary.IsAction("Walk"), Is.False);
            Assert.That(vocabulary.IsAction(null), Is.False);
            Assert.That(vocabulary.ConditionOf("hurt").ArgNames, Is.EqualTo(Lines("fraction")));
            Assert.That(vocabulary.ActionOf("walk").ArgNames, Is.EqualTo(_walkArgs));
            Assert.That(vocabulary.ActionOf("near"), Is.Null);
            Assert.That(vocabulary.ConditionOf(null), Is.Null);
        }

        [Test]
        public void ATreeOfKnownKeysAndGoodArgsPasses()
        {
            var tree = new BehaviorTreeSpec("guard", BehaviorNodes.Selector(
                BehaviorNodes.Sequence(
                    BehaviorNodes.Condition("near", BehaviorNodes.Arg("distance", 1e-4f)),
                    BehaviorNodes.Condition("hurt", BehaviorNodes.Arg("fraction", 1f)),
                    BehaviorNodes.Action("walk", BehaviorNodes.Arg("speed", 2f), BehaviorNodes.Arg("margin", 0f))),
                BehaviorNodes.Action("aim", BehaviorNodes.Arg("hand", "right")),
                BehaviorNodes.Action("walk"),
                BehaviorNodeSpec.Wait(0.5f),
                BehaviorNodes.Action("idle")));

            Assert.DoesNotThrow(() => Guard().Check(tree));
            Assert.That(Guard().ProblemsOf(tree), Is.Empty);
        }

        [Test]
        public void AnIntArgCountsAsANumber()
        {
            var tree = Tree(BehaviorNodeSpec.Condition("near", new BehaviorArgs(new[]
            {
                new KeyValuePair<string, BlackboardValue>("distance", BlackboardValue.FromInt(3)),
            })));

            Assert.That(Guard().ProblemsOf(tree), Is.Empty);
        }

        [Test]
        public void AnUnknownConditionNamesEveryKnownCondition()
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Condition("seen")));

            Assert.That(problems, Is.EqualTo(Lines("unknown condition 'seen' (known: near, hurt)")));
        }

        [Test]
        public void AnUnknownActionNamesEveryKnownAction()
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Action("fly")));

            Assert.That(problems, Is.EqualTo(Lines("unknown action 'fly' (known: walk, aim, idle)")));
        }

        [Test]
        public void AConditionKeyIsUnknownAsAnAction()
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Action("near")));

            Assert.That(problems, Is.EqualTo(Lines("unknown action 'near' (known: walk, aim, idle)")));
        }

        [Test]
        public void AnUnknownArgNamesTheKnownArgsOnlyWhenThereAreSome()
        {
            var withArgs = Guard().ProblemsOf(Tree(BehaviorNodes.Action("walk", BehaviorNodes.Arg("range", 1f))));
            var withoutArgs = Guard().ProblemsOf(Tree(BehaviorNodes.Action("idle", BehaviorNodes.Arg("range", 1f))));

            Assert.That(withArgs, Is.EqualTo(Lines("'walk' has no arg 'range' (known: speed, margin)")));
            Assert.That(withoutArgs, Is.EqualTo(Lines("'idle' has no arg 'range'")));
        }

        [TestCase("distance", 0f, "'near' arg 'distance' must be positive, but is 0")]
        [TestCase("distance", -0.5f, "'near' arg 'distance' must be positive, but is -0.5")]
        [TestCase("distance", float.PositiveInfinity, "'near' arg 'distance' must be positive, but is Infinity")]
        public void APositiveArgRefusesZeroNegativeAndInfinity(string arg, float value, string expected)
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Condition("near", BehaviorNodes.Arg(arg, value))));

            Assert.That(problems, Is.EqualTo(Lines(expected)));
        }

        [TestCase(1e-4f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void AFractionArgTakesAboveZeroUpToOne(float value)
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Condition("hurt", BehaviorNodes.Arg("fraction", value))));

            Assert.That(problems, Is.Empty);
        }

        [TestCase(0f, "'hurt' arg 'fraction' must be greater than 0 and at most 1, but is 0")]
        [TestCase(1.001f, "'hurt' arg 'fraction' must be greater than 0 and at most 1, but is 1.001")]
        [TestCase(-0.5f, "'hurt' arg 'fraction' must be greater than 0 and at most 1, but is -0.5")]
        public void AFractionArgRefusesZeroAndAboveOne(float value, string expected)
        {
            var problems = Guard().ProblemsOf(Tree(BehaviorNodes.Condition("hurt", BehaviorNodes.Arg("fraction", value))));

            Assert.That(problems, Is.EqualTo(Lines(expected)));
        }

        [Test]
        public void AnArgOfZeroOrMoreTakesZeroButNotLess()
        {
            var zero = Guard().ProblemsOf(Tree(BehaviorNodes.Action("walk", BehaviorNodes.Arg("margin", 0f))));
            var negative = Guard().ProblemsOf(Tree(BehaviorNodes.Action("walk", BehaviorNodes.Arg("margin", -0.1f))));

            Assert.That(zero, Is.Empty);
            Assert.That(negative, Is.EqualTo(Lines("'walk' arg 'margin' must be 0 or more, but is -0.1")));
        }

        [Test]
        public void ANumberArgRefusesTextAndTrueOrFalse()
        {
            var text = Guard().ProblemsOf(Tree(BehaviorNodes.Condition("near", BehaviorNodes.Arg("distance", "far"))));
            var flag = Guard().ProblemsOf(Tree(BehaviorNodeSpec.Condition("near", new BehaviorArgs(new[]
            {
                new KeyValuePair<string, BlackboardValue>("distance", BlackboardValue.FromBool(true)),
            }))));

            Assert.That(text, Is.EqualTo(Lines("'near' arg 'distance' must be a number, but is \"far\"")));
            Assert.That(flag, Is.EqualTo(Lines("'near' arg 'distance' must be a number, but is true")));
        }

        [Test]
        public void ATextArgTakesOnlyItsListedTexts()
        {
            var unknown = Guard().ProblemsOf(Tree(BehaviorNodes.Action("aim", BehaviorNodes.Arg("hand", "both"))));
            var number = Guard().ProblemsOf(Tree(BehaviorNodes.Action("aim", BehaviorNodes.Arg("hand", 1f))));
            var cased = Guard().ProblemsOf(Tree(BehaviorNodes.Action("aim", BehaviorNodes.Arg("hand", "Left"))));

            Assert.That(unknown, Is.EqualTo(Lines("'aim' arg 'hand' must be one of left, right, but is \"both\"")));
            Assert.That(number, Is.EqualTo(Lines("'aim' arg 'hand' must be one of left, right, but is 1")));
            Assert.That(cased, Has.Count.EqualTo(1));
        }

        [Test]
        public void CheckLooksIntoEveryChildAndListsEveryProblemInOrder()
        {
            var tree = new BehaviorTreeSpec("guard", BehaviorNodes.Selector(
                BehaviorNodes.Sequence(BehaviorNodes.Condition("seen"), BehaviorNodeSpec.Wait(0.5f)),
                BehaviorNodeSpec.Invert(BehaviorNodes.Action("fly")),
                BehaviorNodeSpec.Repeat(BehaviorNodes.Action("walk", BehaviorNodes.Arg("speed", 0f), BehaviorNodes.Arg("range", 1f)), 2)));

            var message = Assert.Throws<ArgumentException>(() => Guard().Check(tree)).Message;

            Assert.That(message, Does.StartWith(
                "behavior tree 'guard' cannot drive a test guard: "
                + "unknown condition 'seen' (known: near, hurt); "
                + "unknown action 'fly' (known: walk, aim, idle); "
                + "'walk' arg 'speed' must be positive, but is 0; "
                + "'walk' has no arg 'range' (known: speed, margin)"));
        }

        [Test]
        public void CheckAndProblemsOfNeedATree()
        {
            Assert.Throws<ArgumentNullException>(() => Guard().Check(null));
            Assert.Throws<ArgumentNullException>(() => Guard().ProblemsOf(null));
        }

        [Test]
        public void TheVocabularyRefusesABrokenTable()
        {
            var empty = Array.Empty<BehaviorKeySpec>();
            var walk = new[] { new BehaviorKeySpec("walk"), new BehaviorKeySpec("walk") };
            var nullKey = new BehaviorKeySpec[] { null };

            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorVocabulary(null, empty, empty));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorVocabulary(" ", empty, empty));
            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorVocabulary(_subject, null, empty));
            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorVocabulary(_subject, empty, null));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorVocabulary(_subject, empty, walk));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorVocabulary(_subject, nullKey, empty));
            Assert.DoesNotThrow(() => _ = new BehaviorVocabulary(_subject, new[] { walk[0] }, new[] { walk[0] }), "a key may be both a condition and an action");
        }

        [Test]
        public void AKeySpecRefusesABlankKeyAndRepeatedArgs()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorKeySpec(null));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorKeySpec(" "));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorKeySpec("walk", BehaviorArgRule.Positive("speed"), BehaviorArgRule.AtLeastZero("speed")));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorKeySpec("walk", BehaviorArgRule.Positive("speed"), null));
            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorKeySpec("walk", (IEnumerable<BehaviorArgRule>)null));

            var spec = new BehaviorKeySpec("walk", BehaviorArgRule.Positive("speed"));
            Assert.That(spec.ArgOf("speed").Name, Is.EqualTo("speed"));
            Assert.That(spec.ArgOf("Speed"), Is.Null);
            Assert.That(new BehaviorKeySpec("idle").Args, Is.Empty);
        }

        [Test]
        public void ArgRulesDescribeWhatTheyTake()
        {
            Assert.That(BehaviorArgRule.Positive("a").Requirement, Is.EqualTo("positive"));
            Assert.That(BehaviorArgRule.AtLeastZero("a").Requirement, Is.EqualTo("0 or more"));
            Assert.That(BehaviorArgRule.Fraction("a").Requirement, Is.EqualTo("greater than 0 and at most 1"));
            Assert.That(BehaviorArgRule.Number("a", 1f, true, 5f, false).Requirement, Is.EqualTo("1 or more and less than 5"));
            Assert.That(BehaviorArgRule.Number("a", -2.5f, false, float.PositiveInfinity, false).Requirement, Is.EqualTo("greater than -2.5"));
            Assert.That(BehaviorArgRule.OneOf("a", _hands).Requirement, Is.EqualTo("one of left, right"));
            Assert.That(BehaviorArgRule.OneOf("a", _hands).Texts, Is.EqualTo(_hands));
            Assert.That(BehaviorArgRule.OneOf("a", _hands).IsText, Is.True);
            Assert.That(BehaviorArgRule.Positive("a").IsText, Is.False);
            Assert.That(BehaviorArgRule.Positive("a").Texts, Is.Empty);
        }

        [Test]
        public void AGeneralNumberRuleKeepsItsEdges()
        {
            var rule = BehaviorArgRule.Number("a", 1f, true, 5f, false);

            Assert.That(rule.Accepts(BlackboardValue.FromFloat(1f)), Is.True);
            Assert.That(rule.Accepts(BlackboardValue.FromInt(4)), Is.True);
            Assert.That(rule.Accepts(BlackboardValue.FromFloat(0.999f)), Is.False);
            Assert.That(rule.Accepts(BlackboardValue.FromFloat(5f)), Is.False);
            Assert.That(rule.Accepts(BlackboardValue.FromFloat(float.NaN)), Is.False);
            Assert.That(rule.Problem(BlackboardValue.FromFloat(2f)), Is.Null);
            Assert.That(rule.Problem(BlackboardValue.FromFloat(5f)), Is.EqualTo("must be 1 or more and less than 5, but is 5"));
        }

        [Test]
        public void ArgRulesRefuseBrokenSettings()
        {
            Assert.Throws<ArgumentNullException>(() => BehaviorArgRule.Positive(null));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.Positive(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorArgRule.Number("a", float.NaN, false, 1f, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorArgRule.Number("a", float.NegativeInfinity, false, 1f, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorArgRule.Number("a", 0f, false, float.NaN, true));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.Number("a", 2f, true, 1f, true));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.Number("a", 1f, false, 1f, true));
            Assert.DoesNotThrow(() => BehaviorArgRule.Number("a", 1f, true, 1f, true));
            Assert.Throws<ArgumentNullException>(() => BehaviorArgRule.OneOf("a", (IEnumerable<string>)null));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.OneOf("a", Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.OneOf("a", _repeatedHand));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.OneOf("a", _nullHand));
            Assert.Throws<ArgumentException>(() => BehaviorArgRule.OneOf(" ", _hands));
        }

        [Test]
        public void TheNodeBuildersMakeTheSameNodesAsTheSpecFactories()
        {
            var condition = BehaviorNodes.Condition("near", BehaviorNodes.Arg("distance", 2f));
            var action = BehaviorNodes.Action("aim", BehaviorNodes.Arg("hand", "left"));
            var sequence = BehaviorNodes.Sequence(condition, action);
            var selector = BehaviorNodes.Selector(sequence, BehaviorNodes.Action("idle"));

            Assert.That(condition.Kind, Is.EqualTo(BehaviorNodeKind.Condition));
            Assert.That(condition.Key, Is.EqualTo("near"));
            Assert.That(condition.Args.GetFloat("distance", 0f), Is.EqualTo(2f));
            Assert.That(action.Kind, Is.EqualTo(BehaviorNodeKind.Action));
            Assert.That(action.Args.GetText("hand", null), Is.EqualTo("left"));
            Assert.That(BehaviorNodes.Action("idle").Args.Count, Is.Zero);
            Assert.That(sequence.Kind, Is.EqualTo(BehaviorNodeKind.Sequence));
            Assert.That(sequence.Children, Is.EqualTo(new[] { condition, action }).AsCollection);
            Assert.That(selector.Kind, Is.EqualTo(BehaviorNodeKind.Selector));
            Assert.That(selector.Children[0], Is.SameAs(sequence));
            Assert.Throws<ArgumentException>(() => BehaviorNodes.Action("walk", BehaviorNodes.Arg("speed", 1f), BehaviorNodes.Arg("speed", 2f)));
        }

        [Test]
        public void ParseOrReadsTheFileAndFallsBackOnlyWhenItHasNoTrees()
        {
            var fallback = Array.AsReadOnly(new[] { Tree(BehaviorNodes.Action("idle")) });

            var read = BehaviorTreeJson.ParseOr(
                "{ \"trees\": [ { \"id\": \"guard\", \"root\": { \"type\": \"Action\", \"key\": \"walk\", \"args\": { \"speed\": 4 } } } ] }",
                "behaviors.json",
                fallback);

            Assert.That(read, Has.Count.EqualTo(1));
            Assert.That(read[0].Id, Is.EqualTo("guard"));
            Assert.That(read[0].Root.Args.GetInt("speed", 0), Is.EqualTo(4));
            Assert.That(BehaviorTreeJson.ParseOr("{ \"trees\": [] }", "behaviors.json", fallback), Is.SameAs(fallback));
            Assert.That(BehaviorTreeJson.ParseOr("{}", "behaviors.json", fallback), Is.SameAs(fallback));
            Assert.Throws<ArgumentNullException>(() => BehaviorTreeJson.ParseOr("{}", "behaviors.json", null));
        }

        [Test]
        public void ParseOrStillRefusesAFileThatDoesNotRead()
        {
            var fallback = Array.AsReadOnly(new[] { Tree(BehaviorNodes.Action("idle")) });

            Assert.That(() => BehaviorTreeJson.ParseOr("{ \"trees\": [", "behaviors.json", fallback), Throws.Exception);
        }

        private static BehaviorVocabulary Guard()
        {
            return new BehaviorVocabulary(
                _subject,
                new[]
                {
                    new BehaviorKeySpec("near", BehaviorArgRule.Positive("distance")),
                    new BehaviorKeySpec("hurt", BehaviorArgRule.Fraction("fraction")),
                },
                new[]
                {
                    new BehaviorKeySpec("walk", BehaviorArgRule.Positive("speed"), BehaviorArgRule.AtLeastZero("margin")),
                    new BehaviorKeySpec("aim", BehaviorArgRule.OneOf("hand", _hands)),
                    new BehaviorKeySpec("idle"),
                });
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static string[] Lines(params string[] lines)
        {
            return lines;
        }

        private static BehaviorTreeSpec Tree(BehaviorNodeSpec root)
        {
            return new BehaviorTreeSpec("guard", root);
        }
    }
}
