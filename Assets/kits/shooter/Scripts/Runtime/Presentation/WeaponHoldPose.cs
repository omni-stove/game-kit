using System;
using UnityEngine;

namespace Shooter.Runtime
{
    [Serializable]
    public sealed class WeaponHoldPose
    {
        public const float DefaultGripTiltDegrees = 10f;
        public const float DefaultRaisedForward = 0.32f;
        public const float DefaultHandgunRaisedForward = 0.44f;

        public static readonly Vector3 DefaultLeftFingers = new Vector3(0.7f, 0f, 1f);
        public static readonly Vector3 DefaultLeftThumb = new Vector3(-1f, 0.4f, 0f);
        public static readonly Vector3 DefaultHandgunSupport = new Vector3(-0.02f, -0.01f, 0.02f);
        public static readonly Vector3 DefaultHandgunLeftFingers = new Vector3(0.4f, 0f, 1f);

        [SerializeField, Tooltip("右手の手のひらを当てる位置 (m)。武器モデルの根から見た右・上・前")]
        private Vector3 _grip = Vector3.zero;

        [SerializeField, Range(-90f, 90f), Tooltip("右手の指の付け根を、銃口の向きから下へ向ける角度 (度)。銃の握りの傾きに合わせる")]
        private float _gripTiltDegrees = DefaultGripTiltDegrees;

        [SerializeField, Min(0f), Tooltip("顔の高さに構えた銃の握りを、肩より前に出す最小の長さ (m)")]
        private float _raisedForward = DefaultRaisedForward;

        [SerializeField, Tooltip("左手を添えるか。近接武器と二丁持ちは、オンでも添えない")]
        private bool _usesLeftHand = true;

        [SerializeField, Tooltip("左手の支点を下の値で決めるか。オフなら武器モデルの Socket_Support、それも無ければ握りと銃口の間に添える")]
        private bool _hasSupport;

        [SerializeField, Tooltip("左手の支点 (m)。武器モデルの根から見た右・上・前")]
        private Vector3 _support = Vector3.zero;

        [SerializeField, Tooltip("左手が届かないとき、支点を銃身に沿って握りの側へずらすか")]
        private bool _slidesSupport = true;

        [SerializeField, Tooltip("左手の指の付け根の向き。武器モデルから見た右・上・前")]
        private Vector3 _leftFingers = DefaultLeftFingers;

        [SerializeField, Tooltip("左手の親指の側の向き。武器モデルから見た右・上・前")]
        private Vector3 _leftThumb = DefaultLeftThumb;

        [SerializeField, Range(0f, 1f), Tooltip("顔の高さに構えたとき、左肘を銃の下へ入れる割合。手のひらを上にして支える武器は 1")]
        private float _leftElbowUnder = 1f;

        public Vector3 Grip
        {
            get => _grip;
            set => _grip = value;
        }

        public float GripTiltDegrees
        {
            get => _gripTiltDegrees;
            set => _gripTiltDegrees = value;
        }

        public float RaisedForward
        {
            get => _raisedForward;
            set => _raisedForward = value;
        }

        public bool UsesLeftHand
        {
            get => _usesLeftHand;
            set => _usesLeftHand = value;
        }

        public bool HasSupport => _hasSupport;

        public Vector3 Support
        {
            get => _support;
            set
            {
                _support = value;
                _hasSupport = true;
            }
        }

        public bool SlidesSupport
        {
            get => _slidesSupport;
            set => _slidesSupport = value;
        }

        // 長さ 0 の向きでは手の向きが決まらない。
        public Vector3 LeftFingers
        {
            get => _leftFingers.sqrMagnitude > 1e-6f ? _leftFingers : DefaultLeftFingers;
            set => _leftFingers = value;
        }

        public Vector3 LeftThumb
        {
            get => _leftThumb.sqrMagnitude > 1e-6f ? _leftThumb : DefaultLeftThumb;
            set => _leftThumb = value;
        }

        public float LeftElbowUnder
        {
            get => _leftElbowUnder;
            set => _leftElbowUnder = value;
        }

        public static WeaponHoldPose Handgun()
        {
            return new WeaponHoldPose
            {
                RaisedForward = DefaultHandgunRaisedForward,
                Support = DefaultHandgunSupport,
                SlidesSupport = false,
                LeftFingers = DefaultHandgunLeftFingers,
                LeftThumb = Vector3.up,
                LeftElbowUnder = 0f,
            };
        }
    }
}
