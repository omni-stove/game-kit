using GameKit.Runtime;
using Shooter.Core;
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
            if (!(rungSpacing > 0f))
            {
                return false;
            }

            var offset = right ? 1 : 0;
            var rung = (2 * Mathf.RoundToInt(((feetHeight + handHeight) / rungSpacing - offset) * 0.5f)) + offset;
            while (rung * rungSpacing > span.Height)
            {
                rung -= 2;
            }

            if (rung < 1)
            {
                return false;
            }

            var side = span.Right.ToUnity() * (right ? 1f : -1f);
            var position = span.Bottom.ToUnity() + (Vector3.up * (rung * rungSpacing)) + (side * (Mathf.Min(handSpacing, span.Width) * 0.5f));
            grip = new HandGrip(position, Vector3.up, -side);
            return true;
        }
    }
}
