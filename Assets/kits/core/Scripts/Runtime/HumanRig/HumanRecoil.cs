using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が Apply を呼ぶ。
    public sealed class HumanRecoil
    {
        private readonly BoneTurns _turns = new BoneTurns();
        private readonly List<Transform> _torso;
        private readonly Transform _head;
        private readonly HumanRecoilSpring _torsoSpring;
        private readonly HumanRecoilSpring _headSpring;

        private HumanRecoil(List<Transform> torso, Transform head, HumanRecoilSpec spec)
        {
            _torso = torso;
            _head = head;
            Spec = spec;
            _torsoSpring = new HumanRecoilSpring(spec);
            _headSpring = new HumanRecoilSpring(spec);
        }

        public HumanRecoilSpec Spec { get; }

        public static HumanRecoil Bind(Animator animator, HumanRecoilSpec spec = null)
        {
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return head == null ? null : new HumanRecoil(HumanTorso.AboveLegs(animator), head, spec ?? HumanRecoilSpec.Default);
        }

        // direction は押される向き (世界)。水平の成分だけを使い、体の前から測って控えるので、体が回っても体に対して同じ側へ傾く。
        public void Push(Transform body, Vector3 direction, float torsoDegrees, float headDegrees)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            var local = Quaternion.Inverse(body.rotation) * direction;
            var flat = new System.Numerics.Vector2(local.x, local.z);
            _torsoSpring.Push(flat, torsoDegrees);
            _headSpring.Push(flat, headDegrees);
        }

        public void Apply(Transform body, float weight, float deltaSeconds)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            SpecGuard.Fraction(weight, nameof(weight));
            Restore();
            _torsoSpring.Step(deltaSeconds);
            _headSpring.Step(deltaSeconds);
            if (!(weight > 0f))
            {
                return;
            }

            foreach (var bone in _torso)
            {
                _turns.Turn(bone, Turn(body, _torsoSpring.Tilt, weight / _torso.Count));
            }

            _turns.Turn(_head, Turn(body, _headSpring.Tilt, weight));
        }

        public void Restore()
        {
            _turns.Restore();
        }

        public void Reset()
        {
            Restore();
            _torsoSpring.Reset();
            _headSpring.Reset();
        }

        private static Quaternion Turn(Transform body, System.Numerics.Vector2 tilt, float scale)
        {
            var direction = body.rotation * new Vector3(tilt.X, 0f, tilt.Y);
            return Quaternion.AngleAxis(direction.magnitude * scale, Vector3.Cross(body.up, direction));
        }
    }
}
