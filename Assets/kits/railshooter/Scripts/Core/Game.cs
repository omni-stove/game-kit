using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace RailShooter.Core
{
    // 道筋を進みながらの撃ち合いを 1 歩ずつ進める。ステージの出現表の敵と輪を道のりの順に出し、道筋の終わりでボスと戦う。
    // ボスを倒せば勝ち (ボスのいないステージは道筋の終わりに着けば勝ち)、体力が尽きれば負けとし、決まった後の Step は何もしない。
    public sealed class Game
    {
        // 的の Id は 1 から振るので、弾の撃ち手を 0 にすれば、Peek が撃ち手として外す的は無い。
        private const int _shooterId = 0;

        private readonly List<Target> _targets = new List<Target>();
        private readonly List<Target> _marked = new List<Target>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<EnemyShot> _enemyShots = new List<EnemyShot>();
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly Dictionary<Target, Enemy> _enemyOf = new Dictionary<Target, Enemy>();
        private readonly Dictionary<Target, BossPart> _partOf = new Dictionary<Target, BossPart>();
        private readonly EnemyCatalog _catalog;
        private readonly BossKind _bossKind;
        private readonly SpawnSchedule<SpawnSpec> _spawns;
        private readonly SpawnSchedule<RingSpec> _rings;

        private int _nextTargetId = 1;
        private bool _shotHeld;
        private bool _rollHeld;
        private float _shotCooldown;
        private float _shotHeldSeconds;
        private float _rollLeft;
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
            _spawns = new SpawnSchedule<SpawnSpec>(stage.Spawns, s => s.At);
            _rings = new SpawnSchedule<RingSpec>(stage.Rings, r => r.At);

            Ship = new Ship(spec);
            Gauge = new StaminaMeter(spec.Gauge);
            Roll = new AbilitySlot(spec.Roll);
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

        // 加速と減速が分け合うゲージ。使う間は減り、どちらも使わない間に戻る。尽きたら Spec.GaugeRecover まで戻るまで使えない。
        public StaminaMeter Gauge { get; }

        public SpeedChange SpeedChange { get; private set; }

        // 道筋の速さに掛ける倍率。
        public float SpeedScale
        {
            get
            {
                switch (SpeedChange)
                {
                    case SpeedChange.Boost:
                        return Spec.BoostScale;
                    case SpeedChange.Brake:
                        return Spec.BrakeScale;
                    default:
                        return 1f;
                }
            }
        }

        public AbilitySlot Roll { get; }

        // 横転している間は敵の弾をはじく。
        public bool IsRolling => Roll.Phase == AbilityPhase.Active;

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

            var speed = velocity.Length();
            // 止まった弾を Straight にしないのは、core の ShotPatternSpec が速さ 0 の Straight を断り、Projectile が長さ 0 の向きを断るため。
            var kind = speed > 0f ? ShotKind.Straight : ShotKind.Placed;
            var pattern = new ShotPatternSpec(kind, speed: speed, lifetime: seconds, damage: damage, radius: Math.Max(radius, float.Epsilon));
            var shot = new EnemyShot(new Projectile(pattern, _shooterId, position, speed > 0f ? velocity : Vector3.UnitZ), radius);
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

            StepGauge(input.Boost, input.Brake, seconds);
            if (Boss == null)
            {
                Runner.Advance(seconds, SpeedScale);
            }
            else
            {
                _orbitAngle += Boss.Kind.OrbitSpeed / Boss.Kind.Distance * seconds * SpeedScale;
            }

            Ship.Move(input.Move, input.Aim, seconds);
            PassRings();
            StepRoll(rollPressed, seconds);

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

        // 両方を押したときはどちらも使わない。片方を選ぶと、押した順で結果が変わって分かりにくいため。
        private void StepGauge(bool boost, bool brake, float seconds)
        {
            var wanted = boost == brake ? SpeedChange.None : boost ? SpeedChange.Boost : SpeedChange.Brake;
            SpeedChange = Gauge.CanSprint ? wanted : SpeedChange.None;
            Gauge.Tick(seconds, SpeedChange != SpeedChange.None);
        }

        // 横転の長さを AbilitySlot に持たせず数えるのは、AbilitySlot が効き目の終わりを呼び手の End に任せるため。
        private void StepRoll(bool pressed, float seconds)
        {
            if (IsRolling)
            {
                _rollLeft -= seconds;
                if (_rollLeft <= 0f)
                {
                    Roll.End();
                }
            }

            Roll.Tick(seconds);
            if (pressed && Roll.TryStart())
            {
                _rollLeft = Spec.RollSeconds;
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
            while (_rings.TryNext(Runner.Distance, out var ring))
            {
                if (Vector2.DistanceSquared(Ship.Offset, ring.Offset) <= Spec.RingRadius * Spec.RingRadius)
                {
                    RingPassed?.Invoke(ring, Ship.Heal(Spec.RingHeal));
                }
            }
        }

        private void Spawn()
        {
            while (_spawns.TryNext(Runner.Distance, out var spawn))
            {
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

            var shot = new EnemyShot(new Projectile(gun.Pattern, _shooterId, from, toShip), gun.Radius);
            _enemyShots.Add(shot);
            EnemyShotFired?.Invoke(shot);
            return timer;
        }

        private void FireNormal(Vector3 origin, Vector3 aim)
        {
            var shot = new Shot(new Projectile(Spec.NormalShot, _shooterId, origin, aim - origin), Spec.ShotRadius);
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
                var shot = new Shot(new Projectile(Spec.HomingShot, _shooterId, origin, direction), Spec.HomingRadius, target)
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
                var seeking = shot.Target != null && shot.Target.IsAlive && _targets.Contains(shot.Target);

                // 狙う敵が倒れたか場を去った歩に目標を渡さないのは、その向きのまま直進させるため。
                projectile.Advance(seconds, seeking ? shot.Target.Body : (BodyCapsule?)null);

                // 追尾弾は狙う敵がいる間はその敵にだけ当てる。途中の敵に当たると、印をつけた敵へまとめて撃った弾が届かなくなるため。
                var hit = seeking
                    ? (projectile.Peek(shot.Target.Body, out _) ? shot.Target : null)
                    : FirstHit(projectile);
                if (hit != null)
                {
                    projectile.Expire();
                    _shots.RemoveAt(i);
                    Score.Hit();
                    var killed = Hurt(hit, shot.Damage);
                    Spend(shot, killed);
                    continue;
                }

                if (!projectile.IsAlive)
                {
                    _shots.RemoveAt(i);
                    Spend(shot, false);
                }
            }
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

        private Target FirstHit(Projectile projectile)
        {
            Target first = null;
            var firstAt = float.MaxValue;
            foreach (var target in _targets)
            {
                if (!target.IsAlive || !projectile.Peek(target.Body, out var hit))
                {
                    continue;
                }

                var at = Vector3.DistanceSquared(projectile.PreviousPosition, hit.Point);
                if (at < firstAt)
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
            target.Health.TakeDamage(damage);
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
                var projectile = shot.Projectile;
                projectile.Advance(seconds);

                // Peek で自機の体と比べないのは、自機も 1 歩で動き、自機から見た弾の動きで比べないと向き合ってすれ違う弾が抜けるため。
                var reach = Spec.HitRadius + shot.Radius;
                var closest = WorldGeometry.ClosestPointOnSegment(Vector3.Zero, projectile.PreviousPosition - previousShip, projectile.Position - ship);
                if (closest.LengthSquared() <= reach * reach)
                {
                    projectile.Expire();
                    _enemyShots.RemoveAt(i);
                    if (IsRolling)
                    {
                        EnemyShotDeflected?.Invoke(shot);
                    }
                    else
                    {
                        Ship.Health.TakeDamage(shot.Damage);
                        PlayerHit?.Invoke(shot);
                    }

                    continue;
                }

                if (!projectile.IsAlive)
                {
                    _enemyShots.RemoveAt(i);
                }
            }
        }
    }
}
