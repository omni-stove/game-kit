using GameKit.Runtime;
using GameKit.World;
using UnityEngine;

namespace Shooter.Runtime
{
    public static class TraversalHandGrips
    {
        // wallNormal は壁から体へ向かう。手のひらを縁の上面に伏せ、指を壁の奥へ向ける。
        public static HandGrip Ledge(Vector3 point, Vector3 wallNormal, float spacing, bool right)
        {
            var into = -Vector3.ProjectOnPlane(wallNormal, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, into) * (right ? 1f : -1f);
            return new HandGrip(point + (side * (spacing * 0.5f)), into, -side);
        }

        // wallPoint は体の正面の、足元の高さの壁の面。normal は壁から体へ向かう。手のひらを面に当て、指を上へ向ける。
        public static HandGrip Wall(Vector3 wallPoint, Vector3 normal, float height, float spacing, float gap, bool right)
        {
            var outward = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, -outward) * (right ? 1f : -1f);
            return new HandGrip(wallPoint + (Vector3.up * height) + (side * (spacing * 0.5f)) + (outward * gap), Vector3.up, -side);
        }

        // 左右で 1 本おきの横木を握り、登るにつれて交互に持ち替える。
        public static bool TryLadder(
            LadderSpan span, float rungSpacing, float feetHeight, float handHeight, float handSpacing, bool right, out HandGrip grip)
        {
            grip = default;
            if (!TryRung(span, rungSpacing, feetHeight + handHeight, right, out var rung))
            {
                return false;
            }

            var side = span.Right.ToUnity() * (right ? 1f : -1f);
            grip = new HandGrip(RungPoint(span, rungSpacing, rung, handSpacing, right), Vector3.up, -side);
            return true;
        }

        // 左右で 1 本おきの横木を踏み、登るにつれて交互に踏み替える。地面の高さに横木は無いので、下端ではその足を離す。
        // 上端で選べる横木が、選ぶ高さから横木の間隔より下へ離れたら、脚が届かないので離す。
        public static bool TryLadderFoot(
            LadderSpan span, float rungSpacing, float feetHeight, float footHeight, float footSpacing, bool right, out Pose rest)
        {
            rest = default;
            var wanted = feetHeight + footHeight;
            if (!TryRung(span, rungSpacing, wanted, right, out var rung) || wanted - (rung * rungSpacing) > rungSpacing)
            {
                return false;
            }

            rest = new Pose(RungPoint(span, rungSpacing, rung, footSpacing, right), Quaternion.LookRotation(span.Facing.ToUnity(), Vector3.up));
            return true;
        }

        private static bool TryRung(LadderSpan span, float rungSpacing, float height, bool right, out int rung)
        {
            rung = 0;
            if (!(rungSpacing > 0f))
            {
                return false;
            }

            var offset = right ? 1 : 0;
            rung = (2 * Mathf.RoundToInt(((height / rungSpacing) - offset) * 0.5f)) + offset;
            while (rung * rungSpacing > span.Height)
            {
                rung -= 2;
            }

            return rung >= 1;
        }

        private static Vector3 RungPoint(LadderSpan span, float rungSpacing, int rung, float spacing, bool right)
        {
            var side = span.Right.ToUnity() * (right ? 1f : -1f);
            return span.Bottom.ToUnity() + (Vector3.up * (rung * rungSpacing)) + (side * (Mathf.Min(spacing, span.Width) * 0.5f));
        }
    }
}
