using System;

namespace GameKit.Core
{
    public sealed class CooldownCharges
    {
        public CooldownCharges(CooldownSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Charges = spec.MaxCharges;
        }

        public CooldownSpec Spec { get; }

        public int Charges { get; private set; }

        public float CooldownRemaining { get; private set; }

        public float ChargeElapsed { get; private set; }

        public bool IsFull => Charges >= Spec.MaxCharges;

        public float ChargeRemaining => IsFull ? 0f : Math.Max(0f, Spec.ChargeSeconds - ChargeElapsed);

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
            CooldownRemaining = Spec.CooldownSeconds;
            return CooldownBlock.None;
        }

        public int Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaSeconds);

            var gained = 0;
            if (!IsFull)
            {
                ChargeElapsed += deltaSeconds;
                while (ChargeElapsed >= Spec.ChargeSeconds && !IsFull)
                {
                    ChargeElapsed -= Spec.ChargeSeconds;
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

        public void Reset()
        {
            Charges = Spec.MaxCharges;
            CooldownRemaining = 0f;
            ChargeElapsed = 0f;
        }
    }
}
