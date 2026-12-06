using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 自機・敵・壊せる物・拾う物の差し替えは足元を原点にし、+X (画面の右) を向いた形で作る。左を向くときは Y 軸で半回転させるので、
    // 3D のモデルはそのまま振り向き、板に貼った絵 (裏も描く材質) は左右が返る。
    // 地面と奥の壁の差し替えは中心を原点にした 1 x 1 x 1 の箱として作り、ステージの大きさに合わせて伸ばす。
    // どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _ground;

        [SerializeField]
        private AssetOverride<GameObject> _backdrop;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _enemy;

        [SerializeField]
        private List<LookEntry> _enemies = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _prop;

        [SerializeField]
        private AssetOverride<GameObject> _item;

        [SerializeField]
        private List<LookEntry> _items = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _healthBar;

        [SerializeField]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject ground = null,
            GameObject backdrop = null,
            GameObject player = null,
            GameObject enemy = null,
            IEnumerable<LookEntry> enemies = null,
            GameObject prop = null,
            GameObject item = null,
            IEnumerable<LookEntry> items = null,
            GameObject healthBar = null,
            Material material = null)
        {
            _ground = ground;
            _backdrop = backdrop;
            _player = player;
            _enemy = enemy;
            _enemies = new List<LookEntry>(enemies ?? Array.Empty<LookEntry>());
            _prop = prop;
            _item = item;
            _items = new List<LookEntry>(items ?? Array.Empty<LookEntry>());
            _healthBar = healthBar;
            _material = material;
        }

        public AssetOverride<GameObject> Ground => _ground;

        public AssetOverride<GameObject> Backdrop => _backdrop;

        public AssetOverride<GameObject> Player => _player;

        // 種類ごとの差し替え (Enemies) にその敵の Id が無いときに使う。
        public AssetOverride<GameObject> Enemy => _enemy;

        public IReadOnlyList<LookEntry> Enemies => _enemies;

        public AssetOverride<GameObject> Prop => _prop;

        // 種類ごとの差し替え (Items) にその物の Id が無いときに使う。
        public AssetOverride<GameObject> Item => _item;

        public IReadOnlyList<LookEntry> Items => _items;

        // 横 (x) の 1 を体力の満タンとして、残りの割合だけ x を縮める。
        public AssetOverride<GameObject> HealthBar => _healthBar;

        public AssetOverride<Material> Material => _material;

        public GameObject EnemyPrefab(string enemyId)
        {
            return Find(_enemies, enemyId) ?? _enemy.Asset;
        }

        public GameObject ItemPrefab(string itemId)
        {
            return Find(_items, itemId) ?? _item.Asset;
        }

        private static GameObject Find(List<LookEntry> entries, string id)
        {
            if (string.IsNullOrEmpty(id) || entries == null)
            {
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry != null && entry.Prefab.IsSet && string.Equals(entry.Id, id, StringComparison.Ordinal))
                {
                    return entry.Prefab.Asset;
                }
            }

            return null;
        }
    }
}
