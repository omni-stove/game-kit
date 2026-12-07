using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 借りたカメラが壁の向こうへ抜けないよう、球を飛ばして止める。ゲームが ICameraBorrowRig を渡さないとき (StandInCameraRig) に使う。
    public static class CameraWallCheck
    {
        public const float DefaultRadius = 0.2f;

        // 触れたままだと次の移動で重なりとみなして除き、壁を抜けてしまうので、壁の手前にこれだけ隙間を残す。
        public const float FreeMoveSkin = 0.05f;

        // 除くキャラクターの命中で埋まると、その奥の壁が漏れてカメラが壁を抜けるので、群衆でも余る数にする。
        private const int MaxCastHits = 64;

        private static readonly RaycastHit[] _castBuffer = new RaycastHit[MaxCastHits];

        public static Vector3 ResolveBoomPosition(
            Vector3 origin, Vector3 offset, Transform ignoreRoot, Transform alsoIgnore, float radius, LayerMask mask)
        {
            var desired = offset.magnitude;
            if (!(desired >= 1e-6f) || float.IsInfinity(desired))
            {
                return origin;
            }

            var direction = offset / desired;
            var length = TryNearestCast(origin, direction, desired, ignoreRoot, alsoIgnore, false, radius, mask, out var hitDistance, out _)
                ? Mathf.Clamp(hitDistance, 0f, desired)
                : desired;
            return origin + (direction * length);
        }

        // 動き始めにもう重なっているもの (壁の中から始めたときなど) では止めないので、重なりからは抜け出せる。
        public static Vector3 ResolveFreeMove(Vector3 from, Vector3 delta, Transform ignoreRoot, float radius, LayerMask mask)
        {
            var position = from;
            var remaining = delta;

            for (var i = 0; i < 2; i++)
            {
                var length = remaining.magnitude;
                if (!(length >= 1e-6f) || float.IsInfinity(length))
                {
                    return position;
                }

                var direction = remaining / length;
                if (!TryNearestCast(position, direction, length + FreeMoveSkin, ignoreRoot, null, true, radius, mask, out var hitDistance, out var normal))
                {
                    return position + remaining;
                }

                var travel = Mathf.Clamp(hitDistance - FreeMoveSkin, 0f, length);
                position += direction * travel;
                remaining = Vector3.ProjectOnPlane(remaining - (direction * travel), normal);
            }

            return position;
        }

        private static bool TryNearestCast(
            Vector3 origin,
            Vector3 direction,
            float distance,
            Transform ignoreRoot,
            Transform alsoIgnore,
            bool skipStartOverlaps,
            float radius,
            LayerMask mask,
            out float hitDistance,
            out Vector3 normal)
        {
            var count = Physics.SphereCastNonAlloc(
                origin, Mathf.Max(0f, radius), direction, _castBuffer, distance, mask, QueryTriggerInteraction.Ignore);
            hitDistance = 0f;
            normal = Vector3.zero;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = _castBuffer[i];
                var hitTransform = hit.collider.transform;
                if ((ignoreRoot != null && hitTransform.IsChildOf(ignoreRoot)) || (alsoIgnore != null && hitTransform.IsChildOf(alsoIgnore)))
                {
                    continue;
                }

                // Unity は飛ばし始めに重なっていた命中を距離 0・点 0 で返す。
                if (skipStartOverlaps && hit.distance <= 0f && hit.point == Vector3.zero)
                {
                    continue;
                }

                if (!found || hit.distance < hitDistance)
                {
                    found = true;
                    hitDistance = hit.distance;
                    normal = hit.normal;
                }
            }

            Array.Clear(_castBuffer, 0, count);
            return found;
        }
    }
}
