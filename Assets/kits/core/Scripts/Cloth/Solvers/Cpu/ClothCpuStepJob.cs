using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    internal struct ClothCpuStepSettings
    {
        public int Steps;
        public int Substeps;
        public int Iterations;
        public float SubstepDeltaTime;
        public float3 Gravity;
        public float Damping;
        public float StretchCompliance;
        public float BendCompliance;
        public float ShapeCompliance;
        public float Thickness;
        public float Friction;
        public bool SolveBend;
        public bool SolveSelfCollision;
        public bool HasHistory;
        public float WorldFollow;
        public float LocalFollow;
        public float4x4 WorldDelta;
    }

    // 拘束は Gauss-Seidel で順に解くので、1 つの布を 1 本の Job で回す。並列にすると粒子を取り合い、結果が実行ごとに変わる。
    // エディタで最初の数回だけ Mono で走ると Burst と結果がずれるので、同期でコンパイルさせる。
    [BurstCompile(CompileSynchronously = true)]
    internal struct ClothCpuStepJob : IJob
    {
        private const float LengthEpsilon = 1e-6f;

        public ClothCpuStepSettings Settings;

        [ReadOnly]
        public NativeArray<float3> Targets;

        [ReadOnly]
        public NativeArray<float> InverseMasses;

        [ReadOnly]
        public NativeArray<float> MaxDistances;

        [ReadOnly]
        public NativeArray<ClothStretchConstraint> StretchConstraints;

        [ReadOnly]
        public NativeArray<ClothBendConstraint> BendConstraints;

        [ReadOnly]
        public NativeArray<ClothColliderShape> Colliders;

        public NativeArray<float3> Positions;
        public NativeArray<float3> Velocities;
        public NativeArray<float3> PreviousTargets;
        public NativeArray<float3> SubstepTargets;
        public NativeArray<float3> SubstepStarts;
        public NativeArray<float> StretchLambdas;
        public NativeArray<float> BendLambdas;
        public NativeArray<float> ShapeLambdas;

        // 自己衝突を解かない布でも Job の安全確認は中の配列を見るので、空の配列で作ったものを渡す。
        public ClothSelfCollision SelfCollision;

        public void Execute()
        {
            if (Settings.HasHistory)
            {
                CarryOver();
            }
            else
            {
                Snap();
            }

            if (Settings.SolveSelfCollision)
            {
                SelfCollision.BuildOtherTrees();
            }

            var total = Settings.Steps * Settings.Substeps;
            var h = Settings.SubstepDeltaTime;
            var hSq = h * h;
            var stretchAlpha = Settings.StretchCompliance / hSq;
            var bendAlpha = Settings.BendCompliance / hSq;
            var shapeAlpha = Settings.ShapeCompliance / hSq;
            for (var k = 0; k < total; k++)
            {
                SetSubstepTargets(k, total);
                Integrate(h);
                ClearLambdas();
                if (Settings.SolveSelfCollision)
                {
                    SelfCollision.Gather(Positions, SubstepStarts, InverseMasses);
                }

                for (var iteration = 0; iteration < Settings.Iterations; iteration++)
                {
                    SolveStretch(stretchAlpha);
                    if (Settings.SolveBend)
                    {
                        SolveBend(bendAlpha);
                    }

                    SolveShape(shapeAlpha);
                    SolveMaxDistance();
                    SolveCollisions();
                    if (Settings.SolveSelfCollision)
                    {
                        SelfCollision.Solve(Positions, InverseMasses);
                    }
                }

                UpdateVelocities(h);
            }

            for (var i = 0; i < Targets.Length; i++)
            {
                PreviousTargets[i] = Targets[i];
            }
        }

        private void Snap()
        {
            for (var i = 0; i < Targets.Length; i++)
            {
                Positions[i] = Targets[i];
                Velocities[i] = float3.zero;
                PreviousTargets[i] = Targets[i];
            }
        }

        private void CarryOver()
        {
            for (var i = 0; i < Targets.Length; i++)
            {
                var start = math.transform(Settings.WorldDelta, PreviousTargets[i]);
                var x = Positions[i];
                var v = Velocities[i];
                x = math.lerp(x, math.transform(Settings.WorldDelta, x), Settings.WorldFollow);
                v = math.lerp(v, math.rotate(Settings.WorldDelta, v), Settings.WorldFollow);

                // テレポートで目標が遠くへ跳んでも速度を作らないよう、位置だけを揺れ幅の中へ引きずる。
                // サブステップの中で揺れ幅に引き戻すと、その移動が速度になって布が飛ぶ。
                x = ClampToReach(x, start, MaxDistances[i]);
                x += (Targets[i] - start) * Settings.LocalFollow;
                if (InverseMasses[i] == 0f)
                {
                    x = start;
                    v = float3.zero;
                }

                Positions[i] = x;
                Velocities[i] = v;
                PreviousTargets[i] = start;
            }
        }

        private void SetSubstepTargets(int substep, int total)
        {
            if (substep == total - 1)
            {
                // lerp の丸めで最後の目標がずれると、固定した粒子が骨から浮く。
                for (var i = 0; i < Targets.Length; i++)
                {
                    SubstepTargets[i] = Targets[i];
                }

                return;
            }

            var t = (float)(substep + 1) / total;
            for (var i = 0; i < Targets.Length; i++)
            {
                SubstepTargets[i] = math.lerp(PreviousTargets[i], Targets[i], t);
            }
        }

        private void Integrate(float h)
        {
            var keep = 1f - Settings.Damping;
            for (var i = 0; i < Positions.Length; i++)
            {
                var x = Positions[i];
                SubstepStarts[i] = x;
                if (InverseMasses[i] == 0f)
                {
                    Positions[i] = SubstepTargets[i];
                    continue;
                }

                var v = Velocities[i] * keep + Settings.Gravity * h;
                Positions[i] = x + v * h;
            }
        }

        private void ClearLambdas()
        {
            for (var i = 0; i < StretchLambdas.Length; i++)
            {
                StretchLambdas[i] = 0f;
            }

            for (var i = 0; i < BendLambdas.Length; i++)
            {
                BendLambdas[i] = 0f;
            }

            for (var i = 0; i < ShapeLambdas.Length; i++)
            {
                ShapeLambdas[i] = 0f;
            }
        }

        private void SolveStretch(float alpha)
        {
            for (var c = 0; c < StretchConstraints.Length; c++)
            {
                var constraint = StretchConstraints[c];
                var a = constraint.ParticleA;
                var b = constraint.ParticleB;
                var wa = InverseMasses[a];
                var wb = InverseMasses[b];
                if (wa + wb == 0f)
                {
                    continue;
                }

                var delta = Positions[a] - Positions[b];
                var length = math.length(delta);
                if (length < LengthEpsilon)
                {
                    continue;
                }

                var normal = delta / length;
                var lambda = StretchLambdas[c];
                var deltaLambda = (-(length - constraint.RestLength) - alpha * lambda) / (wa + wb + alpha);
                StretchLambdas[c] = lambda + deltaLambda;
                Positions[a] += wa * deltaLambda * normal;
                Positions[b] -= wb * deltaLambda * normal;
            }
        }

        private void SolveBend(float alpha)
        {
            for (var c = 0; c < BendConstraints.Length; c++)
            {
                var constraint = BendConstraints[c];
                var ia = constraint.ParticleA;
                var ib = constraint.ParticleB;
                var ic = constraint.ParticleC;
                var id = constraint.ParticleD;
                var wa = InverseMasses[ia];
                var wb = InverseMasses[ib];
                var wc = InverseMasses[ic];
                var wd = InverseMasses[id];
                if (wa + wb + wc + wd == 0f)
                {
                    continue;
                }

                if (!ClothDihedral.TryGradients(
                        Positions[ia],
                        Positions[ib],
                        Positions[ic],
                        Positions[id],
                        out var angle,
                        out var ga,
                        out var gb,
                        out var gc,
                        out var gd))
                {
                    continue;
                }

                var denominator = wa * math.lengthsq(ga) + wb * math.lengthsq(gb) + wc * math.lengthsq(gc) + wd * math.lengthsq(gd) + alpha;
                if (denominator < LengthEpsilon)
                {
                    continue;
                }

                var error = WrapAngle(angle - constraint.RestAngle);
                var lambda = BendLambdas[c];
                var deltaLambda = (-error - alpha * lambda) / denominator;
                BendLambdas[c] = lambda + deltaLambda;
                Positions[ia] += wa * deltaLambda * ga;
                Positions[ib] += wb * deltaLambda * gb;
                Positions[ic] += wc * deltaLambda * gc;
                Positions[id] += wd * deltaLambda * gd;
            }
        }

        private void SolveShape(float alpha)
        {
            for (var i = 0; i < Positions.Length; i++)
            {
                var w = InverseMasses[i];
                if (w == 0f)
                {
                    continue;
                }

                var delta = Positions[i] - SubstepTargets[i];
                var length = math.length(delta);
                if (length < LengthEpsilon)
                {
                    continue;
                }

                var lambda = ShapeLambdas[i];
                var deltaLambda = (-length - alpha * lambda) / (w + alpha);
                ShapeLambdas[i] = lambda + deltaLambda;
                Positions[i] += w * deltaLambda * (delta / length);
            }
        }

        private void SolveMaxDistance()
        {
            for (var i = 0; i < Positions.Length; i++)
            {
                if (InverseMasses[i] == 0f)
                {
                    continue;
                }

                Positions[i] = ClampToReach(Positions[i], SubstepTargets[i], MaxDistances[i]);
            }
        }

        private void SolveCollisions()
        {
            if (Colliders.Length == 0)
            {
                return;
            }

            for (var i = 0; i < Positions.Length; i++)
            {
                if (InverseMasses[i] == 0f)
                {
                    continue;
                }

                var x = Positions[i];
                for (var k = 0; k < Colliders.Length; k++)
                {
                    var collider = Colliders[k];
                    var closest = collider.ClosestPointOnAxis(x);
                    var offset = x - closest;
                    var reach = collider.Radius + Settings.Thickness;
                    var distanceSq = math.lengthsq(offset);
                    if (distanceSq >= reach * reach)
                    {
                        continue;
                    }

                    var normal = PushDirection(offset, distanceSq, SubstepStarts[i] - closest);
                    var pushed = closest + normal * reach;
                    var moved = pushed - SubstepStarts[i];
                    var tangent = moved - math.dot(moved, normal) * normal;
                    x = pushed - tangent * Settings.Friction;
                }

                Positions[i] = x;
            }
        }

        private void UpdateVelocities(float h)
        {
            var inverseH = 1f / h;
            for (var i = 0; i < Positions.Length; i++)
            {
                Velocities[i] = InverseMasses[i] == 0f ? float3.zero : (Positions[i] - SubstepStarts[i]) * inverseH;
            }
        }

        private static float3 PushDirection(float3 offset, float distanceSq, float3 fromStart)
        {
            if (distanceSq > LengthEpsilon * LengthEpsilon)
            {
                return offset * math.rsqrt(distanceSq);
            }

            // 軸の上に乗った粒子は押し出す向きが決まらないので、サブステップの始めにいた側へ戻す。そこも軸の上なら上へ出す。
            var startSq = math.lengthsq(fromStart);
            return startSq > LengthEpsilon * LengthEpsilon ? fromStart * math.rsqrt(startSq) : new float3(0f, 1f, 0f);
        }

        private static float3 ClampToReach(float3 position, float3 center, float reach)
        {
            var delta = position - center;
            var distanceSq = math.lengthsq(delta);
            if (distanceSq <= reach * reach)
            {
                return position;
            }

            return center + delta * (reach * math.rsqrt(distanceSq));
        }

        private static float WrapAngle(float angle)
        {
            const float twoPi = 2f * (float)math.PI;
            return angle - twoPi * math.round(angle / twoPi);
        }
    }
}
