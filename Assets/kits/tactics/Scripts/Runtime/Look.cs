using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Tactics.Runtime
{
    // タイルの差し替えは中心を原点にした 1 x 1 x 1 の箱として作り、マスの大きさと厚さに合わせて伸ばす。
    // ハイライトとカーソルはマスの中心を原点にした 1 x 1 の板として作り、横 (x・z) だけをマスの大きさに合わせて伸ばす。
    // ユニットは足元を原点にする。どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _tile;

        [SerializeField]
        private List<LookEntry> _tiles = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _unit;

        [SerializeField]
        private List<LookEntry> _units = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _moveHighlight;

        [SerializeField]
        private AssetOverride<GameObject> _attackHighlight;

        [SerializeField]
        private AssetOverride<GameObject> _cursor;

        [SerializeField]
        private AssetOverride<GameObject> _healthBar;

        [SerializeField]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject tile = null,
            IEnumerable<LookEntry> tiles = null,
            GameObject unit = null,
            IEnumerable<LookEntry> units = null,
            GameObject moveHighlight = null,
            GameObject attackHighlight = null,
            GameObject cursor = null,
            GameObject healthBar = null,
            Material material = null)
        {
            _tile = tile;
            _tiles = new List<LookEntry>(tiles ?? Array.Empty<LookEntry>());
            _unit = unit;
            _units = new List<LookEntry>(units ?? Array.Empty<LookEntry>());
            _moveHighlight = moveHighlight;
            _attackHighlight = attackHighlight;
            _cursor = cursor;
            _healthBar = healthBar;
            _material = material;
        }

        // 地形ごとの差し替え (Tiles) に visualId が無い地形に使う。
        public AssetOverride<GameObject> Tile => _tile;

        public IReadOnlyList<LookEntry> Tiles => _tiles;

        // 種類ごとの差し替え (Units) に visualId が無い種類に使う。
        public AssetOverride<GameObject> Unit => _unit;

        public IReadOnlyList<LookEntry> Units => _units;

        public AssetOverride<GameObject> MoveHighlight => _moveHighlight;

        public AssetOverride<GameObject> AttackHighlight => _attackHighlight;

        public AssetOverride<GameObject> Cursor => _cursor;

        // 横 (x) の 1 を体力の満タンとして、残りの割合だけ x を縮める。
        public AssetOverride<GameObject> HealthBar => _healthBar;

        public AssetOverride<Material> Material => _material;

        public GameObject TilePrefab(string visualId) => Find(_tiles, visualId, _tile);

        public GameObject UnitPrefab(string visualId) => Find(_units, visualId, _unit);

        private static GameObject Find(List<LookEntry> entries, string visualId, AssetOverride<GameObject> fallback)
        {
            if (!string.IsNullOrEmpty(visualId) && entries != null)
            {
                foreach (var entry in entries)
                {
                    if (entry != null && entry.Prefab.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                    {
                        return entry.Prefab.Asset;
                    }
                }
            }

            return fallback.Asset;
        }
    }
}
