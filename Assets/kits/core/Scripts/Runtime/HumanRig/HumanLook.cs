using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が Apply を呼ぶ。
    public sealed class HumanLook
    {
        private const float _minSqrDistance = 1e-4f;

        private readonly BoneTurns _turns = new BoneTurns();
        private readonly List<(Transform Bone, float Share)> _bones = new List<(Transform, float)>();
        private readonly HumanLookTracker _tracker;
        private readonly Transform _head;

        private HumanLook(HumanLookSpec spec, Transform head)
        {
            Spec = spec;
            _head = head;
            _tracker = new HumanLookTracker(spec);
        }

        public HumanLookSpec Spec { get; }

        public float Weight => _tracker.Weight;

        public float YawDegrees => _tracker.YawDegrees;

        public float PitchDegrees => _tracker.PitchDegrees;

        public static HumanLook Bind(Animator animator, HumanLookSpec spec = null)
        {
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head == null)
            {
                return null;
            }

            spec ??= HumanLookSpec.Default;
            var look = new HumanLook(spec, head);
            var torso = HumanTorso.AboveLegs(animator);
            foreach (var bone in torso)
            {
                look._bones.Add((bone, spec.TorsoShare / torso.Count));
            }

            // 無い骨の分は頭が受け持ち、合わせて注視点の方へ向く。
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            if (neck != null)
            {
                look._bones.Add((neck, spec.NeckShare));
            }

            look._bones.Add((head, 1f - (torso.Count > 0 ? spec.TorsoShare : 0f) - (neck != null ? spec.NeckShare : 0f)));
            return look;
        }

        // 向きの角度は body の前から測る。point が null なら正面へ戻す。
        public void Apply(Transform body, Vector3? point, float weight, float deltaSeconds)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            SpecGuard.Fraction(weight, nameof(weight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            Restore();
            if (_head == null)
            {
                return;
            }

            var direction = point.HasValue ? Quaternion.Inverse(body.rotation) * (point.Value - _head.position) : Vector3.zero;
            var flat = new Vector2(direction.x, direction.z).magnitude;
            if (direction.sqrMagnitude > _minSqrDistance)
            {
                _tracker.Follow(
                    Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, Mathf.Atan2(direction.y, flat) * Mathf.Rad2Deg, weight, deltaSeconds);
            }
            else
            {
                _tracker.Release(deltaSeconds);
            }

            if (!(_tracker.Weight > 0f))
            {
                return;
            }

            // 骨ごとに上下と左右をまとめて回すと、配分した回転の積が注視の向きからずれる。
            Turn(body.right, -_tracker.PitchDegrees * _tracker.Weight);
            Turn(body.up, _tracker.YawDegrees * _tracker.Weight);
        }

        public void Restore()
        {
            _turns.Restore();
        }

        public void Reset()
        {
            Restore();
            _tracker.Reset();
        }

        private void Turn(Vector3 axis, float degrees)
        {
            foreach (var (bone, share) in _bones)
            {
                _turns.Turn(bone, Quaternion.AngleAxis(degrees * share, axis));
            }
        }
    }
}
