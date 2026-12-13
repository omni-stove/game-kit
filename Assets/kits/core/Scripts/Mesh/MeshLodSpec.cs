using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Meshes
{
    // LOD の作り方。JSON (FromJson) と MeshLodSetting のどちらからでも読み、コードには既定値だけを持つ。
    [Serializable]
    public sealed class MeshLodSpec
    {
        public const int MaxLevelCount = 8;
        public const bool DefaultOptimizeVertexCache = true;
        public const bool DefaultOptimizeOverdraw = true;
        public const float DefaultOverdrawThreshold = 1.05f;
        public const bool DefaultOptimizeVertexFetch = false;
        public const bool DefaultLockBorder = false;
        public const string DefaultLibraryFolder = "Plugins/Meshopt";

        [SerializeField, Tooltip("元のメッシュ (LOD0) の後に作る段。上から LOD1, LOD2, ...")]
        private MeshLodLevel[] _levels = DefaultLevels();

        [SerializeField, Tooltip("GPU の頂点キャッシュに合うよう三角形を並べ替える")]
        private bool _optimizeVertexCache = DefaultOptimizeVertexCache;

        [SerializeField, Tooltip("重なって描かれる画素が減るよう三角形を並べ替える")]
        private bool _optimizeOverdraw = DefaultOptimizeOverdraw;

        [SerializeField, Tooltip("重なりを減らすために頂点キャッシュの効きをどこまで落としてよいか (1 以上)")]
        private float _overdrawThreshold = DefaultOverdrawThreshold;

        [SerializeField, Tooltip("頂点の並びも読む順に並べ替える。焼いた布の位置テクスチャなど、頂点の番号で引くデータがあるメッシュでは切っておく")]
        private bool _optimizeVertexFetch = DefaultOptimizeVertexFetch;

        [SerializeField, Tooltip("開いた縁の頂点を動かさない。分けたメッシュを並べたときに継ぎ目が開かないようにする")]
        private bool _lockBorder = DefaultLockBorder;

        [SerializeField, Tooltip("make meshopt が置くライブラリのフォルダー。相対なら Assets から見る")]
        private string _libraryFolder = DefaultLibraryFolder;

        public IReadOnlyList<MeshLodLevel> Levels => _levels ?? Array.Empty<MeshLodLevel>();

        // 段を 1 つも持たない作り方。LOD を作るかどうかを欄の中身で選ぶ側 (焼いた布など) の既定値に使う。Validate は通らない。
        public bool IsEmpty => Levels.Count == 0;

        public bool OptimizeVertexCache
        {
            get => _optimizeVertexCache;
            set => _optimizeVertexCache = value;
        }

        public bool OptimizeOverdraw
        {
            get => _optimizeOverdraw;
            set => _optimizeOverdraw = value;
        }

        public float OverdrawThreshold
        {
            get => _overdrawThreshold;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 1f)
                {
                    throw new ArgumentOutOfRangeException(nameof(OverdrawThreshold), value, "must be 1 or more");
                }

                _overdrawThreshold = value;
            }
        }

        public bool OptimizeVertexFetch
        {
            get => _optimizeVertexFetch;
            set => _optimizeVertexFetch = value;
        }

        public bool LockBorder
        {
            get => _lockBorder;
            set => _lockBorder = value;
        }

        public string LibraryFolder
        {
            get => _libraryFolder;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException(nameof(LibraryFolder) + " must not be empty", nameof(LibraryFolder));
                }

                _libraryFolder = value;
            }
        }

        public static MeshLodSpec Empty()
        {
            return new MeshLodSpec { _levels = Array.Empty<MeshLodLevel>() };
        }

        public static MeshLodLevel[] DefaultLevels()
        {
            return new[]
            {
                new MeshLodLevel(0.5f, 0.01f),
                new MeshLodLevel(0.25f, 0.02f),
                new MeshLodLevel(0.125f, 0.05f),
            };
        }

        // 欠けた項目は既定値のまま読む。値が範囲の外なら sourceName を添えて ArgumentException を投げる。
        public static MeshLodSpec FromJson(string json, string sourceName)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException($"the mesh LOD spec '{sourceName}' is empty", nameof(json));
            }

            var spec = new MeshLodSpec();
            try
            {
                JsonUtility.FromJsonOverwrite(json, spec);
                spec.Validate();
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException($"the mesh LOD spec '{sourceName}' is not valid: {e.Message}", nameof(json), e);
            }

            return spec;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this, true);
        }

        public void SetLevels(IEnumerable<MeshLodLevel> levels)
        {
            if (levels == null)
            {
                throw new ArgumentNullException(nameof(levels));
            }

            var list = new List<MeshLodLevel>();
            foreach (var level in levels)
            {
                if (level == null)
                {
                    throw new ArgumentException("a LOD level is null", nameof(levels));
                }

                level.Validate();
                list.Add(level.Clone());
            }

            CheckLevelCount(list.Count);
            _levels = list.ToArray();
        }

        // Inspector と JSON で入った値は setter を通らないので、作る前にここで同じ範囲かを見る。
        public void Validate()
        {
            CheckLevelCount(_levels?.Length ?? 0);
            for (var i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == null)
                {
                    throw new ArgumentException($"LOD level {i + 1} is missing", nameof(Levels));
                }

                try
                {
                    _levels[i].Validate();
                }
                catch (ArgumentOutOfRangeException e)
                {
                    throw new ArgumentException($"LOD level {i + 1}: {e.Message}", nameof(Levels), e);
                }
            }

            OverdrawThreshold = _overdrawThreshold;
            LibraryFolder = _libraryFolder;
        }

        public MeshLodSpec Clone()
        {
            var clone = (MeshLodSpec)MemberwiseClone();
            if (_levels != null)
            {
                clone._levels = new MeshLodLevel[_levels.Length];
                for (var i = 0; i < _levels.Length; i++)
                {
                    clone._levels[i] = _levels[i]?.Clone();
                }
            }

            return clone;
        }

        private static void CheckLevelCount(int count)
        {
            if (count < 1 || count > MaxLevelCount)
            {
                throw new ArgumentException($"needs 1 to {MaxLevelCount} LOD levels, but has {count}", nameof(Levels));
            }
        }
    }
}
