using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 操作する体の動き。1 回の Step で Spec の固定の刻みを 1 つ進める。
    // 水平の動きは向き (Facing) と速さ (Speed) で持つ。入力の向きへは旋回の速さでしか回れないので、走りながらの切り返しが弧を描く。
    public sealed class Player
    {
        // 壁に触れているかを調べるときに、当ててみる長さ。StageCollision.Skin より長くして、わずかに離れた壁も拾う。
        private const float _wallProbe = 0.01f;

        // これより短い移動の入力は倒していないものとする。0 にすると、スティックの遊びで向きが揺れる。
        private const float _deadZone = 1e-4f;

        private float _coyote;
        private float _jumpBuffer;
        private int _airJumpsUsed;
        private float _lock;
        private int _poundHangLeft;
        private bool _rising;
        private bool _carriedJump;
        private bool _carriedPound;

        public Player(Spec spec, Vector3 feet, float facing = 0f)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (!WorldGeometry.IsFinite(feet))
            {
                throw new ArgumentOutOfRangeException(nameof(feet), feet, "feet must be finite");
            }

            if (float.IsNaN(facing) || float.IsInfinity(facing))
            {
                throw new ArgumentOutOfRangeException(nameof(facing), facing, "facing must be finite");
            }

            Box = Aabb3.FromFeet(feet, spec.BodyRadius, spec.BodyHeight);
            Facing = NormalizeAngle(facing);
        }

        public Spec Spec { get; }

        public Aabb3 Box { get; private set; }

        public Vector3 Feet => Box.Feet;

        // 向いている水平の向き。上から見て +Z から時計回りの度で、-180 より大きく 180 以下に収める。
        public float Facing { get; private set; }

        public Vector3 FacingDirection => Direction(Facing);

        // 向いている向きへの水平の速さ。負にはならない。
        public float Speed { get; private set; }

        public float VerticalSpeed { get; private set; }

        public Vector3 Velocity => (FacingDirection * Speed) + new Vector3(0f, VerticalSpeed, 0f);

        // 最後に動かしたときに触れた面。
        public BoxContacts Contacts { get; private set; }

        public bool Grounded => (Contacts & BoxContacts.Below) != 0;

        // 乗っている動く足場。足場の上に立っていなければ null。
        public MovingPlatform Platform { get; private set; }

        public int AirJumpsLeft => AirJump.Left(_airJumpsUsed, Spec.AirJumps);

        public bool Pounding { get; private set; }

        // 最後に触れたチェックポイント。まだ触れていなければ null で、落ちたらステージの始めから。
        public Checkpoint LastCheckpoint { get; private set; }

        // 最後の Step で起きたこと。
        public PlayerEvent Events { get; private set; }

        // 1 フレームぶんの入力で、ステージの足場と体を steps 回刻み進める。押し始めは最初の刻みにだけ渡す。返すのは全部の刻みで起きたこと。
        public PlayerEvent Advance(InputFrame input, Stage stage, int steps)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            // 刻みが 0 のフレームの押し始めは捨てず、次に刻みが進む最初の Step へ持ち越す。
            _carriedJump |= input.JumpPressed;
            _carriedPound |= input.PoundPressed;
            if (steps <= 0)
            {
                return PlayerEvent.None;
            }

            var first = input.WithPresses(_carriedJump, _carriedPound);
            _carriedJump = false;
            _carriedPound = false;
            var events = PlayerEvent.None;
            for (var i = 0; i < steps; i++)
            {
                stage.Step(Spec.StepSeconds);
                events |= Step(i == 0 ? first : input.HeldOnly(), stage);
            }

            return events;
        }

        public void Place(Vector3 feet)
        {
            if (!WorldGeometry.IsFinite(feet))
            {
                throw new ArgumentOutOfRangeException(nameof(feet), feet, "feet must be finite");
            }

            Box = Aabb3.FromFeet(feet, Spec.BodyRadius, Spec.BodyHeight);
            Speed = 0f;
            VerticalSpeed = 0f;
            Contacts = BoxContacts.None;
            Platform = null;
            _airJumpsUsed = 0;
            Pounding = false;
            _coyote = 0f;
            _jumpBuffer = 0f;
            _lock = 0f;
            _poundHangLeft = 0;
            _rising = false;
            _carriedJump = false;
            _carriedPound = false;
        }

        // 別のステージへ移したときに呼ぶ。前のステージのチェックポイントを忘れ、落ちたら新しいステージの始めから始め直す。
        public void Restart(Vector3 feet, float facing = 0f)
        {
            if (float.IsNaN(facing) || float.IsInfinity(facing))
            {
                throw new ArgumentOutOfRangeException(nameof(facing), facing, "facing must be finite");
            }

            Place(feet);
            Facing = NormalizeAngle(facing);
            LastCheckpoint = null;
            Events = PlayerEvent.None;
        }

        // 敵に触れて away の水平の向きへはじかれる。lockSeconds の間は移動の入力を効かせない。
        // 水平の動きを向きと速さで持つので、はじかれる向きを向かせる。
        public void Knock(Vector3 away, float speed, float verticalSpeed, float lockSeconds)
        {
            if (!WorldGeometry.IsFinite(away))
            {
                throw new ArgumentOutOfRangeException(nameof(away), away, "away must be finite");
            }

            var horizontal = new Vector3(away.X, 0f, away.Z);
            if (horizontal.Length() > _deadZone)
            {
                Facing = NormalizeAngle(YawOf(horizontal));
            }

            Speed = SpecGuard.NonNegativeFinite(speed, nameof(speed));
            VerticalSpeed = SpecGuard.NonNegativeFinite(verticalSpeed, nameof(verticalSpeed));
            _lock = SpecGuard.NonNegativeFinite(lockSeconds, nameof(lockSeconds));
            LeaveGround();
        }

        // 敵を上から踏んで跳ね上がる。押し続けで高さが変わらないよう、ジャンプを離しても上昇を弱めない。
        public void Bounce(float verticalSpeed)
        {
            VerticalSpeed = SpecGuard.NonNegativeFinite(verticalSpeed, nameof(verticalSpeed));
            _airJumpsUsed = 0;
            LeaveGround();
        }

        // ステージの足場は先に Stage.Step で動かしておく。乗っている足場があれば、その動いた量だけ運んでから自分で動く。
        public PlayerEvent Step(InputFrame input, Stage stage)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            var dt = Spec.StepSeconds;
            var events = PlayerEvent.None;

            if (Platform != null && Platform.LastDelta != Vector3.Zero)
            {
                Box = StageCollision.Move(stage, Box, Platform.LastDelta, Platform, out _, out _);
            }

            var grounded = Grounded;
            var wantsJump = JumpBuffer.Wants(input.JumpPressed, _jumpBuffer);
            var jumped = false;

            if (input.PoundPressed && !grounded && !Pounding)
            {
                Pounding = true;
                _poundHangLeft = Spec.GroundPoundHangSteps;
                _rising = false;
                events |= PlayerEvent.PoundStarted;
            }

            float dy;
            if (Pounding)
            {
                // 踏みつけの間は水平に動かさず、少し止まってから真下へ決まった速さで落とす。押したジャンプは先行入力として残す。
                Speed = 0f;
                if (_poundHangLeft > 0)
                {
                    _poundHangLeft--;
                    VerticalSpeed = 0f;
                    dy = 0f;
                }
                else
                {
                    VerticalSpeed = -Spec.GroundPoundSpeed;
                    dy = VerticalSpeed * dt;
                }
            }
            else
            {
                Steer(input, grounded, dt);

                if (wantsJump)
                {
                    jumped = TryJump(grounded, stage, ref events);
                }

                if (_rising && !input.JumpHeld && VerticalSpeed > 0f)
                {
                    VerticalSpeed *= Spec.JumpCutFactor;
                    _rising = false;
                }

                var next = VerticalSpeed - (Spec.Gravity * dt);
                if (next < -Spec.MaxFallSpeed)
                {
                    next = -Spec.MaxFallSpeed;
                }

                // 刻みの始めと終わりの速さの平均で進めると、一定の重力の下では放物線の上に乗り、最高点が刻みの長さでずれない。
                dy = (VerticalSpeed + next) / 2f * dt;
                VerticalSpeed = next;
                if (VerticalSpeed <= 0f)
                {
                    _rising = false;
                }
            }

            var horizontal = FacingDirection * (Speed * dt);
            Box = StageCollision.Move(stage, Box, new Vector3(horizontal.X, dy, horizontal.Z), null, out var contacts, out var ground);
            Contacts = contacts;

            if (Grounded && VerticalSpeed < 0f)
            {
                VerticalSpeed = 0f;
            }

            if ((contacts & BoxContacts.Above) != 0 && VerticalSpeed > 0f)
            {
                VerticalSpeed = 0f;
                _rising = false;
            }

            if (Grounded)
            {
                if (!grounded)
                {
                    events |= PlayerEvent.Landed;
                }

                if (Pounding)
                {
                    Pounding = false;
                    events |= PlayerEvent.PoundLanded;
                }

                Platform = ground;
                _airJumpsUsed = 0;
            }
            else
            {
                Platform = null;
            }

            _coyote = JumpGrace.Tick(_coyote, Grounded, Spec.CoyoteSeconds, dt);
            _jumpBuffer = JumpBuffer.Step(_jumpBuffer, input.JumpPressed, jumped, Spec.JumpBufferSeconds, dt);

            _lock = Math.Max(_lock - dt, 0f);

            // 今の LastCheckpoint にまだ重なっている間は切り替えない。面で接する 2 つに同時に重なっても毎刻み切り替わらないため。
            if (LastCheckpoint == null || !LastCheckpoint.Area.Overlaps(Box))
            {
                foreach (var checkpoint in stage.Checkpoints)
                {
                    if (!ReferenceEquals(checkpoint, LastCheckpoint) && checkpoint.Area.Overlaps(Box))
                    {
                        LastCheckpoint = checkpoint;
                        events |= PlayerEvent.CheckpointReached;
                        break;
                    }
                }
            }

            if (Box.Min.Y < stage.FallLimit)
            {
                Place(LastCheckpoint != null ? LastCheckpoint.Respawn : stage.Start);
                events |= PlayerEvent.Respawned;
            }

            Events = events;
            return events;
        }

        public static Vector3 Direction(float yaw)
        {
            var radians = yaw * (Math.PI / 180.0);
            return new Vector3((float)Math.Sin(radians), 0f, (float)Math.Cos(radians));
        }

        public static float YawOf(Vector3 direction)
        {
            return (float)(Math.Atan2(direction.X, direction.Z) * (180.0 / Math.PI));
        }

        // 次の刻みで地上のジャンプや足場の運びが効くと、はじかれた・跳ねた勢いが消されるので、空中にいることにする。
        private void LeaveGround()
        {
            Pounding = false;
            _poundHangLeft = 0;
            _rising = false;
            _coyote = 0f;
            _jumpBuffer = 0f;
            Contacts = BoxContacts.None;
            Platform = null;
        }

        private void Steer(InputFrame input, bool grounded, float dt)
        {
            // 壁ジャンプの直後は入力を効かせず、跳んだ勢いのまま壁から離す。
            if (_lock > 0f)
            {
                return;
            }

            var control = grounded ? 1f : Spec.AirControl;
            var world = input.WorldMove;
            var amount = Math.Min(world.Length(), 1f);
            if (amount > _deadZone)
            {
                var target = YawOf(world);
                Facing = grounded && Speed <= 0f
                    ? NormalizeAngle(target)
                    : NormalizeAngle(TowardAngle(Facing, target, Spec.TurnDegreesPerSecond * control * dt));
            }
            else
            {
                amount = 0f;
            }

            var targetSpeed = amount * Spec.RunSpeed;
            var rate = Speed < targetSpeed ? Spec.Acceleration : Spec.Deceleration;
            Speed = Toward(Speed, targetSpeed, rate * control * dt);
        }

        private bool TryJump(bool grounded, Stage stage, ref PlayerEvent events)
        {
            if (JumpGrace.CanGroundJump(grounded, _coyote))
            {
                VerticalSpeed = Spec.JumpSpeed;
                _coyote = 0f;
                _rising = true;
                events |= PlayerEvent.Jumped;
                return true;
            }

            if (TouchingWall(stage, out var away))
            {
                // 今の速さを渡さないのは、水平の動きを向きと速さだけで持つので、壁に沿った勢いを残すと蹴った向きが壁から離れる向きでなくなるため
                var kicked = WallKick.Velocity(Vector3.Zero, away, Spec.WallJumpVerticalSpeed, Spec.WallJumpSpeed);
                var horizontal = WorldGeometry.Flat(kicked);
                Facing = NormalizeAngle(YawOf(horizontal));
                Speed = horizontal.Length();
                VerticalSpeed = kicked.Y;
                _lock = Spec.WallJumpLockSeconds;
                _rising = true;
                events |= PlayerEvent.WallJumped;
                return true;
            }

            _airJumpsUsed = AirJump.TryUse(_airJumpsUsed, Spec.AirJumps, out var airJumped);
            if (airJumped)
            {
                VerticalSpeed = Spec.DoubleJumpSpeed;
                _rising = true;
                events |= PlayerEvent.DoubleJumped;
            }

            return airJumped;
        }

        // 前後左右のどれかに壁があれば、壁から離れる向きを返す。いくつも触れていれば、向いている向きに最も逆らう壁を取る。
        private bool TouchingWall(Stage stage, out Vector3 away)
        {
            away = Vector3.Zero;
            var found = false;
            var best = float.MaxValue;
            var facing = FacingDirection;
            for (var i = 0; i < 4; i++)
            {
                var axis = i < 2 ? 0 : 2;
                var sign = (i % 2) == 0 ? 1f : -1f;
                if (!StageCollision.Blocked(stage, Box, axis, sign * _wallProbe, null))
                {
                    continue;
                }

                var normal = axis == 0 ? new Vector3(-sign, 0f, 0f) : new Vector3(0f, 0f, -sign);
                var along = Vector3.Dot(facing, normal);
                if (along < best)
                {
                    best = along;
                    away = normal;
                    found = true;
                }
            }

            return found;
        }

        private static float Toward(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + (Math.Sign(target - current) * maxDelta);
        }

        private static float TowardAngle(float current, float target, float maxDelta)
        {
            var delta = NormalizeAngle(target - current);
            if (Math.Abs(delta) <= maxDelta)
            {
                return target;
            }

            return current + (Math.Sign(delta) * maxDelta);
        }

        private static float NormalizeAngle(float degrees)
        {
            var wrapped = degrees % 360f;
            if (wrapped > 180f)
            {
                wrapped -= 360f;
            }
            else if (wrapped <= -180f)
            {
                wrapped += 360f;
            }

            return wrapped;
        }
    }
}
