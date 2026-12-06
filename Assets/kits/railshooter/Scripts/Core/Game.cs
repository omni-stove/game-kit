using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailShooter.Core
{
    // 道筋を進みながらの撃ち合いを 1 歩ずつ進める。敵の出し方と動かし方はゲームが決め、AddTarget・FireEnemyShot で渡す。
    // 道筋の終わりに着けば勝ち、体力が尽きれば負けとし、決まった後の Step は何もしない。
    public sealed class Game
    {
        private readonly List<Target> _targets = new List<Target>();
        private readonly List<Target> _marked = new List<Target>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<EnemyShot> _enemyShots = new List<EnemyShot>();

        private int _nextTargetId = 1;
        private bool _shotHeld;
        private bool _rollHeld;
        private float _shotCooldown;
        private float _shotHeldSeconds;

        public Game(Spec spec, RailPath path)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Runner = new RailRunner(path ?? throw new ArgumentNullException(nameof(path)));
            Ship = new Ship(spec);
            Gauge = new SpeedGauge(spec);
            Roll = new Roll(spec);
        }

        public event Action<Shot> ShotFired;

        public event Action<Target> TargetMarked;

        public event Action<Target> TargetDestroyed;

        public event Action<EnemyShot> EnemyShotDeflected;

        public event Action<EnemyShot> PlayerHit;

        public Spec Spec { get; }

        public RailRunner Runner { get; }

        public Ship Ship { get; }

        public SpeedGauge Gauge { get; }

        public Roll Roll { get; }

        public Outcome Outcome { get; private set; }

        public bool IsOver => Outcome != Outcome.None;

        public IReadOnlyList<Target> Targets => _targets;

        // 印をつけた順に並ぶ。
        public IReadOnlyList<Target> Marked => _marked;

        public IReadOnlyList<Shot> Shots => _shots;

        public IReadOnlyList<EnemyShot> EnemyShots => _enemyShots;

        public RailPose Pose => Runner.Pose;

        public Vector3 ShipPosition => Ship.WorldPosition(Pose);

        public Vector3 AimPosition => Ship.AimPosition(Pose);

        public Target AddTarget(Vector3 position, float radius, int health)
        {
            var target = new Target(_nextTargetId++, position, radius, health);
            _targets.Add(target);
            return target;
        }

        // 倒さずに場から外す (画面の後ろへ抜けたときなど)。印も外す。
        public bool RemoveTarget(Target target)
        {
            if (target == null || !_targets.Remove(target))
            {
                return false;
            }

            Unmark(target);
            return true;
        }

        public EnemyShot FireEnemyShot(Vector3 position, Vector3 velocity, float radius, int damage, float seconds)
        {
            if (!(radius >= 0f) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "radius must be a non-negative finite number");
            }

            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "damage must not be negative");
            }

            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be positive and finite");
            }

            var shot = new EnemyShot(position, velocity, radius, damage, seconds);
            _enemyShots.Add(shot);
            return shot;
        }

        public void Step(InputFrame input, float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be positive and finite");
            }

            if (IsOver)
            {
                return;
            }

            var shotPressed = input.Shot && !_shotHeld;
            var shotReleased = !input.Shot && _shotHeld;
            var rollPressed = input.Roll && !_rollHeld;
            _shotHeld = input.Shot;
            _rollHeld = input.Roll;

            var previousOrigin = Ship.WorldPosition(Runner.Pose);

            Gauge.Step(input.Boost, input.Brake, seconds);
            Runner.Advance(seconds, Gauge.Scale);
            Ship.Move(input.Move, input.Aim, seconds);

            Roll.Step(seconds);
            if (rollPressed)
            {
                Roll.TryStart();
            }

            var pose = Runner.Pose;
            var origin = Ship.WorldPosition(pose);
            var aim = Ship.AimPosition(pose);

            _shotCooldown = Math.Max(0f, _shotCooldown - seconds);
            if (shotPressed && _shotCooldown <= 0f)
            {
                FireNormal(origin, aim);
                _shotCooldown = Spec.ShotInterval;
            }

            if (input.Shot)
            {
                // 押した歩をその歩の秒数でなく 0 秒と数えるのは、歩の長さによらず LockOnDelay が 0 のときだけ押した歩で印がつくようにするため。
                _shotHeldSeconds = shotPressed ? 0f : _shotHeldSeconds + seconds;
                if (_shotHeldSeconds >= Spec.LockOnDelay)
                {
                    MarkAlong(origin, aim);
                }
            }
            else if (shotReleased)
            {
                FireHoming(origin);
            }

            MoveShots(seconds);
            MoveEnemyShots(previousOrigin, origin, seconds);

            if (Ship.IsDown)
            {
                Outcome = Outcome.Lost;
            }
            else if (Runner.IsFinished)
            {
                Outcome = Outcome.Won;
            }
        }

        private void FireNormal(Vector3 origin, Vector3 aim)
        {
            var direction = Vector3.Normalize(aim - origin);
            var shot = new Shot(
                ShotKind.Normal, origin, direction * Spec.ShotSpeed, Spec.ShotRadius, Spec.ShotDamage, Spec.ShotRange / Spec.ShotSpeed, null);
            _shots.Add(shot);
            ShotFired?.Invoke(shot);
        }

        // 照準へ向かう線に重なる敵へ、近い順に上限まで印をつける。
        private void MarkAlong(Vector3 origin, Vector3 aim)
        {
            if (_marked.Count >= Spec.LockOnLimit)
            {
                return;
            }

            var direction = Vector3.Normalize(aim - origin);
            var found = new List<(float Along, Target Target)>();
            foreach (var target in _targets)
            {
                if (target.IsMarked || !target.IsAlive)
                {
                    continue;
                }

                var toTarget = target.Position - origin;
                var along = Vector3.Dot(toTarget, direction);
                if (along <= 0f || along > Spec.LockOnRange)
                {
                    continue;
                }

                var reach = Spec.LockOnRadius + target.Radius;
                var across = toTarget.LengthSquared() - (along * along);
                if (across <= reach * reach)
                {
                    found.Add((along, target));
                }
            }

            found.Sort((a, b) => a.Along != b.Along ? a.Along.CompareTo(b.Along) : a.Target.Id.CompareTo(b.Target.Id));
            foreach (var (_, target) in found)
            {
                if (_marked.Count >= Spec.LockOnLimit)
                {
                    break;
                }

                target.IsMarked = true;
                _marked.Add(target);
                TargetMarked?.Invoke(target);
            }
        }

        private void FireHoming(Vector3 origin)
        {
            foreach (var target in _marked)
            {
                target.IsMarked = false;
                var toTarget = target.Position - origin;
                var direction = toTarget.LengthSquared() > 0f ? Vector3.Normalize(toTarget) : Runner.Pose.Forward;
                var shot = new Shot(
                    ShotKind.Homing, origin, direction * Spec.HomingSpeed, Spec.HomingRadius, Spec.HomingDamage, Spec.HomingSeconds, target);
                _shots.Add(shot);
                ShotFired?.Invoke(shot);
            }

            _marked.Clear();
        }

        private void MoveShots(float seconds)
        {
            for (var i = _shots.Count - 1; i >= 0; i--)
            {
                var shot = _shots[i];
                var seeking = shot.Kind == ShotKind.Homing && shot.Target.IsAlive && _targets.Contains(shot.Target);
                if (seeking)
                {
                    var toTarget = shot.Target.Position - shot.Position;
                    if (toTarget.LengthSquared() > 0f)
                    {
                        shot.Velocity = Vector3.Normalize(toTarget) * Spec.HomingSpeed;
                    }
                }

                var from = shot.Position;
                var to = from + (shot.Velocity * seconds);

                // 追尾弾は狙う敵がいる間はその敵にだけ当てる。途中の敵に当たると、印をつけた敵へまとめて撃った弾が届かなくなるため。
                var hit = seeking
                    ? (Sweep(from, to, shot.Target.Position, shot.Radius + shot.Target.Radius, out _) ? shot.Target : null)
                    : FirstHit(from, to, shot.Radius);
                if (hit != null)
                {
                    _shots.RemoveAt(i);
                    Hurt(hit, shot.Damage);
                    continue;
                }

                shot.Position = to;
                shot.SecondsLeft -= seconds;
                if (shot.SecondsLeft <= 0f)
                {
                    _shots.RemoveAt(i);
                }
            }
        }

        private Target FirstHit(Vector3 from, Vector3 to, float radius)
        {
            Target first = null;
            var firstAt = float.MaxValue;
            foreach (var target in _targets)
            {
                if (target.IsAlive && Sweep(from, to, target.Position, radius + target.Radius, out var at) && at < firstAt)
                {
                    first = target;
                    firstAt = at;
                }
            }

            return first;
        }

        private void Hurt(Target target, int damage)
        {
            target.Damage(damage);
            if (target.IsAlive)
            {
                return;
            }

            _targets.Remove(target);
            Unmark(target);
            TargetDestroyed?.Invoke(target);
        }

        private void Unmark(Target target)
        {
            if (target.IsMarked)
            {
                target.IsMarked = false;
                _marked.Remove(target);
            }
        }

        private void MoveEnemyShots(Vector3 previousShip, Vector3 ship, float seconds)
        {
            for (var i = _enemyShots.Count - 1; i >= 0; i--)
            {
                var shot = _enemyShots[i];
                var from = shot.Position;
                var to = from + (shot.Velocity * seconds);
                // 自機も 1 歩で動くので、自機から見た弾の動きで比べる。自機の位置だけ固定すると向き合ってすれ違う弾が抜ける。
                if (Sweep(from - previousShip, to - ship, Vector3.Zero, Spec.HitRadius + shot.Radius, out _))
                {
                    _enemyShots.RemoveAt(i);
                    if (Roll.IsActive)
                    {
                        EnemyShotDeflected?.Invoke(shot);
                    }
                    else
                    {
                        Ship.Damage(shot.Damage);
                        PlayerHit?.Invoke(shot);
                    }

                    continue;
                }

                shot.Position = to;
                shot.SecondsLeft -= seconds;
                if (shot.SecondsLeft <= 0f)
                {
                    _enemyShots.RemoveAt(i);
                }
            }
        }

        // from から to へ動く点が、center から reach 以内を通るか。at は通った中で最も近づいた所の割合 (0〜1)。
        // 1 歩の終わりの位置だけで比べないのは、速い弾が 1 歩で敵を飛び越えて当たらなくなるため。
        private static bool Sweep(Vector3 from, Vector3 to, Vector3 center, float reach, out float at)
        {
            var path = to - from;
            var lengthSquared = path.LengthSquared();
            at = lengthSquared > 0f ? Math.Min(Math.Max(Vector3.Dot(center - from, path) / lengthSquared, 0f), 1f) : 0f;
            var closest = from + (path * at);
            return Vector3.DistanceSquared(closest, center) <= reach * reach;
        }
    }
}
