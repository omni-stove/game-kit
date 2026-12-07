using System;

namespace GameKit.Core
{
    public sealed class AbilitySlot
    {
        private readonly CooldownCharges _charges;

        public AbilitySlot(AbilitySpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _charges = new CooldownCharges(null, spec.MaxCharges, spec.RechargeSeconds, spec.CooldownSeconds);
        }

        public AbilitySpec Spec { get; }

        public event Action Changed;

        public int Charges => _charges.Charges;

        public AbilityPhase Phase { get; private set; }

        public float CooldownRemaining => _charges.CooldownRemaining;

        public float WindupRemaining { get; private set; }

        public float RechargeElapsed => _charges.ChargeElapsed;

        public float RechargeRemaining => _charges.ChargeRemaining;

        public bool IsRunning => Phase != AbilityPhase.Idle;

        public AbilityUseBlock Block
        {
            get
            {
                if (IsRunning)
                {
                    return AbilityUseBlock.Running;
                }

                switch (_charges.Block)
                {
                    case CooldownBlock.Cooldown:
                        return AbilityUseBlock.Cooldown;
                    case CooldownBlock.NoCharges:
                        return AbilityUseBlock.NoCharges;
                    default:
                        return AbilityUseBlock.None;
                }
            }
        }

        public bool CanStart => Block == AbilityUseBlock.None;

        public float SecondsUntilReady => _charges.SecondsUntilReady;

        public bool TryStart()
        {
            if (!CanStart)
            {
                return false;
            }

            var before = Snapshot();
            _charges.TryUse();
            if (Spec.WindupSeconds > 0f)
            {
                Phase = AbilityPhase.WindingUp;
                WindupRemaining = Spec.WindupSeconds;
            }
            else
            {
                Phase = AbilityPhase.Active;
                WindupRemaining = 0f;
            }

            NotifyIfChanged(before);
            return true;
        }

        public AbilitySlotStep Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            var before = Snapshot();
            var step = AbilitySlotStep.None;

            if (Phase == AbilityPhase.WindingUp)
            {
                WindupRemaining -= deltaSeconds;
                if (WindupRemaining <= 0f)
                {
                    WindupRemaining = 0f;
                    Phase = AbilityPhase.Active;
                    step |= AbilitySlotStep.EffectStarted;
                }
            }

            if (_charges.Tick(deltaSeconds) > 0)
            {
                step |= AbilitySlotStep.Recharged;
            }

            NotifyIfChanged(before);
            return step;
        }

        public bool End()
        {
            if (!IsRunning)
            {
                return false;
            }

            var before = Snapshot();
            Phase = AbilityPhase.Idle;
            WindupRemaining = 0f;
            NotifyIfChanged(before);
            return true;
        }

        // 回数は使い始めた時点で減るので、置けない所で離したなど効果を出さずに終えた能力が、その 1 回を返すのに使う。
        public void Refund()
        {
            var before = Snapshot();
            _charges.Refund();
            NotifyIfChanged(before);
        }

        public void Reset()
        {
            var before = Snapshot();
            _charges.Reset();
            Phase = AbilityPhase.Idle;
            WindupRemaining = 0f;
            NotifyIfChanged(before);
        }

        private (int Charges, AbilityPhase Phase, float Cooldown, float Windup, float Recharge) Snapshot()
        {
            return (Charges, Phase, CooldownRemaining, WindupRemaining, RechargeElapsed);
        }

        private void NotifyIfChanged((int Charges, AbilityPhase Phase, float Cooldown, float Windup, float Recharge) before)
        {
            if (before != Snapshot())
            {
                Changed?.Invoke();
            }
        }
    }
}
