using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class QuestJsonTests
    {
        private static readonly string[] _wolfRewards = { "reward.gold.small", "reward.xp" };
        private static readonly string[] _firstQuest = { "first-steps" };
        private static readonly string[] _withFish = { "fish", "talk" };

        private const string _text = "{\"quests\": ["
            + "{\"id\": \"first-steps\", \"objectives\": [{\"id\": \"elder\", \"kind\": \"talk\", \"target\": \"elder\"}]},"
            + "{\"id\": \"wolves\", \"nameKey\": \"quest.wolves\", \"prerequisites\": [\"first-steps\"],"
            + " \"rewardKeys\": [\"reward.gold.small\", \"reward.xp\"], \"autoComplete\": false,"
            + " \"objectives\": [{\"id\": \"hunt\", \"kind\": \"defeat\", \"target\": \"wolf\", \"count\": 3},"
            + " {\"id\": \"pelts\", \"kind\": \"collect\", \"count\": 2}]}"
            + "]}";

        [Test]
        public void TheQuestsAndTheirObjectivesAreRead()
        {
            var spec = QuestJson.Parse(_text, "quests.json");

            Assert.That(spec.Quests.Count, Is.EqualTo(2));
            Assert.That(spec.ObjectiveKinds, Is.EqualTo(QuestSpec.DefaultObjectiveKinds));

            var first = spec.Find("first-steps");
            Assert.That(first.Prerequisites, Is.Empty);
            Assert.That(first.RewardKeys, Is.Empty);
            Assert.That(first.DisplayNameKey, Is.Empty);
            Assert.That(first.AutoComplete, Is.EqualTo(QuestDefinition.DefaultAutoComplete));
            Assert.That(first.Objectives[0].Count, Is.EqualTo(QuestObjective.DefaultCount));

            var wolves = spec.Find("wolves");
            Assert.That(wolves.DisplayNameKey, Is.EqualTo("quest.wolves"));
            Assert.That(wolves.Prerequisites, Is.EqualTo(_firstQuest));
            Assert.That(wolves.RewardKeys, Is.EqualTo(_wolfRewards));
            Assert.That(wolves.AutoComplete, Is.False);
            Assert.That(wolves.Objectives.Count, Is.EqualTo(2));
            Assert.That(wolves.FindObjective("hunt").Kind, Is.EqualTo("defeat"));
            Assert.That(wolves.FindObjective("hunt").Target, Is.EqualTo("wolf"));
            Assert.That(wolves.FindObjective("hunt").Count, Is.EqualTo(3));
            Assert.That(wolves.FindObjective("pelts").Target, Is.Empty);
        }

        [Test]
        public void AnEmptyFileKeepsTheDefaults()
        {
            var spec = QuestJson.Parse("{}", "quests.json");

            Assert.That(spec.Quests, Is.Empty);
            Assert.That(spec.ObjectiveKinds, Is.EqualTo(QuestSpec.DefaultObjectiveKinds));
        }

        [Test]
        public void TheGameCanAddItsOwnObjectiveKinds()
        {
            const string text = "{\"objectiveKinds\": [\"fish\", \"talk\"],"
                + " \"quests\": [{\"id\": \"angler\", \"objectives\": [{\"id\": \"catch\", \"kind\": \"fish\", \"count\": 5}]}]}";

            var spec = QuestJson.Parse(text, "quests.json");

            Assert.That(spec.ObjectiveKinds, Is.EqualTo(_withFish));
            Assert.That(spec.Find("angler").Objectives[0].Kind, Is.EqualTo("fish"));
        }

        [TestCase("{\"quests\": [{\"id\": \"a\", \"objectives\": [{\"id\": \"o\", \"kind\": \"fish\"}]}]}", "quests")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"prerequisites\": [\"missing\"]}]}", "quests")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"prerequisites\": [\"b\"]}, {\"id\": \"b\", \"prerequisites\": [\"a\"]}]}", "quests")]
        [TestCase("{\"quests\": [{\"id\": \"a\"}, {\"id\": \"a\"}]}", "quests")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"prerequisites\": [\"a\"]}]}", "quests[0].prerequisites")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"rewardKeys\": [\"r\", \"r\"]}]}", "quests[0].rewardKeys")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"objectives\": [{\"id\": \"o\", \"kind\": \"talk\"}, {\"id\": \"o\", \"kind\": \"talk\"}]}]}", "quests[0].objectives")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"objectives\": [{\"id\": \"o\", \"kind\": \"talk\", \"count\": 0}]}]}", "quests[0].objectives[0].count")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"objectives\": [{\"id\": \"o\"}]}]}", "quests[0].objectives[0].kind")]
        [TestCase("{\"quests\": [{\"id\": \" \"}]}", "quests[0].id")]
        [TestCase("{\"quests\": [{\"nameKey\": \"q\"}]}", "quests[0].id")]
        [TestCase("{\"quests\": [{\"id\": \"a\", \"reward\": \"r\"}]}", "quests[0].reward")]
        [TestCase("{\"objectiveKinds\": [\"talk\", \"talk\"]}", "objectiveKinds")]
        public void ABadItemIsRefusedWithItsName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => QuestJson.Parse(text, "quests.json"));

            Assert.That(e.Item, Is.EqualTo(item), e.Message);
        }

        [Test]
        public void TextThatIsNotJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => QuestJson.Parse("{", "quests.json"));
        }
    }
}
