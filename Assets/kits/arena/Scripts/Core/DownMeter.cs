using System;
using GameKit.Core;

namespace Arena.Core
{
    // 1 機のダウン値と転倒・起き上がり。体力は持たないので、ダメージは呼ぶ側が別に引く。
    public sealed class DownMeter
    {
        private readonly Spec _spec;

        public DownMeter(Spec spec, float downResistance)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            DownResistance = SpecGuard.PositiveFinite(downResistance, nameof(downResistance));
        }

        public float DownResistance { get; }

        // ためたダウン値。0 から Spec.DownMax の手前までを動く。
        public float Value { get; private set; }

        // ゲージに出すための、Value を Spec.DownMax で割った値。
        public float Ratio => Value / _spec.DownMax;

        public DownState State { get; private set; } = DownState.Standing;

        // Downed と GettingUp の残りの秒数。Standing では 0。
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
            if (float.IsNaN(deltaSeconds) || deltaSeconds < 0f || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be zero or more and finite");
            }

            var left = deltaSeconds;

            // 状態を 1 つ進めて終えずにループするのは、転倒の残りを越えた秒数を起き上がり無敵と減衰へ回し、フレームの長さで起き上がる時刻がずれないようにするため。
            while (true)
            {
                if (State == DownState.Standing)
                {
                    Value = Math.Max(0f, Value - _spec.DownDecayPerSecond * left);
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

        // ラウンドの始めなどで、立った状態の 0 に戻す。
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
