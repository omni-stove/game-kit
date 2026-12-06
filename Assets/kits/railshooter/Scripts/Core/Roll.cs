using System;

namespace RailShooter.Core
{
    // 横転。始めてから決まった秒数のあいだ敵の弾をはじき、終わってから決まった秒数は次を始められない。
    public sealed class Roll
    {
        private readonly Spec _spec;

        private float _left;
        private float _cooldown;

        public Roll(Spec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public bool IsActive => _left > 0f;

        public bool CanStart => !IsActive && _cooldown <= 0f;

        public bool TryStart()
        {
            if (!CanStart)
            {
                return false;
            }

            _left = _spec.RollSeconds;
            return true;
        }

        public void Step(float seconds)
        {
            if (_left > 0f)
            {
                _left -= seconds;
                if (_left <= 0f)
                {
                    _left = 0f;
                    _cooldown = _spec.RollCooldownSeconds;
                }

                return;
            }

            _cooldown = Math.Max(0f, _cooldown - seconds);
        }
    }
}
