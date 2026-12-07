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
        private List<LookEntry<GameObject>> _tiles = new List<LookEntry<GameObject>>();

        [SerializeField]
        private AssetOverride<GameObject> _unit;

        [SerializeField]
        private List<LookEntry<GameObject>> _units = new List<LookEntry<GameObject>>();

        [SerializeField]
        private AssetOverride<GameObject> _building;

        [SerializeField]
        private List<LookEntry<GameObject>> _buildings = new List<LookEntry<GameObject>>();

        [SerializeField]
        private AssetOverride<GameObject> _site;

        [SerializeField]
        private List<LookEntry<GameObject>> _sites = new List<LookEntry<GameObject>>();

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

        [SerializeField]
        private LookColors _colors = new LookColors();

        public Look()
        {
        }

        public Look(
            GameObject tile = null,
            IEnumerable<LookEntry<GameObject>> tiles = null,
            GameObject unit = null,
            IEnumerable<LookEntry<GameObject>> units = null,
            GameObject building = null,
            IEnumerable<LookEntry<GameObject>> buildings = null,
            GameObject site = null,
            IEnumerable<LookEntry<GameObject>> sites = null,
            GameObject selectionRing = null,
            GameObject fog = null,
            GameObject explored = null,
            GameObject landmark = null,
            GameObject label = null,
            GameObject placement = null,
            GameObject healthBar = null,
            Material material = null,
            LookColors colors = null)
        {
            _tile = tile;
            _tiles = new List<LookEntry<GameObject>>(tiles ?? Array.Empty<LookEntry<GameObject>>());
            _unit = unit;
            _units = new List<LookEntry<GameObject>>(units ?? Array.Empty<LookEntry<GameObject>>());
            _building = building;
            _buildings = new List<LookEntry<GameObject>>(buildings ?? Array.Empty<LookEntry<GameObject>>());
            _site = site;
            _sites = new List<LookEntry<GameObject>>(sites ?? Array.Empty<LookEntry<GameObject>>());
            _selectionRing = selectionRing;
            _fog = fog;
            _explored = explored;
            _landmark = landmark;
            _label = label;
            _placement = placement;
            _healthBar = healthBar;
            _material = material;
            _colors = colors ?? new LookColors();
        }

        // 地形ごとの差し替え (Tiles) に visualId が無い地形に使う。
        public AssetOverride<GameObject> Tile => _tile;

        public IReadOnlyList<LookEntry<GameObject>> Tiles => _tiles;

        public AssetOverride<GameObject> Unit => _unit;

        public IReadOnlyList<LookEntry<GameObject>> Units => _units;

        public AssetOverride<GameObject> Building => _building;

        public IReadOnlyList<LookEntry<GameObject>> Buildings => _buildings;

        // 資源の種類 (resources の visualId) ごとに引く。
        public AssetOverride<GameObject> Site => _site;

        public IReadOnlyList<LookEntry<GameObject>> Sites => _sites;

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

        public LookColors Colors => _colors ?? LookColors.Default;

        public GameObject TilePrefab(string visualId) => LookEntries.Find(_tiles, visualId) ?? _tile.Asset;

        public GameObject UnitPrefab(string visualId) => LookEntries.Find(_units, visualId) ?? _unit.Asset;

        public GameObject BuildingPrefab(string visualId) => LookEntries.Find(_buildings, visualId) ?? _building.Asset;

        public GameObject SitePrefab(string visualId) => LookEntries.Find(_sites, visualId) ?? _site.Asset;
    }
}
