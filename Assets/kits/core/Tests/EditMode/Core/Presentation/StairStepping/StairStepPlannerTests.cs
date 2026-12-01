using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StairStepPlannerTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly Vector3 _lift = Vector3.Zero;
        private static readonly Vector3 _predicted = new Vector3(0f, 0f, 0.5f);
        private static readonly Vector3 _forward = Vector3.UnitZ;

        [Test]
        public void TheDefaultSpecHoldsTheDefaults()
        {
            var spec = StairStepSpec.Default;

            Assert.That(spec.LiftHeight, Is.EqualTo(0.04f));
            Assert.That(spec.ProbeCount, Is.EqualTo(9));
            Assert.That(spec.ProbeSpacing, Is.EqualTo(0.05f));
            Assert.That(spec.EdgeHeight, Is.EqualTo(0.05f));
            Assert.That(spec.EdgeMargin, Is.EqualTo(0.08f));
            Assert.That(spec.MaxStrideScale, Is.EqualTo(1.3f));
            Assert.That(spec.ArcClearance, Is.EqualTo(0.05f));
            Assert.That(new StairStepPlanner().Spec, Is.SameAs(spec));
            Assert.That(new StairStepPlanner().FootCount, Is.EqualTo(2));
        }

        [Test]
        public void TheSpecRejectsBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(liftHeight: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(probeCount: 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(probeSpacing: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(edgeHeight: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(edgeMargin: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(maxStrideScale: 0.9f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(maxStrideScale: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepSpec(arcClearance: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StairStepPlanner(StairStepSpec.Default, 0));
            Assert.Throws<ArgumentNullException>(() => new StairStepPlanner(null));
        }

        [Test]
        public void TheAnimatedFootHeightDecidesWhenEachFootLiftsAndLands()
        {
            var planner = new StairStepPlanner();

            Assert.That(planner.UpdateContact(0, 0f), Is.EqualTo(StairFootContact.Planted));
            Assert.That(planner.UpdateContact(0, 0.04f), Is.EqualTo(StairFootContact.Planted), "the lift height itself is still planted");
            Assert.That(planner.UpdateContact(0, 0.1f), Is.EqualTo(StairFootContact.Lifted));
            Assert.That(planner.IsSwinging(0), Is.True);
            Assert.That(planner.UpdateContact(1, 0f), Is.EqualTo(StairFootContact.Planted), "the other foot is independent");
            Assert.That(planner.UpdateContact(0, 0.2f), Is.EqualTo(StairFootContact.Swinging));
            Assert.That(planner.UpdateContact(0, 0.03f), Is.EqualTo(StairFootContact.Landed));
            Assert.That(planner.IsSwinging(0), Is.False);
            Assert.That(planner.UpdateContact(0, 0f), Is.EqualTo(StairFootContact.Planted));
        }

        [Test]
        public void TheConfiguredLiftHeightIsRead()
        {
            var planner = new StairStepPlanner(new StairStepSpec(liftHeight: 0.2f));

            Assert.That(planner.UpdateContact(0, 0.1f), Is.EqualTo(StairFootContact.Planted));
            Assert.That(planner.UpdateContact(0, 0.25f), Is.EqualTo(StairFootContact.Lifted));
        }

        [Test]
        public void ContactRejectsABadFootOrHeight()
        {
            var planner = new StairStepPlanner();

            Assert.Throws<ArgumentOutOfRangeException>(() => planner.UpdateContact(2, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.UpdateContact(-1, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.UpdateContact(0, float.NaN));
        }

        [Test]
        public void TheLandingIsPredictedFromTheBodyVelocityAndTheRemainingTime()
        {
            var landing = StairStepPlanner.PredictLanding(
                new Vector3(1f, 2f, 3f), new Vector3(2f, -5f, 4f), 0.25f, new Vector3(0.1f, -0.9f, 0.3f));

            Assert.That(landing.X, Is.EqualTo(1.6f).Within(_tolerance));
            Assert.That(landing.Y, Is.EqualTo(1.1f).Within(_tolerance), "the vertical velocity is not carried");
            Assert.That(landing.Z, Is.EqualTo(4.3f).Within(_tolerance));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StairStepPlanner.PredictLanding(Vector3.Zero, Vector3.Zero, -1f, Vector3.Zero));
        }

        [Test]
        public void ProbesAreLaidAlongTheHorizontalDirectionAroundTheLanding()
        {
            var planner = new StairStepPlanner();

            Assert.That(planner.ProbeDistance(0), Is.EqualTo(-0.2f).Within(_tolerance));
            Assert.That(planner.ProbeDistance(4), Is.EqualTo(0f).Within(_tolerance));
            Assert.That(planner.ProbeDistance(8), Is.EqualTo(0.2f).Within(_tolerance));
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.ProbeDistance(9));

            var point = planner.ProbePoint(new Vector3(1f, 0.5f, 2f), new Vector3(3f, 7f, 4f), 8);
            Assert.That(point.X, Is.EqualTo(1.12f).Within(_tolerance));
            Assert.That(point.Y, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(point.Z, Is.EqualTo(2.16f).Within(_tolerance));
        }

        [Test]
        public void FlatGroundKeepsTheLandingAndTheSpeed()
        {
            var planner = Lifted(StairStepSpec.Default);

            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, new float[9]);

            Assert.That(plan.Adjusted, Is.False);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1f));
            AssertVector(plan.Landing, 0f, 0f, 0.5f);
        }

        [Test]
        public void ASlopeBelowTheEdgeHeightKeepsTheLandingOnTheGround()
        {
            var planner = Lifted(StairStepSpec.Default);
            var heights = new[] { 0f, 0.02f, 0.04f, 0.06f, 0.08f, 0.1f, 0.12f, 0.14f, 0.16f };

            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, heights);

            Assert.That(plan.Adjusted, Is.False);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1f));
            AssertVector(plan.Landing, 0f, 0.08f, 0.5f);
        }

        [Test]
        public void AnEdgeBeyondTheMarginKeepsTheLanding()
        {
            var planner = Lifted(StairStepSpec.Default);

            // 縁は 0.1 と 0.15 の間 (0.125) で、余裕 0.08 の外。
            var heights = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.18f, 0.18f };
            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, heights);

            Assert.That(plan.Adjusted, Is.False);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1f));
            AssertVector(plan.Landing, 0f, 0f, 0.5f);
        }

        [Test]
        public void ALandingOnTheEdgeGoingUpMovesToTheNearerTreadCenter()
        {
            var planner = Lifted(StairStepSpec.Default);

            // 縁は -0.05 と 0 の間 (-0.025)。手前の踏面は [-0.2, -0.025] で中央 -0.1125、奥の踏面は [-0.025, 0.2] で中央 0.0875。
            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, UpstairsEdgeJustBehind());

            Assert.That(plan.Adjusted, Is.True);
            AssertVector(plan.Landing, 0f, 0.18f, 0.5875f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1.175f).Within(_tolerance), "0.5875 / 0.5");
        }

        [Test]
        public void TheSpeedScaleStopsAtTheLimitWhenNoTreadIsWithinReach()
        {
            // 上限 1.1 では、奥の中央 (比 1.175) にも手前の中央 (比 0.775 < 1 / 1.1) にも届かない。
            var planner = Lifted(new StairStepSpec(maxStrideScale: 1.1f));

            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, UpstairsEdgeJustBehind());

            Assert.That(plan.Adjusted, Is.True);
            AssertVector(plan.Landing, 0f, 0.18f, 0.5875f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1.1f).Within(_tolerance));
        }

        [Test]
        public void TheReachableTreadWinsWhenTheNearerOneIsOutOfReach()
        {
            var planner = Lifted(new StairStepSpec(probeCount: 13, maxStrideScale: 2f));

            // 縁は -0.175・0.025・0.225。踏面の中央は -0.2375・-0.075・0.125・0.2625。
            // 歩幅 0.14 では一番近い -0.075 は比 0.464 で 1 / 2 に届かず、次に近い 0.125 は比 1.893 で届く。
            var heights = new[] { 0f, 0f, 0f, 0.18f, 0.18f, 0.18f, 0.18f, 0.36f, 0.36f, 0.36f, 0.36f, 0.54f, 0.54f };
            var plan = planner.PlanLanding(0, _lift, new Vector3(0f, 0f, 0.14f), _forward, heights);

            Assert.That(plan.Adjusted, Is.True);
            AssertVector(plan.Landing, 0f, 0.36f, 0.265f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(0.265f / 0.14f).Within(_tolerance));
        }

        [Test]
        public void ALandingOnTheEdgeGoingDownMovesOntoATread()
        {
            var planner = Lifted(StairStepSpec.Default);

            // 縁は -0.025。手前の中央 -0.1125 (比 0.775) と奥の中央 0.0875 (比 1.175) の、近い奥へ寄る。
            var heights = new[] { 0f, 0f, 0f, 0f, -0.18f, -0.18f, -0.18f, -0.18f, -0.18f };
            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, heights);

            Assert.That(plan.Adjusted, Is.True);
            AssertVector(plan.Landing, 0f, -0.18f, 0.5875f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1.175f).Within(_tolerance));
        }

        [Test]
        public void ALandingOnTheEdgeGoingDownCanShortenTheStride()
        {
            var planner = Lifted(StairStepSpec.Default);

            // 縁は 0.025。手前の中央 -0.0875 (比 0.825) が奥の中央 0.1125 より近い。
            var heights = new[] { 0f, 0f, 0f, 0f, 0f, -0.18f, -0.18f, -0.18f, -0.18f };
            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, heights);

            Assert.That(plan.Adjusted, Is.True);
            AssertVector(plan.Landing, 0f, 0f, 0.4125f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(0.825f).Within(_tolerance));
        }

        [Test]
        public void TheTreadIsFoundAlongAnyHorizontalDirection()
        {
            var planner = Lifted(StairStepSpec.Default);

            var plan = planner.PlanLanding(
                0, _lift, new Vector3(-0.5f, 0f, 0f), new Vector3(-2f, 0.5f, 0f), UpstairsEdgeJustBehind());

            AssertVector(plan.Landing, -0.5875f, 0.18f, 0f);
            Assert.That(plan.AnimationSpeedScale, Is.EqualTo(1.175f).Within(_tolerance));
        }

        [Test]
        public void ATinyStrideOrNoDirectionKeepsTheLanding()
        {
            var planner = Lifted(StairStepSpec.Default);

            var inPlace = planner.PlanLanding(0, _lift, new Vector3(0f, 0f, 0.005f), _forward, UpstairsEdgeJustBehind());
            Assert.That(inPlace.Adjusted, Is.False);
            Assert.That(inPlace.AnimationSpeedScale, Is.EqualTo(1f));
            Assert.That(inPlace.Landing.Z, Is.EqualTo(0.005f).Within(_tolerance));

            var noDirection = planner.PlanLanding(0, _lift, _predicted, Vector3.UnitY, UpstairsEdgeJustBehind());
            Assert.That(noDirection.Adjusted, Is.False);
            Assert.That(noDirection.Landing.Z, Is.EqualTo(0.5f).Within(_tolerance));
        }

        [Test]
        public void PlanningNeedsASwingingFootAndOneHeightPerProbe()
        {
            var planner = new StairStepPlanner();

            Assert.Throws<InvalidOperationException>(() => planner.PlanLanding(0, _lift, _predicted, _forward, new float[9]));
            Assert.Throws<InvalidOperationException>(() => planner.SwingPosition(0, 0.5f));

            planner.UpdateContact(0, 1f);
            Assert.Throws<ArgumentNullException>(() => planner.PlanLanding(0, _lift, _predicted, _forward, null));
            Assert.Throws<ArgumentException>(() => planner.PlanLanding(0, _lift, _predicted, _forward, new float[8]));
            var bad = new float[9];
            bad[3] = float.NaN;
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.PlanLanding(0, _lift, _predicted, _forward, bad));
        }

        [Test]
        public void ANewLiftDropsThePreviousPlan()
        {
            var planner = Lifted(StairStepSpec.Default);
            planner.PlanLanding(0, _lift, _predicted, _forward, new float[9]);

            planner.UpdateContact(0, 0f);
            Assert.That(planner.TryGetPlan(0, out var kept), Is.True, "the plan stays until the next lift");
            AssertVector(kept.Landing, 0f, 0f, 0.5f);

            planner.UpdateContact(0, 1f);
            Assert.That(planner.TryGetPlan(0, out _), Is.False);
            Assert.That(planner.TryGetPlan(1, out _), Is.False);
        }

        [Test]
        public void TheSwingArcPeaksTheClearanceAboveTheRiser()
        {
            var planner = Lifted(new StairStepSpec(arcClearance: 0.09f));

            // 頂点 0.25 = 着地点の 0.16 + 0.09。上る高さ √0.25 = 0.5、下る高さ √0.09 = 0.3 なので頂点の時刻は 0.5 / 0.8 = 0.625。
            var heights = new[] { 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f, 0.16f };
            var plan = planner.PlanLanding(0, _lift, new Vector3(0f, 0f, 0.4f), _forward, heights);

            Assert.That(plan.ApexHeight, Is.EqualTo(0.25f).Within(_tolerance));
            Assert.That(plan.ApexProgress, Is.EqualTo(0.625f).Within(_tolerance));
            AssertVector(planner.SwingPosition(0, 0f), 0f, 0f, 0f);
            AssertVector(planner.SwingPosition(0, 0.625f), 0f, 0.25f, 0.25f);
            AssertVector(planner.SwingPosition(0, 1f), 0f, 0.16f, 0.4f);
            Assert.That(planner.SwingPosition(0, 0.5f).Y, Is.EqualTo(0.25f - (0.64f * 0.015625f)).Within(_tolerance));
            Assert.That(planner.SwingPosition(0, 0.9f).Y, Is.EqualTo(0.25f - (0.64f * 0.075625f)).Within(_tolerance));
            AssertVector(planner.SwingPosition(0, 2f), 0f, 0.16f, 0.4f);
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.SwingPosition(0, float.NaN));
        }

        [Test]
        public void TheSwingArcClearsTheRiserOfAnAdjustedStep()
        {
            var planner = Lifted(StairStepSpec.Default);

            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, UpstairsEdgeJustBehind());

            Assert.That(plan.ApexHeight, Is.EqualTo(0.23f).Within(_tolerance), "0.18 + 0.05");
            Assert.That(plan.PositionAt(plan.ApexProgress).Y, Is.EqualTo(0.23f).Within(_tolerance));
        }

        [Test]
        public void TheSwingArcOverFlatGroundPeaksHalfway()
        {
            var planner = Lifted(StairStepSpec.Default);
            planner.PlanLanding(0, _lift, _predicted, _forward, new float[9]);

            AssertVector(planner.SwingPosition(0, 0.5f), 0f, 0.05f, 0.25f);
            Assert.That(planner.SwingPosition(0, 0.25f).Y, Is.EqualTo(0.0375f).Within(_tolerance));
        }

        [Test]
        public void TheSwingArcGoingDownPeaksAboveTheLift()
        {
            var planner = Lifted(StairStepSpec.Default);

            // 頂点 0.05 = 上げた位置の 0 + 0.05。上る高さ √0.05、下る高さ √0.23。
            var heights = new[] { -0.18f, -0.18f, -0.18f, -0.18f, -0.18f, -0.18f, -0.18f, -0.18f, -0.18f };
            var plan = planner.PlanLanding(0, _lift, _predicted, _forward, heights);

            var rise = Math.Sqrt(0.05);
            var fall = Math.Sqrt(0.23);
            Assert.That(plan.ApexHeight, Is.EqualTo(0.05f).Within(_tolerance));
            Assert.That(plan.ApexProgress, Is.EqualTo((float)(rise / (rise + fall))).Within(_tolerance));
            Assert.That(plan.PositionAt(plan.ApexProgress).Y, Is.EqualTo(0.05f).Within(_tolerance));
            AssertVector(plan.PositionAt(1f), 0f, -0.18f, 0.5f);
        }

        private static StairStepPlanner Lifted(StairStepSpec spec)
        {
            var planner = new StairStepPlanner(spec);
            planner.UpdateContact(0, 1f);
            return planner;
        }

        private static float[] UpstairsEdgeJustBehind()
        {
            return new[] { 0f, 0f, 0f, 0f, 0.18f, 0.18f, 0.18f, 0.18f, 0.18f };
        }

        private static void AssertVector(Vector3 actual, float x, float y, float z)
        {
            Assert.That(actual.X, Is.EqualTo(x).Within(_tolerance), "X");
            Assert.That(actual.Y, Is.EqualTo(y).Within(_tolerance), "Y");
            Assert.That(actual.Z, Is.EqualTo(z).Within(_tolerance), "Z");
        }
    }
}
