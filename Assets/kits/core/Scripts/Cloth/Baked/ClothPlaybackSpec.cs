using System;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothPlaybackSpec
    {
        public const float DefaultSpeed = 1f;
        public const bool DefaultLoop = true;

        [SerializeField, Tooltip("再生の速さの倍率。0 で止まり、負で逆に流れる")]
        private float _speed = DefaultSpeed;

        [SerializeField, Tooltip("最後まで流したら始めに戻るか")]
        private bool _loop = DefaultLoop;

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

        // Inspector で入った値は setter を通らないので、再生を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            Speed = _speed;
        }

        public ClothPlaybackSpec Clone()
        {
            return (ClothPlaybackSpec)MemberwiseClone();
        }
    }
}
