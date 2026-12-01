using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // +Y を上とする。地面は呼び出し側が ProbePoint の位置で測り、その高さの列を PlanLanding に渡す。
    public sealed class StairStepPlanner
    {
        public const int DefaultFootCount = 2;

        // これより短い歩幅は伸縮の比が大きく振れるので、足踏みや向きを変える一歩では着地点を動かさない。
        public const float MinStride = 0.01f;

        private const float _minDirectionLengthSquared = 1e-8f;

        private readonly bool[] _swinging;
        private readonly bool[] _hasPlan;
        private readonly StairStepPlan[] _plans;

        public StairStepPlanner()
            : this(StairStepSpec.Default, DefaultFootCount)
        {
        }

        public StairStepPlanner(StairStepSpec spec, int footCount = DefaultFootCount)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            FootCount = SpecGuard.AtLeast(footCount, 1, nameof(footCount));
            _swinging = new bool[footCount];
            _hasPlan = new bool[footCount];
            _plans = new StairStepPlan[footCount];
        }

        public StairStepSpec Spec { get; }

        public int FootCount { get; }

        public bool IsSwinging(int foot)
        {
            return _swinging[RequireFoot(foot)];
        }

        public StairFootContact UpdateContact(int foot, float animatedFootHeight)
        {
            RequireFoot(foot);
            if (float.IsNaN(animatedFootHeight) || float.IsInfinity(animatedFootHeight))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(animatedFootHeight), animatedFootHeight, nameof(animatedFootHeight) + " must be finite");
            }

            var lifted = animatedFootHeight > Spec.LiftHeight;
            if (_swinging[foot])
            {
                if (lifted)
                {
                    return StairFootContact.Swinging;
                }

                _swinging[foot] = false;
                return StairFootContact.Landed;
            }

            if (!lifted)
            {
                return StairFootContact.Planted;
            }

            _swinging[foot] = true;

            // 前の一歩の計画で次の遊脚を運ばないよう、浮いた時点で捨てる。
            _hasPlan[foot] = false;
            return StairFootContact.Lifted;
        }

        // 縦の速度を足さないのは、着地点の高さは測った地面で決まり、段ごとの当たり判定の跳びを持ち込まないため。
        public static Vector3 PredictLanding(Vector3 bodyPosition, Vector3 bodyVelocity, float secondsToLanding, Vector3 landingOffset)
        {
            SpecGuard.NonNegativeFinite(secondsToLanding, nameof(secondsToLanding));
            return new Vector3(
                bodyPosition.X + (bodyVelocity.X * secondsToLanding) + landingOffset.X,
                bodyPosition.Y + landingOffset.Y,
                bodyPosition.Z + (bodyVelocity.Z * secondsToLanding) + landingOffset.Z);
        }

        // 進む向きに沿った、予測した着地点からの距離。負は手前。
        public float ProbeDistance(int index)
        {
            if (index < 0 || index >= Spec.ProbeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, nameof(index) + " must be within the probe count");
            }

            return (index - ((Spec.ProbeCount - 1) * 0.5f)) * Spec.ProbeSpacing;
        }

        public Vector3 ProbePoint(Vector3 predictedLanding, Vector3 direction, int index)
        {
            var distance = ProbeDistance(index);
            if (!TryHorizontalDirection(direction, out var forward))
            {
                return predictedLanding;
            }

            return predictedLanding + (forward * distance);
        }

        public StairStepPlan PlanLanding(
            int foot, Vector3 liftPosition, Vector3 predictedLanding, Vector3 direction, IReadOnlyList<float> groundHeights)
        {
            RequireFoot(foot);
            if (!_swinging[foot])
            {
                throw new InvalidOperationException("foot " + foot + " is not swinging");
            }

            RequireHeights(groundHeights);
            var plan = Plan(liftPosition, predictedLanding, direction, groundHeights);
            _plans[foot] = plan;
            _hasPlan[foot] = true;
            return plan;
        }

        public bool TryGetPlan(int foot, out StairStepPlan plan)
        {
            RequireFoot(foot);
            plan = _plans[foot];
            return _hasPlan[foot];
        }

        public Vector3 SwingPosition(int foot, float progress)
        {
            if (!TryGetPlan(foot, out var plan))
            {
                throw new InvalidOperationException("foot " + foot + " has no landing plan");
            }

            return plan.PositionAt(progress);
        }

        public void Reset()
        {
            Array.Clear(_swinging, 0, _swinging.Length);
            Array.Clear(_hasPlan, 0, _hasPlan.Length);
        }

        private StairStepPlan Plan(Vector3 lift, Vector3 predicted, Vector3 direction, IReadOnlyList<float> heights)
        {
            var treads = FindTreads(heights);
            if (!TryHorizontalDirection(direction, out var forward))
            {
                return Unchanged(lift, predicted, heights, treads);
            }

            var stride = Vector3.Dot(predicted - lift, forward);
            if (stride < MinStride || !NearEdge(treads))
            {
                return Unchanged(lift, predicted, heights, treads);
            }

            var minScale = 1f / Spec.MaxStrideScale;
            var chosen = -1;
            var chosenDistance = float.PositiveInfinity;
            var nearest = -1;
            var nearestDistance = float.PositiveInfinity;
            for (var i = 0; i < treads.Count; i++)
            {
                var distance = Math.Abs(Center(treads[i]));
                if (distance < nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }

                var scale = (stride + Center(treads[i])) / stride;
                if (scale >= minScale && scale <= Spec.MaxStrideScale && distance < chosenDistance)
                {
                    chosen = i;
                    chosenDistance = distance;
                }
            }

            // どちらの踏面にも届かないときは近い方に置き、速さの倍率だけ上限で止める。縁や蹴上げに着くよりは足が滑る方が目立たない。
            var target = chosen >= 0 ? treads[chosen] : treads[nearest];
            var shift = Center(target);
            var speedScale = Math.Min(Math.Max((stride + shift) / stride, minScale), Spec.MaxStrideScale);
            var landing = predicted + (forward * shift);
            landing.Y = HeightAt(shift, target, heights);
            return new StairStepPlan(lift, landing, speedScale, true, Spec.ArcClearance);
        }

        private StairStepPlan Unchanged(Vector3 lift, Vector3 predicted, IReadOnlyList<float> heights, List<Tread> treads)
        {
            var landing = predicted;
            landing.Y = HeightAt(0f, TreadAt(0f, treads), heights);
            return new StairStepPlan(lift, landing, 1f, false, Spec.ArcClearance);
        }

        private List<Tread> FindTreads(IReadOnlyList<float> heights)
        {
            var treads = new List<Tread>();
            var first = 0;
            for (var i = 0; i + 1 < heights.Count; i++)
            {
                if (Math.Abs(heights[i + 1] - heights[i]) >= Spec.EdgeHeight)
                {
                    treads.Add(MakeTread(first, i));
                    first = i + 1;
                }
            }

            treads.Add(MakeTread(first, heights.Count - 1));
            return treads;
        }

        // 縁は隣り合う 2 点の真ん中にあるとみなす。測った範囲の端は、その先が分からないので測った点で切る。
        private Tread MakeTread(int first, int last)
        {
            var start = first == 0 ? ProbeDistance(0) : (ProbeDistance(first - 1) + ProbeDistance(first)) * 0.5f;
            var end = last == Spec.ProbeCount - 1
                ? ProbeDistance(last)
                : (ProbeDistance(last) + ProbeDistance(last + 1)) * 0.5f;
            return new Tread(first, last, start, end);
        }

        private bool NearEdge(List<Tread> treads)
        {
            for (var i = 0; i + 1 < treads.Count; i++)
            {
                if (Math.Abs(treads[i].End) < Spec.EdgeMargin)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Center(Tread tread)
        {
            return (tread.Start + tread.End) * 0.5f;
        }

        private static Tread TreadAt(float distance, List<Tread> treads)
        {
            for (var i = 0; i < treads.Count; i++)
            {
                if (distance <= treads[i].End)
                {
                    return treads[i];
                }
            }

            return treads[treads.Count - 1];
        }

        // 踏面の外の点を混ぜないよう、その踏面の点の間だけで補間する。
        private float HeightAt(float distance, Tread tread, IReadOnlyList<float> heights)
        {
            if (tread.First == tread.Last || distance <= ProbeDistance(tread.First))
            {
                return heights[tread.First];
            }

            for (var i = tread.First; i < tread.Last; i++)
            {
                var next = ProbeDistance(i + 1);
                if (distance <= next)
                {
                    var t = (distance - ProbeDistance(i)) / Spec.ProbeSpacing;
                    return heights[i] + ((heights[i + 1] - heights[i]) * t);
                }
            }

            return heights[tread.Last];
        }

        private void RequireHeights(IReadOnlyList<float> groundHeights)
        {
            if (groundHeights == null)
            {
                throw new ArgumentNullException(nameof(groundHeights));
            }

            if (groundHeights.Count != Spec.ProbeCount)
            {
                throw new ArgumentException(
                    "groundHeights must have " + Spec.ProbeCount + " heights but has " + groundHeights.Count, nameof(groundHeights));
            }

            for (var i = 0; i < groundHeights.Count; i++)
            {
                if (float.IsNaN(groundHeights[i]) || float.IsInfinity(groundHeights[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(groundHeights), groundHeights[i], "groundHeights must be finite");
                }
            }
        }

        private int RequireFoot(int foot)
        {
            if (foot < 0 || foot >= FootCount)
            {
                throw new ArgumentOutOfRangeException(nameof(foot), foot, nameof(foot) + " must be within the foot count");
            }

            return foot;
        }

        private static bool TryHorizontalDirection(Vector3 direction, out Vector3 forward)
        {
            var horizontal = new Vector3(direction.X, 0f, direction.Z);
            var lengthSquared = horizontal.LengthSquared();
            if (!(lengthSquared > _minDirectionLengthSquared) || float.IsInfinity(lengthSquared))
            {
                forward = Vector3.Zero;
                return false;
            }

            forward = horizontal / (float)Math.Sqrt(lengthSquared);
            return true;
        }

        private readonly struct Tread
        {
            public Tread(int first, int last, float start, float end)
            {
                First = first;
                Last = last;
                Start = start;
                End = end;
            }

            public int First { get; }

            public int Last { get; }

            public float Start { get; }

            public float End { get; }
        }
    }
}
