using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFollowModelTests
    {
        private const float _tolerance = 1e-3f;

        [Test]
        public void TheRemainingDistanceHalvesInTheHalfLife()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0.5f, lookaheadSeconds: 0f, maxLagDistance: 100f));

            var focus = model.Step(new Vector3(10f, 0f, 0f), Vector3.Zero, 0.5f, 1f);

            Assert.That(focus.X, Is.EqualTo(5f).Within(_tolerance));
            Assert.That(focus.Y, Is.Zero);
            Assert.That(focus.Z, Is.Zero);
            Assert.That(model.Current.Velocity.X, Is.GreaterThan(0f), "the spring keeps its speed into the next step");
        }

        [Test]
        public void TheHalfLifeDoesNotDependOnTheFrameRate()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0.5f, lookaheadSeconds: 0f, maxLagDistance: 100f));

            for (var i = 0; i < 30; i++)
            {
                model.Step(new Vector3(0f, -8f, 0f), Vector3.Zero, 0.5f / 30f, 1f);
            }

            Assert.That(model.Focus.Y, Is.EqualTo(-4f).Within(_tolerance));
        }

        [Test]
        public void ZeroHalfLifeFollowsAtOnce()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0f, lookaheadSeconds: 0f));

            var focus = model.Step(new Vector3(1f, 2f, 3f), Vector3.Zero, 1f / 60f, 1f);

            Assert.That(focus, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(model.Current.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TheFocusStaysWhileTheTargetIsInsideTheDeadZone()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0f, deadZoneX: 1f, deadZoneY: 0.5f, lookaheadSeconds: 0f));

            Assert.That(model.Step(new Vector3(0.8f, -0.4f, 0f), Vector3.Zero, 0.1f, 1f), Is.EqualTo(Vector3.Zero));
            Assert.That(model.Step(new Vector3(-1f, 0.5f, 0f), Vector3.Zero, 0.1f, 1f), Is.EqualTo(Vector3.Zero), "the edge is still inside");

            var pushed = model.Step(new Vector3(1.5f, 0.4f, 0.25f), Vector3.Zero, 0.1f, 1f);

            Assert.That(pushed.X, Is.EqualTo(0.5f).Within(_tolerance), "only the part beyond the half width moves the focus");
            Assert.That(pushed.Y, Is.Zero);
            Assert.That(pushed.Z, Is.EqualTo(0.25f).Within(_tolerance), "no dead zone on z");

            var back = model.Step(new Vector3(0f, 0f, 0.25f), Vector3.Zero, 0.1f, 1f);

            Assert.That(back.X, Is.EqualTo(0.5f).Within(_tolerance), "moving back inside the dead zone leaves the focus");
        }

        [Test]
        public void TheLookaheadLeadsByTheTargetVelocity()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0f, lookaheadSeconds: 0.5f, lookaheadMaxDistance: 10f, lookaheadChangeSpeed: 100f));

            var focus = model.Step(Vector3.Zero, new Vector3(4f, 0f, -2f), 0.1f, 1f);

            Assert.That(model.Current.Lookahead.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(model.Current.Lookahead.Z, Is.EqualTo(-1f).Within(_tolerance));
            Assert.That(focus.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(focus.Z, Is.EqualTo(-1f).Within(_tolerance));
        }

        [Test]
        public void TheLookaheadStopsAtItsMaxDistance()
        {
            var model = Placed(new CameraFollowSpec(lookaheadSeconds: 1f, lookaheadMaxDistance: 2f, lookaheadChangeSpeed: 100f));

            for (var i = 0; i < 10; i++)
            {
                model.Step(Vector3.Zero, new Vector3(30f, 40f, 0f), 0.1f, 1f);
            }

            var lookahead = model.Current.Lookahead;
            Assert.That(lookahead.Length(), Is.EqualTo(2f).Within(_tolerance));
            Assert.That(lookahead.X, Is.EqualTo(1.2f).Within(_tolerance), "keeps the direction of the velocity");
            Assert.That(lookahead.Y, Is.EqualTo(1.6f).Within(_tolerance));

            model.Step(Vector3.Zero, new Vector3(30f, 40f, 0f), 0.1f, 0.5f);

            Assert.That(model.Current.Lookahead.Length(), Is.EqualTo(1f).Within(_tolerance), "motionScale scales the clamped lookahead");
        }

        [Test]
        public void TheLookaheadChangesAtItsChangeSpeed()
        {
            var model = Placed(new CameraFollowSpec(lookaheadSeconds: 1f, lookaheadMaxDistance: 10f, lookaheadChangeSpeed: 1f));

            model.Step(Vector3.Zero, new Vector3(5f, 0f, 0f), 0.5f, 1f);

            Assert.That(model.Current.Lookahead.X, Is.EqualTo(0.5f).Within(_tolerance));

            model.Step(Vector3.Zero, new Vector3(5f, 0f, 0f), 0.5f, 1f);

            Assert.That(model.Current.Lookahead.X, Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void ZeroMotionScaleRemovesTheLookahead()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0f, lookaheadSeconds: 1f, lookaheadMaxDistance: 5f, lookaheadChangeSpeed: 100f));

            var focus = model.Step(Vector3.Zero, new Vector3(20f, 0f, 0f), 0.1f, 0f);

            Assert.That(model.Current.Lookahead, Is.EqualTo(Vector3.Zero));
            Assert.That(focus, Is.EqualTo(Vector3.Zero));

            model.Step(Vector3.Zero, new Vector3(20f, 0f, 0f), 0.1f, 1f);
            Assert.That(model.Current.Lookahead.X, Is.EqualTo(5f).Within(_tolerance));

            model.Step(Vector3.Zero, new Vector3(20f, 0f, 0f), 0.1f, 0f);
            Assert.That(model.Current.Lookahead, Is.EqualTo(Vector3.Zero), "turning motion down takes the lookahead away");
        }

        [Test]
        public void TheFocusIsPulledInToTheMaxLagDistance()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 1f, lookaheadSeconds: 0f, maxLagDistance: 3f));

            var focus = model.Step(new Vector3(100f, 0f, 0f), Vector3.Zero, 0.01f, 1f);

            Assert.That(focus.X, Is.EqualTo(97f).Within(_tolerance));
            Assert.That(Vector3.Distance(focus, model.Current.Goal), Is.EqualTo(3f).Within(_tolerance));

            var next = model.Step(new Vector3(100f, 0f, 0f), Vector3.Zero, 0.01f, 1f);

            Assert.That(next.X, Is.EqualTo(97.0004f).Within(0.01f), "the spring restarts from rest after the pull-in");

            var near = Placed(new CameraFollowSpec(halfLifeSeconds: 1f, lookaheadSeconds: 0f, maxLagDistance: 3f));
            var springOnly = near.Step(new Vector3(2f, 0f, 0f), Vector3.Zero, 0.01f, 1f);

            Assert.That(springOnly.X, Is.LessThan(0.1f), "a lag under the limit is left to the spring");
        }

        [Test]
        public void SnapPlacesTheFocusOnTheTargetAndStopsIt()
        {
            var model = Placed(new CameraFollowSpec(halfLifeSeconds: 0.5f, lookaheadSeconds: 1f, lookaheadChangeSpeed: 100f));
            model.Step(new Vector3(5f, 0f, 0f), new Vector3(3f, 0f, 0f), 0.1f, 1f);

            model.Snap(new Vector3(-20f, 4f, 9f));

            Assert.That(model.Focus, Is.EqualTo(new Vector3(-20f, 4f, 9f)));
            Assert.That(model.Current.Goal, Is.EqualTo(new Vector3(-20f, 4f, 9f)));
            Assert.That(model.Current.Lookahead, Is.EqualTo(Vector3.Zero));
            Assert.That(model.Current.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(model.Step(new Vector3(-20f, 4f, 9f), Vector3.Zero, 0.1f, 1f), Is.EqualTo(new Vector3(-20f, 4f, 9f)));
        }

        [Test]
        public void TheFirstStepAndTheFirstStepAfterResetSnap()
        {
            var model = new CameraFollowModel(CameraFollowSpec.Default);

            Assert.That(model.IsPlaced, Is.False);
            Assert.That(model.Step(new Vector3(7f, 1f, 2f), new Vector3(9f, 0f, 0f), 0.1f, 1f), Is.EqualTo(new Vector3(7f, 1f, 2f)));
            Assert.That(model.IsPlaced, Is.True);

            model.Step(new Vector3(9f, 1f, 2f), Vector3.Zero, 0.1f, 1f);
            model.Reset();

            Assert.That(model.IsPlaced, Is.False);
            Assert.That(model.Focus, Is.EqualTo(Vector3.Zero));
            Assert.That(model.Step(new Vector3(-3f, 0f, 0f), Vector3.Zero, 0.1f, 1f), Is.EqualTo(new Vector3(-3f, 0f, 0f)));
        }

        [Test]
        public void ZeroDeltaLeavesTheFocus()
        {
            var model = Placed(CameraFollowSpec.Default);

            Assert.That(model.Step(new Vector3(5f, 5f, 5f), new Vector3(1f, 0f, 0f), 0f, 1f), Is.EqualTo(Vector3.Zero));
            Assert.That(model.Current.Lookahead, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new CameraFollowModel(null));

            var model = Placed(CameraFollowSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(new Vector3(float.NaN, 0f, 0f), Vector3.Zero, 0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(Vector3.Zero, new Vector3(0f, float.PositiveInfinity, 0f), 0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(Vector3.Zero, Vector3.Zero, -0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(Vector3.Zero, Vector3.Zero, float.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(Vector3.Zero, Vector3.Zero, 0.1f, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Step(Vector3.Zero, Vector3.Zero, 0.1f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Snap(new Vector3(0f, 0f, float.NegativeInfinity)));
            Assert.That(model.Focus, Is.EqualTo(Vector3.Zero), "a refused call leaves the focus");
        }

        private static CameraFollowModel Placed(CameraFollowSpec spec)
        {
            var model = new CameraFollowModel(spec);
            model.Snap(Vector3.Zero);
            return model;
        }
    }
}
