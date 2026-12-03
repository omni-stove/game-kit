using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // FootPlacementRig と同じく Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が Reach を呼ぶ。
    public sealed class HumanArm
    {
        private const float _minBoneLength = 1e-4f;

        private const int _rightFingerOffset = HumanBodyBones.RightThumbProximal - HumanBodyBones.LeftThumbProximal;

        private static readonly HumanBodyBones[] _leftFingers =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
        };

        private readonly List<(Transform Bone, Quaternion Open)> _fingers = new List<(Transform, Quaternion)>();
        private readonly HumanArmSpec _spec;
        private readonly bool _isRight;
        private readonly List<(Transform Bone, Quaternion Before, Quaternion After)> _written = new List<(Transform, Quaternion, Quaternion)>();
        private bool _isWritten;
        private Quaternion _frame;
        private Quaternion _upperRest;
        private Quaternion _lowerStart;
        private Quaternion _handRest;

        private HumanArm(bool right, HumanArmSpec spec, Transform upper, Transform lower, Transform hand)
        {
            _isRight = right;
            _spec = spec;
            Upper = upper;
            Lower = lower;
            Hand = hand;
        }

        public HumanArmSpec Spec => _spec;

        public bool IsRight => _isRight;

        public Transform Upper { get; }

        public Transform Lower { get; }

        public Transform Hand { get; }

        public float Length { get; private set; }

        // 伸びきった腕は肘の向きが定まらず、前腕のひねりが飛ぶので、届かせる先はこの長さまでに収める。
        public float MaxReach => Length * _spec.MaxReach;

        // 手の局所の向きで測るが、骨の大きさに左右されないよう長さは世界の m。
        public Vector3 PalmLocal { get; private set; }

        public static HumanArm Bind(Animator animator, bool right, HumanArmSpec spec = null)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            spec ??= HumanArmSpec.Default;
            var offset = right ? _rightFingerOffset : 0;
            var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var middle = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal + offset);
            var index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal + offset);
            var little = animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal + offset);
            if (upper == null || lower == null || hand == null || middle == null || index == null || little == null)
            {
                return null;
            }

            var upperLength = Vector3.Distance(upper.position, lower.position);
            var lowerLength = Vector3.Distance(lower.position, hand.position);
            if (!(upperLength > _minBoneLength) || !(lowerLength > _minBoneLength))
            {
                return null;
            }

            var arm = new HumanArm(right, spec, upper, lower, hand) { Length = upperLength + lowerLength };
            arm.ReadRest(animator, middle.position - hand.position, index.position - little.position);
            foreach (var bone in _leftFingers)
            {
                var finger = animator.GetBoneTransform(bone + offset);
                if (finger != null)
                {
                    arm._fingers.Add((finger, finger.localRotation));
                }
            }

            arm._written.Add((upper, Quaternion.identity, Quaternion.identity));
            arm._written.Add((lower, Quaternion.identity, Quaternion.identity));
            arm._written.Add((hand, Quaternion.identity, Quaternion.identity));
            foreach (var finger in arm._fingers)
            {
                arm._written.Add((finger.Bone, Quaternion.identity, Quaternion.identity));
            }

            return arm;
        }

        public Quaternion HandRotation(HandGrip grip)
        {
            return Quaternion.LookRotation(grip.Fingers, grip.Thumb) * Quaternion.Inverse(_frame);
        }

        public Vector3 WristFor(HandGrip grip)
        {
            return grip.Position - (HandRotation(grip) * PalmLocal);
        }

        public void Curl(float degrees)
        {
            // 動きが書かれないフレームでも積み重ならないよう、控えた向きから曲げる。
            foreach (var finger in _fingers)
            {
                finger.Bone.localRotation = finger.Open;
            }

            var axis = Hand.rotation * _frame * Vector3.up * (_isRight ? -1f : 1f);
            foreach (var finger in _fingers)
            {
                finger.Bone.rotation = Quaternion.AngleAxis(degrees, axis) * finger.Bone.rotation;
            }
        }

        public void Reach(HandGrip grip, Vector3 pole, float weight)
        {
            Reach(grip, pole, _spec.FingerCurlDegrees, weight);
        }

        public void Reach(HandGrip grip, Vector3 pole, float fingerCurlDegrees, float weight)
        {
            SpecGuard.Fraction(weight, nameof(weight));
            if (!(weight > 0f))
            {
                return;
            }

            KeepBefore();
            var animatedUpper = Upper.rotation;
            var animatedLower = Lower.rotation;
            var animatedHand = Hand.rotation;

            // IK は今の曲がりから肘の軸を取る。動きの腕は伸びきりかけていて軸が定まらず、前腕のひねりが飛ぶので、肘を曲げた T ポーズから解く。
            Upper.localRotation = _upperRest;
            Lower.localRotation = _lowerStart;
            var solved = TwoBoneIk.Solve(
                ToNumerics(Upper.position), ToNumerics(Lower.position), ToNumerics(Hand.position),
                ToNumerics(pole), ToNumerics(WristFor(grip)));
            var hand = HandRotation(grip);

            // 上腕を回すと前腕も動くので、両方を解いてから混ぜる。
            Upper.rotation = ToUnity(solved.RootRotation) * Upper.rotation;
            Lower.rotation = ToUnity(solved.MidRotation) * Lower.rotation;
            var upper = Upper.rotation;
            var lower = Lower.rotation;
            Upper.rotation = Quaternion.Slerp(animatedUpper, upper, weight);
            Lower.rotation = Quaternion.Slerp(animatedLower, lower, weight);
            Hand.rotation = Quaternion.Slerp(animatedHand, hand, weight);
            TwistForearm(weight);
            Curl(fingerCurlDegrees * weight);
            KeepAfter();
        }

        // Reach は今の向きから寄せるので、動きが書かれないフレームで続けて呼ぶと寄せた分が積み重なる。呼ぶ側が次の Animator の評価より前に戻す。
        // 同じ骨を BoneTurns などでも回すなら、あとに回した側から戻す。
        public void Restore()
        {
            if (!_isWritten)
            {
                return;
            }

            _isWritten = false;
            foreach (var (bone, before, after) in _written)
            {
                // ほかに書き換えられた骨は、その向きを残す。
                if (bone != null && bone.localRotation == after)
                {
                    bone.localRotation = before;
                }
            }
        }

        // 肩から見た手首の位置が届くまで、direction (単位の長さ) に沿って戻す長さ。
        public static float SlideIntoReach(Vector3 fromShoulder, Vector3 direction, float reach)
        {
            var along = Vector3.Dot(fromShoulder, direction);
            var aside = fromShoulder.sqrMagnitude - (along * along);
            return Mathf.Max(0f, along - Mathf.Sqrt(Mathf.Max(0f, (reach * reach) - aside)));
        }

        private void KeepBefore()
        {
            for (var i = 0; i < _written.Count; i++)
            {
                var (bone, before, after) = _written[i];
                var current = bone.localRotation;

                // 戻さずに続けて Reach しても、最初に書く前の向きまで戻せるようにする。
                _written[i] = (bone, _isWritten && current == after ? before : current, after);
            }
        }

        private void KeepAfter()
        {
            for (var i = 0; i < _written.Count; i++)
            {
                var (bone, before, _) = _written[i];
                _written[i] = (bone, before, bone.localRotation);
            }

            _isWritten = true;
        }

        private void ReadRest(Animator animator, Vector3 fingers, Vector3 thumbSide)
        {
            // 読む時点の骨は動きの途中でありうるので、アバターが控える T ポーズから取る。
            var rest = new Dictionary<string, Quaternion>(StringComparer.Ordinal);
            foreach (var skeleton in animator.avatar.humanDescription.skeleton)
            {
                // humanDescription は骨を名前でしか持たない。
                rest.TryAdd(skeleton.name, skeleton.rotation);
            }

            Quaternion RestRotation(Transform bone) => rest.TryGetValue(bone.name, out var rotation) ? rotation : bone.localRotation;

            var toLocal = Quaternion.Inverse(Hand.rotation);
            _frame = toLocal * Quaternion.LookRotation(fingers, thumbSide);
            PalmLocal = toLocal * (fingers.normalized * _spec.PalmMeters);
            _upperRest = RestRotation(Upper);
            _handRest = RestRotation(Hand);

            var upperInBody = Quaternion.identity;
            for (var bone = Upper; bone != null && bone != animator.transform; bone = bone.parent)
            {
                upperInBody = RestRotation(bone) * upperInBody;
            }

            var flexAxis = Quaternion.Inverse(upperInBody) * Vector3.up;
            var flex = _isRight ? -_spec.StartFlexDegrees : _spec.StartFlexDegrees;
            _lowerStart = Quaternion.AngleAxis(flex, flexAxis) * RestRotation(Lower);
        }

        // 手だけを回すと、手首の皮がねじ切れて細くなる。
        private void TwistForearm(float weight)
        {
            var hand = Hand.rotation;
            var axis = (Hand.position - Lower.position).normalized;
            var turn = hand * Quaternion.Inverse(Lower.rotation * _handRest);
            var along = Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis);
            var degrees = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(along, turn.w) * Mathf.Rad2Deg);
            Lower.rotation = Quaternion.AngleAxis(degrees * _spec.ForearmTwist * weight, axis) * Lower.rotation;
            Hand.rotation = hand;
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
