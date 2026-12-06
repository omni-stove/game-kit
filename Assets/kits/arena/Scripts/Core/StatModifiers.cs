using System;

namespace Arena.Core
{
    // 基の能力に足す差分。負の値で下げる。引数名を JSON の項目名と同じにするのは、断った引数名からどの項目の誤りかを示すため。
    public sealed class StatModifiers
    {
        public static readonly StatModifiers None = new StatModifiers();

        public StatModifiers(
            int maxHealth = 0,
            float weight = 0f,
            float downResistance = 0f,
            float walkSpeed = 0f,
            int jumpCount = 0,
            float jumpPower = 0f,
            float airDashSpeed = 0f,
            int airDashCount = 0,
            float landingLagSeconds = 0f)
        {
            MaxHealth = maxHealth;
            Weight = Finite(weight, nameof(weight));
            DownResistance = Finite(downResistance, nameof(downResistance));
            WalkSpeed = Finite(walkSpeed, nameof(walkSpeed));
            JumpCount = jumpCount;
            JumpPower = Finite(jumpPower, nameof(jumpPower));
            AirDashSpeed = Finite(airDashSpeed, nameof(airDashSpeed));
            AirDashCount = airDashCount;
            LandingLagSeconds = Finite(landingLagSeconds, nameof(landingLagSeconds));
        }

        public int MaxHealth { get; }

        public float Weight { get; }

        public float DownResistance { get; }

        public float WalkSpeed { get; }

        public int JumpCount { get; }

        public float JumpPower { get; }

        public float AirDashSpeed { get; }

        public int AirDashCount { get; }

        public float LandingLagSeconds { get; }

        public bool TouchesFrameStats => MaxHealth != 0 || Weight != 0f || DownResistance != 0f;

        public bool TouchesLegsStats =>
            WalkSpeed != 0f || JumpCount != 0 || JumpPower != 0f || AirDashSpeed != 0f || AirDashCount != 0 || LandingLagSeconds != 0f;

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be a finite number");
            }

            return value;
        }
    }
}
