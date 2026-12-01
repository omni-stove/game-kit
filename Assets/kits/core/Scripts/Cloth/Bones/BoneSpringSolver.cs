using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    // Kawaii Physics (MIT) の計算の流れを移植した。骨の階層を組まずにテストでき、骨以外の入力元にも使えるよう Transform には触れない。
    public sealed class BoneSpringSolver
    {
        // 1/60 を足し重ねた時間に 60 を掛けると 0.9999 になりステップを落とすことがあるので、この分だけ切り上げる。
        private const float StepCountTolerance = 1e-4f;
        private const float MinLength = 1e-6f;

        private readonly BoneSpringSpec _spec;
        private float[] _stiffness = Array.Empty<float>();
        private float[] _damping = Array.Empty<float>();

        public BoneSpringSolver(BoneSpringSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _spec.Validate();
        }

        public BoneSpringSpec Spec => _spec;

        public void Reset(BoneSpringState state, ReadOnlySpan<float3> targets)
        {
            CheckChain(state, targets);
            var last = state.LastTargetsBuffer;
            for (var i = 0; i < targets.Length; i++)
            {
                state.Positions[i] = targets[i];
                state.PreviousPositions[i] = targets[i];
                last[i] = targets[i];
            }

            state.PendingTime = 0f;
            state.IsInitialized = true;
        }

        public int Advance(BoneSpringState state, ReadOnlySpan<float3> targets, float deltaTime, float3 gravity, IReadOnlyList<ClothColliderShape> colliders)
        {
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            CheckChain(state, targets);
            if (!state.IsInitialized || IsTeleport(state, targets))
            {
                Reset(state, targets);
                return 0;
            }

            var frequency = _spec.TargetFrequency;
            var pending = state.PendingTime + deltaTime;
            var steps = (int)math.floor(pending * frequency + StepCountTolerance);
            if (steps > _spec.MaxSubsteps)
            {
                // 追いつけない時間は捨てる。持ち越すと次のフレームも上限まで回り続ける。
                steps = _spec.MaxSubsteps;
                pending = 0f;
            }
            else
            {
                pending = math.max(0f, pending - steps / frequency);
            }

            state.PendingTime = pending;
            if (steps > 0)
            {
                Simulate(state, targets, steps, gravity, colliders);
            }

            return steps;
        }

        // 1 フレームの中で根元が動いた分は、最後に進めたときの目標から新しい目標までを steps 回に分けて補間する。
        // 新しい目標へ一度に寄せると、ステップの数だけ同じ移動が重なって揺れが大きくなる。
        public void Simulate(BoneSpringState state, ReadOnlySpan<float3> targets, int steps, float3 gravity, IReadOnlyList<ClothColliderShape> colliders)
        {
            if (steps < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(steps), steps, "must not be negative");
            }

            if (math.any(!math.isfinite(gravity)))
            {
                throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "must be finite");
            }

            CheckChain(state, targets);
            if (!state.IsInitialized || IsTeleport(state, targets))
            {
                Reset(state, targets);
                return;
            }

            if (steps == 0)
            {
                return;
            }

            PrepareFactors(targets);
            var last = state.LastTargetsBuffer;
            var step = 1f / _spec.TargetFrequency;
            var acceleration = gravity * (_spec.GravityScale * step * step);
            var carryRate = 1f - _spec.WorldInertiaScale;
            for (var k = 1; k <= steps; k++)
            {
                var from = (k - 1) / (float)steps;
                var to = k / (float)steps;
                var rootBefore = math.lerp(last[0], targets[0], from);
                var rootNow = math.lerp(last[0], targets[0], to);
                SubStep(state, last, targets, to, rootNow, (rootNow - rootBefore) * carryRate, acceleration, colliders);
            }

            for (var i = 0; i < targets.Length; i++)
            {
                last[i] = targets[i];
            }
        }

        private void SubStep(BoneSpringState state, float3[] last, ReadOnlySpan<float3> targets, float t, float3 rootNow, float3 carry, float3 acceleration, IReadOnlyList<ClothColliderShape> colliders)
        {
            var positions = state.Positions;
            var previous = state.PreviousPositions;
            previous[0] = positions[0];
            positions[0] = rootNow;

            var parentTarget = rootNow;
            for (var i = 1; i < positions.Length; i++)
            {
                var target = math.lerp(last[i], targets[i], t);
                var parent = positions[i - 1];

                // 根元の動きのうち受け継ぐ分は、前回の位置ごと動かして速度にしない。
                var position = positions[i] + carry;
                var velocity = position - (previous[i] + carry);
                previous[i] = position;
                position += velocity * (1f - _damping[i]);
                position += acceleration;

                var offset = target - parentTarget;
                var pose = parent + offset;
                position += (pose - position) * _stiffness[i];

                if (_spec.KeepLength)
                {
                    position = KeepLength(position, parent, pose, math.length(offset));
                }

                position = PushOut(position, colliders, _spec.CollisionRadius);
                positions[i] = position;
                parentTarget = target;
            }
        }

        private static float3 KeepLength(float3 position, float3 parent, float3 pose, float length)
        {
            var direction = position - parent;
            var distance = math.length(direction);
            if (distance > MinLength)
            {
                return parent + direction * (length / distance);
            }

            // 親と重なって向きが決まらないので、アニメーションの向きへ伸ばす。
            return pose;
        }

        private static float3 PushOut(float3 position, IReadOnlyList<ClothColliderShape> colliders, float radius)
        {
            if (colliders == null)
            {
                return position;
            }

            for (var c = 0; c < colliders.Count; c++)
            {
                var shape = colliders[c];
                var center = shape.Kind == ClothColliderKind.Sphere ? shape.Start : shape.ClosestPointOnAxis(position);
                var limit = shape.Radius + radius;
                var away = position - center;
                var distanceSq = math.lengthsq(away);
                if (distanceSq >= limit * limit)
                {
                    continue;
                }

                var distance = math.sqrt(distanceSq);
                // 中心に重なると押し出す向きが決まらないので、上へ逃がす。
                var direction = distance > MinLength ? away / distance : new float3(0f, 1f, 0f);
                position = center + direction * limit;
            }

            return position;
        }

        private bool IsTeleport(BoneSpringState state, ReadOnlySpan<float3> targets)
        {
            var limit = _spec.TeleportDistance;
            return math.lengthsq(targets[0] - state.LastTargets[0]) > limit * limit;
        }

        // 曲線を節の番号でなく根元からの長さの割合で引くのは、節の数や間隔が違う鎖でも同じ曲線が同じ揺れ方になるようにするため。
        private void PrepareFactors(ReadOnlySpan<float3> targets)
        {
            var count = targets.Length;
            if (_stiffness.Length != count)
            {
                _stiffness = new float[count];
                _damping = new float[count];
            }

            var total = 0f;
            for (var i = 1; i < count; i++)
            {
                total += math.distance(targets[i], targets[i - 1]);
            }

            var along = 0f;
            for (var i = 1; i < count; i++)
            {
                along += math.distance(targets[i], targets[i - 1]);
                var rate = total > MinLength ? along / total : i / (float)(count - 1);
                _stiffness[i] = math.saturate(_spec.Stiffness * _spec.StiffnessCurve.Evaluate(rate));
                _damping[i] = math.saturate(_spec.Damping * _spec.DampingCurve.Evaluate(rate));
            }
        }

        private static void CheckChain(BoneSpringState state, ReadOnlySpan<float3> targets)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (targets.Length != state.BoneCount)
            {
                throw new ArgumentException($"expected {state.BoneCount} targets but got {targets.Length}", nameof(targets));
            }

            for (var i = 0; i < targets.Length; i++)
            {
                if (math.any(!math.isfinite(targets[i])))
                {
                    throw new ArgumentException($"target {i} is not finite", nameof(targets));
                }
            }
        }
    }
}
