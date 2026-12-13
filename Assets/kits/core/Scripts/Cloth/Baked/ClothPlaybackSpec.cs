using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothPlaybackSpec
    {
        public const float DefaultSpeed = 1f;
        public const bool DefaultLoop = true;

        public const float LodTransitionFalloff = 0.5f;

        [SerializeField, Tooltip("再生の速さの倍率。0 で止まり、負で逆に流れる")]
        private float _speed = DefaultSpeed;

        [SerializeField, Tooltip("最後まで流したら始めに戻るか")]
        private bool _loop = DefaultLoop;

        [SerializeField, Tooltip("clip が LOD を持つとき、LOD0, LOD1, ... の布が画面の高さに対してこの割合より小さく映ると次の段に替える (0 より大きく 1 より小さく、後ろほど小さく)。"
            + "段の方が多ければ、足りない分は前の値の半分ずつにする。最後の段は小さくなっても消さない")]
        private float[] _lodTransitionHeights = DefaultLodTransitionHeights();

        public float Speed
        {
            get => _speed;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Speed), value, "must be finite");
                }

                _speed = value;
            }
        }

        public bool Loop
        {
            get => _loop;
            set => _loop = value;
        }

        public IReadOnlyList<float> LodTransitionHeights => _lodTransitionHeights ?? Array.Empty<float>();

        public static float[] DefaultLodTransitionHeights()
        {
            return new[] { 0.5f, 0.25f, 0.1f };
        }

        public void SetLodTransitionHeights(IReadOnlyList<float> heights)
        {
            if (heights == null)
            {
                throw new ArgumentNullException(nameof(heights));
            }

            var copy = new float[heights.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = heights[i];
            }

            CheckLodTransitionHeights(copy);
            _lodTransitionHeights = copy;
        }

        // LODGroup の LOD.screenRelativeTransitionHeight に渡す値。最後の段は 0 にして、どれだけ離れても消さない。
        public float LodTransitionHeight(int level, int levelCount)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount), levelCount, "must be at least 1");
            }

            if (level < 0 || level >= levelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"must be 0 to {levelCount - 1}");
            }

            if (level == levelCount - 1)
            {
                return 0f;
            }

            var heights = LodTransitionHeights;
            if (level < heights.Count)
            {
                return heights[level];
            }

            var height = heights.Count > 0 ? heights[heights.Count - 1] : 1f;
            for (var i = heights.Count - 1; i < level; i++)
            {
                height *= LodTransitionFalloff;
            }

            return height;
        }

        // Inspector で入った値は setter を通らないので、再生を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            Speed = _speed;
            CheckLodTransitionHeights(_lodTransitionHeights ?? Array.Empty<float>());
        }

        public ClothPlaybackSpec Clone()
        {
            var clone = (ClothPlaybackSpec)MemberwiseClone();
            clone._lodTransitionHeights = (float[])(_lodTransitionHeights ?? Array.Empty<float>()).Clone();
            return clone;
        }

        private static void CheckLodTransitionHeights(float[] heights)
        {
            for (var i = 0; i < heights.Length; i++)
            {
                var height = heights[i];
                if (!(height > 0f && height < 1f))
                {
                    throw new ArgumentOutOfRangeException(nameof(LodTransitionHeights), height, $"LOD{i} must switch at a height greater than 0 and less than 1");
                }

                if (i > 0 && !(height < heights[i - 1]))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(LodTransitionHeights), height, $"LOD{i} must switch at a height less than LOD{i - 1} ({heights[i - 1]})");
                }
            }
        }
    }
}
