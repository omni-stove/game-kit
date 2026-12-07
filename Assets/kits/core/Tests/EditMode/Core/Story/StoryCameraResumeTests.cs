using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryCameraResumeTests
    {
        private static StoryScript Script()
        {
            return new StoryScript("opening", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a")),
                new StoryCommand(StoryCutsceneCommands.CutsceneId, new StoryCutscene("intro")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.b")),
                new StoryCommand(StoryCutsceneCommands.ShotId, new StoryShot("intro", "close")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.c")),
                new StoryCommand(StoryCommands.JumpId, new StoryJump("top")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.d"), "top"),
            });
        }

        [Test]
        public void TheNearestCameraCommandAtOrBeforeTheIndexIsFound()
        {
            var script = Script();

            Assert.That(StoryCameraResume.Find(script, 1), Is.SameAs(script.Commands[1]));
            Assert.That(StoryCameraResume.Find(script, 2), Is.SameAs(script.Commands[1]));
            Assert.That(StoryCameraResume.Find(script, 3), Is.SameAs(script.Commands[3]));
            Assert.That(StoryCameraResume.Find(script, 4), Is.SameAs(script.Commands[3]));
        }

        [Test]
        public void TheSearchGoesBackInCommandOrderWithoutFollowingJumps()
        {
            var script = Script();

            // line.d には jump からしか来ないが、並び順で前にある shot を返す。
            Assert.That(StoryCameraResume.Find(script, 6), Is.SameAs(script.Commands[3]));
            Assert.That(StoryCameraResume.Find(script, script.Commands.Count), Is.SameAs(script.Commands[3]));
        }

        [Test]
        public void NothingIsFoundBeforeTheFirstCameraCommand()
        {
            Assert.That(StoryCameraResume.Find(Script(), 0), Is.Null);
            Assert.That(StoryCameraResume.Find(new StoryScript("empty", Array.Empty<StoryCommand>()), 0), Is.Null);
        }

        [Test]
        public void ABadArgumentIsRefused()
        {
            var script = Script();

            Assert.Throws<ArgumentNullException>(() => StoryCameraResume.Find(null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => StoryCameraResume.Find(script, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => StoryCameraResume.Find(script, script.Commands.Count + 1));
        }
    }
}
