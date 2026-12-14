using System;

namespace Shooter.Core
{
    // 試合の進行は文を作らず、何をどう出すかは UI が決めるので、再生の値だけを持つ。
    // 倒した相手は名前でなく PlayerId と (敵なら) データの名前のキーで持つ。GameObject の名前を表示に流さないため。
    public readonly struct KillCamStatus : IEquatable<KillCamStatus>
    {
        public const int NoKiller = -1;

        // default では null になるので、読むときに空文字へ寄せる。
        private readonly string _killerNameKey;
        private readonly string _weaponId;

        // default でも「相手なし」になるよう、Id に 1 を足して持つ。
        private readonly int _killerIdPlusOne;

        public KillCamStatus(int killerId, string killerNameKey, string weaponId, float durationSeconds, float elapsedSeconds, float speed)
        {
            if (!(durationSeconds >= 0f) || float.IsInfinity(durationSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), durationSeconds, "durationSeconds must be finite and not negative");
            }

            if (float.IsNaN(elapsedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds), elapsedSeconds, "elapsedSeconds must be a number");
            }

            if (!KillCamPlayback.IsValidSpeed(speed))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "speed must be positive and finite");
            }

            _killerIdPlusOne = killerId < 0 ? 0 : killerId + 1;
            _killerNameKey = killerNameKey == null ? string.Empty : killerNameKey.Trim();
            _weaponId = weaponId ?? string.Empty;
            DurationSeconds = durationSeconds;
            ElapsedSeconds = Math.Clamp(elapsedSeconds, 0f, durationSeconds);
            Speed = speed;
        }

        public int KillerId => _killerIdPlusOne - 1;

        public bool HasKiller => _killerIdPlusOne > 0;

        public string KillerNameKey => _killerNameKey ?? string.Empty;

        public bool IsEnemyKiller => KillerNameKey.Length > 0;

        public string WeaponId => _weaponId ?? string.Empty;

        public float DurationSeconds { get; }

        public float ElapsedSeconds { get; }

        public float Speed { get; }

        public float Progress => DurationSeconds > 0f ? ElapsedSeconds / DurationSeconds : 1f;

        public float RemainingSeconds => Speed > 0f ? (DurationSeconds - ElapsedSeconds) / Speed : 0f;

        public KillCamStatus At(float elapsedSeconds)
        {
            return new KillCamStatus(KillerId, KillerNameKey, WeaponId, DurationSeconds, elapsedSeconds, Speed);
        }

        public bool Equals(KillCamStatus other)
        {
            return KillerId == other.KillerId
                && KillerNameKey == other.KillerNameKey
                && WeaponId == other.WeaponId
                && DurationSeconds.Equals(other.DurationSeconds)
                && ElapsedSeconds.Equals(other.ElapsedSeconds)
                && Speed.Equals(other.Speed);
        }

        public static bool operator ==(KillCamStatus left, KillCamStatus right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(KillCamStatus left, KillCamStatus right)
        {
            return !left.Equals(right);
        }

        public override bool Equals(object obj)
        {
            return obj is KillCamStatus other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(KillerId, KillerNameKey, WeaponId, DurationSeconds, ElapsedSeconds, Speed);
        }

        public override string ToString()
        {
            return "killer=" + KillerId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + (IsEnemyKiller ? "(" + KillerNameKey + ")" : string.Empty)
                + " weapon=" + WeaponId
                + " " + ElapsedSeconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + "/" + DurationSeconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + "s at " + Speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x";
        }
    }
}
