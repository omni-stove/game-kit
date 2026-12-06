using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed partial class GameBootstrap
    {
        private readonly struct PlayerTuning
        {
            public PlayerTuning(
                int maxHealth,
                Vector3 thirdPersonOffset,
                float minBoomLength,
                float boomReturnSeconds,
                float boomSnapDistance,
                float aimHoldMinDistance,
                float adsTransitionSeconds,
                MotorSettings motorSettings,
                TraversalSpec traversal,
                float height,
                float radius,
                Vector3 eyeOffset)
            {
                MaxHealth = maxHealth;
                Height = height;
                Radius = radius;
                EyeOffset = eyeOffset;
                ThirdPersonOffset = thirdPersonOffset;
                MinBoomLength = minBoomLength;
                BoomReturnSeconds = boomReturnSeconds;
                BoomSnapDistance = boomSnapDistance;
                AimHoldMinDistance = aimHoldMinDistance;
                AdsTransitionSeconds = adsTransitionSeconds;
                MotorSettings = motorSettings;
                Traversal = traversal;
            }

            public int MaxHealth { get; }

            public PlayerTuning WithMaxHealth(int maxHealth)
            {
                return new PlayerTuning(
                    maxHealth,
                    ThirdPersonOffset,
                    MinBoomLength,
                    BoomReturnSeconds,
                    BoomSnapDistance,
                    AimHoldMinDistance,
                    AdsTransitionSeconds,
                    MotorSettings,
                    Traversal,
                    Height,
                    Radius,
                    EyeOffset);
            }

            public Vector3 ThirdPersonOffset { get; }

            public float MinBoomLength { get; }

            public float BoomReturnSeconds { get; }

            public float BoomSnapDistance { get; }

            public float AimHoldMinDistance { get; }

            public float AdsTransitionSeconds { get; }

            // null なら PlayerController が自分の引き先 (入口・Resources・既定) から読む。
            public MotorSettings MotorSettings { get; }

            public TraversalSpec Traversal { get; }

            public float Height { get; }

            public float Radius { get; }

            public Vector3 EyeOffset { get; }
        }
    }
}
