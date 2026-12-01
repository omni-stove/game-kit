using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothPaintView : IDisposable
    {
        public const string OverlayShaderName = "Hidden/Internal-Colored";

        private Mesh _baked;
        private Material _material;
        private Vector3[] _world = Array.Empty<Vector3>();
        private int[] _triangles = Array.Empty<int>();
        private Color[] _colors;
        private Matrix4x4 _matrix = Matrix4x4.identity;
        private SkinnedMeshRenderer _renderer;
        private Mesh _source;

        public bool IsReady => _baked != null && _world.Length > 0;

        public IReadOnlyList<Vector3> WorldPositions => _world;

        // 骨で曲がった今の形で塗れるよう、SkinnedMeshRenderer が描いている形を焼いて使う。
        public void Bake(SkinnedMeshRenderer renderer)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            var source = renderer.sharedMesh;
            if (source == null)
            {
                throw new InvalidOperationException($"the {nameof(SkinnedMeshRenderer)} on '{renderer.name}' has no mesh");
            }

            if (!source.isReadable)
            {
                throw new InvalidOperationException($"mesh '{source.name}' is not readable; turn on Read/Write to paint the cloth on it");
            }

            if (_baked == null)
            {
                _baked = new Mesh { name = nameof(ClothPaintView), hideFlags = HideFlags.HideAndDontSave };
            }

            renderer.BakeMesh(_baked, true);
            var transform = renderer.transform;
            // BakeMesh に拡大率を入れさせたので、行列には位置と回転だけを持たせる。
            _matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            var local = _baked.vertices;
            if (_world.Length != local.Length)
            {
                _world = new Vector3[local.Length];
            }

            for (var i = 0; i < local.Length; i++)
            {
                _world[i] = _matrix.MultiplyPoint3x4(local[i]);
            }

            if (renderer != _renderer || source != _source)
            {
                _renderer = renderer;
                _source = source;
                _triangles = _baked.triangles;
            }

            if (_colors != null && _colors.Length == local.Length)
            {
                _baked.colors = _colors;
            }
        }

        public void SetColors(Color[] colors)
        {
            _colors = colors ?? throw new ArgumentNullException(nameof(colors));
            if (_baked != null && _baked.vertexCount == colors.Length)
            {
                _baked.colors = colors;
            }
        }

        public bool Raycast(Ray ray, out ClothBrushHit hit)
        {
            if (!IsReady)
            {
                hit = default;
                return false;
            }

            return ClothBrush.Raycast(ray, _world, _triangles, out hit);
        }

        public void Draw()
        {
            if (!IsReady || _colors == null || _colors.Length != _baked.vertexCount)
            {
                return;
            }

            var material = EnsureMaterial();
            material.SetPass(0);
            for (var subMesh = 0; subMesh < _baked.subMeshCount; subMesh++)
            {
                Graphics.DrawMeshNow(_baked, _matrix, subMesh);
            }
        }

        public void Clear()
        {
            _world = Array.Empty<Vector3>();
            _triangles = Array.Empty<int>();
            _renderer = null;
            _source = null;
        }

        public void Dispose()
        {
            Clear();
            if (_baked != null)
            {
                Object.DestroyImmediate(_baked);
                _baked = null;
            }

            if (_material != null)
            {
                Object.DestroyImmediate(_material);
                _material = null;
            }
        }

        private Material EnsureMaterial()
        {
            if (_material != null)
            {
                return _material;
            }

            var shader = Shader.Find(OverlayShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"the shader '{OverlayShaderName}' is missing, so the painted weights cannot be drawn");
            }

            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            _material.SetInt("_Cull", (int)CullMode.Off);
            _material.SetInt("_ZWrite", 0);
            _material.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            return _material;
        }
    }
}
