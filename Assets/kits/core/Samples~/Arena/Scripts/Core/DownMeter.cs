using System;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 1 体のダウン値と転倒・起き上がり。体力は持たないので、ダメージは呼ぶ側が別に引く。
    public sealed class DownMeter
    {
        private readonly DownMeterSpec _spec;

        public DownMeter(DownMeterSpec spec, float downResistance = 1f)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            DownResistance = SpecGuard.PositiveFinite(downResistance, nameof(downResistance));
        }

        public DownMeterSpec Spec => _spec;

        public float DownResistance { get; }

        public float Value { get; private set; }

        public float Ratio => Value / _spec.DownMax;

        public DownState State { get; private set; } = DownState.Standing;

        public float StateSecondsLeft { get; private set; }

        public bool IsDowned => State == DownState.Downed;

        public bool IsInvulnerable => State == DownState.GettingUp;

        public DownHit Hit(float downPower)
        {
            if (float.IsNaN(downPower) || downPower < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(downPower), downPower, "downPower must be zero or more");
            }

            switch (State)
            {
                case DownState.GettingUp:
                    return DownHit.Missed;
                case DownState.Downed:
                    // 転んでいる間にためると、起き上がってすぐまた転ぶため。
                    return DownHit.Taken;
            }

            Value += downPower / DownResistance;
            if (Value < _spec.DownMax)
            {
                return DownHit.Taken;
            }

            Value = 0f;
            Enter(DownState.Downed, _spec.DownedSeconds);
            return DownHit.KnockedDown;
        }

        public void Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            var left = deltaSeconds;

            // 状態を 1 つ進めて終えずにループするのは、転倒の残りを越えた秒数を起き上がり無敵と減衰へ回し、フレームの長さで起き上がる時刻がずれないようにするため。
            while (true)
            {
                if (State == DownState.Standing)
                {
                    Value = Math.Max(0f, Value - _spec.DecayPerSecond * left);
                    return;
                }

                if (StateSecondsLeft > left)
                {
                    StateSecondsLeft -= left;
                    return;
                }

                left -= StateSecondsLeft;
                if (State == DownState.Downed)
                {
                    Enter(DownState.GettingUp, _spec.GetUpInvulnerableSeconds);
                }
                else
                {
                    Enter(DownState.Standing, 0f);
                }
            }
        }

        public void Reset()
        {
            Value = 0f;
            Enter(DownState.Standing, 0f);
        }

        private void Enter(DownState state, float seconds)
        {
            State = state;
            StateSecondsLeft = seconds;
        }
    }
}
