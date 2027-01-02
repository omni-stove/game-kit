using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StashSaveTests
    {
        private const string _ammo = "5e6f7a8b-9c0d-4e1f-8a2b-4c5d6e7f8091";
        private const string _bandage = "6f7a8b9c-0d1e-4f2a-9b3c-5d6e7f8091a2";

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"stacks\":[{\"itemId\":\"" + _ammo + "\",\"count\":30},{\"itemId\":\"" + _bandage + "\",\"count\":2}]}";

            var stacks = StashSave.FromJson(saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(StashSave.ToJson(stacks), Is.EqualTo(saved));
        }

        [TestCase("{\"version\":2,\"stacks\":[]}", "the saved stash has an unknown version: version 2 is newer than the current version 1")]
        [TestCase("{\"version\":0,\"stacks\":[]}", "the saved stash has an unknown version: version 0 is older than the oldest readable version 1")]
        [TestCase("{\"stacks\":[]}", "the saved stash has an unknown version: the save has no integer 'version'")]
        public void AnUnreadableVersionIsRefusedWithWhatWasWrong(string text, string expected)
        {
            var stacks = StashSave.FromJson(text, out var problem);

            Assert.That(stacks, Is.Null);
            Assert.That(problem, Is.EqualTo(expected));
        }
    }
}
