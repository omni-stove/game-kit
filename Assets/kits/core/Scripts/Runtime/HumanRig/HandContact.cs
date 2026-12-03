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

        // elbow は肩から見た肘を向ける側 (世界の向き)。grip が null か届かなければ手を離す。
        public void Apply(HandGrip? grip, Vector3 elbow, float weight, float deltaSeconds)
        {
            SpecGuard.Fraction(weight, nameof(weight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            Restore();
            if (_arm.Upper == null || _arm.Lower == null || _arm.Hand == null)
            {
                Weight = 0f;
                return;
            }

            var target = 0f;
            if (grip.HasValue && weight > 0f && Reaches(grip.Value))
            {
                target = weight;
                Move(grip.Value, deltaSeconds);
            }

            Weight = _spec.BlendSeconds > 0f ? Mathf.MoveTowards(Weight, target, deltaSeconds / _spec.BlendSeconds) : target;
            if (Weight > 0f)
            {
                _arm.Reach(_grip, _arm.Upper.position + elbow, Weight);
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

        private void Move(HandGrip to, float deltaSeconds)
        {
            // 離している間の場所は見えないので、前に当てていた所から動かし直さない。
            var blend = Weight > 0f ? 1f - Mathf.Exp(-_spec.MoveSharpness * deltaSeconds) : 1f;
            _grip = new HandGrip(
                Vector3.Lerp(_grip.Position, to.Position, blend),
                Vector3.Slerp(_grip.Fingers, to.Fingers, blend),
                Vector3.Slerp(_grip.Thumb, to.Thumb, blend));
        }
    }
}
