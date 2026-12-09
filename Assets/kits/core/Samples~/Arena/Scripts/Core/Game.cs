using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 陣営 (Alpha・Bravo) に分かれた N 機の試合。進行を Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器も物理も無しに進めるため。
    // 乱れの元を持たず、決まった順で進めるので、同じ内容・同じ入力・同じ刻みなら同じ結果になる。
    // 機体の id は参加の一覧の並び (0 から) で、Robots と Step に渡す入力も同じ並びにする。
    public sealed class Game
    {
        // CapsuleMover は床の少し上から下へ動かしたときに床を見つけるので、出る位置を床からわずかに浮かせる。
        public const float SpawnLift = 0.05f;

        private static readonly Predicate<Projectile> _gone = p => !p.IsAlive;

        private readonly BvhWorldCollision _world;
        private readonly ModeSession _session;
        private readonly Fighter[] _fighters;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<LockOnCandidate>[] _candidates;

        // 1 対 1 の組。1 機目を Alpha、2 機目を Bravo に置く。
        public Game(Content content, string firstRobotId, string secondRobotId, string stageId)
            : this(content, firstRobotId, secondRobotId, stageId, null)
        {
        }

        // firstBuild は 1 機目を robots.json の組でなく持ち主が組んだパーツで出すときの組。null なら robots.json の組。
        public Game(Content content, string firstRobotId, string secondRobotId, string stageId, RobotBuild firstBuild)
            : this(content, firstRobotId, secondRobotId, stageId, firstBuild, null)
        {
        }

        // secondBuild も同じく、2 機目を対戦の相手が組んだパーツで出すときの組。null なら robots.json の組。
        public Game(Content content, string firstRobotId, string secondRobotId, string stageId, RobotBuild firstBuild, RobotBuild secondBuild)
            : this(content, Duel(firstRobotId, secondRobotId, firstBuild, secondBuild), stageId)
        {
        }

        public Game(Content content, IReadOnlyList<Entrant> entrants, string stageId)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            var list = CheckEntrants(content, entrants);
            Stage = new Stage(content.FindStage(stageId));
            _world = new BvhWorldCollision(Stage.Map);
            Entrants = new ReadOnlyCollection<Entrant>(list);

            var spawns = Stage.SpawnsFor(list, SpawnLift);
            _fighters = new Fighter[list.Length];
            var robots = new Robot[list.Length];
            for (var i = 0; i < list.Length; i++)
            {
                var entrant = list[i];
                var facing = FacingOf(i, list, spawns);
                var robot = new Robot(i, entrant.Build ?? content.BuildOf(entrant.RobotId), content.Spec, _world, spawns[i], facing);
                _fighters[i] = new Fighter(content.Robots.Find(entrant.RobotId), robot, entrant.Side, content.Spec);
                robots[i] = robot;
            }

            Robots = new ReadOnlyCollection<Robot>(robots);
            Projectiles = _projectiles.AsReadOnly();

            // ロックの候補を機体ごとに分けるのは、味方を狙えないよう、その機体の敵だけを渡すため。
            _candidates = new List<LockOnCandidate>[list.Length];
            for (var i = 0; i < list.Length; i++)
            {
                _candidates[i] = new List<LockOnCandidate>(list.Length);
            }

            var sides = new Side[list.Length];
            var healths = new Health[list.Length];
            for (var i = 0; i < list.Length; i++)
            {
                sides[i] = list[i].Side;
                healths[i] = robots[i].Health;
            }

            _session = new ModeSession(
                TeamSides.Instance,
                content.Spec.TimeLimitSeconds,
                Array.Empty<IScoreRule>(),
                new NoRespawn(),
                new IWinCondition[] { new LastSideStandingWin(), new HealthShareWin(sides, healths) });
            for (var i = 0; i < list.Length; i++)
            {
                _session.AddPlayer(i, sides[i]);
            }

            _session.Ended += winner => Ended?.Invoke(winner);
        }

        // 起き上がりの無敵で外れた弾も DownHit.Missed を付けて知らせるのは、ゲームが弾の消えた所に当たりの見た目を出せるようにするため。
        public event Action<ShotHit, DownHit> ShotLanded;

        public event Action<Projectile> ShotBlocked;

        // 引き分けなら null。
        public event Action<Side?> Ended;

        public Content Content { get; }

        public Stage Stage { get; }

        public IWorldCollision World => _world;

        // 参加の一覧。Robots と同じ並び。
        public IReadOnlyList<Entrant> Entrants { get; }

        public IReadOnlyList<Robot> Robots { get; }

        // 飛んでいる弾。消えた弾は Step の終わりに除く。
        public IReadOnlyList<Projectile> Projectiles { get; }

        public GameModeState State => _session.State;

        public Side? Winner => _session.Winner;

        public float RemainingSeconds => _session.RemainingSeconds;

        public double ElapsedSeconds => _session.ElapsedSeconds;

        public FriendlyFire FriendlyFire => Content.Spec.FriendlyFire;

        public Side SideOf(int robotId) => FighterOf(robotId).Side;

        public bool AreEnemies(int robotId, int otherId) => SideOf(robotId) != SideOf(otherId);

        public Robot RobotOf(int robotId) => FighterOf(robotId).Robot;

        public RobotSpec RobotSpecOf(int robotId) => FighterOf(robotId).Spec;

        public DownMeter DownOf(int robotId) => FighterOf(robotId).Down;

        // 撃つ枠の数。InputFrame の撃つボタンの番号と EmitterAt の番号はこの数より小さい。
        public int FireSlotCount => Content.Armory.FireSlots.Count;

        // 撃つ枠の id で引く。枠が空なら null。撃つ枠でない id は ArgumentOutOfRangeException で断る。
        public ShotEmitter EmitterOf(int robotId, string slotId)
        {
            var index = Content.Armory.FireIndexOf(slotId);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotId), slotId, "is not a firing slot");
            }

            return FighterOf(robotId).Emitters[index];
        }

        // 撃つ枠の並びの番号で引く。枠が空なら null。
        public ShotEmitter EmitterAt(int robotId, int fireIndex)
        {
            var emitters = FighterOf(robotId).Emitters;
            if (fireIndex < 0 || fireIndex >= emitters.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(fireIndex), fireIndex, "no firing slot with this index");
            }

            return emitters[fireIndex];
        }

        // 撃てる枠の弾を出した回数の合計。Game は弾を出したことをイベントで知らせないので、音などは前後の差で見る。
        public int ReleaseCountOf(int robotId)
        {
            var count = 0;
            foreach (var emitter in FighterOf(robotId).Emitters)
            {
                count += emitter?.ReleaseCount ?? 0;
            }

            return count;
        }

        public BodyCapsule CapsuleOf(int robotId) => Capsule(FighterOf(robotId).Robot);

        // その機体が相手にする敵。ロックしている敵が生きていればそれ、無ければいちばん近い生きている敵、皆倒れていればいちばん近い敵。
        // 思考とカメラが同じ相手を見るよう、選び方をここ 1 か所にする。
        public Robot FocusOf(int robotId)
        {
            var robot = RobotOf(robotId);
            var target = robot.TargetId;
            if (target.HasValue && IsRobotId(target.Value) && AreEnemies(robotId, target.Value) && !RobotOf(target.Value).Health.IsDead)
            {
                return RobotOf(target.Value);
            }

            return NearestEnemy(robot, true) ?? NearestEnemy(robot, false);
        }

        public void Start()
        {
            _session.Start();
        }

        // inputs は Robots と同じ並びで、機体ごとに 1 つ。
        public void Step(IReadOnlyList<InputFrame> inputs, float deltaSeconds)
        {
            if (inputs == null)
            {
                throw new ArgumentNullException(nameof(inputs));
            }

            if (inputs.Count != _fighters.Length)
            {
                throw new ArgumentException("every robot needs its input; got " + inputs.Count + " for " + _fighters.Length + " robots", nameof(inputs));
            }

            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (State != GameModeState.Playing)
            {
                return;
            }

            // 動く前の位置をすべての機体に見せる。先に動いた機体の新しい位置を後の機体だけが見ると、並びの順で狙いが変わるため。
            for (var i = 0; i < _fighters.Length; i++)
            {
                FillCandidates(i);
            }

            for (var i = 0; i < _fighters.Length; i++)
            {
                Move(_fighters[i], inputs[i], _candidates[i], deltaSeconds);
            }

            for (var i = 0; i < _fighters.Length; i++)
            {
                Fire(_fighters[i], inputs[i], deltaSeconds);
            }

            for (var i = 0; i < _projectiles.Count; i++)
            {
                Fly(_projectiles[i], deltaSeconds);
            }

            _projectiles.RemoveAll(_gone);

            // 弾のほか (ゲームが体力を直に減らしたときなど) で倒れた機体も、陣営の全滅に数える。
            foreach (var fighter in _fighters)
            {
                if (fighter.Robot.Health.IsDead && !fighter.IsReported)
                {
                    fighter.IsReported = true;
                    fighter.CancelShots();

                    _session.ReportDeath(fighter.Robot.Id);
                }
            }

            _session.Tick(deltaSeconds);
        }

        private static Entrant[] Duel(string firstRobotId, string secondRobotId, RobotBuild firstBuild, RobotBuild secondBuild)
        {
            if (firstRobotId == null)
            {
                throw new ArgumentNullException(nameof(firstRobotId));
            }

            if (secondRobotId == null)
            {
                throw new ArgumentNullException(nameof(secondRobotId));
            }

            return new[] { new Entrant(firstRobotId, Team.Alpha, firstBuild), new Entrant(secondRobotId, Team.Bravo, secondBuild) };
        }

        // 機体の id は無い機体を ArgumentOutOfRangeException で断る。ステージより先に確かめるのは、どの引数の誤りかを先に示すため。
        private static Entrant[] CheckEntrants(Content content, IReadOnlyList<Entrant> entrants)
        {
            if (entrants == null)
            {
                throw new ArgumentNullException(nameof(entrants));
            }

            var list = new Entrant[entrants.Count];
            var alpha = 0;
            var bravo = 0;
            for (var i = 0; i < list.Length; i++)
            {
                var entrant = entrants[i] ?? throw new ArgumentException("entrants must not contain null", nameof(entrants));
                if (!content.Robots.Contains(entrant.RobotId))
                {
                    throw new ArgumentOutOfRangeException(nameof(entrants), entrant.RobotId, "no robot with this id");
                }

                // 撃つボタンの番号は試合のパーツの表の撃つ枠で決まるので、別の表で組んだ組は番号が合わない。
                if (entrant.Build != null && !ReferenceEquals(entrant.Build.Armory, content.Armory))
                {
                    throw new ArgumentException("entrant " + i + " was built from other parts than the content's", nameof(entrants));
                }

                if (entrant.Team == Team.Alpha)
                {
                    alpha++;
                }
                else
                {
                    bravo++;
                }

                list[i] = entrant;
            }

            // 片方の陣営しかいなければ、始めた時点で決着が付かず、時間切れまで誰も撃つ相手がいない。
            if (alpha == 0 || bravo == 0)
            {
                throw new ArgumentException("a match needs at least one robot on each team", nameof(entrants));
            }

            return list;
        }

        // 出た位置からいちばん近い敵の出る位置へ向く。
        private static Vector3 FacingOf(int index, Entrant[] entrants, IReadOnlyList<Vector3> spawns)
        {
            var here = spawns[index];
            var best = float.MaxValue;
            var facing = Vector3.Zero;
            for (var i = 0; i < entrants.Length; i++)
            {
                if (entrants[i].Team == entrants[index].Team)
                {
                    continue;
                }

                var offset = spawns[i] - here;
                var distance = offset.LengthSquared();
                if (distance < best)
                {
                    best = distance;
                    facing = offset;
                }
            }

            return facing;
        }

        // 倒れた敵を候補から外すのは、LockOnAcquisition に倒した敵のロックを外させ、残った敵へ向き直らせるため。
        private void FillCandidates(int robotId)
        {
            var candidates = _candidates[robotId];
            var side = _fighters[robotId].Side;
            candidates.Clear();
            for (var i = 0; i < _fighters.Length; i++)
            {
                var robot = _fighters[i].Robot;
                if (_fighters[i].Side != side && !robot.Health.IsDead)
                {
                    candidates.Add(robot.AsCandidate());
                }
            }
        }

        private static void Move(Fighter fighter, InputFrame input, IReadOnlyList<LockOnCandidate> candidates, float deltaSeconds)
        {
            fighter.Robot.Step(fighter.Down.IsDowned ? InputFrame.None : input, deltaSeconds, candidates);
            fighter.Down.Tick(deltaSeconds);
        }

        private void Fire(Fighter fighter, InputFrame input, float deltaSeconds)
        {
            var robot = fighter.Robot;
            var canShoot = !fighter.Down.IsDowned && !robot.Health.IsDead;
            var muzzle = robot.AimPoint;
            for (var i = 0; i < fighter.Emitters.Length; i++)
            {
                var emitter = fighter.Emitters[i];
                emitter?.Tick(deltaSeconds, canShoot && input.Fires(i), muzzle, AimOf(robot, emitter.Spec), _projectiles);
            }
        }

        // ロックしていればその敵の中心へ、していなければ機体の向きへ撃つ。落ちる弾は、まっすぐ向けると手前に落ちるので打ち上げて届かせる。
        private Vector3 AimOf(Robot robot, ShotPatternSpec spec)
        {
            var target = robot.TargetId;
            if (target.HasValue && IsRobotId(target.Value))
            {
                var point = RobotOf(target.Value).AimPoint;
                var toward = point - robot.AimPoint;
                if (toward.LengthSquared() > 0f && WorldGeometry.IsFinite(toward))
                {
                    return spec.Kind == ShotKind.Arc && spec.Gravity > 0f ? ShotArc.LaunchToward(robot.AimPoint, point, spec) : toward;
                }
            }

            return robot.Facing;
        }

        private void Fly(Projectile projectile, float deltaSeconds)
        {
            // 弾けた子機は、当たりを置いた次の Advance で消えるだけなので、同じ区間で壁や機体をもう一度調べない。
            if (projectile.IsBurst)
            {
                projectile.Advance(deltaSeconds);
                return;
            }

            var owner = FighterOf(projectile.OwnerId);

            // 撃った機体のロックが外れた刻みは目標を渡さない。弾が自分で近くの機体を選ぶと、ロックを切って逃げても追われ続けるため。
            var target = ShotKinds.Steers(projectile.Kind) ? owner.Robot.TargetId : null;
            var homing = target.HasValue && IsRobotId(target.Value) ? Capsule(RobotOf(target.Value)) : (BodyCapsule?)null;
            projectile.Advance(deltaSeconds, homing);

            var blocked = TryBlock(projectile, out var wallDistance);
            var landed = false;
            if (TryHitRobot(projectile, owner, out var struck, out var hit))
            {
                // 同じ刻みで壁にも当たるなら、壁より手前で当たったときだけ機体に入れる。
                if (!blocked || Vector3.Distance(projectile.PreviousPosition, hit.Point) <= wallDistance)
                {
                    Land(owner, struck, hit);
                    landed = true;
                }
            }

            if (blocked && !landed)
            {
                projectile.Expire();
                ShotBlocked?.Invoke(projectile);
            }
        }

        // 当たりうる機体のうち、この刻みでいちばん手前で当たる 1 機。
        // 味方は FriendlyFire が Off なら当たりとして見ず、弾は味方を抜けて飛ぶ。
        private bool TryHitRobot(Projectile projectile, Fighter owner, out Fighter struck, out ShotHit hit)
        {
            struck = null;
            hit = default;
            var nearest = float.MaxValue;
            foreach (var fighter in _fighters)
            {
                if (ReferenceEquals(fighter, owner) || fighter.Robot.Health.IsDead || (fighter.Side == owner.Side && FriendlyFire == FriendlyFire.Off))
                {
                    continue;
                }

                if (!projectile.Peek(Capsule(fighter.Robot), out var candidate))
                {
                    continue;
                }

                var distance = Vector3.DistanceSquared(projectile.PreviousPosition, candidate.Point);
                if (distance < nearest)
                {
                    nearest = distance;
                    struck = fighter;
                    hit = candidate;
                }
            }

            return struck != null && projectile.TryHit(Capsule(struck.Robot), out hit);
        }

        // 弾が触れたのが味方で FriendlyFire が Reflect なら、当たりの量を撃った側が受ける。
        private void Land(Fighter owner, Fighter struck, ShotHit hit)
        {
            var target = struck;
            if (struck.Side == owner.Side && FriendlyFire == FriendlyFire.Reflect)
            {
                target = owner;
                hit = new ShotHit(owner.Robot.Id, hit.OwnerId, hit.Damage, hit.DownPower, hit.Point);
            }

            var down = target.Down.Hit(hit.DownPower);
            if (down != DownHit.Missed)
            {
                var wasAlive = !target.Robot.Health.IsDead;
                target.Robot.Health.TakeDamage(hit.Damage);
                if (down == DownHit.KnockedDown || target.Robot.Health.IsDead)
                {
                    // 転んだ機体は撃てないので、まだ出していない弾を起き上がった後に出さない。
                    target.CancelShots();
                }

                if (wasAlive && target.Robot.Health.IsDead && !target.IsReported)
                {
                    target.IsReported = true;
                    _session.ReportKill(hit.OwnerId, hit.TargetId);
                }
            }

            ShotLanded?.Invoke(hit, down);
        }

        // 弾の当たりと同じく直前の位置からの線分で見るのは、速い弾が 1 刻みで薄い壁を飛び越えないようにするため。
        private bool TryBlock(Projectile projectile, out float distance)
        {
            distance = 0f;
            var path = projectile.Position - projectile.PreviousPosition;
            var length = path.Length();
            if (!(length > 0f))
            {
                return false;
            }

            if (!_world.Raycast(projectile.PreviousPosition, path / length, length, Stage.LayerMask, out var hit))
            {
                return false;
            }

            distance = hit.Distance;
            return true;
        }

        private Robot NearestEnemy(Robot robot, bool aliveOnly)
        {
            Robot nearest = null;
            var best = float.MaxValue;
            var side = SideOf(robot.Id);
            foreach (var fighter in _fighters)
            {
                if (fighter.Side == side || (aliveOnly && fighter.Robot.Health.IsDead))
                {
                    continue;
                }

                var distance = Vector3.DistanceSquared(fighter.Robot.Position, robot.Position);
                if (distance < best)
                {
                    best = distance;
                    nearest = fighter.Robot;
                }
            }

            return nearest;
        }

        private static BodyCapsule Capsule(Robot robot)
        {
            var radius = robot.Spec.RobotRadius;
            var foot = robot.Position;
            return new BodyCapsule(
                robot.Id,
                foot + new Vector3(0f, radius, 0f),
                foot + new Vector3(0f, robot.Spec.RobotHeight - radius, 0f),
                radius);
        }

        private bool IsRobotId(int robotId) => robotId >= 0 && robotId < _fighters.Length;

        private Fighter FighterOf(int robotId)
        {
            if (!IsRobotId(robotId))
            {
                throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
            }

            return _fighters[robotId];
        }

        private sealed class Fighter
        {
            public Fighter(RobotSpec spec, Robot robot, Side side, Spec tuning)
            {
                Spec = spec;
                Robot = robot;
                Side = side;
                Down = new DownMeter(tuning.Down, robot.DownResistance);

                // 撃つ枠の並びに合わせ、空の枠は null のままにする。撃つボタンの番号をそのまま添字に使うため。
                Emitters = new ShotEmitter[robot.Build.FireSlotCount];
                for (var i = 0; i < Emitters.Length; i++)
                {
                    var shot = robot.Build.ShotAt(i);
                    Emitters[i] = shot == null ? null : new ShotEmitter(shot, robot.Id);
                }
            }

            public RobotSpec Spec { get; }

            public Robot Robot { get; }

            public Side Side { get; }

            public DownMeter Down { get; }

            public ShotEmitter[] Emitters { get; }

            public void CancelShots()
            {
                foreach (var emitter in Emitters)
                {
                    emitter?.Cancel();
                }
            }

            // 倒れたことを ModeSession に知らせ終えたか。Health は倒れた後に Heal で戻らないので、一度知らせたら戻さない。
            public bool IsReported { get; set; }
        }

        // 2 つの陣営に何機でも入れる。入る陣営は参加の一覧が決めるので、Join の割り当ては使わない。
        private sealed class TeamSides : ITeamLayout
        {
            public static readonly TeamSides Instance = new TeamSides();

            private static readonly Side[] _sides = { Side.Alpha, Side.Bravo };

            public IReadOnlyList<Side> FixedSides => _sides;

            public int? Capacity => null;

            public bool Contains(Side side) => side.IsTeam;

            public Side? Assign(int joinIndex, Func<Side, int> memberCount) => null;
        }
    }
}
