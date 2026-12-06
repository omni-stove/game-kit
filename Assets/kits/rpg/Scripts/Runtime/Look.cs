using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 地形のタイル・置物・宝箱は中心を、仲間と NPC の歩く姿は足元を原点にした Sprite で受け、横幅を 1 マスに合わせて置く。
    // 空ならどれも GameKit.Runtime の StandInShapes で仮の形を作る。大きさと時間は Inspector で替えられるよう、ここに既定値ごと持つ。
    [Serializable]
    public sealed class Look
    {
        public const float DefaultCellSize = 1f;
        public const float DefaultViewHeight = 9f;
        public const float DefaultWalkSeconds = 0.2f;

        [SerializeField]
        private List<LookEntry> _tiles = new List<LookEntry>();

        [SerializeField, Tooltip("仲間 (先頭の 1 人を歩かせる) と NPC の歩く姿")]
        private List<WalkerLookEntry> _walkers = new List<WalkerLookEntry>();

        [SerializeField, Tooltip("看板や花など、field.json の things の見た目")]
        private List<LookEntry> _things = new List<LookEntry>();

        [SerializeField]
        private List<ChestLookEntry> _chests = new List<ChestLookEntry>();

        [SerializeField, Tooltip("仮の形に使う材質。空なら今の描画の仕組みに合う物を作る")]
        private AssetOverride<Material> _material;

        [SerializeField, Tooltip("1 マスの一辺 (ワールドの単位)")]
        private float _cellSize = DefaultCellSize;

        [SerializeField, Tooltip("カメラに映す縦の広さ (マスの数)")]
        private float _viewHeight = DefaultViewHeight;

        [SerializeField, Tooltip("1 マス歩くのにかける秒。歩き終えるまで次の一歩を受けない")]
        private float _walkSeconds = DefaultWalkSeconds;

        public Look()
        {
        }

        public Look(
            IEnumerable<LookEntry> tiles = null,
            IEnumerable<WalkerLookEntry> walkers = null,
            IEnumerable<LookEntry> things = null,
            IEnumerable<ChestLookEntry> chests = null,
            Material material = null,
            float cellSize = DefaultCellSize,
            float viewHeight = DefaultViewHeight,
            float walkSeconds = DefaultWalkSeconds)
        {
            _tiles = new List<LookEntry>(tiles ?? Array.Empty<LookEntry>());
            _walkers = new List<WalkerLookEntry>(walkers ?? Array.Empty<WalkerLookEntry>());
            _things = new List<LookEntry>(things ?? Array.Empty<LookEntry>());
            _chests = new List<ChestLookEntry>(chests ?? Array.Empty<ChestLookEntry>());
            _material = material;
            _cellSize = cellSize;
            _viewHeight = viewHeight;
            _walkSeconds = walkSeconds;
        }

        public IReadOnlyList<LookEntry> Tiles => _tiles;

        public IReadOnlyList<WalkerLookEntry> Walkers => _walkers;

        public IReadOnlyList<LookEntry> Things => _things;

        public IReadOnlyList<ChestLookEntry> Chests => _chests;

        public AssetOverride<Material> Material => _material;

        // Inspector で 0 や負の値、数でない値を入れても形が潰れたり止まったりしないよう、読むときに既定値か 0 へ戻す。
        public float CellSize => Positive(_cellSize, DefaultCellSize);

        public float ViewHeight => Positive(_viewHeight, DefaultViewHeight);

        public float WalkSeconds => NonNegative(_walkSeconds);

        // 空なら仮の形を作る。
        public Sprite TileSprite(string visualId) => Find(_tiles, visualId);

        public Sprite ThingSprite(string visualId) => Find(_things, visualId);

        // 向きの絵が無ければ、下を向いた絵で代える。どちらも無ければ null
        public Sprite WalkerSprite(string visualId, FieldDirection facing)
        {
            var entry = FindWalker(visualId);
            return entry == null ? null : entry.SpriteFacing(facing) ?? entry.SpriteFacing(FieldDirection.Down);
        }

        public Sprite ChestSprite(string visualId, bool opened)
        {
            if (string.IsNullOrEmpty(visualId) || _chests == null)
            {
                return null;
            }

            foreach (var entry in _chests)
            {
                if (entry != null && entry.Closed.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                {
                    return opened && entry.Opened.IsSet ? entry.Opened.Asset : entry.Closed.Asset;
                }
            }

            return null;
        }

        private static Sprite Find(List<LookEntry> entries, string visualId)
        {
            if (string.IsNullOrEmpty(visualId) || entries == null)
            {
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry != null && entry.Sprite.IsSet && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                {
                    return entry.Sprite.Asset;
                }
            }

            return null;
        }

        private WalkerLookEntry FindWalker(string visualId)
        {
            if (string.IsNullOrEmpty(visualId) || _walkers == null)
            {
                return null;
            }

            foreach (var entry in _walkers)
            {
                if (entry != null && string.Equals(entry.VisualId, visualId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private static float Positive(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value <= 0f ? fallback : value;
        }

        private static float NonNegative(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f ? 0f : value;
        }
    }
}
