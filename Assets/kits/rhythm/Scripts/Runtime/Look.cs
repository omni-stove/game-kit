using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 差し替えのプレハブは中心を原点にした 1 x 1 の板として XY の面に作る。キットがレーンの幅とノーツの高さに合わせて伸ばす。
    // 空の欄は GameKit.Runtime の StandInTint で色を付けた四角で作る。
    [Serializable]
    public sealed class Look
    {
        public const float DefaultLaneWidth = 1f;
        public const float DefaultLaneLength = 8f;
        public const float DefaultNoteHeight = 0.3f;

        [SerializeField, Tooltip("1 本のレーンの背景")]
        private AssetOverride<GameObject> _lane;

        [SerializeField, Tooltip("全部のレーンを横切る判定線")]
        private AssetOverride<GameObject> _judgeLine;

        [SerializeField, Tooltip("ノーツ。長押しの頭にも使う")]
        private AssetOverride<GameObject> _note;

        [SerializeField, Tooltip("長押しの頭から終わりまでの帯。縦に伸ばす")]
        private AssetOverride<GameObject> _holdBand;

        [SerializeField, Tooltip("仮の形に使う材質。空なら光の当たらない材質をコードで作る")]
        private AssetOverride<Material> _material;

        [SerializeField, Tooltip("1 本のレーンの幅 (m)")]
        private float _laneWidth = DefaultLaneWidth;

        [SerializeField, Tooltip("判定線からレーンの奥の端までの長さ (m)。tuning.json の scrollSpeed はこの長さを 1 として数える")]
        private float _laneLength = DefaultLaneLength;

        [SerializeField, Tooltip("ノーツの高さ (m)")]
        private float _noteHeight = DefaultNoteHeight;

        public Look()
        {
        }

        public Look(
            GameObject lane = null,
            GameObject judgeLine = null,
            GameObject note = null,
            GameObject holdBand = null,
            Material material = null,
            float laneWidth = DefaultLaneWidth,
            float laneLength = DefaultLaneLength,
            float noteHeight = DefaultNoteHeight)
        {
            _lane = lane;
            _judgeLine = judgeLine;
            _note = note;
            _holdBand = holdBand;
            _material = material;
            _laneWidth = laneWidth;
            _laneLength = laneLength;
            _noteHeight = noteHeight;
        }

        public AssetOverride<GameObject> Lane => _lane;

        public AssetOverride<GameObject> JudgeLine => _judgeLine;

        public AssetOverride<GameObject> Note => _note;

        public AssetOverride<GameObject> HoldBand => _holdBand;

        public AssetOverride<Material> Material => _material;

        public float LaneWidth => _laneWidth;

        public float LaneLength => _laneLength;

        public float NoteHeight => _noteHeight;
    }
}
