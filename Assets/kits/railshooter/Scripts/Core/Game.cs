using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.World;

namespace RailShooter.Core
{
    // 道筋を進みながらの撃ち合いを 1 歩ずつ進める。ステージの出現表の敵と輪を道のりの順に出し、道筋の終わりでボスと戦う。
    // ボスを倒せば勝ち (ボスのいないステージは道筋の終わりに着けば勝ち)、体力が尽きれば負けとし、決まった後の Step は何もしない。
    public sealed class Game
    {
        private readonly List<Target> _targets = new List<Target>();
        private readonly List<Target> _marked = new List<Target>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<EnemyShot> _enemyShots = new List<EnemyShot>();
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly Dictionary<Target, Enemy> _enemyOf = new Dictionary<Target, Enemy>();
        private readonly Dictionary<Target, BossPart> _partOf = new Dictionary<Target, BossPart>();
        private readonly EnemyCatalog _catalog;
        private readonly BossKind _bossKind;

        private int _nextTargetId = 1;
        private int _nextSpawn;
        private int _nextRing;
        private bool _shotHeld;
        private bool _rollHeld;
        private float _shotCooldown;
        private float _shotHeldSeconds;
        private float _orbitAngle;
        private RailPose _end;

        // 出現表も輪もボスも無い、道筋を飛ぶだけのステージで始める。敵は AddTarget で渡す。
        public Game(Spec spec, RailPath path)
            : this(spec, path, StageSpec.Bare(path ?? throw new ArgumentNullException(nameof(path))), EnemyCatalog.Default)
        {
        }

        public Game(Spec spec, RailPath path, StageSpec stage, EnemyCatalog enemies)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Runner = new RailRunner(path ?? throw new ArgumentNullException(nameof(path)));
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            _catalog = enemies ?? throw new ArgumentNullException(nameof(enemies));
            if (!string.Equals(stage.PathId, path.Id, StringComparison.Ordinal))
            {
                throw new ArgumentException("stage '" + stage.Id + "' flies path '" + stage.PathId + "', not '" + path.Id + "'", nameof(path));
            }

            stage.CheckAgainst(enemies, nameof(stage));
            _bossKind = stage.HasBoss ? enemies.FindBoss(stage.BossId) : null;

            Ship = new Ship(spec);
            Gauge = new SpeedGauge(spec);
            Roll = new Roll(spec);
            Score = new Score(spec);
        }

        public event Action<Shot> ShotFired;

        public event Action<Target> TargetMarked;

        // 敵もボスの部位も AddTarget の的も、落ちたらまずこれを出す。
        public event Action<Target> TargetDestroyed;

        public event Action<EnemyShot> EnemyShotFired;

        public event Action<EnemyShot> EnemyShotDeflected;

        public event Action<EnemyShot> PlayerHit;

        public event Action<Enemy> EnemySpawned;

        public event Action<Enemy> EnemyDestroyed;

        // 倒されずに場を去った (秒数が尽きたか、自機の後ろへ抜けた)。
        public event Action<Enemy> EnemyLeft;

        public event Action<Chain> ChainDestroyed;

        public event Action<Boss> BossAppeared;

        public event Action<BossPart> BossPartDestroyed;

        // くぐった輪と、戻った体力の量。体力が満ちていれば 0。
        public event Action<RingSpec, int> RingPassed;

        public event Action<Outcome> Decided;

        public Spec Spec { get; }

        public StageSpec Stage { get; }

        public RailRunner Runner { get; }

        public Ship Ship { get; }

        public SpeedGauge Gauge { get; }

        public Roll Roll { get; }

        public Score Score { get; }

        public Outcome Outcome { get; private set; }

        public bool IsOver => Outcome != Outcome.None;

        // 始めてからの秒数。ボスとの戦いの間も数える。
        public float Seconds { get; private set; }

        public IReadOnlyList<Target> Targets => _targets;

        // 印をつけた順に並ぶ。
        public IReadOnlyList<Target> Marked => _marked;

        public IReadOnlyList<Shot> Shots => _shots;

        public IReadOnlyList<EnemyShot> EnemyShots => _enemyShots;

        public IReadOnlyList<Enemy> Enemies => _enemies;

        // 道筋の終わりに着くまでは null。
        public Boss Boss { get; private set; }

        public bool IsBossFight => Boss != null;

        // ボスとの戦いの間は、ボスの中心を向いてその周りを回る向きになる。
        public RailPose Pose => Boss == null ? Runner.Pose : OrbitPose();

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
            // 部位を外すと壊せず、PartsLeft が減らず決着しないので、外させない。
            if (target == null || _partOf.ContainsKey(target) || !_targets.Remove(target))
            {
                return false;
            }

            Unmark(target);
            if (_enemyOf.TryGetValue(target, out var enemy))
            {
                _enemyOf.Remove(target);
                _enemies.Remove(enemy);
            }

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

            Seconds += seconds;

            // 前の歩との比べも残すのは、押しているかどうかだけで組んだ入力 (Presses が空) でも押した・離したを読むため。
            var shotPressed = input.ShotPressed || (input.Shot && !_shotHeld);
            var shotReleased = input.ShotReleased || (!input.Shot && _shotHeld);
            var rollPressed = input.RollPressed || (input.Roll && !_rollHeld);
            _shotHeld = input.Shot;
            _rollHeld = input.Roll;

            var previousOrigin = ShipPosition;

            Gauge.Step(input.Boost, input.Brake, seconds);
            if (Boss == null)
            {
                Runner.Advance(seconds, Gauge.Scale);
            }
            else
            {
                _orbitAngle += Boss.Kind.OrbitSpeed / Boss.Kind.Distance * seconds * Gauge.Scale;
            }

            Ship.Move(input.Move, input.Aim, seconds);
            PassRings();

            Roll.Step(seconds);
            if (rollPressed)
            {
                Roll.TryStart();
            }

            var pose = Pose;
            var origin = Ship.WorldPosition(pose);
            var aim = Ship.AimPosition(pose);

            // 出た歩には動かさず撃たせないよう、場にいる敵を動かしてから出現表の敵を出す。
            MoveEnemies(pose, origin, seconds);
            Spawn();
            if (Boss == null && _bossKind != null && Runner.IsFinished)
            {
                BeginBoss();
            }

            _shotCooldown = Math.Max(0f, _shotCooldown - seconds);
            if (shotPressed && _shotCooldown <= 0f)
            {
                FireNormal(origin, aim);
                _shotCooldown = Spec.ShotInterval;
            }

            // 押している歩でも離したなら先に放つのは、刻みの間に離して押し直したとき、前の押しの印を次の押しへ持ち越さないため。
            if (shotReleased)
            {
                FireHoming(origin);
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

            MoveShots(seconds);
            MoveEnemyShots(previousOrigin, origin, seconds);

            if (Ship.IsDown)
            {
                Decide(Outcome.Lost);
            }
            else if (Boss != null ? Boss.IsDestroyed : _bossKind == null && Runner.IsFinished)
            {
                Decide(Outcome.Won);
            }
        }

        private void Decide(Outcome outcome)
        {
            Outcome = outcome;
            Decided?.Invoke(outcome);
        }

        private RailPose OrbitPose()
        {
            var turn = Quaternion.CreateFromAxisAngle(_end.Up, _orbitAngle);
            var position = Boss.Center + Vector3.Transform(-_end.Forward * Boss.Kind.Distance, turn);
            var forward = Vector3.Normalize(Boss.Center - position);
            var right = Vector3.Normalize(Vector3.Cross(_end.Up, forward));
            var up = Vector3.Cross(forward, right);
            return new RailPose(position, forward, up, right);
        }

        private void BeginBoss()
        {
            _end = Runner.Path.PoseAt(Runner.Path.Length);
            var center = _end.Position + (_end.Forward * _bossKind.Distance);
            Boss = new Boss(_bossKind, center, _end, AddTarget);
            foreach (var part in Boss.Parts)
            {
                _partOf.Add(part.Target, part);
            }

            BossAppeared?.Invoke(Boss);
        }

        // 輪はその道のりをまたいだ歩の自機の位置で、くぐったかを決める。くぐり損ねた輪はそれきりにする。
        private void PassRings()
        {
            var rings = Stage.Rings;
            while (_nextRing < rings.Count && rings[_nextRing].At <= Runner.Distance)
            {
                var ring = rings[_nextRing++];
                if (Vector2.DistanceSquared(Ship.Offset, ring.Offset) <= Spec.RingRadius * Spec.RingRadius)
                {
                    RingPassed?.Invoke(ring, Ship.Heal(Spec.RingHeal));
                }
            }
        }

        private void Spawn()
        {
            var spawns = Stage.Spawns;
            while (_nextSpawn < spawns.Count && spawns[_nextSpawn].At <= Runner.Distance)
            {
                var spawn = spawns[_nextSpawn++];
                var kind = _catalog.FindEnemy(spawn.EnemyId);
                var distance = spawn.At + spawn.Ahead;
                var target = AddTarget(Runner.Path.PoseAt(distance).ToWorld(spawn.Offset, 0f), kind.Radius, kind.Health);
                var enemy = new Enemy(kind, spawn, target, distance);
                _enemies.Add(enemy);
                _enemyOf.Add(target, enemy);
                EnemySpawned?.Invoke(enemy);
            }
        }

        private void MoveEnemies(RailPose pose, Vector3 ship, float seconds)
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                var kind = enemy.Kind;
                switch (kind.Motion)
                {
                    case EnemyMotion.Formation:
                        enemy.Distance += kind.Speed * seconds;
                        enemy.Target.MoveTo(Runner.Path.PoseAt(enemy.Distance).ToWorld(enemy.Offset, 0f));
                        break;
                    case EnemyMotion.Cross:
                        enemy.Offset += new Vector2(enemy.CrossDirection * kind.Speed * seconds, 0f);
                        enemy.Target.MoveTo(Runner.Path.PoseAt(enemy.Distance).ToWorld(enemy.Offset, 0f));
                        break;
                    case EnemyMotion.Turret:
                        break;
                }

                enemy.Seconds += seconds;
                if (enemy.Seconds >= kind.Seconds || Vector3.Dot(enemy.Position - pose.Position, pose.Forward) < -kind.Radius)
                {
                    _enemies.RemoveAt(i);
                    _enemyOf.Remove(enemy.Target);
                    _targets.Remove(enemy.Target);
                    Unmark(enemy.Target);
                    EnemyLeft?.Invoke(enemy);
                    continue;
                }

                enemy.GunTimer = TickGun(kind.Gun, enemy.GunTimer, enemy.Position, pose, ship, seconds);
            }

            if (Boss == null)
            {
                return;
            }

            foreach (var part in Boss.Parts)
            {
                if (!part.IsDestroyed)
                {
                    part.GunTimer = TickGun(part.Kind.Gun, part.GunTimer, part.Target.Position, pose, ship, seconds);
                }
            }
        }

        // 次に撃つまでの秒数を返す。1 歩に撃つのは 1 発までにし、歩が長くても弾がまとめて重ならないようにする。
        private float TickGun(Gun gun, float timer, Vector3 from, RailPose pose, Vector3 ship, float seconds)
        {
            if (gun == null)
            {
                return timer;
            }

            timer -= seconds;
            if (timer > 0f)
            {
                return timer;
            }

            timer = Math.Max(timer + gun.Interval, 0f);
            var toShip = ship - from;
            // 自機より後ろからは撃たない。見えない所からの弾は避けようがないため。
            if (Vector3.Dot(from - pose.Position, pose.Forward) <= 0f || toShip.LengthSquared() <= 0f)
            {
                return timer;
            }

            var shot = new EnemyShot(from, Vector3.Normalize(toShip) * gun.Speed, gun.Radius, gun.Damage, gun.Seconds);
            _enemyShots.Add(shot);
            EnemyShotFired?.Invoke(shot);
            return timer;
        }

        private void FireNormal(Vector3 origin, Vector3 aim)
        {
            var direction = Vector3.Normalize(aim - origin);
            var shot = new Shot(origin, direction * Spec.ShotSpeed, Spec.ShotRadius, Spec.ShotDamage, Spec.ShotRange / Spec.ShotSpeed);
            _shots.Add(shot);
            Score.Fired();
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
            var volley = _marked.Count > 0 ? new Volley(_marked.Count) : null;
            foreach (var target in _marked)
            {
                target.IsMarked = false;
                var toTarget = target.Position - origin;
                var direction = toTarget.LengthSquared() > 0f ? Vector3.Normalize(toTarget) : Pose.Forward;
                var shot = new Shot(Spec.HomingShot, origin, direction, target)
                {
                    Volley = volley,
                };
                _shots.Add(shot);
                Score.Fired();
                ShotFired?.Invoke(shot);
            }

            _marked.Clear();
        }

        private void MoveShots(float seconds)
        {
            for (var i = _shots.Count - 1; i >= 0; i--)
            {
                var shot = _shots[i];
                var projectile = shot.Projectile;
                var seeking = projectile != null && shot.Target.IsAlive && _targets.Contains(shot.Target);
                Vector3 from;
                Vector3 to;
                if (projectile != null)
                {
                    // 狙う敵が倒れたか場を去った歩に目標を渡さないのは、その向きのまま直進させるため。
                    projectile.Advance(seconds, seeking ? SteerTo(shot.Target) : (BodyCapsule?)null);
                    from = projectile.PreviousPosition;
                    to = projectile.Position;
                }
                else
                {
                    from = shot.Position;
                    to = from + (shot.Velocity * seconds);
                }

                // 追尾弾は狙う敵がいる間はその敵にだけ当てる。途中の敵に当たると、印をつけた敵へまとめて撃った弾が届かなくなるため。
                var hit = seeking
                    ? (Sweep(from, to, shot.Target.Position, shot.Radius + shot.Target.Radius, out _) ? shot.Target : null)
                    : FirstHit(from, to, shot.Radius);
                if (hit != null)
                {
                    projectile?.Expire();
                    _shots.RemoveAt(i);
                    Score.Hit();
                    var killed = Hurt(hit, shot.Damage);
                    Spend(shot, killed);
                    continue;
                }

                bool spent;
                if (projectile != null)
                {
                    spent = !projectile.IsAlive;
                }
                else
                {
                    shot.Position = to;
                    shot.SecondsLeft -= seconds;
                    spent = shot.SecondsLeft <= 0f;
                }

                if (spent)
                {
                    _shots.RemoveAt(i);
                    Spend(shot, false);
                }
            }
        }

        // 半径を 0 より大きく寄せるのは、半径 0 の的を BodyCapsule が断るため。当たりは Sweep で見るので、この半径は向き直りに使われない。
        private static BodyCapsule SteerTo(Target target)
        {
            return new BodyCapsule(target.Id, target.Position, target.Position, Math.Max(target.Radius, float.Epsilon));
        }

        // 追尾弾が当たるか尽きたら放ちの組から外し、組の最後の弾ならまとめて落とした数を決める。
        private void Spend(Shot shot, bool killed)
        {
            var volley = shot.Volley;
            if (volley == null)
            {
                return;
            }

            if (killed)
            {
                volley.Kills++;
            }

            volley.ShotsLeft--;
            if (volley.ShotsLeft > 0 || volley.Kills < 2)
            {
                return;
            }

            var bonus = Spec.ChainBonus * (volley.Kills - 1);
            Score.Chained(bonus);
            ChainDestroyed?.Invoke(new Chain(volley.Kills, bonus));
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

        // 落としたかを返す。
        private bool Hurt(Target target, int damage)
        {
            target.Damage(damage);
            if (target.IsAlive)
            {
                return false;
            }

            _targets.Remove(target);
            Unmark(target);
            TargetDestroyed?.Invoke(target);

            if (_enemyOf.TryGetValue(target, out var enemy))
            {
                _enemyOf.Remove(target);
                _enemies.Remove(enemy);
                Score.Killed(enemy.Kind.Score);
                EnemyDestroyed?.Invoke(enemy);
            }
            else if (_partOf.TryGetValue(target, out var part))
            {
                _partOf.Remove(target);
                Score.Killed(part.Kind.Score);
                BossPartDestroyed?.Invoke(part);
            }
            else
            {
                Score.Killed(0);
            }

            return true;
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
