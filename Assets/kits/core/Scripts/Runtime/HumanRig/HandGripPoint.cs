using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class HandGripPoint : MonoBehaviour
    {
        [SerializeField, Tooltip("手のひらを当てる点。前 (z) が指の向き、上 (y) が親指の側。空ならこの部品の Transform")]
        private Transform _point;

        [SerializeField, Tooltip("握る手。どちらでもよいなら、空いている手のうち近い方が握る")]
        private HandGripSide _side = HandGripSide.Either;

        [SerializeField, Tooltip("指の曲げを下の角度で上書きするか。オフなら腕の設定の角度で握る")]
        private bool _overridesFingerCurl;

        [SerializeField, Range(0f, 90f), Tooltip("指を曲げる角度 (度)。上書きするときだけ使う")]
        private float _fingerCurlDegrees = HumanArmSpec.DefaultFingerCurlDegrees;

        public Transform Point
        {
            get => _point != null ? _point : transform;
            set => _point = value;
        }

        public HandGripSide Side
        {
            get => _side;
            set => _side = value;
        }

        // null なら腕の設定の角度で握る。
        public float? FingerCurlDegrees
        {
            get => _overridesFingerCurl ? _fingerCurlDegrees : (float?)null;
            set
            {
                if (value.HasValue)
                {
                    _fingerCurlDegrees = SpecGuard.Angle(value.Value, nameof(value));
                }

                _overridesFingerCurl = value.HasValue;
            }
        }

        public HandGrip Grip
        {
            get
            {
                var point = Point;
                return new HandGrip(point.position, point.forward, point.up);
            }
        }

        public bool Accepts(bool right)
        {
            return _side == HandGripSide.Either || (_side == HandGripSide.Right) == right;
        }
    }
}
