using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothCollisionSpec
    {
        public const float DefaultThickness = 0.01f;
        public const float DefaultFriction = 0.1f;
        public const bool DefaultSelfCollision = false;

        [SerializeField, Tooltip("当てる ClothCollider の Id")]
        private string[] _colliderIds = Array.Empty<string>();

        [SerializeField, Min(0f), Tooltip("布の厚み (m)。コライダーの表面からこの分だけ離す")]
        private float _thickness = DefaultThickness;

        [SerializeField, Range(0f, 1f), Tooltip("コライダーに触れたときに接する向きの動きから引く割合")]
        private float _friction = DefaultFriction;

        [SerializeField, Tooltip("布どうしを当てるか")]
        private bool _selfCollision = DefaultSelfCollision;

        public IReadOnlyList<string> ColliderIds => _colliderIds ?? Array.Empty<string>();

        public float Thickness
        {
            get => _thickness;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Thickness), value, "must be finite and not negative");
                }

                _thickness = value;
            }
        }

        public float Friction
        {
            get => _friction;
            set
            {
                if (!(value >= 0f && value <= 1f))
                {
                    throw new ArgumentOutOfRangeException(nameof(Friction), value, "must be between 0 and 1");
                }

                _friction = value;
            }
        }

        public bool SelfCollision
        {
            get => _selfCollision;
            set => _selfCollision = value;
        }

        public void SetColliderIds(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            var list = new List<string>();
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id))
                {
                    throw new ArgumentException("a collider id is empty", nameof(ids));
                }

                list.Add(id);
            }

            _colliderIds = list.ToArray();
        }

        public bool Uses(string colliderId)
        {
            return !string.IsNullOrEmpty(colliderId) && Array.IndexOf(_colliderIds ?? Array.Empty<string>(), colliderId) >= 0;
        }

        // Inspector で入った値は setter を通らないので、計算を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            Thickness = _thickness;
            Friction = _friction;
            foreach (var id in ColliderIds)
            {
                if (string.IsNullOrEmpty(id))
                {
                    throw new ArgumentException("a collider id is empty", nameof(ColliderIds));
                }
            }
        }

        public ClothCollisionSpec Clone()
        {
            var copy = (ClothCollisionSpec)MemberwiseClone();
            copy._colliderIds = (string[])(_colliderIds ?? Array.Empty<string>()).Clone();
            return copy;
        }
    }
}
