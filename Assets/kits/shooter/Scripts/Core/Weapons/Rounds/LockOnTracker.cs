using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class LockOnTracker
    {
        private readonly LockOnAcquisition _acquisition = new LockOnAcquisition();

        private HomingSpec _homing;
        private LockOnSettings _settings;

        public int? TargetId => _acquisition.TargetId;

        public float HeldSeconds => _acquisition.HeldSeconds;

        public float Progress => _acquisition.Progress;

        public bool IsLocked => _acquisition.IsLocked;

        public int? LockedTargetId => _acquisition.LockedTargetId;

        public void Update(
            HomingSpec homing, float deltaSeconds, bool aiming, Vector3 eye, Vector3 forward, IReadOnlyList<LockOnCandidate> candidates)
        {
            if (homing == null)
            {
                throw new ArgumentNullException(nameof(homing));
            }

            // 捕捉は設定が別の物になると捉え直すので、同じ武器のあいだは同じ設定を渡し続ける。
            // 距離は候補を集める ILockOnTargets が弾の射程で絞っているので、ここでは絞らない。
            if (!ReferenceEquals(homing, _homing))
            {
                _homing = homing;
                _settings = new LockOnSettings(homing.LockOnSeconds, homing.LockOnConeDegrees);
            }

            _acquisition.Update(_settings, deltaSeconds, aiming, eye, forward, candidates);
        }

        public void Clear()
        {
            _acquisition.Clear();
        }

        public static float AngleTo(Vector3 eye, Vector3 forward, Vector3 point)
        {
            return LockOnAcquisition.AngleTo(eye, forward, point);
        }

        public static bool IsInCone(HomingSpec homing, Vector3 eye, Vector3 forward, Vector3 point)
        {
            if (homing == null)
            {
                throw new ArgumentNullException(nameof(homing));
            }

            return LockOnAcquisition.IsInCone(homing.LockOnConeDegrees, eye, forward, point);
        }
    }
}
