using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace RailShooter.Runtime
{
    // 差し替えはどれも中心を原点にし、前を +z に向けて作る。敵・ボスの部位・弾・印は半径 1 の大きさで作り、当たりの半径に合わせて伸ばす。
    // 輪は半径 1 で作り、くぐれる半径 (ringRadius) に合わせて伸ばす。自機・照準・道しるべは作った大きさのまま置く。
    // どれも空なら RailStage が仮の形 (三角の機体・箱・球) を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _ship;

        [SerializeField]
        private AssetOverride<GameObject> _aim;

        [SerializeField]
        private AssetOverride<GameObject> _lockMark;

        [SerializeField]
        private AssetOverride<GameObject> _enemy;

        [SerializeField]
        private AssetOverride<GameObject> _bossPart;

        [SerializeField]
        private List<LookEntry> _entries = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _shot;

        [SerializeField]
        private AssetOverride<GameObject> _homingShot;

        [SerializeField]
        private AssetOverride<GameObject> _enemyShot;

        [SerializeField]
        private AssetOverride<GameObject> _ring;

        [SerializeField]
        private AssetOverride<GameObject> _guide;

        [SerializeField]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject ship = null,
            GameObject aim = null,
            GameObject lockMark = null,
            GameObject enemy = null,
            GameObject bossPart = null,
            IEnumerable<LookEntry> entries = null,
            GameObject shot = null,
            GameObject homingShot = null,
            GameObject enemyShot = null,
            GameObject ring = null,
            GameObject guide = null,
            Material material = null)
        {
            _ship = ship;
            _aim = aim;
            _lockMark = lockMark;
            _enemy = enemy;
            _bossPart = bossPart;
            _entries = new List<LookEntry>(entries ?? Array.Empty<LookEntry>());
            _shot = shot;
            _homingShot = homingShot;
            _enemyShot = enemyShot;
            _ring = ring;
            _guide = guide;
            _material = material;
        }

        public AssetOverride<GameObject> Ship => _ship;

        public AssetOverride<GameObject> Aim => _aim;

        // ロックオンの印。印のついた敵の上に、敵の半径に合わせて伸ばして置く。
        public AssetOverride<GameObject> LockMark => _lockMark;

        // visualId ごとの差し替え (Entries) が無い敵に使う。
        public AssetOverride<GameObject> Enemy => _enemy;

        // visualId ごとの差し替え (Entries) が無いボスの部位に使う。
        public AssetOverride<GameObject> BossPart => _bossPart;

        // 敵とボスの部位の visualId ごとの差し替え。
        public IReadOnlyList<LookEntry> Entries => _entries;

        public AssetOverride<GameObject> Shot => _shot;

        // 空なら通常弾 (Shot) の差し替えを使う。
        public AssetOverride<GameObject> HomingShot => _homingShot;

        public AssetOverride<GameObject> EnemyShot => _enemyShot;

        public AssetOverride<GameObject> Ring => _ring;

        // 進んでいるのが見えるよう、道筋の下に決まった間隔で並べる。
        public AssetOverride<GameObject> Guide => _guide;

        public AssetOverride<Material> Material => _material;

        public GameObject EnemyPrefab(string visualId)
        {
            return Entry(visualId) ?? _enemy.Asset;
        }

        public GameObject BossPartPrefab(string visualId)
        {
            return Entry(visualId) ?? _bossPart.Asset;
        }

        public GameObject HomingShotPrefab()
        {
            return _homingShot.IsSet ? _homingShot.Asset : _shot.Asset;
        }

        private GameObject Entry(string visualId)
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
