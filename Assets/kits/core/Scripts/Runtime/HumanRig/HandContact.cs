using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が Apply を呼ぶ。
    public sealed class HandContact
    {
        private readonly HumanArm _arm;
        private readonly HandContactSpec _spec;
        private HandGrip _grip;
        private Transform _space;
        private bool _hasSpace;
        private float _curl;

        public HandContact(HumanArm arm, HandContactSpec spec = null)
        {
            _arm = arm ?? throw new ArgumentNullException(nameof(arm));
            _spec = spec ?? HandContactSpec.Default;
        }

        public HumanArm Arm => _arm;

        public float Weight { get; private set; }

        public bool Reaches(HandGrip grip)
        {
            return Vector3.Distance(_arm.Upper.position, _arm.WristFor(grip)) <= _arm.Length + _spec.OverreachMeters;
        }

        public void Apply(HandGrip? grip, Vector3 elbow, float weight, float deltaSeconds)
        {
            Apply(grip, null, elbow, weight, deltaSeconds);
        }

        public void Apply(HandGrip? grip, Transform space, Vector3 elbow, float weight, float deltaSeconds)
        {
            Apply(grip, space, elbow, null, weight, deltaSeconds);
        }

        // elbow は肩から見た肘を向ける側 (世界の向き)。grip が null か届かなければ手を離す。
        // space は grip が付いて動く物。世界の位置で寄せると、速い乗り物のハンドルから手が遅れる。
        // fingerCurlDegrees が null なら腕の設定の角度で握る。
        public void Apply(
            HandGrip? grip, Transform space, Vector3 elbow, float? fingerCurlDegrees, float weight, float deltaSeconds)
        {
            SpecGuard.Fraction(weight, nameof(weight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            Restore();
            if (_arm.Upper == null || _arm.Lower == null || _arm.Hand == null)
            {
                Weight = 0f;
                return;
            }

            // 付いていた物が消えると、控えた位置を世界の位置と取り違える。
            if (_hasSpace && _space == null)
            {
                Weight = 0f;
                _hasSpace = false;
            }

            var target = 0f;
            if (grip.HasValue && weight > 0f && Reaches(grip.Value))
            {
                target = weight;
                Move(grip.Value, space, deltaSeconds);
                _curl = fingerCurlDegrees ?? _arm.Spec.FingerCurlDegrees;
            }

            Weight = _spec.BlendSeconds > 0f ? Mathf.MoveTowards(Weight, target, deltaSeconds / _spec.BlendSeconds) : target;
            if (Weight > 0f)
            {
                _arm.Reach(ToWorld(_grip, _space), _arm.Upper.position + elbow, _curl, Weight);
            }
        }

        public void Restore()
        {
            _arm.Restore();
        }

        public void Reset()
        {
            Restore();
            Weight = 0f;
        }

        private void Move(HandGrip to, Transform space, float deltaSeconds)
        {
            // 離している間の場所は見えないので、前に当てていた所から動かし直さない。
            var blend = Weight > 0f ? 1f - Mathf.Exp(-_spec.MoveSharpness * deltaSeconds) : 1f;
            var from = ToLocal(ToWorld(_grip, _space), space);
            var target = ToLocal(to, space);
            _space = space;
            _hasSpace = space != null;
            _grip = new HandGrip(
                Vector3.Lerp(from.Position, target.Position, blend),
                Vector3.Slerp(from.Fingers, target.Fingers, blend),
                Vector3.Slerp(from.Thumb, target.Thumb, blend));
        }

        private static HandGrip ToWorld(HandGrip grip, Transform space)
        {
            return space == null
                ? grip
                : new HandGrip(space.TransformPoint(grip.Position), space.rotation * grip.Fingers, space.rotation * grip.Thumb);
        }

        private static HandGrip ToLocal(HandGrip grip, Transform space)
        {
            if (space == null)
            {
                return grip;
            }

            var inverse = Quaternion.Inverse(space.rotation);
            return new HandGrip(space.InverseTransformPoint(grip.Position), inverse * grip.Fingers, inverse * grip.Thumb);
        }
    }
}
