using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunJsonTests
    {
        private static readonly string[] _rarities = { "common", "rare" };
        private static readonly string[] _needsBlade = { "blade" };
        private static readonly string[] _needsMerchant = { "merchant" };

        [Test]
        public void TheMapTheRewardsAndTheUnlocksAreRead()
        {
            var spec = RunFixture.Spec();

            Assert.That(spec.Map.LayerCount, Is.EqualTo(7));
            Assert.That(spec.Map.MinRooms, Is.EqualTo(2));
            Assert.That(spec.Map.MaxRooms, Is.EqualTo(4));
            Assert.That(spec.Map.MaxLinks, Is.EqualTo(2));
            Assert.That(spec.Map.StartKind, Is.EqualTo(RunMapSpec.DefaultStartKind));
            Assert.That(spec.Map.EndKind, Is.EqualTo(RunMapSpec.DefaultEndKind));
            Assert.That(spec.Map.Kinds.Count, Is.EqualTo(4));
            Assert.That(spec.Map.FindKind("fight").Weight, Is.EqualTo(6.0));
            Assert.That(spec.Map.FindKind("fight").MinLayer, Is.EqualTo(RunRoomKind.DefaultMinLayer));
            Assert.That(spec.Map.FindKind("fight").MaxLayer, Is.EqualTo(RunRoomKind.DefaultMaxLayer));
            Assert.That(spec.Map.FindKind("rest").MinLayer, Is.EqualTo(2));
            Assert.That(spec.Map.FindKind("rest").MaxLayer, Is.EqualTo(4));
            Assert.That(spec.Map.FindKind("shop").Unlock, Is.EqualTo("merchant"));
            Assert.That(spec.Map.FindKind("fight").Unlock, Is.Empty);

            Assert.That(spec.Rewards.OfferCount, Is.EqualTo(3));
            Assert.That(spec.Rewards.Rarities, Is.EqualTo(_rarities));
            Assert.That(spec.Rewards.Candidates.Count, Is.EqualTo(7));
            Assert.That(spec.Rewards.Find("blade").MaxCount, Is.EqualTo(2));
            Assert.That(spec.Rewards.Find("blade").Rarity, Is.EqualTo("common"));
            Assert.That(spec.Rewards.Find("blade-plus").Requires, Is.EqualTo(_needsBlade));
            Assert.That(spec.Rewards.Find("crown").Unlock, Is.EqualTo("relics"));
            Assert.That(spec.Rewards.Find("charm").Rarity, Is.Empty);
            Assert.That(spec.Rewards.Find("charm").MaxCount, Is.EqualTo(RunRewardCandidate.DefaultMaxCount));
            Assert.That(spec.Rewards.Find("cursed").Weight, Is.Zero);

            Assert.That(spec.Unlocks.Count, Is.EqualTo(2));
            Assert.That(spec.FindUnlock("merchant").Cost, Is.EqualTo(5));
            Assert.That(spec.FindUnlock("merchant").Requires, Is.Empty);
            Assert.That(spec.FindUnlock("relics").Requires, Is.EqualTo(_needsMerchant));
        }

        [Test]
        public void AnEmptyFileKeepsTheDefaults()
        {
            var spec = RunJson.Parse("{}", "run.json");

            Assert.That(spec.Map.LayerCount, Is.EqualTo(RunMapSpec.DefaultLayerCount));
            Assert.That(spec.Map.Kinds, Is.EqualTo(RunMapSpec.DefaultKinds));
            Assert.That(spec.Rewards.OfferCount, Is.EqualTo(RunRewardSpec.DefaultOfferCount));
            Assert.That(spec.Rewards.Candidates, Is.Empty);
            Assert.That(spec.Unlocks, Is.Empty);
        }

        [TestCase("{\"map\": {\"kinds\": [{\"id\": \"shop\", \"unlock\": \"ghost\"}]}}", "map.kinds[0].unlock")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"unlock\": \"ghost\"}]}}", "rewards.candidates[0].unlock")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\"}, {\"id\": \"b\", \"requires\": [\"ghost\"]}]}}", "rewards.candidates[1].requires")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"requires\": [\"b\"]}, {\"id\": \"b\", \"requires\": [\"a\"]}]}}", "rewards.candidates[0].requires")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"requires\": [\"a\"]}]}}", "rewards.candidates[0].requires")]
        [TestCase("{\"rewards\": {\"rarities\": [\"common\"], \"candidates\": [{\"id\": \"a\", \"rarity\": \"epic\"}]}}", "rewards.candidates[0].rarity")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"rarity\": \"epic\"}]}}", "rewards.candidates[0].rarity")]
        [TestCase("{\"rewards\": {\"rarities\": [\"common\", \"common\"], \"candidates\": [{\"id\": \"a\"}]}}", "rewards.rarities")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\"}, {\"id\": \"a\"}]}}", "rewards.candidates[1].id")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"maxCount\": 0}]}}", "rewards.candidates[0].maxCount")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"weight\": -1}]}}", "rewards.candidates[0].weight")]
        [TestCase("{\"rewards\": {\"offerCount\": 0}}", "rewards.offerCount")]
        [TestCase("{\"unlocks\": [{\"id\": \"a\", \"requires\": [\"ghost\"]}]}", "unlocks[0].requires")]
        [TestCase("{\"unlocks\": [{\"id\": \"a\", \"requires\": [\"c\"]}, {\"id\": \"b\", \"requires\": [\"a\"]}, {\"id\": \"c\", \"requires\": [\"b\"]}]}", "unlocks[0].requires")]
        [TestCase("{\"unlocks\": [{\"id\": \"a\"}, {\"id\": \"a\"}]}", "unlocks[1].id")]
        [TestCase("{\"unlocks\": [{\"id\": \"a\", \"cost\": -1}]}", "unlocks[0].cost")]
        [TestCase("{\"map\": {\"minRooms\": 2, \"maxRooms\": 5, \"maxLinks\": 2}}", "map.maxRooms")]
        [TestCase("{\"map\": {\"minRooms\": 3, \"maxRooms\": 2}}", "map.maxRooms")]
        [TestCase("{\"map\": {\"minRooms\": 0}}", "map.minRooms")]
        [TestCase("{\"map\": {\"maxLinks\": 0}}", "map.maxLinks")]
        [TestCase("{\"map\": {\"layerCount\": 1}}", "map.layerCount")]
        [TestCase("{\"map\": {\"layerCount\": 4, \"kinds\": [{\"id\": \"fight\", \"maxLayer\": 1}]}}", "map.kinds")]
        [TestCase("{\"map\": {\"kinds\": [{\"id\": \"fight\", \"minLayer\": 3, \"maxLayer\": 2}]}}", "map.kinds[0].maxLayer")]
        [TestCase("{\"map\": {\"kinds\": [{\"id\": \"fight\"}, {\"id\": \"fight\"}]}}", "map.kinds[1].id")]
        [TestCase("{\"map\": {\"kinds\": [{\"weight\": 1}]}}", "map.kinds[0].id")]
        [TestCase("{\"map\": {\"startKind\": \" \"}}", "map.startKind")]
        [TestCase("{\"map\": {\"rooms\": 3}}", "map.rooms")]
        [TestCase("{\"rewards\": {\"candidates\": [{\"id\": \"a\", \"name\": \"Blade\"}]}}", "rewards.candidates[0].name")]
        [TestCase("{\"run\": {}}", "run")]
        public void ABadItemIsRefusedWithItsName(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => RunJson.Parse(text, "run.json"));

            Assert.That(e.Item, Is.EqualTo(item), e.Message);
        }

        [Test]
        public void ACycleNamesTheUnlocksOnIt()
        {
            const string text = "{\"unlocks\": [{\"id\": \"a\", \"requires\": [\"b\"]}, {\"id\": \"b\", \"requires\": [\"a\"]}]}";

            var e = Assert.Throws<TuningJsonException>(() => RunJson.Parse(text, "run.json"));

            Assert.That(e.Message, Does.Contain("a -> b -> a"));
        }

        [Test]
        public void AnUnknownReferenceNamesTheMissingId()
        {
            const string text = "{\"map\": {\"kinds\": [{\"id\": \"shop\", \"unlock\": \"ghost\"}]}}";

            var e = Assert.Throws<TuningJsonException>(() => RunJson.Parse(text, "run.json"));

            Assert.That(e.Message, Does.Contain("'shop'"));
            Assert.That(e.Message, Does.Contain("'ghost'"));
        }

        [Test]
        public void TextThatIsNotJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => RunJson.Parse("{", "run.json"));
        }
    }
}
