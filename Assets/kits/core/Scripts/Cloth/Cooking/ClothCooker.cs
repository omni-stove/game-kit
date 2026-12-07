using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    public static class ClothCooker
    {
        public static void Cook(ClothSetting setting)
        {
            CookAll(setting, ReducerFor);
        }

        public static void Cook(ClothSetting setting, IClothReducer reducer)
        {
            if (reducer == null)
            {
                throw new ArgumentNullException(nameof(reducer));
            }

            CookAll(setting, _ => reducer);
        }

        public static IClothReducer ReducerFor(ClothPart part)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            switch (part.Reduction)
            {
                case ClothReductionKind.None:
                    return ClothNoReducer.Instance;
                case ClothReductionKind.Reduction:
                    return ClothReduction.For(part);
                case ClothReductionKind.Remesh:
                    return ClothRemesh.For(part);
                default:
                    throw new ArgumentOutOfRangeException(nameof(part), part.Reduction, "is not a reduction kind");
            }
        }

        private static void CookAll(ClothSetting setting, Func<ClothPart, IClothReducer> reducerFor)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            setting.Validate();
            var source = ClothSourceMesh.Read(setting.Mesh);
            var cooked = new List<ClothCookedData>();
            foreach (var part in setting.Parts)
            {
                cooked.Add(CookPart(source, part, reducerFor(part)));
            }

            // 途中の部位で失敗しても前の出力を残すよう、全部位が済んでから入れ替える。消えた部位の古い出力もここで捨てる。
            setting.ClearCooked();
            foreach (var data in cooked)
            {
                setting.SetCooked(data);
            }
        }

        public static ClothCookedData CookPart(Mesh mesh, ClothPart part, IClothReducer reducer)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            if (reducer == null)
            {
                throw new ArgumentNullException(nameof(reducer));
            }

            try
            {
                part.Validate(mesh.vertexCount);
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"cloth part '{part.Id}' does not fit mesh '{mesh.name}': {e.Message}", e);
            }

            return CookPart(ClothSourceMesh.Read(mesh), part, reducer);
        }

        private static ClothCookedData CookPart(ClothSourceMesh source, ClothPart part, IClothReducer reducer)
        {
            var triangles = SimulatedTriangles(source, part);
            if (triangles.Count == 0)
            {
                throw new InvalidOperationException($"cloth part '{part.Id}' has no triangle with a simulation weight above 0");
            }

            var weld = ClothWeld.Weld(source.Positions, triangles, part.WeldDistance);
            var welded = weld.Mesh;
            if (welded.TriangleCount == 0)
            {
                throw new InvalidOperationException(
                    $"cloth part '{part.Id}' has no triangle left after welding vertices within {part.WeldDistance}");
            }

            var weldedPin = WeldedPins(weld, part);
            var reduced = reducer.Reduce(welded, weldedPin, part)
                ?? throw new InvalidOperationException($"the reducer for cloth part '{part.Id}' returned nothing");
            var weldedToReduced = MapSources(reduced, welded.ParticleCount, part.Id);

            var particleCount = reduced.ParticleCount;
            var pinWeights = new float[particleCount];
            var skinWeights = new BoneWeight[particleCount];
            var isFixed = new bool[particleCount];
            for (var i = 0; i < particleCount; i++)
            {
                if (reduced.Sources[i] != ClothParticleMesh.NewParticle)
                {
                    var kept = reduced.Sources[i];
                    pinWeights[i] = weldedPin[kept];
                    skinWeights[i] = source.BoneWeights[welded.Sources[kept]];
                }
                else
                {
                    var (pin, nearest) = InterpolatePin(welded, weldedPin, reduced.Positions[i]);
                    pinWeights[i] = pin;
                    skinWeights[i] = source.BoneWeights[welded.Sources[nearest]];
                }

                isFixed[i] = pinWeights[i] <= ClothPart.FixedWeight;
            }

            var constraints = ClothConstraintBuilder.Build(reduced, isFixed);

            var boundVertices = new List<int>();
            var bindings = new List<ClothVertexBinding>();
            for (var vertex = 0; vertex < weld.VertexCount; vertex++)
            {
                var weldedParticle = weld.VertexToParticle[vertex];
                if (weldedParticle == ClothWeldResult.Unused)
                {
                    continue;
                }

                var kept = weldedToReduced[weldedParticle];
                boundVertices.Add(vertex);
                bindings.Add(kept != ClothParticleMesh.NewParticle
                    ? ClothVertexBinder.BindToParticle(kept)
                    : ClothVertexBinder.BindToSurface(source.Positions[vertex], reduced));
            }

            var positions = new Vector3[particleCount];
            for (var i = 0; i < particleCount; i++)
            {
                positions[i] = reduced.Positions[i];
            }

            var particleTriangles = new int[reduced.Triangles.Count];
            for (var i = 0; i < particleTriangles.Length; i++)
            {
                particleTriangles[i] = reduced.Triangles[i];
            }

            return new ClothCookedData(
                part.Id,
                source.Positions.Length,
                positions,
                skinWeights,
                pinWeights,
                constraints.Stretch,
                constraints.Bend,
                boundVertices.ToArray(),
                bindings.ToArray(),
                particleTriangles);
        }

        public static float[] WeldedPins(ClothWeldResult weld, ClothPart part)
        {
            if (weld == null)
            {
                throw new ArgumentNullException(nameof(weld));
            }

            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            var weldedPin = new float[weld.Mesh.ParticleCount];
            for (var i = 0; i < weldedPin.Length; i++)
            {
                weldedPin[i] = ClothPart.FreeWeight;
            }

            // 継ぎ目の片側だけ固定に塗られても裂けないよう、まとめた頂点のうち最も固定に近い値を取る。
            for (var vertex = 0; vertex < weld.VertexCount; vertex++)
            {
                var particle = weld.VertexToParticle[vertex];
                if (particle == ClothWeldResult.Unused)
                {
                    continue;
                }

                var pin = part.SimulationWeightAt(vertex) <= ClothPart.FixedWeight ? ClothPart.FixedWeight : part.PinWeightAt(vertex);
                weldedPin[particle] = Mathf.Min(weldedPin[particle], pin);
            }

            return weldedPin;
        }

        private static List<int> SimulatedTriangles(ClothSourceMesh source, ClothPart part)
        {
            var simulated = new List<int>();
            var triangles = source.Triangles;
            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = triangles[t];
                var b = triangles[t + 1];
                var c = triangles[t + 2];
                if (part.SimulationWeightAt(a) > ClothPart.FixedWeight
                    || part.SimulationWeightAt(b) > ClothPart.FixedWeight
                    || part.SimulationWeightAt(c) > ClothPart.FixedWeight)
                {
                    simulated.Add(a);
                    simulated.Add(b);
                    simulated.Add(c);
                }
            }

            return simulated;
        }

        private static int[] MapSources(ClothParticleMesh reduced, int weldedCount, string partId)
        {
            var map = new int[weldedCount];
            for (var i = 0; i < map.Length; i++)
            {
                map[i] = ClothParticleMesh.NewParticle;
            }

            for (var i = 0; i < reduced.ParticleCount; i++)
            {
                var source = reduced.Sources[i];
                if (source == ClothParticleMesh.NewParticle)
                {
                    continue;
                }

                if (source >= weldedCount)
                {
                    throw new InvalidOperationException(
                        $"the reducer for cloth part '{partId}' made particle {i} keep particle {source} of {weldedCount}");
                }

                if (map[source] != ClothParticleMesh.NewParticle)
                {
                    throw new InvalidOperationException(
                        $"the reducer for cloth part '{partId}' kept particle {source} twice, as {map[source]} and {i}");
                }

                map[source] = i;
            }

            return map;
        }

        // 最も近い粒子の Pin をそのまま取ると、固定の境目のすぐ外に作った自由な粒子まで固定になって固定の領域が広がる。
        // 元の面の三角形で補間すれば、固定の粒子だけで囲まれた所に置かれた粒子だけが固定になる。
        // 骨の重みは補間すると 4 本に収まらないので、三角形の中で最も重心座標の大きい角の粒子から取る。
        private static (float Pin, int Nearest) InterpolatePin(ClothParticleMesh welded, float[] weldedPin, Vector3 position)
        {
            var binding = ClothVertexBinder.BindToSurface(position, welded);
            var weights = new Vector3(
                Mathf.Max(0f, binding.Barycentric.x),
                Mathf.Max(0f, binding.Barycentric.y),
                Mathf.Max(0f, binding.Barycentric.z));
            var total = weights.x + weights.y + weights.z;
            if (!(total > 0f))
            {
                weights = new Vector3(1f, 0f, 0f);
                total = 1f;
            }

            weights /= total;
            var pin = weights.x * weldedPin[binding.ParticleA]
                + weights.y * weldedPin[binding.ParticleB]
                + weights.z * weldedPin[binding.ParticleC];
            var nearest = weights.x >= weights.y && weights.x >= weights.z
                ? binding.ParticleA
                : weights.y >= weights.z ? binding.ParticleB : binding.ParticleC;
            return (Mathf.Clamp(pin, ClothPart.FixedWeight, ClothPart.FreeWeight), nearest);
        }

        private sealed class ClothSourceMesh
        {
            private ClothSourceMesh(Vector3[] positions, int[] triangles, BoneWeight[] boneWeights)
            {
                Positions = positions;
                Triangles = triangles;
                BoneWeights = boneWeights;
            }

            public Vector3[] Positions { get; }

            public int[] Triangles { get; }

            public BoneWeight[] BoneWeights { get; }

            public static ClothSourceMesh Read(Mesh mesh)
            {
                var positions = mesh.vertices;
                var boneWeights = mesh.boneWeights;
                if (boneWeights.Length != positions.Length)
                {
                    throw new InvalidOperationException(
                        $"mesh '{mesh.name}' has {boneWeights.Length} bone weights for {positions.Length} vertices; cloth needs a skinned mesh");
                }

                var triangles = new List<int>();
                for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                {
                    if (mesh.GetTopology(subMesh) == MeshTopology.Triangles)
                    {
                        triangles.AddRange(mesh.GetTriangles(subMesh));
                    }
                }

                return new ClothSourceMesh(positions, triangles.ToArray(), boneWeights);
            }
        }
    }
}
