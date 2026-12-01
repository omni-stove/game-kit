using System;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class BoneSpringSpec
    {
        public const float DefaultDamping = 0.1f;
        public const float DefaultStiffness = 0.05f;
        public const float DefaultGravityScale = 1f;
        public const float DefaultWorldInertiaScale = 0.8f;
        public const bool DefaultKeepLength = true;
        public const float DefaultCollisionRadius = 0.02f;
        public const float DefaultTargetFrequency = 60f;
        public const int DefaultMaxSubsteps = 4;
        public const float DefaultTeleportDistance = 1f;

        [SerializeField, Range(0f, 1f), Tooltip("ステップごとに速度から引く割合")]
        private float _damping = DefaultDamping;

        [SerializeField, Range(0f, 1f), Tooltip("ステップごとにアニメーションの姿勢へ戻す割合。1 で姿勢どおりになる")]
        private float _stiffness = DefaultStiffness;

        [SerializeField, Tooltip("重力の倍率")]
        private float _gravityScale = DefaultGravityScale;

        [SerializeField, Range(0f, 1f), Tooltip("根元がワールドで動いた分を節が受け継ぐ割合。0 で動きにそのまま付いていく")]
        private float _worldInertiaScale = DefaultWorldInertiaScale;

        [SerializeField, Tooltip("親からの長さをアニメーションの長さに保つか")]
        private bool _keepLength = DefaultKeepLength;

        [SerializeField, Tooltip("根元 (0) から先端 (1) までで剛性に掛ける倍率")]
        private AnimationCurve _stiffnessCurve = AnimationCurve.Constant(0f, 1f, 1f);

        [SerializeField, Tooltip("根元 (0) から先端 (1) までで減衰に掛ける倍率")]
        private AnimationCurve _dampingCurve = AnimationCurve.Constant(0f, 1f, 1f);

        [SerializeField, Min(0f), Tooltip("節の当たり判定の半径 (m)")]
        private float _collisionRadius = DefaultCollisionRadius;

        [SerializeField, Min(1f), Tooltip("計算する頻度 (Hz)。描画のフレームレートとは別に、この間隔で進める")]
        private float _targetFrequency = DefaultTargetFrequency;

        [SerializeField, Min(1), Tooltip("1 フレームで進めるステップの上限。重いフレームで計算が膨らまないようにする")]
        private int _maxSubsteps = DefaultMaxSubsteps;

        [SerializeField, Min(0.0001f), Tooltip("根元が 1 回でこの距離 (m) より動いたらテレポートとみなし、揺れを姿勢に合わせ直す")]
        private float _teleportDistance = DefaultTeleportDistance;

        public float Damping
        {
            get => _damping;
            set => _damping = UnitInterval(value, nameof(Damping));
        }

        public float Stiffness
        {
            get => _stiffness;
            set => _stiffness = UnitInterval(value, nameof(Stiffness));
        }

        public float GravityScale
        {
            get => _gravityScale;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(GravityScale), value, "must be finite");
                }

                _gravityScale = value;
            }
        }

        public float WorldInertiaScale
        {
            get => _worldInertiaScale;
            set => _worldInertiaScale = UnitInterval(value, nameof(WorldInertiaScale));
        }

        public bool KeepLength
        {
            get => _keepLength;
            set => _keepLength = value;
        }

        public AnimationCurve StiffnessCurve
        {
            get => _stiffnessCurve;
            set => _stiffnessCurve = value ?? throw new ArgumentNullException(nameof(StiffnessCurve));
        }

        public AnimationCurve DampingCurve
        {
            get => _dampingCurve;
            set => _dampingCurve = value ?? throw new ArgumentNullException(nameof(DampingCurve));
        }

        public float CollisionRadius
        {
            get => _collisionRadius;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(CollisionRadius), value, "must be finite and not negative");
                }

                _collisionRadius = value;
            }
        }

        public float TargetFrequency
        {
            get => _targetFrequency;
            set
            {
                if (!(value >= 1f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(TargetFrequency), value, "must be a finite frequency of at least 1 Hz");
                }

                _targetFrequency = value;
            }
        }

        public int MaxSubsteps
        {
            get => _maxSubsteps;
            set
            {
                if (value < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(MaxSubsteps), value, "must be at least 1");
                }

                _maxSubsteps = value;
            }
        }

        public float TeleportDistance
        {
            get => _teleportDistance;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(TeleportDistance), value, "must be finite and positive");
                }

                _teleportDistance = value;
            }
        }

        // Inspector で入った値は setter を通らないので、計算を始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            Damping = _damping;
            Stiffness = _stiffness;
            GravityScale = _gravityScale;
            WorldInertiaScale = _worldInertiaScale;
            StiffnessCurve = _stiffnessCurve;
            DampingCurve = _dampingCurve;
            CollisionRadius = _collisionRadius;
            TargetFrequency = _targetFrequency;
            MaxSubsteps = _maxSubsteps;
            TeleportDistance = _teleportDistance;
        }

        // AnimationCurve は参照型なので、複製先で曲線を書き換えても元に響かないよう作り直す。
        public BoneSpringSpec Clone()
        {
            var copy = (BoneSpringSpec)MemberwiseClone();
            copy._stiffnessCurve = CopyCurve(_stiffnessCurve);
            copy._dampingCurve = CopyCurve(_dampingCurve);
            return copy;
        }

        private static AnimationCurve CopyCurve(AnimationCurve curve)
        {
            if (curve == null)
            {
                return null;
            }

            return new AnimationCurve(curve.keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };
        }

        private static float UnitInterval(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be between 0 and 1");
            }

            return value;
        }
    }
}
