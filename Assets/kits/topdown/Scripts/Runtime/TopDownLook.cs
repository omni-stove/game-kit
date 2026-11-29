using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace TopDown.Runtime
{
    // 床・壁・扉の差し替えは中心を原点にした 1 x 1 x 1 の箱として作り、部屋の大きさに合わせて伸ばす。プレイヤーと敵は足元を原点にする。
    // どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
    [Serializable]
    public sealed class TopDownLook
    {
        [SerializeField]
        private AssetOverride<GameObject> _floor;

        [SerializeField]
        private AssetOverride<GameObject> _wall;

        [SerializeField]
        private AssetOverride<GameObject> _door;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _enemy;

        [SerializeField]
        private List<TopDownLookEntry> _enemies = new List<TopDownLookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _healthBar;

        [SerializeField]
        private AssetOverride<Material> _material;

        public TopDownLook()
        {
        }

        public TopDownLook(
            GameObject floor = null,
            GameObject wall = null,
            GameObject door = null,
            GameObject player = null,
            GameObject enemy = null,
            IEnumerable<TopDownLookEntry> enemies = null,
            GameObject healthBar = null,
            Material material = null)
        {
            _floor = floor;
            _wall = wall;
            _door = door;
            _player = player;
            _enemy = enemy;
            _enemies = new List<TopDownLookEntry>(enemies ?? Array.Empty<TopDownLookEntry>());
            _healthBar = healthBar;
            _material = material;
        }

        public AssetOverride<GameObject> Floor => _floor;

        public AssetOverride<GameObject> Wall => _wall;

        public AssetOverride<GameObject> Door => _door;

        public AssetOverride<GameObject> Player => _player;

        // 種類ごとの差し替え (Enemies) に visualId が無い敵に使う。
        public AssetOverride<GameObject> Enemy => _enemy;

        public IReadOnlyList<TopDownLookEntry> Enemies => _enemies;

        // 横 (x) の 1 を体力の満タンとして、残りの割合だけ x を縮める。
        public AssetOverride<GameObject> HealthBar => _healthBar;

        public AssetOverride<Material> Material => _material;

        public GameObject EnemyPrefab(string visualId)
        {
            if (!string.IsNullOrEmpty(visualId) && _enemies != null)
            {
                foreach (var entry in _enemies)
                {
                    if (entry != null && entry.Prefab.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                    {
                        return entry.Prefab.Asset;
                    }
                }
            }

            return _enemy.Asset;
        }
    }
}
