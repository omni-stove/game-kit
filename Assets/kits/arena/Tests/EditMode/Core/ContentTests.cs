using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentTests
    {
        private static readonly Vector2[] _spawns = { new Vector2(0f, -5f), new Vector2(0f, 5f) };

        [Test]
        public void TheDefaultContentHoldsEveryRobotAndStage()
        {
            var content = Content.Default;

            Assert.That(content.Stages, Is.EqualTo(StageSpec.Defaults));
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True);
            Assert.That(content.HasStage("stage.none"), Is.False);
            Assert.That(content.HasStage(null), Is.False);
            Assert.That(content.FindStage(StageSpec.OpenId).Obstacles, Is.Empty);
            Assert.That(content.StatsOf(RobotCatalog.BastionId).MaxHealth, Is.EqualTo(800));
            Assert.Throws<ArgumentOutOfRangeException>(() => content.FindStage("stage.none"));
            Assert.Throws<ArgumentOutOfRangeException>(() => content.StatsOf("robot.none"));
            Assert.Throws<ArgumentNullException>(() => content.StatsOf(null));
        }

        [Test]
        public void ASpawnInsideAnObstacleOrAgainstAWallIsRefused()
        {
            var blocked = new StageSpec("a", null, 20f, 20f, _spawns, new[] { new StageBox(new Vector3(0f, 1f, 5f), new Vector3(2f, 2f, 2f)) });
            var tight = new StageSpec("a", null, 20f, 20f, new[] { new Vector2(9.75f, 0f), new Vector2(0f, 5f) });
            var overhead = new StageSpec("a", null, 20f, 20f, _spawns, new[] { new StageBox(new Vector3(0f, 6f, 5f), new Vector3(2f, 2f, 2f)) });

            Assert.Throws<ArgumentException>(() => With(blocked));
            Assert.Throws<ArgumentException>(() => With(tight));
            Assert.DoesNotThrow(() => With(overhead), "a box above the robot's height leaves the spawn free");
        }

        [Test]
        public void ContentThatCannotHoldAMatchIsRefused()
        {
            var stage = new StageSpec("a", null, 20f, 20f, _spawns);
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, PartCatalog.Default, new RobotCatalog(Array.Empty<RobotSpec>()), new[] { stage }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, Array.Empty<StageSpec>()));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { stage, stage }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, new StageSpec[] { null }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, new PartCatalog(Array.Empty<PartSpec>()), RobotCatalog.Default, new[] { stage }));
            Assert.Throws<ArgumentNullException>(() => new Content(null, PartCatalog.Default, RobotCatalog.Default, new[] { stage }));
            Assert.Throws<ArgumentNullException>(() => new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, null));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackToItsDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new Source("{}", "tuning"), new Source("{}", "parts"), new Source(null, "robots"), new Source("{ \"stages\": [] }", "stages"), problems);

            Assert.That(content.Stages, Is.SameAs(StageSpec.Defaults));
            Assert.That(content.Robots, Is.SameAs(RobotCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo(Log.SourceMissing("robots")));
            Assert.That(problems[1], Does.StartWith(Log.Tag).And.Contain("stages"));
        }

        [Test]
        public void FilesThatDoNotFitTogetherFallBackToTheDefaultsForAll()
        {
            var problems = new List<string>();
            var stages = "{ \"stages\": [ { \"id\": \"a\", \"width\": 20, \"depth\": 20, \"spawns\": [[0, -5], [0, 5]] } ] }";

            // 半径 6 の機体は、壁から 5 しか離れていない出る位置に収まらない。
            var content = ContentJson.Read(
                new Source("{ \"robotRadius\": 6, \"robotHeight\": 12 }", "tuning"),
                new Source("{}", "parts"),
                new Source("{}", "robots"),
                new Source(stages, "stages"),
                problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("stage 'a'"));
            Assert.Throws<ArgumentNullException>(() => ContentJson.Read(default, default, default, default, null));
        }

        private static Content With(StageSpec stage)
        {
            return new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, new[] { stage });
        }
    }
}
