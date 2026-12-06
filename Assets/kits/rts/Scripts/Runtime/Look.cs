using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Rts.Runtime
{
    // 地形のタイル・霧・見たことのある所の覆い・選択の輪・置く前の建物の影は、マスの中心を原点にした 1 x 1 の板か箱として作り、横 (x・z) をマスの数に合わせて伸ばす。
    // ユニット・建物・資源の置き場・目印は足元の中心を原点にし、建物は横を占めるマスの数に合わせて伸ばす。
    // 目印の名札は TextMesh を持つ物にし、文言キーで引いた名前を入れる。どれも空なら GameKit.Runtime の StandInShapes で仮の形を作る。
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
        private AssetOverride<GameObject> _building;

        [SerializeField]
        private List<LookEntry> _buildings = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _site;

        [SerializeField]
        private List<LookEntry> _sites = new List<LookEntry>();

        [SerializeField]
        private AssetOverride<GameObject> _selectionRing;

        [SerializeField]
        private AssetOverride<GameObject> _fog;

        [SerializeField]
        private AssetOverride<GameObject> _explored;

        [SerializeField]
        private AssetOverride<GameObject> _landmark;

        [SerializeField]
        private AssetOverride<GameObject> _label;

        [SerializeField]
        private AssetOverride<GameObject> _placement;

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
            GameObject building = null,
            IEnumerable<LookEntry> buildings = null,
            GameObject site = null,
            IEnumerable<LookEntry> sites = null,
            GameObject selectionRing = null,
            GameObject fog = null,
            GameObject explored = null,
            GameObject landmark = null,
            GameObject label = null,
            GameObject placement = null,
            GameObject healthBar = null,
            Material material = null)
        {
            _tile = tile;
            _tiles = new List<LookEntry>(tiles ?? Array.Empty<LookEntry>());
            _unit = unit;
            _units = new List<LookEntry>(units ?? Array.Empty<LookEntry>());
            _building = building;
            _buildings = new List<LookEntry>(buildings ?? Array.Empty<LookEntry>());
            _site = site;
            _sites = new List<LookEntry>(sites ?? Array.Empty<LookEntry>());
            _selectionRing = selectionRing;
            _fog = fog;
            _explored = explored;
            _landmark = landmark;
            _label = label;
            _placement = placement;
            _healthBar = healthBar;
            _material = material;
        }

        // 地形ごとの差し替え (Tiles) に visualId が無い地形に使う。
        public AssetOverride<GameObject> Tile => _tile;

        public IReadOnlyList<LookEntry> Tiles => _tiles;

        public AssetOverride<GameObject> Unit => _unit;

        public IReadOnlyList<LookEntry> Units => _units;

        public AssetOverride<GameObject> Building => _building;

        public IReadOnlyList<LookEntry> Buildings => _buildings;

        // 資源の種類 (resources の visualId) ごとに引く。
        public AssetOverride<GameObject> Site => _site;

        public IReadOnlyList<LookEntry> Sites => _sites;

        public AssetOverride<GameObject> SelectionRing => _selectionRing;

        // まだ見たことの無いマスを隠す覆い。
        public AssetOverride<GameObject> Fog => _fog;

        // 見たことはあるが今は見えていないマスに重ねる物。空なら仮の地形の色を暗くし、差し替えたタイルには何も重ねない。
        public AssetOverride<GameObject> Explored => _explored;

        public AssetOverride<GameObject> Landmark => _landmark;

        // TextMesh を子に持てば、そこに目印の名前を入れる。
        public AssetOverride<GameObject> Label => _label;

        // 建物を置く場所を選ぶ間に見せる影。置けるかどうかは仮の形の色でだけ見せる。
        public AssetOverride<GameObject> Placement => _placement;

        // 横 (x) の 1 を体力の満タンとして、残りの割合だけ x を縮める。
        public AssetOverride<GameObject> HealthBar => _healthBar;

        public AssetOverride<Material> Material => _material;

        public GameObject TilePrefab(string visualId) => Find(_tiles, visualId, _tile);

        public GameObject UnitPrefab(string visualId) => Find(_units, visualId, _unit);

        public GameObject BuildingPrefab(string visualId) => Find(_buildings, visualId, _building);

        public GameObject SitePrefab(string visualId) => Find(_sites, visualId, _site);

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
