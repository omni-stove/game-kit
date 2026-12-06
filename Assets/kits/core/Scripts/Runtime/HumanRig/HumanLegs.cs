using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // FootPlacementRig と同じく Animator が骨を書いたあとに当てる必要があるので、自分では更新せず、使う側が呼ぶ。
    public sealed class HumanLegs
    {
        private const float _minOffset = 1e-4f;
        private const float _minBend = 1e-6f;

        private readonly Transform[] _left;
        private readonly Transform[] _right;

        private HumanLegs(Transform hips, Transform[] left, Transform[] right)
        {
            Hips = hips;
            _left = left;
            _right = right;
        }

        public Transform Hips { get; }

        public static HumanLegs Bind(Animator animator)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var left = new[]
            {
                animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                animator.GetBoneTransform(HumanBodyBones.LeftFoot),
            };
            var right = new[]
            {
                animator.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                animator.GetBoneTransform(HumanBodyBones.RightLowerLeg),
                animator.GetBoneTransform(HumanBodyBones.RightFoot),
            };
            if (hips == null || Missing(left) || Missing(right))
            {
                return null;
            }

            return new HumanLegs(hips, left, right);
        }

        // 足は動かす前の位置と向きに残し、膝は今の曲がる向きへ曲げる。
        public void MoveHips(Vector3 offset, Vector3 fallbackKnee)
        {
            if (offset.sqrMagnitude < _minOffset * _minOffset)
            {
                return;
            }

            var leftFoot = _left[2].position;
            var rightFoot = _right[2].position;
            var leftTurn = _left[2].rotation;
            var rightTurn = _right[2].rotation;
            Hips.position += offset;
            Reach(_left, leftFoot, leftTurn, fallbackKnee);
            Reach(_right, rightFoot, rightTurn, fallbackKnee);
        }

        private static void Reach(Transform[] leg, Vector3 position, Quaternion rotation, Vector3 fallbackKnee)
        {
            var upper = leg[0];
            var lower = leg[1];
            var foot = leg[2];
            var reach = foot.position - upper.position;
            var thigh = lower.position - upper.position;
            var bend = thigh - Vector3.Project(thigh, reach);
            var pole = lower.position + (bend.sqrMagnitude > _minBend ? bend.normalized : fallbackKnee);
            var solved = TwoBoneIk.Solve(
                ToNumerics(upper.position), ToNumerics(lower.position), ToNumerics(foot.position), ToNumerics(pole), ToNumerics(position));
            upper.rotation = ToUnity(solved.RootRotation) * upper.rotation;
            lower.rotation = ToUnity(solved.MidRotation) * lower.rotation;
            foot.rotation = rotation;
        }

        private static bool Missing(Transform[] bones)
        {
            foreach (var bone in bones)
            {
                if (bone == null)
                {
                    return true;
                }
            }

            return false;
        }

        private static System.Numerics.Vector3 ToNumerics(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        private static Quaternion ToUnity(System.Numerics.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W);
    }
}
