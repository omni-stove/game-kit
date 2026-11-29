using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DialogueJsonTests
    {
        internal const string Text = "{\"dialogues\": [{\"id\": \"king\", \"start\": \"greet\", \"nodes\": ["
            + "{\"id\": \"intro\", \"lineKey\": \"line.king.intro\", \"next\": \"greet\"},"
            + "{\"id\": \"greet\", \"speakerKey\": \"speaker.king\", \"lineKey\": \"line.king.greet\", \"next\": \"bye\", \"choices\": ["
            + "  {\"lineKey\": \"choice.king.weather\", \"next\": \"bye\"},"
            + "  {\"lineKey\": \"choice.king.dragon\", \"next\": \"dragon\","
            + "   \"conditions\": [{\"flag\": \"heardRumor\"}],"
            + "   \"changes\": [{\"flag\": \"askedKing\"}, {\"flag\": \"favor\", \"operation\": \"add\", \"value\": 2}]},"
            + "  {\"lineKey\": \"choice.king.reward\", \"conditions\": [{\"flag\": \"dragonsSlain\", \"comparison\": \"greater\", \"value\": 0}]}"
            + "]},"
            + "{\"id\": \"dragon\", \"speakerKey\": \"speaker.king\", \"lineKey\": \"line.king.dragon\", \"next\": \"bye\"},"
            + "{\"id\": \"bye\", \"speakerKey\": \"speaker.king\", \"lineKey\": \"line.king.bye\"}"
            + "]}]}";

        [Test]
        public void TheNodesAndChoicesAreRead()
        {
            var spec = DialogueJson.Parse(Text, "dialogues.json");
            var king = spec.Find("king");

            Assert.That(king.Start, Is.EqualTo("greet"));
            Assert.That(king.Nodes.Count, Is.EqualTo(4));

            var intro = king.FindNode("intro");
            Assert.That(intro.SpeakerKey, Is.Empty);
            Assert.That(intro.Choices, Is.Empty);

            var greet = king.FindNode("greet");
            Assert.That(greet.SpeakerKey, Is.EqualTo("speaker.king"));
            Assert.That(greet.LineKey, Is.EqualTo("line.king.greet"));
            Assert.That(greet.Next, Is.EqualTo("bye"));
            Assert.That(greet.Choices.Count, Is.EqualTo(3));

            var dragon = greet.Choices[1];
            Assert.That(dragon.LineKey, Is.EqualTo("choice.king.dragon"));
            Assert.That(dragon.Next, Is.EqualTo("dragon"));
            Assert.That(dragon.Conditions[0].Flag, Is.EqualTo("heardRumor"));
            Assert.That(dragon.Conditions[0].Comparison, Is.EqualTo(StoryFlagCondition.DefaultComparison));
            Assert.That(dragon.Conditions[0].Value, Is.EqualTo(StoryFlagCondition.DefaultValue));
            Assert.That(dragon.Changes[0].Operation, Is.EqualTo(StoryFlagChange.DefaultOperation));
            Assert.That(dragon.Changes[0].Value, Is.EqualTo(StoryFlagChange.DefaultValue));
            Assert.That(dragon.Changes[1].Flag, Is.EqualTo("favor"));
            Assert.That(dragon.Changes[1].Operation, Is.EqualTo(StoryFlagRules.AddKey));
            Assert.That(dragon.Changes[1].Value, Is.EqualTo(2));

            var reward = greet.Choices[2];
            Assert.That(reward.Next, Is.Empty);
            Assert.That(reward.Conditions[0].Comparison, Is.EqualTo(StoryFlagRules.GreaterKey));
            Assert.That(reward.Conditions[0].Value, Is.Zero);
        }

        [Test]
        public void WithoutAStartTheFirstNodeStarts()
        {
            const string text = "{\"dialogues\": [{\"id\": \"sign\", \"nodes\": [{\"id\": \"read\", \"lineKey\": \"line.sign\"}]}]}";

            Assert.That(DialogueJson.Parse(text, "dialogues.json").Find("sign").Start, Is.EqualTo("read"));
        }

        [Test]
        public void AChoiceWithConditionsAndChangesNestedToTheDeepestLevelIsRead()
        {
            const string text = "{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"n\", \"lineKey\": \"l\", \"choices\": ["
                + "{\"lineKey\": \"c\", \"conditions\": [{\"flag\": \"a\"}], \"changes\": [{\"flag\": \"b\"}]}]}]}]}";

            var choice = DialogueJson.Parse(text, "dialogues.json").Find("d").Nodes[0].Choices[0];

            Assert.That(choice.Conditions[0].Flag, Is.EqualTo("a"));
            Assert.That(choice.Changes[0].Flag, Is.EqualTo("b"));
        }

        [Test]
        public void AnEmptyFileHasNoDialogues()
        {
            Assert.That(DialogueJson.Parse("{}", "dialogues.json").Dialogues, Is.Empty);
        }

        [Test]
        public void TheSelectionWrapsUnlessTheFileTurnsItOff()
        {
            Assert.That(DialogueJson.Parse("{}", "dialogues.json").WrapSelection, Is.True);
            Assert.That(DialogueJson.Parse("{\"wrapSelection\": false}", "dialogues.json").WrapSelection, Is.False);
        }

        [Test]
        public void TheGamesOwnKeysAreReadWhenItPassesItsRules()
        {
            const string text = "{\"dialogues\": [{\"id\": \"door\", \"nodes\": [{\"id\": \"look\", \"lineKey\": \"line.door\", \"choices\": ["
                + "{\"lineKey\": \"choice.open\", \"conditions\": [{\"flag\": \"keys\", \"comparison\": \"hasBit\", \"value\": 2}],"
                + " \"changes\": [{\"flag\": \"doors\", \"operation\": \"setBit\", \"value\": 2}]}]}]}]}";
            var rules = StoryFlagRules.Default
                .WithComparison("hasBit", (flag, bit) => (flag & (1 << bit)) != 0)
                .WithOperation("setBit", (flag, bit) => flag | (1 << bit));

            var choice = DialogueJson.Parse(text, "dialogues.json", rules).Find("door").Nodes[0].Choices[0];

            Assert.That(choice.Conditions[0].Comparison, Is.EqualTo("hasBit"));
            Assert.That(choice.Changes[0].Operation, Is.EqualTo("setBit"));
            Assert.Throws<TuningJsonException>(() => DialogueJson.Parse(text, "dialogues.json"));
        }

        [TestCase("{\"wrapSelection\": 1}", "wrapSelection")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": []}]}", "dialogues[0].nodes")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\"}]}", "dialogues[0].nodes")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"start\": \"x\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\"}]}]}", "dialogues[0].start")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"next\": \"x\"}]}]}", "dialogues[0].nodes")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\"}, {\"id\": \"a\", \"lineKey\": \"l\"}]}]}", "dialogues[0].nodes")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"lineKey\": \"c\", \"next\": \"x\"}]}]}]}", "dialogues[0].nodes")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\"}]}]}", "dialogues[0].nodes[0].lineKey")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"text\": \"Hello\"}]}]}", "dialogues[0].nodes[0].text")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"next\": \"a\"}]}]}]}", "dialogues[0].nodes[0].choices[0].lineKey")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"lineKey\": \"c\", \"conditions\": [{\"value\": 1}]}]}]}]}", "dialogues[0].nodes[0].choices[0].conditions[0].flag")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"lineKey\": \"c\", \"conditions\": [{\"flag\": \"f\", \"comparison\": \"same\"}]}]}]}]}", "dialogues[0].nodes[0].choices[0].conditions[0].comparison")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"lineKey\": \"c\", \"changes\": [{\"flag\": \"f\", \"operation\": \"double\"}]}]}]}]}", "dialogues[0].nodes[0].choices[0].changes[0].operation")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\", \"choices\": [{\"lineKey\": \"c\", \"changes\": [{\"flag\": \"f\", \"value\": 1.5}]}]}]}]}", "dialogues[0].nodes[0].choices[0].changes[0].value")]
        [TestCase("{\"dialogues\": [{\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\"}]}, {\"id\": \"d\", \"nodes\": [{\"id\": \"a\", \"lineKey\": \"l\"}]}]}", "dialogues")]
        public void ABadItemIsRefusedWithItsName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => DialogueJson.Parse(text, "dialogues.json"));

            Assert.That(e.Item, Is.EqualTo(item), e.Message);
        }
    }
}
