using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // Game の 1 機から見た試合を、core の LockOnBrain が読む見え方に直す。
    public sealed class GameLockOnView : ILockOnView
    {
        private static readonly PartSlot[] _weaponSlots = { PartSlot.Gun, PartSlot.Bomb, PartSlot.Pod };

        private readonly Game _game;
        private readonly Robot _robot;
        private readonly List<LockOnFoe> _foes = new List<LockOnFoe>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();

        public GameLockOnView(Game game, int robotId)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _robot = game.RobotOf(robotId);
            var obstacles = new Aabb3[game.Stage.Obstacles.Count];
            for (var i = 0; i < obstacles.Length; i++)
            {
                var box = game.Stage.Obstacles[i];
                obstacles[i] = new Aabb3(box.Min, box.Max);
            }

            Obstacles = Array.AsReadOnly(obstacles);
        }

        // 撃てる枠の名前。先頭が、木に slot を書かない節の枠になる。
        public static IReadOnlyList<string> WeaponSlotIds { get; } = Array.AsReadOnly(Array.ConvertAll<PartSlot, string>(_weaponSlots, PartSlots.NameOf));

        public int RobotId => _robot.Id;

        public bool IsInPlay => _game.State == GameModeState.Playing && !_robot.Health.IsDead;

        public LockOnSelf Self => new LockOnSelf(
            _robot.Id,
            _robot.Position,
            _robot.AimPoint,
            _game.CapsuleOf(_robot.Id),
            _robot.IsGrounded,
            _robot.JumpsLeft,
            _robot.AirDashesLeft,
            _robot.IsAirDashing,
            _robot.IsInLandingLag,
            _game.DownOf(_robot.Id).IsDowned,
            _robot.TargetId);

        // 床の上面。障害物の上に立っても、弾は床まで落ちてから消えるので、床から測る。
        public float FloorY => _game.Stage.Floor.Max.Y;

        // 読むたびに今の試合から並べ直す。木は 1 度の Think の間にも機体が倒れたかを見直すため。
        public IReadOnlyList<LockOnFoe> Foes
        {
            get
            {
                _foes.Clear();
                foreach (var robot in _game.Robots)
                {
                    if (robot.Id != _robot.Id && _game.AreEnemies(_robot.Id, robot.Id) && !robot.Health.IsDead)
                    {
                        _foes.Add(new LockOnFoe(robot.Id, robot.AimPoint));
                    }
                }

                return _foes;
            }
        }

        // 味方の弾は FriendlyFire が Off なら抜けていくので並べない。並べると、当たらない弾まで避けてしまう。
        public IReadOnlyList<Projectile> Projectiles
        {
            get
            {
                _projectiles.Clear();
                var friendlyPassThrough = _game.FriendlyFire == FriendlyFire.Off;
                foreach (var projectile in _game.Projectiles)
                {
                    if (projectile.OwnerId == _robot.Id || (friendlyPassThrough && !_game.AreEnemies(projectile.OwnerId, _robot.Id)))
                    {
                        continue;
                    }

                    _projectiles.Add(projectile);
                }

                return _projectiles;
            }
        }

        public IReadOnlyList<Aabb3> Obstacles { get; }

        public static bool TryGetSlot(string slotId, out PartSlot slot)
        {
            for (var i = 0; i < _weaponSlots.Length; i++)
            {
                if (string.Equals(WeaponSlotIds[i], slotId, StringComparison.Ordinal))
                {
                    slot = _weaponSlots[i];
                    return true;
                }
            }

            slot = default;
            return false;
        }

        public bool Raycast(Vector3 origin, Vector3 direction, float maxDistance)
        {
            return _game.World.Raycast(origin, direction, maxDistance, Stage.LayerMask, out _);
        }

        public bool CanStand(Vector3 feet)
        {
            if (!WorldGeometry.IsFinite(feet))
            {
                return false;
            }

            var spec = _game.Stage.Spec;
            var radius = _game.Content.Spec.RobotRadius;
            if (Math.Abs(feet.X) + radius > spec.Width * 0.5f || Math.Abs(feet.Z) + radius > spec.Depth * 0.5f)
            {
                return false;
            }

            var min = new Vector3(feet.X - radius, feet.Y, feet.Z - radius);
            var max = new Vector3(feet.X + radius, feet.Y + _game.Content.Spec.RobotHeight, feet.Z + radius);
            foreach (var obstacle in _game.Stage.Obstacles)
            {
                var low = obstacle.Min;
                var high = obstacle.Max;
                if (min.X < high.X && low.X < max.X && min.Y < high.Y && low.Y < max.Y && min.Z < high.Z && low.Z < max.Z)
                {
                    return false;
                }
            }

            return true;
        }

        public bool TryGetWeapon(string slotId, out LockOnWeapon weapon)
        {
            if (!TryGetSlot(slotId, out var slot))
            {
                weapon = default;
                return false;
            }

            weapon = new LockOnWeapon(_robot.Stats.ShotOf(slot), _game.EmitterOf(_robot.Id, slot).IsReady);
            return true;
        }
    }
}
