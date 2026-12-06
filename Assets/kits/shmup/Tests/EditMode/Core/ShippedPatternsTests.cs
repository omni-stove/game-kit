using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    // キットの Resources/Shmup/patterns.json を Id で引いて撃ち、各型の弾の数と向きを確かめる。弾数や角度はこの JSON から読むので、
    // JSON を書き換えるとここが期待する値と食い違って落ちる。
    public sealed class ShippedPatternsTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Vector2 _origin = new Vector2(0f, 0f);

        private static readonly float[] _ringHeadings = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
        private static readonly float[] _fanHeadings = { 240f, 255f, 270f, 285f, 300f };
        private static readonly float[] _spiralFirstHeadings = { 0f, 90f, 180f, 270f };
        private static readonly float[] _spiralSecondHeadings = { 10f, 100f, 190f, 280f };

        private PatternCatalog _catalog;
        private BulletPool _pool;

        [SetUp]
        public void SetUp()
        {
            _catalog = PatternJson.Parse(File.ReadAllText(PathOf("patterns.json")), "patterns.json");
            _pool = new BulletPool(1024, new PlayArea(new Vector2(-1000f, -1000f), new Vector2(1000f, 1000f)));
        }

        [Test]
        public void TheShippedPatternsAreAllFound()
        {
            Assert.That(_catalog.Patterns, Has.Count.EqualTo(5));
            Assert.That(_catalog.Contains("ring"), Is.True);
            Assert.That(_catalog.Contains("aimed"), Is.True);
            Assert.That(_catalog.Contains("fan"), Is.True);
            Assert.That(_catalog.Contains("spiral"), Is.True);
            Assert.That(_catalog.Contains("opening"), Is.True);
        }

        [Test]
        public void TheRingFiresEightBullets45DegreesApart()
        {
            var player = new PatternPlayer(_catalog, "ring");

            var fired = player.Step(_origin, new Vector2(0f, -100f), _pool);

            Assert.That(fired, Is.EqualTo(8));
            Assert.That(_pool.Count, Is.EqualTo(8));
            for (var i = 0; i < _ringHeadings.Length; i++)
            {
                Assert.That(_pool.HeadingDegreesOf(i), Is.EqualTo(_ringHeadings[i]).Within(_tolerance), "bullet " + i);
                Assert.That(_pool.SpeedOf(i), Is.EqualTo(120f), "bullet " + i);
                Assert.That(_pool.RadiusOf(i), Is.EqualTo(4f), "bullet " + i);
                Assert.That(_pool.VisualIdOf(i), Is.EqualTo("bullet.round"), "bullet " + i);
                Assert.That(_pool.PositionOf(i), Is.EqualTo(_origin), "bullet " + i);
            }

            Assert.That(player.Finished, Is.True);
        }

        [Test]
        public void TheAimedPatternFiresAtWhereThePlayerWasWhenItFired()
        {
            var player = new PatternPlayer(_catalog, "aimed");

            Assert.That(player.Step(_origin, new Vector2(100f, 0f), _pool), Is.EqualTo(1));
            Assert.That(_pool.HeadingDegreesOf(0), Is.EqualTo(0f).Within(_tolerance));

            // 間隔 0.25 秒は 1/60 秒の刻みで 15 刻み目。その間は撃たない。
            var above = new Vector2(0f, 100f);
            for (var i = 1; i < 15; i++)
            {
                Assert.That(player.Step(_origin, above, _pool), Is.Zero, "step " + i);
            }

            Assert.That(player.Step(_origin, above, _pool), Is.EqualTo(1));
            Assert.That(_pool.Count, Is.EqualTo(2));
            Assert.That(_pool.HeadingDegreesOf(0), Is.EqualTo(0f).Within(_tolerance), "the first bullet keeps the old aim");
            Assert.That(_pool.HeadingDegreesOf(1), Is.EqualTo(90f).Within(_tolerance));
            Assert.That(_pool.SpeedOf(1), Is.EqualTo(180f));
            Assert.That(_pool.VisualIdOf(1), Is.EqualTo("bullet.needle"));
            Assert.That(player.Volleys, Is.EqualTo(2));
            Assert.That(player.Finished, Is.False, "three volleys are written");
        }

        [Test]
        public void TheFanSpreadsFiveBulletsOver60DegreesAroundStraightDown()
        {
            var player = new PatternPlayer(_catalog, "fan");

            Assert.That(player.Step(_origin, new Vector2(50f, 50f), _pool), Is.EqualTo(5));
            for (var i = 0; i < _fanHeadings.Length; i++)
            {
                Assert.That(_pool.HeadingDegreesOf(i), Is.EqualTo(_fanHeadings[i]).Within(_tolerance), "bullet " + i);
            }
        }

        [Test]
        public void TheSpiralTurnsTenDegreesEachVolley()
        {
            var player = new PatternPlayer(_catalog, "spiral");
            var target = new Vector2(0f, -100f);

            Assert.That(player.Step(_origin, target, _pool), Is.EqualTo(4));
            Assert.That(player.Step(_origin, target, _pool), Is.Zero);
            Assert.That(player.Step(_origin, target, _pool), Is.Zero);

            // 間隔 0.05 秒は 3 刻み目。
            Assert.That(player.Step(_origin, target, _pool), Is.EqualTo(4));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(_pool.HeadingDegreesOf(i), Is.EqualTo(_spiralFirstHeadings[i]).Within(_tolerance), "first volley " + i);
                Assert.That(_pool.HeadingDegreesOf(4 + i), Is.EqualTo(_spiralSecondHeadings[i]).Within(_tolerance), "second volley " + i);
            }
        }

        [Test]
        public void TheSpiralEndsAfterItsRepeats()
        {
            var player = new PatternPlayer(_catalog, "spiral");

            var steps = 0;
            while (!player.Finished && steps < 1000)
            {
                player.Step(_origin, _origin, _pool);
                steps++;
            }

            Assert.That(player.Volleys, Is.EqualTo(36));
            Assert.That(_pool.Count, Is.EqualTo(36 * 4));

            // 36 回目の斉射は 35 × 3 刻み目なので、その刻みを含めて 106 回。
            Assert.That(steps, Is.EqualTo(106));
        }

        [Test]
        public void TheOpeningPlaysItsStepsAfterTheirDelays()
        {
            var player = new PatternPlayer(_catalog, "opening");
            var target = new Vector2(0f, 100f);

            Assert.That(player.Step(_origin, target, _pool), Is.EqualTo(8), "the ring starts at once");

            // 0.5 秒は 30 刻み目、1 秒は 60 刻み目。
            for (var i = 1; i < 30; i++)
            {
                Assert.That(player.Step(_origin, target, _pool), Is.Zero, "step " + i);
            }

            Assert.That(player.Step(_origin, target, _pool), Is.EqualTo(1), "the aimed pattern starts at 0.5 s");
            Assert.That(_pool.HeadingDegreesOf(8), Is.EqualTo(90f).Within(_tolerance));

            var fired = 0;
            for (var i = 31; i < 60; i++)
            {
                fired += player.Step(_origin, target, _pool);
            }

            Assert.That(fired, Is.EqualTo(1), "the second aimed volley comes 0.25 s after the first");
            Assert.That(player.Finished, Is.False);

            Assert.That(player.Step(_origin, target, _pool), Is.EqualTo(1 + 5), "the third aimed volley and the fan land on the same step");
            Assert.That(_pool.Count, Is.EqualTo(8 + 3 + 5));
            Assert.That(player.Finished, Is.True);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "shmup", "Resources", "Shmup", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/shmup exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
