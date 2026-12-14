using System;
using System.Numerics;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class PatternPlayerTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly PlayArea _wide = new PlayArea(new Vector2(-1000f, -1000f), new Vector2(1000f, 1000f));

        private static readonly float[] _aimedFanHeadings = { 80f, 90f, 100f };

        private static readonly float[] _fullFanHeadings = { 90f, 135f, 180f, 225f, 270f, 315f, 0f, 45f };

        private static readonly float[] _fullAimedHeadings = { 225f, 315f, 45f, 135f };

        [Test]
        public void AnAimedSpreadCentersOnThePlayer()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("a", PatternKind.Aimed, count: 3, spread: 20f) });
            var pool = new BulletPool(8, _wide);

            new PatternPlayer(catalog, "a").Step(new Vector2(10f, 10f), new Vector2(10f, 60f), pool);

            Assert.That(pool.Count, Is.EqualTo(3));
            for (var i = 0; i < _aimedFanHeadings.Length; i++)
            {
                Assert.That(pool.HeadingDegreesOf(i), Is.EqualTo(_aimedFanHeadings[i]).Within(_tolerance), "bullet " + i);
                Assert.That(pool.PositionOf(i), Is.EqualTo(new Vector2(10f, 10f)), "bullet " + i);
            }
        }

        [Test]
        public void AFanSpreadOverTheFullCircleSplitsItWithoutDoublingTheEnds()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("f", PatternKind.Fan, count: 8, spread: 360f) });
            var pool = new BulletPool(16, _wide);

            new PatternPlayer(catalog, "f").Step(Vector2.Zero, Vector2.Zero, pool);

            Assert.That(pool.Count, Is.EqualTo(8));
            for (var i = 0; i < _fullFanHeadings.Length; i++)
            {
                Assert.That(pool.HeadingDegreesOf(i), Is.EqualTo(_fullFanHeadings[i]).Within(_tolerance), "bullet " + i);
            }
        }

        [Test]
        public void AnAimedSpreadOverTheFullCircleSplitsItAroundThePlayer()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("a", PatternKind.Aimed, count: 4, spread: 360f) });
            var pool = new BulletPool(8, _wide);

            new PatternPlayer(catalog, "a").Step(Vector2.Zero, new Vector2(50f, 50f), pool);

            Assert.That(pool.Count, Is.EqualTo(4));
            for (var i = 0; i < _fullAimedHeadings.Length; i++)
            {
                Assert.That(pool.HeadingDegreesOf(i), Is.EqualTo(_fullAimedHeadings[i]).Within(_tolerance), "bullet " + i);
            }
        }

        [Test]
        public void AnAimedPatternOnTopOfThePlayerFiresAlongItsAngle()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("a", PatternKind.Aimed, angle: 45f) });
            var pool = new BulletPool(8, _wide);

            new PatternPlayer(catalog, "a").Step(Vector2.Zero, Vector2.Zero, pool);

            Assert.That(pool.HeadingDegreesOf(0), Is.EqualTo(45f).Within(_tolerance));
        }

        [Test]
        public void ARepeatWithNoIntervalFiresEveryVolleyAtOnce()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("r", PatternKind.Ring, count: 4, repeat: 3) });
            var pool = new BulletPool(32, _wide);
            var player = new PatternPlayer(catalog, "r");

            Assert.That(player.Step(Vector2.Zero, Vector2.Zero, pool), Is.EqualTo(12));
            Assert.That(player.Finished, Is.True);
            Assert.That(player.Step(Vector2.Zero, Vector2.Zero, pool), Is.Zero);
        }

        [Test]
        public void AFullPoolFiresOnlyWhatFits()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("r", PatternKind.Ring, count: 8) });
            var pool = new BulletPool(5, _wide);

            Assert.That(new PatternPlayer(catalog, "r").Step(Vector2.Zero, Vector2.Zero, pool), Is.EqualTo(5));
            Assert.That(pool.Dropped, Is.EqualTo(3));
        }

        [Test]
        public void RestartPlaysThePatternAgain()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("r", PatternKind.Ring, count: 2) });
            var pool = new BulletPool(8, _wide);
            var player = new PatternPlayer(catalog, "r");
            player.Step(Vector2.Zero, Vector2.Zero, pool);

            player.Restart();

            Assert.That(player.Finished, Is.False);
            Assert.That(player.Step(Vector2.Zero, Vector2.Zero, pool), Is.EqualTo(2));
        }

        [Test]
        public void ANestedSequencePlaysItsInnerSteps()
        {
            var catalog = new PatternCatalog(new[]
            {
                new Pattern("r", PatternKind.Ring, count: 2),
                new Pattern("inner", PatternKind.Sequence, steps: new[] { new PatternStep("r", 0f) }),
                new Pattern("outer", PatternKind.Sequence, steps: new[] { new PatternStep("inner", 0f), new PatternStep("r", 0f) }),
            });
            var pool = new BulletPool(8, _wide);
            var player = new PatternPlayer(catalog, "outer");

            Assert.That(player.Step(Vector2.Zero, Vector2.Zero, pool), Is.EqualTo(4));
            Assert.That(player.Finished, Is.True);
        }

        [Test]
        public void AnUnknownIdIsRefused()
        {
            var catalog = new PatternCatalog(new[] { new Pattern("r", PatternKind.Ring) });

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new PatternPlayer(catalog, "missing"));
        }

        [Test]
        public void SequencesThatContainEachOtherAreRefused()
        {
            var a = new Pattern("a", PatternKind.Sequence, steps: new[] { new PatternStep("b", 0f) });
            var b = new Pattern("b", PatternKind.Sequence, steps: new[] { new PatternStep("a", 1f) });

            var e = Assert.Throws<ArgumentException>(() => _ = new PatternCatalog(new[] { a, b }));

            Assert.That(e.Message, Does.Contain("a > b > a"));
        }
    }
}
