using System;

namespace GameKit.Core
{
    public sealed class HealthRegenerator
    {
        public Health Health { get; }

        public float RegenDelaySeconds { get; }

        public float RegenPerSecond { get; }

        public float DelayRemainingSeconds => _delayRemaining;

        private float _delayRemaining;

        // float だと大きな Tick を足したときに桁落ちしやすいので double でためる
        private double _pending;

        public HealthRegenerator(Health health, MatchRules rules)
            : this(
                health,
                (rules ?? throw new ArgumentNullException(nameof(rules))).RegenDelaySeconds,
                rules.RegenPerSecond)
        {
        }

        public HealthRegenerator(Health health, float regenDelaySeconds, float regenPerSecond)
        {
            SpecGuard.NonNegativeFinite(regenDelaySeconds, nameof(regenDelaySeconds));
            SpecGuard.NonNegativeFinite(regenPerSecond, nameof(regenPerSecond));
            Health = health ?? throw new ArgumentNullException(nameof(health));
            RegenDelaySeconds = regenDelaySeconds;
            RegenPerSecond = regenPerSecond;
        }

        public void NotifyDamaged()
        {
            _delayRemaining = RegenDelaySeconds;
            _pending = 0d;
        }

        // 体力の上限を替えるときは Health を作り直すので、被弾からの待ちと回復の端数を作り直す前の分から引き継ぐ。
        // NotifyDamaged で済ませないのは、上限を替えただけで回復の待ちが初めからになるため。
        // internal にしないのは、GameKit.Core は内部をキットのアセンブリに見せないので、作り直す側 (Shooter.Core.TeamDeathmatchSession など) から呼べなくなるため
        public void ContinueFrom(HealthRegenerator previous)
        {
            if (previous == null)
            {
                throw new ArgumentNullException(nameof(previous));
            }

            _delayRemaining = Math.Min(previous._delayRemaining, RegenDelaySeconds);
            _pending = previous._pending;
        }

        public int Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (RegenPerSecond == 0f || Health.IsDead || Health.Current >= Health.Max)
            {
                // 端数を捨てるのは、満タンになった後に持ち越すと次の被弾直後の回復が早まるため。
                _pending = 0d;
                return 0;
            }

            if (deltaSeconds <= _delayRemaining)
            {
                _delayRemaining -= deltaSeconds;
                return 0;
            }

            var regenSeconds = (double)deltaSeconds - _delayRemaining;
            _delayRemaining = 0f;

            _pending += regenSeconds * RegenPerSecond;
            var missing = Health.Max - Health.Current;
            if (_pending >= missing)
            {
                _pending = 0d;
                Health.Heal(missing);
                return missing;
            }

            var whole = (int)Math.Floor(_pending);
            if (whole == 0)
            {
                return 0;
            }

            _pending -= whole;
            Health.Heal(whole);
            return whole;
        }
    }
}
