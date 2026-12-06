using System;

namespace RailShooter.Core
{
    // 加速と減速が分け合うゲージ。使う間は減り、どちらも使わない間に戻る。空なら使えず、道筋の速さのまま進む。
    public sealed class SpeedGauge
    {
        private readonly Spec _spec;

        public SpeedGauge(Spec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Value = spec.GaugeMax;
        }

        public float Value { get; private set; }

        public float Max => _spec.GaugeMax;

        public SpeedChange Change { get; private set; }

        // 道筋の速さに掛ける倍率。
        public float Scale
        {
            get
            {
                switch (Change)
                {
                    case SpeedChange.Boost:
                        return _spec.BoostScale;
                    case SpeedChange.Brake:
                        return _spec.BrakeScale;
                    default:
                        return 1f;
                }
            }
        }

        // 両方を押したときはどちらも使わない。片方を選ぶと、押した順で結果が変わって分かりにくいため。
        public void Step(bool boost, bool brake, float seconds)
        {
            var wanted = boost == brake ? SpeedChange.None : boost ? SpeedChange.Boost : SpeedChange.Brake;
            if (wanted == SpeedChange.None)
            {
                Change = SpeedChange.None;
                Value = Math.Min(Max, Value + (_spec.GaugeRefillPerSecond * seconds));
                return;
            }

            if (Value <= 0f)
            {
                Change = SpeedChange.None;
                return;
            }

            Change = wanted;
            Value = Math.Max(0f, Value - (_spec.GaugeDrainPerSecond * seconds));
        }
    }
}
