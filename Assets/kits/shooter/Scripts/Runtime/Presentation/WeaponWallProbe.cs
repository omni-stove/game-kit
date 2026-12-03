using System;
using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed class WeaponWallProbe
    {
        // 人型の体は当たり判定の骨だけで十数個ある。体と銃で埋まり切って奥の壁を取りこぼさないよう、それより多く持つ。
        public const int DefaultBufferSize = 32;

        private readonly RaycastHit[] _hits;

        public WeaponWallProbe(int bufferSize = DefaultBufferSize)
        {
            _hits = new RaycastHit[SpecGuard.AtLeast(bufferSize, 1, nameof(bufferSize))];
        }

        public float Measure(
            Vector3 grip,
            Vector3 muzzle,
            float beyondMuzzle,
            float radius,
            LayerMask mask,
            Transform body,
            Transform weapon)
        {
            SpecGuard.NonNegativeFinite(beyondMuzzle, nameof(beyondMuzzle));
            SpecGuard.NonNegativeFinite(radius, nameof(radius));
            var toMuzzle = muzzle - grip;
            var barrel = toMuzzle.magnitude;
            if (!(barrel > 0f) || float.IsInfinity(barrel))
            {
                return float.PositiveInfinity;
            }

            var direction = toMuzzle / barrel;
            var reach = barrel + beyondMuzzle;
            var count = radius > 0f
                ? Physics.SphereCastNonAlloc(grip, radius, direction, _hits, reach, mask, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(grip, direction, _hits, reach, mask, QueryTriggerInteraction.Ignore);
            var nearest = float.PositiveInfinity;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                var hitTransform = hit.collider != null ? hit.collider.transform : null;
                if (hitTransform == null || IsOwn(hitTransform, body) || IsOwn(hitTransform, weapon))
                {
                    continue;
                }

                // 握りの球が始めから重なっている壁は、Unity が距離 0 で返す。銃口が既に壁の中にあるので 0 のまま扱う。
                nearest = Math.Min(nearest, Math.Max(0f, hit.distance));
            }

            // 外した参照で破棄済みのコライダーを掴み続けないよう、使った分を空ける。
            Array.Clear(_hits, 0, count);
            return nearest;
        }

        private static bool IsOwn(Transform hit, Transform root)
        {
            return root != null && hit.IsChildOf(root);
        }
    }
}
