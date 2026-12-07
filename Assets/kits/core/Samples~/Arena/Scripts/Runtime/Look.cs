using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    // 床・壁・障害物の差し替えは中心を原点にした 1 x 1 x 1 の箱として作り、ステージの箱の大きさに合わせて伸ばす。
    // 機体は足元を原点にする。弾は中心を原点にした直径 1 の物として作り、当たりの直径に合わせて伸ばす。
    // どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _floor;

        [SerializeField]
        private AssetOverride<GameObject> _wall;

        [SerializeField]
        private AssetOverride<GameObject> _obstacle;

        [SerializeField]
        private AssetOverride<GameObject> _robot;

        [SerializeField]
        private List<LookEntry<GameObject>> _robots = new List<LookEntry<GameObject>>();

        [SerializeField]
        private AssetOverride<GameObject> _shot;

        [SerializeField]
        private AssetOverride<GameObject> _healthBar;

        [SerializeField]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject floor = null,
            GameObject wall = null,
            GameObject obstacle = null,
            GameObject robot = null,
            IEnumerable<LookEntry<GameObject>> robots = null,
            GameObject shot = null,
            GameObject healthBar = null,
            Material material = null)
        {
            _floor = floor;
            _wall = wall;
            _obstacle = obstacle;
            _robot = robot;
            _robots = new List<LookEntry<GameObject>>(robots ?? Array.Empty<LookEntry<GameObject>>());
            _shot = shot;
            _healthBar = healthBar;
            _material = material;
        }

        public AssetOverride<GameObject> Floor => _floor;

        public AssetOverride<GameObject> Wall => _wall;

        public AssetOverride<GameObject> Obstacle => _obstacle;

        // 機体ごとの差し替え (Robots) に id が無い機体に使う。
        public AssetOverride<GameObject> Robot => _robot;

        public IReadOnlyList<LookEntry<GameObject>> Robots => _robots;

        public AssetOverride<GameObject> Shot => _shot;

        // 横 (x) の 1 を体力の満タンとして、残りの割合だけ x を縮める。
        public AssetOverride<GameObject> HealthBar => _healthBar;

        public AssetOverride<Material> Material => _material;

        public GameObject RobotPrefab(string robotId)
        {
            return LookEntries.Find(_robots, robotId) ?? _robot.Asset;
        }
    }
}
