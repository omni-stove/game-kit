using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class LockOnAcquisition
    {
        private const float _minLength = 1e-6f;

        public LockOnSettings Settings { get; private set; }

        public int? TargetId { get; private set; }

        public float HeldSeconds { get; private set; }

        public float Progress
        {
            get
            {
                if (!TargetId.HasValue || Settings == null)
                {
                    return 0f;
                }

                var needed = Settings.LockOnSeconds;
                return needed <= 0f ? 1f : Math.Min(1f, HeldSeconds / needed);
            }
        }

        public bool IsLocked => TargetId.HasValue && Progress >= 1f;

        public int? LockedTargetId => IsLocked ? TargetId : null;

        public void Update(
            LockOnSettings settings, float deltaSeconds, bool aiming, Vector3 eye, Vector3 forward, IReadOnlyList<LockOnCandidate> candidates)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            // 持ち替えた設定の秒数で前の設定の捉えた時間を数えないよう、設定が変わったら捉え直す。
            if (!ReferenceEquals(settings, Settings))
            {
                Clear();
                Settings = settings;
            }

            if (!aiming || forward.LengthSquared() < _minLength * _minLength)
            {
                Clear();
                return;
            }

            var unit = Vector3.Normalize(forward);
            int? nearest = null;
            var nearestAngle = float.MaxValue;
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (!IsInRange(settings, eye, candidate.Point))
                {
                    continue;
                }

                var angle = AngleTo(eye, unit, candidate.Point);
                if (angle > settings.ConeDegrees || IsLured(eye, candidate))
                {
                    continue;
                }

                if (candidate.Id == TargetId)
                {
                    HeldSeconds += deltaSeconds;
                    return;
                }

                if (angle < nearestAngle)
                {
                    nearestAngle = angle;
                    nearest = candidate.Id;
                }
            }

            // 捉えたこの刻みも円錐に入っていた時間なので数える。0 から始めると、ロックが毎回 1 刻み遅れる。
            TargetId = nearest;
            HeldSeconds = nearest.HasValue ? deltaSeconds : 0f;
        }

        public void Clear()
        {
            TargetId = null;
            HeldSeconds = 0f;
        }

        public static float AngleTo(Vector3 eye, Vector3 forward, Vector3 point)
        {
            var offset = point - eye;
            var distance = offset.Length();
            if (distance < _minLength)
            {
                return 0f;
            }

            var cos = Math.Max(-1f, Math.Min(1f, Vector3.Dot(forward, offset / distance)));
            return (float)(Math.Acos(cos) * 180.0 / Math.PI);
        }

        public static bool IsInCone(float coneDegrees, Vector3 eye, Vector3 forward, Vector3 point)
        {
            return forward.LengthSquared() >= _minLength * _minLength
                && AngleTo(eye, Vector3.Normalize(forward), point) <= coneDegrees;
        }

        public static bool IsInCone(LockOnSettings settings, Vector3 eye, Vector3 forward, Vector3 point)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return IsInRange(settings, eye, point) && IsInCone(settings.ConeDegrees, eye, forward, point);
        }

        public static bool IsReachable(LockOnSettings settings, Vector3 eye, LockOnCandidate candidate)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return IsInRange(settings, eye, candidate.Point) && !IsLured(eye, candidate);
        }

        private static bool IsInRange(LockOnSettings settings, Vector3 eye, Vector3 point)
        {
            return float.IsPositiveInfinity(settings.Range) || Vector3.Distance(eye, point) <= settings.Range;
        }

        // 囮に誘われた相手は円錐の外にいるのと同じに扱い、捉えた時間を 0 に戻す。囮が消えたあとに残りの時間だけでロックし直させないため。
        private static bool IsLured(Vector3 eye, LockOnCandidate candidate)
        {
            return candidate.Lure != null && candidate.Lure.TryLure(eye, candidate.Point, out _, out _);
        }
    }
}
