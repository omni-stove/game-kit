using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MusicCueTests
    {
        [Test]
        public void TheDefaultCueIsSilence()
        {
            Assert.That(default(MusicCue), Is.EqualTo(MusicCue.None));
        }

        [Test]
        public void EachSceneHasItsOwnCue()
        {
            Assert.That(
                new[] { MusicCue.None, MusicCue.Menu, MusicCue.Match, MusicCue.Victory, MusicCue.Defeat, MusicCue.MatchEnd },
                Is.Unique);
        }
    }
}
