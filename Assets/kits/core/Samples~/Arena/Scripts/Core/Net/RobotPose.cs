using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Net
{
    // 入った側が表示する 1 機の様子。
    public readonly struct RobotPose
    {
        public RobotPose(int id, Vector3 position, Vector3 facing, int health, int maxHealth, float downValue, DownState downState)
        {
            Id = id;
            Position = position;
            Facing = facing;
            Health = health;
            MaxHealth = maxHealth;
            DownValue = downValue;
            DownState = downState;
        }

        public int Id { get; }

        public Vector3 Position { get; }

        public Vector3 Facing { get; }

        public int Health { get; }

        public int MaxHealth { get; }

        public float DownValue { get; }

        public DownState DownState { get; }

        public bool IsDead => Health <= 0;

        public bool IsDowned => DownState == DownState.Downed;

        public bool IsInvulnerable => DownState == DownState.GettingUp;

        public float HealthRatio => MaxHealth > 0 ? (float)Health / MaxHealth : 0f;
    }
}
