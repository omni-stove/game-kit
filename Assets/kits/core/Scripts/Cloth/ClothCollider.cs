using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    public enum ClothColliderAxis
    {
        X,
        Y,
        Z,
    }

    [DisallowMultipleComponent]
    public sealed class ClothCollider : MonoBehaviour
    {
        public const ClothColliderKind DefaultKind = ClothColliderKind.Sphere;
        public const ClothColliderAxis DefaultAxis = ClothColliderAxis.Y;
        public const float DefaultRadius = 0.05f;
        public const float DefaultLength = 0.2f;

        [SerializeField, Tooltip("ClothCollisionSpec からこのコライダーを指す Id")]
        private string _id = string.Empty;

        [SerializeField]
        private ClothColliderKind _kind = DefaultKind;

        [SerializeField, Tooltip("骨のローカル座標での中心")]
        private Vector3 _center = Vector3.zero;

        [SerializeField, Min(0f), Tooltip("半径 (骨のローカルの長さ)")]
        private float _radius = DefaultRadius;

        [SerializeField, Min(0f), Tooltip("カプセルの両端の球の中心どうしの距離 (骨のローカルの長さ)")]
        private float _length = DefaultLength;

        [SerializeField, Tooltip("カプセルの軸の向き (骨のローカル)")]
        private ClothColliderAxis _axis = DefaultAxis;

        public string Id
        {
            get => _id ?? string.Empty;
            set => _id = value ?? throw new ArgumentNullException(nameof(Id));
        }

        public ClothColliderKind Kind
        {
            get => _kind;
            set
            {
                if (!Enum.IsDefined(typeof(ClothColliderKind), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Kind), value, "is not a collider kind");
                }

                _kind = value;
            }
        }

        public Vector3 Center
        {
            get => _center;
            set => _center = value;
        }

        public float Radius
        {
            get => _radius;
            set => _radius = NonNegative(value, nameof(Radius));
        }

        public float Length
        {
            get => _length;
            set => _length = NonNegative(value, nameof(Length));
        }

        public ClothColliderAxis Axis
        {
            get => _axis;
            set
            {
                if (!Enum.IsDefined(typeof(ClothColliderAxis), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Axis), value, "is not an axis");
                }

                _axis = value;
            }
        }

        // 同じプレハブを並べると Id が重なるので、シーン全体ではなく持ち主のキャラクターの中だけで Id を引く。
        public static Transform CharacterRootOf(Transform member)
        {
            if (member == null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            // キャラクターをまとめる親の下に並べると一番上の親は共有になるので、動かしている Animator があればそこを根とする。
            var animator = member.GetComponentInParent<Animator>(true);
            return animator != null ? animator.transform : member.root;
        }

        public static void CollectUnder(Transform root, List<ClothCollider> into)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (into == null)
            {
                throw new ArgumentNullException(nameof(into));
            }

            into.Clear();
            root.GetComponentsInChildren(true, into);
        }

        // 骨が拡大されていても球のままにするため、半径には 3 軸のうち最も大きい拡大率を掛ける。
        public ClothColliderShape GetWorldShape()
        {
            var t = transform;
            var scale = t.lossyScale;
            var radius = Mathf.Max(0f, _radius) * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            if (_kind == ClothColliderKind.Sphere)
            {
                return ClothColliderShape.Sphere((float3)t.TransformPoint(_center), radius);
            }

            var half = LocalAxis(_axis) * (Mathf.Max(0f, _length) * 0.5f);
            return ClothColliderShape.Capsule((float3)t.TransformPoint(_center - half), (float3)t.TransformPoint(_center + half), radius);
        }

        private static Vector3 LocalAxis(ClothColliderAxis axis)
        {
            switch (axis)
            {
                case ClothColliderAxis.X:
                    return Vector3.right;
                case ClothColliderAxis.Z:
                    return Vector3.forward;
                default:
                    return Vector3.up;
            }
        }

        private static float NonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be finite and not negative");
            }

            return value;
        }
    }
}
