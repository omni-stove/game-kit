using System;
using System.Collections.Generic;
using Shmup.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Shmup.Runtime
{
    // 弾を visualId ごとに行列の並びへ集め、GPU インスタンシングでまとめて描く。弾ごとに GameObject を作ると数千発で重くなるため。
    // 集める配列は使い回し、足りなくなったときだけ広げる。毎フレームの GC を起こさないため。
    public sealed class BulletBatch : IDisposable
    {
        // 1 回のインスタンシングで描ける数の上限。これを超える分は分けて描く。
        public const int MaxPerDraw = 1023;

        private const int _initialCapacity = 64;

        private static readonly int _baseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int _color = Shader.PropertyToID("_Color");

        private readonly Look _look;
        private readonly Dictionary<string, Group> _byVisualId = new Dictionary<string, Group>(StringComparer.Ordinal);
        private readonly List<Group> _groups = new List<Group>();
        private readonly Dictionary<Material, Material> _instanced = new Dictionary<Material, Material>();
        private readonly Matrix4x4[] _chunk = new Matrix4x4[MaxPerDraw];
        private MaterialPropertyBlock _block;
        private bool _disposed;

        public BulletBatch(Look look, Color standInColor, float depth)
        {
            _look = look ?? new Look();
            StandInColor = standInColor;
            Depth = depth;
        }

        public Color StandInColor { get; }

        public float Depth { get; }

        public int Count { get; private set; }

        public int GroupCount => _groups.Count;

        public void Clear()
        {
            foreach (var group in _groups)
            {
                group.Count = 0;
            }

            Count = 0;
        }

        public void Collect(BulletPool pool)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            Group group = null;
            string visualId = null;
            for (var i = 0; i < pool.Count; i++)
            {
                var id = pool.VisualIdOf(i);

                // 同じ弾幕の弾は同じ文字列を持つので、前の弾と同じなら辞書を引かずに済ませる。
                if (group == null || !ReferenceEquals(id, visualId))
                {
                    group = GroupOf(id);
                    visualId = id;
                }

                var position = pool.PositionOf(i);
                group.Add(Placement(position.X, position.Y, pool.HeadingDegreesOf(i), pool.RadiusOf(i) * 2f, Depth));
                Count++;
            }
        }

        public int CountOf(string visualId)
        {
            return _byVisualId.TryGetValue(visualId ?? string.Empty, out var group) ? group.Count : 0;
        }

        public Matrix4x4 PlacementOf(string visualId, int index)
        {
            if (!_byVisualId.TryGetValue(visualId ?? string.Empty, out var group) || index < 0 || index >= group.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "no bullet of '" + visualId + "' was collected at this index");
            }

            return group.Matrices[index];
        }

        public bool IsStandIn(string visualId)
        {
            return GroupOf(visualId).StandIn;
        }

        public Mesh MeshOf(string visualId)
        {
            return GroupOf(visualId).Mesh;
        }

        public Material MaterialOf(string visualId)
        {
            return GroupOf(visualId).Material;
        }

        // 平らな形を z 軸で回すだけなので、Matrix4x4.TRS を使わずに組む。弾の数だけ毎フレーム呼ぶため。
        public static Matrix4x4 Placement(float x, float y, float headingDegrees, float diameter, float depth)
        {
            var radians = (headingDegrees - 90f) * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians) * diameter;
            var sin = Mathf.Sin(radians) * diameter;
            var m = Matrix4x4.identity;
            m.m00 = cos;
            m.m01 = -sin;
            m.m10 = sin;
            m.m11 = cos;
            m.m22 = diameter;
            m.m03 = x;
            m.m13 = y;
            m.m23 = depth;
            return m;
        }

        public void Draw(int layer, Bounds bounds)
        {
            if (_disposed)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            _block.SetColor(_baseColor, StandInColor);
            _block.SetColor(_color, StandInColor);
            foreach (var group in _groups)
            {
                if (group.Count == 0 || group.Material == null)
                {
                    continue;
                }

                var parameters = new RenderParams(group.Material)
                {
                    layer = layer,
                    worldBounds = bounds,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    matProps = group.StandIn ? _block : null,
                };

                for (var start = 0; start < group.Count; start += MaxPerDraw)
                {
                    var count = Math.Min(MaxPerDraw, group.Count - start);
                    Array.Copy(group.Matrices, start, _chunk, 0, count);
                    Graphics.RenderMeshInstanced(parameters, group.Mesh, 0, _chunk, count);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var copy in _instanced.Values)
            {
                Destroy(copy);
            }

            _instanced.Clear();
        }

        private Group GroupOf(string visualId)
        {
            visualId ??= string.Empty;
            if (_byVisualId.TryGetValue(visualId, out var group))
            {
                return group;
            }

            group = Resolve(visualId);
            _byVisualId.Add(visualId, group);
            _groups.Add(group);
            return group;
        }

        private Group Resolve(string visualId)
        {
            var prefab = _look.Prefab(visualId);
            if (prefab != null)
            {
                var filter = prefab.GetComponentInChildren<MeshFilter>(true);
                var renderer = prefab.GetComponentInChildren<MeshRenderer>(true);
                if (filter != null && filter.sharedMesh != null && renderer != null && renderer.sharedMaterial != null)
                {
                    return new Group(filter.sharedMesh, Instanced(renderer.sharedMaterial), false);
                }

                Debug.LogWarning(
                    $"{Log.Tag} the look for '{visualId}' ('{prefab.name}') has no MeshFilter mesh with a MeshRenderer material; drawing those bullets as the stand-in circle");
            }

            return new Group(Shapes.Circle(), Instanced(Shapes.StandInMaterial(_look.Material.Asset)), true);
        }

        // インスタンシングを切った材質で RenderMeshInstanced を呼ぶとエラーになるので、差し替えの材質は書き換えずに写しを作って入れる。
        private Material Instanced(Material material)
        {
            if (material == null || material.enableInstancing)
            {
                return material;
            }

            if (_instanced.TryGetValue(material, out var copy))
            {
                return copy;
            }

            copy = new Material(material) { name = material.name + " (Instanced)", hideFlags = HideFlags.DontSave, enableInstancing = true };
            _instanced.Add(material, copy);
            return copy;
        }

        private static void Destroy(Object made)
        {
            if (made == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Object.Destroy(made);
            }
            else
            {
                Object.DestroyImmediate(made);
            }
        }

        private sealed class Group
        {
            public Group(Mesh mesh, Material material, bool standIn)
            {
                Mesh = mesh;
                Material = material;
                StandIn = standIn;
                Matrices = new Matrix4x4[_initialCapacity];
            }

            public Mesh Mesh { get; }

            public Material Material { get; }

            public bool StandIn { get; }

            public Matrix4x4[] Matrices { get; private set; }

            public int Count { get; set; }

            public void Add(Matrix4x4 placement)
            {
                if (Count == Matrices.Length)
                {
                    var grown = new Matrix4x4[Matrices.Length * 2];
                    Array.Copy(Matrices, grown, Count);
                    Matrices = grown;
                }

                Matrices[Count] = placement;
                Count++;
            }
        }
    }
}
