using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class AutoTrigger : ITriggerModel
    {
        private float _cooldownRemaining;
        private bool _held;

        public AutoTrigger(float fireInterval)
        {
            MinShotSpacingSeconds = SpecGuard.NonNegativeFinite(fireInterval, nameof(fireInterval));
        }

        public float MinShotSpacingSeconds { get; }

        public bool BlocksAds => false;

        public float ChargeFraction => 0f;

        public float SpinFraction => 0f;

        public void SetPreSpin(bool spinning)
        {
        }

        public int Press()
        {
            _held = true;
            return TryShoot();
        }

        public int Release()
        {
            _held = false;
            return 0;
        }

        public int Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            _cooldownRemaining -= deltaSeconds;
            if (!_held)
            {
                // 離している間の時間を溜めると、押し直した直後に間隔より速く続けて撃ててしまう。
                _cooldownRemaining = Math.Max(0f, _cooldownRemaining);
                return 0;
            }

            // 間隔 0 では 1 回の Tick で撃てる回数が決まらないので、1 発に留める。
            if (MinShotSpacingSeconds <= 0f)
            {
                _cooldownRemaining = 0f;
                return 1;
            }

            var shots = 0;
            while (TryShoot() > 0)
            {
                shots++;
            }

            return shots;
        }

        // 連射の残りを持たない撃ち方なので取り消すものが無い。
        public void Cancel()
        {
        }

        public void Stow()
        {
        }

        private int TryShoot()
        {
            if (_cooldownRemaining > 0f)
            {
                return 0;
            }

            // 間隔いっぱいに戻すと、フレームの長さが間隔で割り切れない分だけ毎発遅れ、フレームレートが低いほど連射が遅くなる。
            _cooldownRemaining += MinShotSpacingSeconds;
            return 1;
        }
    }
}
