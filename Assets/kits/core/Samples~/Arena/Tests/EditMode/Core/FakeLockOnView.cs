using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core.Tests
{
    // 試合を組まずに LockOnBrain を回すための見え方。Step で意図どおりに歩き・跳び、弾を進めるだけの小さな世界にする。
    internal sealed class FakeLockOnView : ILockOnView
    {
        public const int SelfId = 1;
        public const float Radius = 0.5f;
        public const float Height = 2f;
        public const float AimHeight = 1f;
        public const float WalkSpeed = 6f;
        public const float JumpSpeed = 8f;
        public const float Gravity = 20f;
        public const int JumpCount = 2;
        public const int AirDashCount = 1;

        private readonly Dictionary<string, LockOnWeapon> _weapons = new Dictionary<string, LockOnWeapon>(StringComparer.Ordinal);
        private float _verticalSpeed;

        public FakeLockOnView(Vector3 position, float halfWidth = 50f, float halfDepth = 50f)
        {
            Position = position;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            JumpsLeft = JumpCount;
            AirDashesLeft = AirDashCount;
        }

        public bool IsInPlay { get; set; } = true;

        public Vector3 Position { get; set; }

        public float HalfWidth { get; }

        public float HalfDepth { get; }

        public float FloorY { get; set; }

        public bool IsAirborne { get; set; }

        public int JumpsLeft { get; set; }

        public int AirDashesLeft { get; set; }

        public bool IsDowned { get; set; }

        public bool IsInLandingLag { get; set; }

        public int? TargetId { get; set; }

        public int Jumps { get; private set; }

        public int Dashes { get; private set; }

        public List<LockOnFoe> FoeList { get; } = new List<LockOnFoe>();

        public List<Projectile> ProjectileList { get; } = new List<Projectile>();

        public List<Aabb3> ObstacleList { get; } = new List<Aabb3>();

        public LockOnSelf Self => new LockOnSelf(
            SelfId,
            Position,
            AimPoint,
            new BodyCapsule(SelfId, Position + new Vector3(0f, Radius, 0f), Position + new Vector3(0f, Height - Radius, 0f), Radius),
            !IsAirborne,
            JumpsLeft,
            AirDashesLeft,
            false,
            IsInLandingLag,
            IsDowned,
            TargetId);

        public Vector3 AimPoint => Position + new Vector3(0f, AimHeight, 0f);

        public IReadOnlyList<LockOnFoe> Foes => FoeList;

        public IReadOnlyList<Projectile> Projectiles => ProjectileList;

        public IReadOnlyList<Aabb3> Obstacles => ObstacleList;

        public static ShotPatternSpec Gun { get; } = new ShotPatternSpec(ShotKind.Straight, speed: 30f, lifetime: 2f, radius: 0.3f, cooldown: 0.5f);

        public static ShotPatternSpec Bomb { get; } = new ShotPatternSpec(ShotKind.Arc, speed: 20f, gravity: 20f, lifetime: 3f, cooldown: 1.5f);

        public static ShotPatternSpec Pod { get; } = new ShotPatternSpec(ShotKind.Pod, speed: 8f, lifetime: 4f, burstRadius: 2f, cooldown: 3f);

        public void SetWeapon(string slotId, ShotPatternSpec shot, bool isReady = true)
        {
            _weapons[slotId] = new LockOnWeapon(shot, isReady);
        }

        public void ArmAll()
        {
            SetWeapon(LockOnBrain.GunSlotId, Gun);
            SetWeapon(LockOnBrain.BombSlotId, Bomb);
            SetWeapon(LockOnBrain.PodSlotId, Pod);
        }

        public bool TryGetWeapon(string slotId, out LockOnWeapon weapon)
        {
            return _weapons.TryGetValue(slotId, out weapon);
        }

        public bool Raycast(Vector3 origin, Vector3 direction, float maxDistance)
        {
            foreach (var obstacle in ObstacleList)
            {
                if (WorldGeometry.RayAabb(origin, direction, obstacle.Min, obstacle.Max, maxDistance))
                {
                    return true;
                }
            }

            return false;
        }

        public bool CanStand(Vector3 feet)
        {
            if (Math.Abs(feet.X) + Radius > HalfWidth || Math.Abs(feet.Z) + Radius > HalfDepth)
            {
                return false;
            }

            var body = Aabb3.FromFeet(feet, Radius, Height);
            foreach (var obstacle in ObstacleList)
            {
                if (body.Overlaps(obstacle))
                {
                    return false;
                }
            }

            return true;
        }

        public void Step(LockOnIntent intent, float deltaSeconds)
        {
            if (intent.Jump && JumpsLeft > 0)
            {
                JumpsLeft--;
                Jumps++;
                _verticalSpeed = JumpSpeed;
                IsAirborne = true;
            }
            else if (intent.Dash && IsAirborne && AirDashesLeft > 0)
            {
                AirDashesLeft--;
                Dashes++;
            }

            var position = Position + (intent.Move * WalkSpeed * deltaSeconds);
            if (IsAirborne)
            {
                position.Y += _verticalSpeed * deltaSeconds;
                _verticalSpeed -= Gravity * deltaSeconds;
                if (position.Y <= 0f)
                {
                    position.Y = 0f;
                    _verticalSpeed = 0f;
                    IsAirborne = false;
                    JumpsLeft = JumpCount;
                    AirDashesLeft = AirDashCount;
                }
            }

            Position = position;
            foreach (var projectile in ProjectileList)
            {
                projectile.Advance(deltaSeconds);
            }

            ProjectileList.RemoveAll(projectile => !projectile.IsAlive);
        }
    }
}
