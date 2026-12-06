using System;
using System.Numerics;

namespace Action3D.Core
{
    // ステージに置いた敵の 1 体。巡回の点の間を往復し、自機が見つける距離に入ると追う。足場の端では止まり、落ちない。
    public sealed class Enemy
    {
        // 着いたとみなす、巡回の点との水平の距離。0 にすると浮動小数の誤差で点の周りを回り続ける。
        private const float _arrival = 1e-3f;

        // 次の位置の下に床があるかを調べるときに、当ててみる長さ。StageCollision.Skin より長くして、わずかに浮いた床も拾う。
        private const float _groundProbe = 0.05f;

        private int _target;
        private int _direction = 1;
        private float _verticalSpeed;
        private bool _grounded;

        public Enemy(PlacedEnemySpec placement, EnemySpec kind)
        {
            Placement = placement ?? throw new ArgumentNullException(nameof(placement));
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            if (!string.Equals(placement.Kind, kind.Id, StringComparison.Ordinal))
            {
                throw new ArgumentException("enemy '" + placement.Id + "' is a '" + placement.Kind + "', not a '" + kind.Id + "'", nameof(kind));
            }

            Box = Aabb.FromFeet(placement.At, kind.Radius, kind.Height);
        }

        public PlacedEnemySpec Placement { get; }

        public EnemySpec Kind { get; }

        public string Id => Placement.Id;

        public Aabb Box { get; private set; }

        public Vector3 Feet => Box.Feet;

        // 向いている水平の向き。Player.Facing と同じく、上から見て +Z から時計回りの度。
        public float Facing { get; private set; }

        public bool Chasing { get; private set; }

        // 踏まれて倒れた。
        public bool Defeated { get; private set; }

        // ステージの下へ落ちて消えた。倒したとは数えない。
        public bool Fell { get; private set; }

        public bool Active => !Defeated && !Fell;

        // 足場は先に Stage.Step で動かしておく。
        public void Step(Stage stage, Vector3 playerFeet, Spec spec)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!Active)
            {
                return;
            }

            var dt = spec.StepSeconds;
            var feet = Feet;
            Chasing = Kind.SightRange > 0f && Vector3.Distance(playerFeet, feet) <= Kind.SightRange;

            Vector3 goal;
            float speed;
            if (Chasing)
            {
                goal = playerFeet;
                speed = Kind.ChaseSpeed;
            }
            else
            {
                if (Horizontal(Placement.Route[_target] - feet).Length() <= _arrival)
                {
                    NextPoint();
                }

                goal = Placement.Route[_target];
                speed = Kind.PatrolSpeed;
            }

            var offset = Horizontal(goal - feet);
            var distance = offset.Length();
            var move = Vector3.Zero;
            if (distance > _arrival && speed > 0f)
            {
                move = offset * (Math.Min(speed * dt, distance) / distance);
                Facing = Player.YawOf(offset);
            }

            if (move != Vector3.Zero && _grounded && !StageCollision.Blocked(stage, Box.Moved(move), 1, -_groundProbe, null))
            {
                move = Vector3.Zero;
                if (!Chasing)
                {
                    NextPoint();
                }
            }

            var next = Math.Max(_verticalSpeed - (spec.Gravity * dt), -spec.MaxFallSpeed);

            // Player と同じく、刻みの始めと終わりの速さの平均で落とす。
            var dy = (_verticalSpeed + next) / 2f * dt;
            _verticalSpeed = next;
            Box = StageCollision.Move(stage, Box, new Vector3(move.X, dy, move.Z), null, out var contacts, out _);
            _grounded = (contacts & Contact.Ground) != 0;
            if (_grounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = 0f;
            }

            if (!Chasing && move != Vector3.Zero && (contacts & Contact.Wall) != 0)
            {
                NextPoint();
            }

            if (Box.Min.Y < stage.FallLimit)
            {
                Fell = true;
                Chasing = false;
            }
        }

        internal void Defeat()
        {
            Defeated = true;
            Chasing = false;
        }

        private void NextPoint()
        {
            var count = Placement.Route.Count;
            if (count < 2)
            {
                return;
            }

            if (_target + _direction < 0 || _target + _direction >= count)
            {
                _direction = -_direction;
            }

            _target += _direction;
        }

        private static Vector3 Horizontal(Vector3 v)
        {
            return new Vector3(v.X, 0f, v.Z);
        }
    }
}
