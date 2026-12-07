using System;

namespace GameKit.Core
{
    public sealed class CooldownCharges
    {
        private readonly int _maxCharges;
        private readonly float _chargeSeconds;
        private readonly float _cooldownSeconds;

        public CooldownCharges(CooldownSpec spec)
            : this(RequireSpec(spec), spec.MaxCharges, spec.ChargeSeconds, spec.CooldownSeconds)
        {
        }

        // AbilitySpec は溜め直さない能力を 0 秒で書け、CooldownSpec はその 0 秒を断るので、AbilitySlot は検査済みの値を直に渡す。
        // chargeSeconds が 0 なら回数は溜め直さない。spec はその場合 null になる。
        internal CooldownCharges(CooldownSpec spec, int maxCharges, float chargeSeconds, float cooldownSeconds)
        {
            Spec = spec;
            _maxCharges = SpecGuard.AtLeast(maxCharges, 1, nameof(maxCharges));
            _chargeSeconds = SpecGuard.NonNegativeFinite(chargeSeconds, nameof(chargeSeconds));
            _cooldownSeconds = SpecGuard.NonNegativeFinite(cooldownSeconds, nameof(cooldownSeconds));
            Charges = maxCharges;
        }

        public CooldownSpec Spec { get; }

        public int MaxCharges => _maxCharges;

        public bool Recharges => _chargeSeconds > 0f;

        public int Charges { get; private set; }

        public float CooldownRemaining { get; private set; }

        public float ChargeElapsed { get; private set; }

        public bool IsFull => Charges >= _maxCharges;

        public float ChargeRemaining
        {
            get
            {
                if (IsFull)
                {
                    return 0f;
                }

                return Recharges ? Math.Max(0f, _chargeSeconds - ChargeElapsed) : float.PositiveInfinity;
            }
        }

        // 待ち時間と回数の両方で止まっているときは、AbilitySlot.Block と同じく待ち時間を先に返し、理由の示し方をキットでそろえる。
        public CooldownBlock Block
        {
            get
            {
                if (CooldownRemaining > 0f)
                {
                    return CooldownBlock.Cooldown;
                }

                return Charges <= 0 ? CooldownBlock.NoCharges : CooldownBlock.None;
            }
        }

        public bool CanUse => Block == CooldownBlock.None;

        public float SecondsUntilReady => Charges <= 0 ? Math.Max(CooldownRemaining, ChargeRemaining) : CooldownRemaining;

        public CooldownBlock TryUse()
        {
            var block = Block;
            if (block != CooldownBlock.None)
            {
                return block;
            }

            Charges--;
            CooldownRemaining = _cooldownSeconds;
            return CooldownBlock.None;
        }

        public int Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaSeconds);

            var gained = 0;
            if (!IsFull && Recharges)
            {
                ChargeElapsed += deltaSeconds;
                while (ChargeElapsed >= _chargeSeconds && !IsFull)
                {
                    ChargeElapsed -= _chargeSeconds;
                    Charges++;
                    gained++;
                }
            }

            // 満ちたあとに余った時間を持ち越すと、次に使った直後の 1 回が早く溜まってしまう。
            if (IsFull)
            {
                ChargeElapsed = 0f;
            }

            return gained;
        }

        // 回数は使った時点で減るので、効果を出さずに終えた使い方が、その 1 回と待ち時間を返すのに使う。
        public void Refund()
        {
            Charges = Math.Min(_maxCharges, Charges + 1);
            CooldownRemaining = 0f;
            if (IsFull)
            {
                ChargeElapsed = 0f;
            }
        }

        public void Reset()
        {
            Charges = _maxCharges;
            CooldownRemaining = 0f;
            ChargeElapsed = 0f;
        }

        private static CooldownSpec RequireSpec(CooldownSpec spec)
        {
            return spec ?? throw new ArgumentNullException(nameof(spec));
        }
    }
}
