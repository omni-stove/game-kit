using System;

namespace Shooter.Core
{
    // 近接武器のふつうの振りを段 (MeleeWeaponSpec.Combo) の順に選ぶ。
    // サーバー (ServerMelee)・オフライン (MeleeController)・持ち主の予測 (ClientMelee) が同じ段を選ぶよう、選び方をここに 1 つだけ置く。
    public sealed class MeleeCombo
    {
        private MeleeWeaponSpec _weapon;
        private int _next;
        private float _sinceSwing = float.PositiveInfinity;

        // 直前に Take で選んだ段 (0 から)。まだ選んでいなければ -1。
        public int LastStep { get; private set; } = -1;

        // 振り終えてから ComboResetSeconds を過ぎるか、ほかの武器に替えたら最初の段に戻る。
        public MeleeSpec Take(MeleeWeaponSpec weapon)
        {
            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            if (!ReferenceEquals(weapon, _weapon) || _sinceSwing > weapon.ComboResetSeconds)
            {
                _next = 0;
            }

            _weapon = weapon;
            var step = _next % weapon.Combo.Count;
            _next = (step + 1) % weapon.Combo.Count;
            _sinceSwing = 0f;
            LastStep = step;
            return weapon.Combo[step];
        }

        // 毎 tick、振っている最中かを渡す。受付の秒数は振り終えてから数える (MeleeSpec.CooldownSeconds と同じ)。
        public void Advance(float deltaSeconds, bool swinging)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            _sinceSwing = swinging ? 0f : _sinceSwing + deltaSeconds;
        }

        // 溜めた振り・出現し直し・試合の始まりで、次のふつうの振りを最初の段からにする。
        public void Reset()
        {
            _weapon = null;
            _next = 0;
            _sinceSwing = float.PositiveInfinity;
            LastStep = -1;
        }
    }
}
