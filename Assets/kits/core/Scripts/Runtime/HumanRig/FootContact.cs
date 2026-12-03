using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が Apply を呼ぶ。
    public sealed class FootContact
    {
        private const float _minBoneLength = 1e-4f;

        private readonly BoneTurns _turns = new BoneTurns();
        private readonly HandContactSpec _spec;
        private readonly Transform _upper;
        private readonly Transform _lower;
        private readonly Transform _foot;
        private readonly float _length;
        private Quaternion _footRest = Quaternion.identity;
        private Transform _rest;
        private Vector3 _lastPosition;
        private Quaternion _lastRotation;

        private FootContact(Transform upper, Transform lower, Transform foot, float length, HandContactSpec spec)
        {
            _upper = upper;
            _lower = lower;
            _foot = foot;
            _length = length;
            _spec = spec;
        }

        public float Weight { get; private set; }

        public Transform Foot => _foot;

        public static FootContact Bind(Animator animator, bool right, HandContactSpec spec = null)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
            var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
            var foot = animator.GetBoneTransform(right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
            if (upper == null || lower == null || foot == null)
            {
                return null;
            }

            var upperLength = Vector3.Distance(upper.position, lower.position);
            var lowerLength = Vector3.Distance(lower.position, foot.position);
            if (!(upperLength > _minBoneLength) || !(lowerLength > _minBoneLength))
            {
                return null;
            }

            var contact = new FootContact(upper, lower, foot, upperLength + lowerLength, spec ?? HandContactSpec.Default);
            contact.ReadRest(animator);
            return contact;
        }

        // rest は足の裏を置く位置で、前がつま先、上が甲。knee は腿の付け根から見た膝を向ける側 (世界の向き)。rest が null か届かなければ足を離す。
        public void Apply(Transform rest, float ankleMeters, Vector3 knee, float weight, float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(ankleMeters, nameof(ankleMeters));
            SpecGuard.Fraction(weight, nameof(weight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            Restore();
            if (_upper == null || _lower == null || _foot == null)
            {
                Weight = 0f;
                return;
            }

            var target = 0f;
            if (rest != null && weight > 0f
                && Vector3.Distance(_upper.position, rest.position + (rest.up * ankleMeters)) <= _length + _spec.OverreachMeters)
            {
                target = weight;
                _rest = rest;
            }

            Weight = _spec.BlendSeconds > 0f ? Mathf.MoveTowards(Weight, target, deltaSeconds / _spec.BlendSeconds) : target;
            if (!(Weight > 0f))
            {
                return;
            }

            // 離している間も、乗り物が壊されて消えるまでは一緒に動く置き場から離す。
            if (_rest != null)
            {
                _lastPosition = _rest.position + (_rest.up * ankleMeters);
                _lastRotation = _rest.rotation * _footRest;
            }

            var foot = _foot.rotation;
            var solved = TwoBoneIk.Solve(
                ToNumerics(_upper.position), ToNumerics(_lower.position), ToNumerics(_foot.position),
                ToNumerics(_upper.position + knee), ToNumerics(_lastPosition));

            // 腿を回すと脛も動くので、両方を解いた向きを先に求めてから混ぜる。
            var root = ToUnity(solved.RootRotation);
            var lower = Quaternion.Slerp(_lower.rotation, ToUnity(solved.MidRotation) * root * _lower.rotation, Weight);
            _turns.Turn(_upper, Quaternion.Slerp(Quaternion.identity, root, Weight));
            _turns.Turn(_lower, lower * Quaternion.Inverse(_lower.rotation));
            _turns.Turn(_foot, Quaternion.Slerp(foot, _lastRotation, Weight) * Quaternion.Inverse(_foot.rotation));
        }

        public void Restore()
        {
            _turns.Restore();
        }

        public void Reset()
        {
            Restore();
            Weight = 0f;
            _rest = null;
        }

        private void ReadRest(Animator animator)
        {
            // 読む時点の骨は動きの途中でありうるので、アバターが控える T ポーズから取る。
            var rest = new Dictionary<string, Quaternion>(StringComparer.Ordinal);
            foreach (var skeleton in animator.avatar.humanDescription.skeleton)
            {
                // humanDescription は骨を名前でしか持たない。
                rest.TryAdd(skeleton.name, skeleton.rotation);
            }

            for (var bone = _foot; bone != null && bone != animator.transform; bone = bone.parent)
            {
                _footRest = (rest.TryGetValue(bone.name, out var rotation) ? rotation : bone.localRotation) * _footRest;
            }
        }

        private static System.Numerics.Vector3 ToNumerics(Vector3 v)
        {
            return new System.Numerics.Vector3(v.x, v.y, v.z);
        }

        private static Quaternion ToUnity(System.Numerics.Quaternion q)
        {
            return new Quaternion(q.X, q.Y, q.Z, q.W);
        }
    }
}
