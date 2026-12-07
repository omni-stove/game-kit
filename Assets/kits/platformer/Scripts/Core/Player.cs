using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 操作する体の動き。1 回の Step で Spec の固定の刻みを 1 つ進める。
    public sealed class Player
    {
        // 壁や床に接しているかを調べるときに、当ててみる長さ。マスの大きさに対する割合。
        private const float _probeFraction = 0.01f;

        private float _coyote;
        private float _jumpBuffer;
        private int _airJumpsUsed;
        private float _wallLock;
        private int _dashStepsLeft;
        private float _dashCooldown;
        private bool _dashReady = true;
        private bool _rising;
        private bool _carriedJump;
        private bool _carriedDash;

        public Player(Spec spec, AbilitySet abilities, Vector2 feet)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));
            Body = new Body(Aabb2.FromFeet(feet, spec.BodyWidth, spec.BodyHeight));
        }

        public Spec Spec { get; }

        // 能力を拾ったら、ここに足すとその刻みから使える。
        public AbilitySet Abilities { get; }

        public Body Body { get; }

        public bool Grounded => Body.Touches(BoxContacts.Below);

        public bool TouchedSpike => Body.TouchedSpike;

        public bool WallSliding { get; private set; }

        public bool Dashing => _dashStepsLeft > 0;

        // 1 なら右、-1 なら左を向いている。
        public int Facing { get; private set; } = 1;

        public int AirJumpsLeft => AirJump.Left(_airJumpsUsed, Spec.AirJumps);

        // 1 フレームぶんの入力で steps 回刻みを進める。押し始めは最初の刻みにだけ渡す。
        public void Advance(InputFrame input, TileGrid grid, int steps)
        {
            // 刻みが 0 のフレームの押し始めは捨てず、次に刻みが進む最初の Step へ持ち越す。
            _carriedJump |= input.JumpPressed;
            _carriedDash |= input.Dash;
            if (steps <= 0)
            {
                return;
            }

            var first = new InputFrame(input.Horizontal, _carriedJump, input.JumpHeld, _carriedDash);
            _carriedJump = false;
            _carriedDash = false;
            for (var i = 0; i < steps; i++)
            {
                Step(i == 0 ? first : input.HeldOnly(), grid);
            }
        }

        public void Place(Vector2 feet)
        {
            Body.Place(feet);
            _coyote = 0f;
            _jumpBuffer = 0f;
            _wallLock = 0f;
            _dashStepsLeft = 0;
            _dashCooldown = 0f;
            _dashReady = true;
            _rising = false;
            _carriedJump = false;
            _carriedDash = false;
            WallSliding = false;
            _airJumpsUsed = 0;
        }

        // Place と違って速さと空中の状態を残す。部屋をまたいだ後も、走った勢い・跳んだ勢い・ダッシュのまま隣の部屋で続けるため。
        public void Transfer(Vector2 feet)
        {
            var velocity = Body.Velocity;
            Body.Place(feet);
            Body.Velocity = velocity;
        }

        // 被弾ののけぞり。ダッシュと上昇を打ち切り、lockSeconds の間は左右の入力を効かせず、飛ばされた勢いのまま動かす。
        public void Knock(Vector2 velocity, float lockSeconds)
        {
            if (float.IsNaN(velocity.X) || float.IsInfinity(velocity.X) || float.IsNaN(velocity.Y) || float.IsInfinity(velocity.Y))
            {
                throw new ArgumentOutOfRangeException(nameof(velocity), velocity, "velocity must be finite");
            }

            var lockFor = SpecGuard.NonNegativeFinite(lockSeconds, nameof(lockSeconds));
            Body.Velocity = velocity;

            // 接地とコヨーテタイムを残すと、次の刻みの地上ジャンプがのけぞりの縦の速さを上書きする。
            Body.LeaveGround();
            _coyote = 0f;
            _dashStepsLeft = 0;
            _rising = false;
            _jumpBuffer = 0f;
            _wallLock = Math.Max(_wallLock, lockFor);
            WallSliding = false;
        }

        public void Step(InputFrame input, TileGrid grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            var dt = Spec.StepSeconds;
            var grounded = Grounded;
            var wall = WallSide(grid);
            var velocity = Body.Velocity;
            var wantsJump = JumpBuffer.Wants(input.JumpPressed, _jumpBuffer);
            var jumped = false;

            if (input.Dash && !Dashing && _dashReady && _dashCooldown <= 0f && Abilities.Has(AbilitySet.Dash))
            {
                var direction = input.Horizontal > 0f ? 1 : input.Horizontal < 0f ? -1 : Facing;
                Facing = direction;
                _dashStepsLeft = Spec.DashSteps;
                _dashReady = false;
                _dashCooldown = Spec.DashCooldownSeconds;
                _rising = false;
            }

            float dy;
            if (Dashing)
            {
                // ダッシュの間は重力もジャンプも効かせず、真横へ決まった速さで進める。押したジャンプは先行入力として残す。
                velocity = new Vector2(Facing * Spec.DashSpeed, 0f);

                // 地上では足元へわずかに当て、ダッシュの間も足場に乗っていると分かるようにする。0 にすると床に触れず、空中と取り違える。
                dy = grounded ? -grid.TileSize * _probeFraction : 0f;
                _dashStepsLeft--;
                WallSliding = false;
            }
            else
            {
                velocity.X = Run(velocity.X, input.Horizontal, grounded, dt);

                if (wantsJump)
                {
                    jumped = TryJump(ref velocity, grounded, wall);
                }

                if (_rising && !input.JumpHeld && velocity.Y > 0f)
                {
                    velocity.Y *= Spec.JumpCutFactor;
                    _rising = false;
                }

                var pushingIntoWall = wall != 0 && Math.Sign(input.Horizontal) == wall;
                var next = velocity.Y - (Spec.Gravity * dt);
                WallSliding = !grounded && pushingIntoWall && next < 0f;
                var cap = WallSliding ? Spec.WallSlideSpeed : Spec.MaxFallSpeed;
                if (next < -cap)
                {
                    next = -cap;
                }

                // 刻みの始めと終わりの速さの平均で進めると、一定の重力の下では放物線の上に乗り、最高点が刻みの長さでずれない。
                dy = (velocity.Y + next) / 2f * dt;
                velocity.Y = next;
                if (velocity.Y <= 0f)
                {
                    _rising = false;
                }
            }

            Body.Velocity = velocity;
            Body.Move(grid, velocity.X * dt, dy);

            if (Body.Touches(BoxContacts.Above))
            {
                _rising = false;
            }

            _coyote = JumpGrace.Tick(_coyote, Grounded, Spec.CoyoteSeconds, dt);
            if (Grounded)
            {
                _airJumpsUsed = 0;
                _dashReady = true;
                WallSliding = false;
            }

            _jumpBuffer = JumpBuffer.Step(_jumpBuffer, input.JumpPressed, jumped, Spec.JumpBufferSeconds, dt);

            _wallLock = Math.Max(_wallLock - dt, 0f);
            _dashCooldown = Math.Max(_dashCooldown - dt, 0f);
            if (!Dashing && _wallLock <= 0f && input.Horizontal != 0f)
            {
                Facing = input.Horizontal > 0f ? 1 : -1;
            }
        }

        private float Run(float vx, float horizontal, bool grounded, float dt)
        {
            // 壁ジャンプの直後は左右を効かせず、跳んだ勢いのまま壁から離す。
            if (_wallLock > 0f)
            {
                return vx;
            }

            var target = horizontal * Spec.RunSpeed;
            var speedingUp = target != 0f && (vx == 0f || Math.Sign(vx) == Math.Sign(target)) && Math.Abs(vx) < Math.Abs(target);
            var rate = speedingUp ? Spec.GroundAcceleration : Spec.GroundDeceleration;
            if (!grounded)
            {
                rate *= Spec.AirControl;
            }

            return Toward(vx, target, rate * dt);
        }

        private bool TryJump(ref Vector2 velocity, bool grounded, int wall)
        {
            if (JumpGrace.CanGroundJump(grounded, _coyote))
            {
                velocity.Y = Spec.JumpSpeed;
                _coyote = 0f;
                _rising = true;
                return true;
            }

            if (wall != 0 && Abilities.Has(AbilitySet.WallJump))
            {
                var kicked = WallKick.Velocity(
                    new Vector3(velocity.X, velocity.Y, 0f), new Vector3(-wall, 0f, 0f), Spec.WallJumpVerticalSpeed, Spec.WallJumpSpeed);
                velocity = new Vector2(kicked.X, kicked.Y);
                Facing = -wall;
                _wallLock = Spec.WallJumpLockSeconds;
                _rising = true;
                return true;
            }

            if (!Abilities.Has(AbilitySet.DoubleJump))
            {
                return false;
            }

            _airJumpsUsed = AirJump.TryUse(_airJumpsUsed, Spec.AirJumps, out var airJumped);
            if (airJumped)
            {
                velocity.Y = Spec.DoubleJumpSpeed;
                _rising = true;
            }

            return airJumped;
        }

        // 左に壁があれば -1、右なら 1、どちらにも無ければ 0。両側にあれば向いている側を取る。
        private int WallSide(TileGrid grid)
        {
            var probe = grid.TileSize * _probeFraction;
            var left = (TileCollision.Probe(grid, Body.Box, -probe, 0f) & BoxContacts.Left) != 0;
            var right = (TileCollision.Probe(grid, Body.Box, probe, 0f) & BoxContacts.Right) != 0;
            if (left && right)
            {
                return Facing;
            }

            return left ? -1 : right ? 1 : 0;
        }

        private static float Toward(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + (Math.Sign(target - current) * maxDelta);
        }
    }
}
