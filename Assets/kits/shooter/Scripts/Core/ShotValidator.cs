using System;
using System.Numerics;
using GameKit.World;

namespace Shooter.Core
{
    public static class ShotValidator
    {
        // 目の高さと、予測で先に進んでいる分 (ダッシュ 8m/s で 0.2 秒ほど) を見込んだ長さ。
        public const float DefaultMaxOriginOffset = 3f;

        // これより短い向きは 0 とみなす。
        private const float _minDirectionLengthSquared = 1e-12f;

        public static ShotRejection Check(Vector3 origin, Vector3 direction, ShotTime time, Vector3 shooterPosition, float maxOriginOffset)
        {
            if (float.IsNaN(maxOriginOffset) || float.IsInfinity(maxOriginOffset) || maxOriginOffset < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxOriginOffset), maxOriginOffset, "maxOriginOffset must be finite and not negative");
            }

            if (!WorldGeometry.IsFinite(origin))
            {
                return ShotRejection.InvalidOrigin;
            }

            if (!TryNormalizeDirection(direction, _minDirectionLengthSquared, out _))
            {
                return ShotRejection.InvalidDirection;
            }

            if (!time.IsValid)
            {
                return ShotRejection.InvalidTime;
            }

            // サーバー側の位置は自分で計算した値なので有限のはずだが、念のため比較が偽になる NaN も弾く
            var offset = Vector3.DistanceSquared(origin, shooterPosition);
            if (!(offset <= (double)maxOriginOffset * maxOriginOffset))
            {
                return ShotRejection.OriginTooFar;
            }

            return ShotRejection.None;
        }

        public static bool TryNormalizeDirection(Vector3 direction, float minLengthSquared, out Vector3 unit)
        {
            unit = default;
            if (!WorldGeometry.IsFinite(direction))
            {
                return false;
            }

            // 成分が有限でも 2 乗の和は float で +∞ にあふれ、そのまま割ると零ベクトルや NaN になるので、長さの 2 乗も有限か見る。
            // 下限は「以上でなければ断る」と書く。「未満なら断る」では NaN の下限や長さが比較を偽にして通ってしまう
            var lengthSquared = direction.LengthSquared();
            if (!WorldGeometry.IsFinite(lengthSquared) || !(lengthSquared > 0f) || !(lengthSquared >= minLengthSquared))
            {
                return false;
            }

            var normalized = direction / (float)Math.Sqrt(lengthSquared);
            if (!WorldGeometry.IsFinite(normalized))
            {
                return false;
            }

            unit = normalized;
            return true;
        }
    }
}
