using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Runtime
{
    // マス (固い床・すり抜け床・とげ)・取得物・弾・攻撃の当たり・部屋の背景の差し替えは、中心を原点にした 1 x 1 x 1 の大きさで作り、キットがマスや当たりの大きさに伸ばす。
    // 自機・敵・セーブ地点は足元を原点にし、右を向いた形で作る。キットは伸ばさず、左を向くときは Y 軸で半回転させる。
    // 敵は種類の visualId、取得物は手に入る能力の visualId、部屋の背景は部屋の visualId で Entries から引く。
    // どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _solid;

        [SerializeField]
        private AssetOverride<GameObject> _platform;

        [SerializeField]
        private AssetOverride<GameObject> _spike;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _savePoint;

        [SerializeField]
        private AssetOverride<GameObject> _shot;

        [SerializeField]
        private AssetOverride<GameObject> _attack;

        [SerializeField]
        private List<LookEntry> _entries = new List<LookEntry>();

        [SerializeField, Tooltip("仮の形に使う材質。空なら描画の仕組みに合う材質をコードで作る")]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject solid = null,
            GameObject platform = null,
            GameObject spike = null,
            GameObject player = null,
            GameObject savePoint = null,
            GameObject shot = null,
            GameObject attack = null,
            IEnumerable<LookEntry> entries = null,
            Material material = null)
        {
            _solid = solid;
            _platform = platform;
            _spike = spike;
            _player = player;
            _savePoint = savePoint;
            _shot = shot;
            _attack = attack;
            _entries = new List<LookEntry>(entries ?? Array.Empty<LookEntry>());
            _material = material;
        }

        public AssetOverride<GameObject> Solid => _solid;

        public AssetOverride<GameObject> Platform => _platform;

        public AssetOverride<GameObject> Spike => _spike;

        public AssetOverride<GameObject> Player => _player;

        public AssetOverride<GameObject> SavePoint => _savePoint;

        public AssetOverride<GameObject> Shot => _shot;

        public AssetOverride<GameObject> Attack => _attack;

        public IReadOnlyList<LookEntry> Entries => _entries ?? (IReadOnlyList<LookEntry>)Array.Empty<LookEntry>();

        public AssetOverride<Material> Material => _material;

        // 空のマスは何も置かないので null を返す。
        public GameObject TilePrefab(Tile tile)
        {
            switch (tile)
            {
                case Tile.Solid:
                    return _solid.Asset;
                case Tile.Platform:
                    return _platform.Asset;
                case Tile.Spike:
                    return _spike.Asset;
                default:
                    return null;
            }
        }

        // 入っていない Id や、プレハブの欄が空の行は null を返し、呼ぶ側に仮の形を作らせる。
        public GameObject Prefab(string visualId)
        {
            if (string.IsNullOrEmpty(visualId) || _entries == null)
            {
                return null;
            }

            foreach (var entry in _entries)
            {
                if (entry != null && entry.Prefab.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                {
                    return entry.Prefab.Asset;
                }
            }

            return null;
        }
    }
}
