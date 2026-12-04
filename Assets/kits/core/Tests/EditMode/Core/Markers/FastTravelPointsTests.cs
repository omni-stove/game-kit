using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FastTravelPointsTests
    {
        private static readonly string[] _combat = { "combat" };
        private static readonly string[] _blankBlockers = { "", " " };

        private static FastTravelSpec Spec()
        {
            return new FastTravelSpec(
                new[]
                {
                    new FastTravelPoint("village", new Vector3(0f, 0f, 0f), 90f, "travel.village", discoveredAtStart: true),
                    new FastTravelPoint("tower", new Vector3(100f, 20f, 0f), -90f, "travel.tower"),
                    new FastTravelPoint("harbor", new Vector3(0f, 0f, 200f)),
                },
                discoverRadius: 5f);
        }

        [Test]
        public void OnlyTheStartPointsAreDiscoveredAtFirst()
        {
            var points = new FastTravelPoints(Spec());

            Assert.That(points.IsDiscovered("village"), Is.True);
            Assert.That(points.IsDiscovered("tower"), Is.False);
            Assert.That(points.IsDiscovered("harbor"), Is.False);
            Assert.That(points.IsDiscovered(null), Is.False);
            Assert.That(points.DiscoveredCount, Is.EqualTo(1));
        }

        [Test]
        public void ADiscoveredPointCanBeTravelledTo()
        {
            var points = new FastTravelPoints(Spec());

            Assert.That(points.Discover("tower"), Is.True);
            Assert.That(points.Discover("tower"), Is.False);

            var refusal = points.Check("tower", null, out var destination, out var blocker);
            Assert.That(refusal, Is.EqualTo(FastTravelRefusal.None));
            Assert.That(destination.Id, Is.EqualTo("tower"));
            Assert.That(destination.Position, Is.EqualTo(new Vector3(100f, 20f, 0f)));
            Assert.That(destination.HeadingDegrees, Is.EqualTo(270f));
            Assert.That(destination.NameKey, Is.EqualTo("travel.tower"));
            Assert.That(blocker, Is.Null);
        }

        [Test]
        public void AnUndiscoveredPointIsRefused()
        {
            var points = new FastTravelPoints(Spec());

            var refusal = points.Check("harbor", null, out var destination, out var blocker);

            Assert.That(refusal, Is.EqualTo(FastTravelRefusal.Undiscovered));
            Assert.That(destination, Is.Null);
            Assert.That(blocker, Is.Null);
        }

        [Test]
        public void ABlockerFromTheCallerRefusesEvenADiscoveredPoint()
        {
            var points = new FastTravelPoints(Spec());

            var refusal = points.Check("village", new[] { " ", null, " combat ", "mounted" }, out var destination, out var blocker);

            Assert.That(refusal, Is.EqualTo(FastTravelRefusal.Blocked));
            Assert.That(destination, Is.Null);
            Assert.That(blocker, Is.EqualTo("combat"));
            Assert.That(points.Check("village", _blankBlockers), Is.EqualTo(FastTravelRefusal.None));
            Assert.That(points.Check("village", Array.Empty<string>()), Is.EqualTo(FastTravelRefusal.None));
        }

        [Test]
        public void AnUndiscoveredPointIsReportedBeforeABlocker()
        {
            var points = new FastTravelPoints(Spec());

            Assert.That(points.Check("harbor", _combat), Is.EqualTo(FastTravelRefusal.Undiscovered));
        }

        [Test]
        public void AnUnknownPointIsRefused()
        {
            var points = new FastTravelPoints(Spec());

            Assert.That(points.Check("castle", null), Is.EqualTo(FastTravelRefusal.UnknownDestination));
            Assert.That(points.Check(null, _combat), Is.EqualTo(FastTravelRefusal.UnknownDestination));
            Assert.That(Assert.Throws<ArgumentException>(() => points.Discover("castle")).ParamName, Is.EqualTo("id"));
        }

        [Test]
        public void WalkingNearAPointDiscoversIt()
        {
            var points = new FastTravelPoints(Spec());

            Assert.That(points.DiscoverNear(new Vector3(94f, 20f, 0f)), Is.Empty);

            var found = points.DiscoverNear(new Vector3(96f, 17f, 0f));
            Assert.That(found.Count, Is.EqualTo(1));
            Assert.That(found[0].Id, Is.EqualTo("tower"));
            Assert.That(points.IsDiscovered("tower"), Is.True);
            Assert.That(points.DiscoverNear(new Vector3(100f, 20f, 0f)), Is.Empty);
        }

        [Test]
        public void TheDiscoveredListFollowsTheTableOrder()
        {
            var points = new FastTravelPoints(Spec());
            points.Discover("harbor");
            points.Discover("tower");

            var discovered = points.Discovered;

            Assert.That(discovered.Count, Is.EqualTo(3));
            Assert.That(discovered[0].Id, Is.EqualTo("village"));
            Assert.That(discovered[1].Id, Is.EqualTo("tower"));
            Assert.That(discovered[2].Id, Is.EqualTo("harbor"));
        }

        [Test]
        public void SavingAndRestoringKeepsTheSameDiscoveries()
        {
            var points = new FastTravelPoints(Spec());
            points.Discover("harbor");
            var saved = points.ToJson();

            Assert.That(saved, Is.EqualTo("{\"version\":1,\"discovered\":[\"village\",\"harbor\"]}"));

            var restored = new FastTravelPoints(Spec());
            Assert.That(restored.TryRestore(saved, out var problem), Is.True, problem);
            Assert.That(problem, Is.Null);
            Assert.That(restored.IsDiscovered("village"), Is.True);
            Assert.That(restored.IsDiscovered("tower"), Is.False);
            Assert.That(restored.IsDiscovered("harbor"), Is.True);
            Assert.That(restored.Check("harbor", null), Is.EqualTo(FastTravelRefusal.None));
            Assert.That(restored.Check("tower", null), Is.EqualTo(FastTravelRefusal.Undiscovered));
            Assert.That(restored.ToJson(), Is.EqualTo(saved));
        }

        [Test]
        public void RestoringReplacesTheDiscoveriesButKeepsTheStartPoints()
        {
            var points = new FastTravelPoints(Spec());
            points.Discover("tower");

            Assert.That(points.TryRestore("{\"version\":1,\"discovered\":[\"harbor\",\"removed\"]}", out var problem), Is.True, problem);

            Assert.That(points.IsDiscovered("village"), Is.True);
            Assert.That(points.IsDiscovered("tower"), Is.False);
            Assert.That(points.IsDiscovered("harbor"), Is.True);
            Assert.That(points.IsDiscovered("removed"), Is.False);
            Assert.That(points.DiscoveredCount, Is.EqualTo(2));
        }

        [Test]
        public void ABrokenSaveIsRefusedAndKeepsTheCurrentDiscoveries()
        {
            var points = new FastTravelPoints(Spec());
            points.Discover("tower");

            Assert.That(points.TryRestore(" ", out var empty), Is.False);
            Assert.That(empty, Is.EqualTo("the saved fast travel points are empty"));
            Assert.That(points.TryRestore("{\"version\":1,", out var notJson), Is.False);
            Assert.That(notJson, Does.StartWith("the saved fast travel points are not valid JSON"));
            Assert.That(points.TryRestore("[]", out var notObject), Is.False);
            Assert.That(notObject, Is.EqualTo("the saved fast travel points are not a JSON object"));
            Assert.That(points.TryRestore("{\"version\":2,\"discovered\":[]}", out var version), Is.False);
            Assert.That(version, Is.EqualTo("the saved fast travel points have an unknown version"));
            Assert.That(points.TryRestore("{\"version\":1}", out var noList), Is.False);
            Assert.That(noList, Is.EqualTo("the saved fast travel points have no discovered list"));
            Assert.That(points.TryRestore("{\"version\":1,\"discovered\":[\"harbor\",3]}", out var notId), Is.False);
            Assert.That(notId, Is.EqualTo("entry 1 of the saved discovered list is not an id"));

            Assert.That(points.IsDiscovered("tower"), Is.True);
            Assert.That(points.IsDiscovered("harbor"), Is.False);
        }

        [Test]
        public void TheSpecRefusesBadPoints()
        {
            var twice = new[] { new FastTravelPoint("a", Vector3.Zero), new FastTravelPoint("a", Vector3.One) };

            Assert.That(Assert.Throws<ArgumentException>(() => new FastTravelSpec(twice)).ParamName, Is.EqualTo("points"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new FastTravelSpec(null, -1f)).ParamName, Is.EqualTo("discoverRadius"));
            Assert.That(Assert.Throws<ArgumentException>(() => new FastTravelPoint(" ", Vector3.Zero)).ParamName, Is.EqualTo("id"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new FastTravelPoint("a", new Vector3(float.NaN, 0f, 0f))).ParamName,
                Is.EqualTo("position"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new FastTravelPoint("a", Vector3.Zero, float.PositiveInfinity)).ParamName,
                Is.EqualTo("headingDegrees"));
            Assert.That(FastTravelSpec.Default.Points, Is.Empty);
            Assert.That(FastTravelSpec.Default.DiscoverRadius, Is.EqualTo(5f));
        }
    }
}
