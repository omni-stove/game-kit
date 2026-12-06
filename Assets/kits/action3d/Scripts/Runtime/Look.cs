using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 箱・動く足場・扉の差し替えは中心を原点にした 1 x 1 x 1 の箱として作り、当たりの箱の大きさに合わせて伸ばす。
    // 自機と敵は足元を、星とコインは取る箱の中心を、チェックポイントは触れる箱の底の真ん中を原点にし、伸ばさない。
    // どれも空なら GameKit.Runtime の StandInShapes と StarShape で仮の形を作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private AssetOverride<GameObject> _block;

        [SerializeField]
        private List<LookEntry> _stageBlocks = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _platform;

        [SerializeField]
        private AssetOverride<GameObject> _door;

        [SerializeField]
        private AssetOverride<GameObject> _checkpoint;

        [SerializeField]
        private AssetOverride<GameObject> _star;

        [SerializeField]
        private AssetOverride<GameObject> _coin;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _enemy;

        [SerializeField]
        private List<LookEntry> _enemies = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(
            GameObject block = null,
            IEnumerable<LookEntry> stageBlocks = null,
            GameObject platform = null,
            GameObject door = null,
            GameObject checkpoint = null,
            GameObject star = null,
            GameObject coin = null,
            GameObject player = null,
            GameObject enemy = null,
            IEnumerable<LookEntry> enemies = null,
            Material material = null)
        {
            _block = block;
            _stageBlocks = new List<LookEntry>(stageBlocks ?? Array.Empty<LookEntry>());
            _platform = platform;
            _door = door;
            _checkpoint = checkpoint;
            _star = star;
            _coin = coin;
            _player = player;
            _enemy = enemy;
            _enemies = new List<LookEntry>(enemies ?? Array.Empty<LookEntry>());
            _material = material;
        }

        // ステージごとの差し替え (StageBlocks) に visualId が無いステージの箱に使う。
        public AssetOverride<GameObject> Block => _block;

        public IReadOnlyList<LookEntry> StageBlocks => _stageBlocks;

        public AssetOverride<GameObject> Platform => _platform;

        public AssetOverride<GameObject> Door => _door;

        public AssetOverride<GameObject> Checkpoint => _checkpoint;

        public AssetOverride<GameObject> Star => _star;

        public AssetOverride<GameObject> Coin => _coin;

        // 人型の Animator を持つモデルなら、走る向きへ足と腰を回し、段差で腰を沿わせる (HumanFigure)。
        public AssetOverride<GameObject> Player => _player;

        // 種類ごとの差し替え (Enemies) に visualId が無い敵に使う。
        public AssetOverride<GameObject> Enemy => _enemy;

        public IReadOnlyList<LookEntry> Enemies => _enemies;

        public AssetOverride<Material> Material => _material;

        public GameObject BlockPrefab(string stageVisualId)
        {
            return Pick(_stageBlocks, stageVisualId, _block);
        }

        public GameObject EnemyPrefab(string visualId)
        {
            return Pick(_enemies, visualId, _enemy);
        }

        private static GameObject Pick(List<LookEntry> entries, string visualId, AssetOverride<GameObject> shared)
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

            return shared.Asset;
        }
    }
}
