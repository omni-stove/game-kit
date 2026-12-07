using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // 1 対 1 の試合。進行を Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器も物理も無しに進めるため。
    // 乱れの元を持たず、決まった順で進めるので、同じ内容・同じ入力・同じ刻みなら同じ結果になる。
    public sealed class Game
    {
        public const int FirstId = 0;
        public const int SecondId = 1;

        // CapsuleMover は床の少し上から下へ動かしたときに床を見つけるので、出る位置を床からわずかに浮かせる。
        public const float SpawnLift = 0.05f;

        private static readonly PartSlot[] _shooters = { PartSlot.Gun, PartSlot.Bomb, PartSlot.Pod };
        private static readonly Predicate<Projectile> _gone = p => !p.IsAlive;

        private readonly BvhWorldCollision _world;
        private readonly ModeSession _session;
        private readonly Fighter[] _fighters;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly LockOnCandidate[] _candidates = new LockOnCandidate[2];

        public Game(Content content, string firstRobotId, string secondRobotId, string stageId)
            : this(content, firstRobotId, secondRobotId, stageId, null)
        {
        }

        // firstStats は 1 機目を robots.json の組でなく持ち主が組んだパーツで出すときの能力。null なら robots.json の組の能力。
        // 機体の id は見た目と名前を引くために残す。
        public Game(Content content, string firstRobotId, string secondRobotId, string stageId, RobotStats firstStats)
            : this(content, firstRobotId, secondRobotId, stageId, firstStats, null)
        {
        }

        // secondStats も同じく、2 機目を対戦の相手が組んだパーツで出すときの能力。null なら robots.json の組の能力。
        public Game(Content content, string firstRobotId, string secondRobotId, string stageId, RobotStats firstStats, RobotStats secondStats)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Stage = new Stage(content.FindStage(stageId));
            _world = new BvhWorldCollision(Stage.Map);

            var firstSpawn = Stage.SpawnOf(0, SpawnLift);
            var secondSpawn = Stage.SpawnOf(1, SpawnLift);
            _fighters = new[]
            {
                new Fighter(content.Robots.Find(firstRobotId), new Robot(
                    FirstId, firstStats ?? content.StatsOf(firstRobotId), content.Spec, _world, firstSpawn, secondSpawn - firstSpawn), content.Spec),
                new Fighter(content.Robots.Find(secondRobotId), new Robot(
                    SecondId, secondStats ?? content.StatsOf(secondRobotId), content.Spec, _world, secondSpawn, firstSpawn - secondSpawn), content.Spec),
            };
            Robots = new ReadOnlyCollection<Robot>(new[] { First, Second });
            Projectiles = _projectiles.AsReadOnly();

            var layout = DuelLayout.Default;
            _session = new ModeSession(
                layout,
                content.Spec.TimeLimitSeconds,
                Array.Empty<IScoreRule>(),
                null,
                new IWinCondition[] { new DuelWin(layout.First, First.Health, layout.Second, Second.Health) });
            _session.AddPlayer(FirstId, layout.First);
            _session.AddPlayer(SecondId, layout.Second);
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

        public Robot First => _fighters[0].Robot;

        public Robot Second => _fighters[1].Robot;

        public IReadOnlyList<Robot> Robots { get; }

        // 飛んでいる弾。消えた弾は Step の終わりに除く。
        public IReadOnlyList<Projectile> Projectiles { get; }

        public GameModeState State => _session.State;

        public Side? Winner => _session.Winner;

        public float RemainingSeconds => _session.RemainingSeconds;

        public double ElapsedSeconds => _session.ElapsedSeconds;

        public static Side SideOf(int robotId)
        {
            return robotId == FirstId ? DuelLayout.Default.First
                : robotId == SecondId ? DuelLayout.Default.Second
                : throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
        }

        public static int OpponentIdOf(int robotId)
        {
            return robotId == FirstId ? SecondId
                : robotId == SecondId ? FirstId
                : throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
        }

        public Robot RobotOf(int robotId) => FighterOf(robotId).Robot;

        public RobotSpec RobotSpecOf(int robotId) => FighterOf(robotId).Spec;

        public DownMeter DownOf(int robotId) => FighterOf(robotId).Down;

        public ShotEmitter EmitterOf(int robotId, PartSlot slot)
        {
            var fighter = FighterOf(robotId);
            for (var i = 0; i < _shooters.Length; i++)
            {
                if (_shooters[i] == slot)
                {
                    return fighter.Emitters[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(slot), slot, "only gun, bomb and pod shoot");
        }

        public BodyCapsule CapsuleOf(int robotId) => Capsule(FighterOf(robotId).Robot);

        public void Start()
        {
            _session.Start();
        }

        public void Step(InputFrame first, InputFrame second, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (State != GameModeState.Playing)
            {
                return;
            }

            // 動く前の位置を両機に見せる。先に動いた機体の新しい位置を後の機体だけが見ると、1 機目と 2 機目で狙いが変わるため。
            _candidates[0] = First.AsCandidate();
            _candidates[1] = Second.AsCandidate();
            Move(_fighters[0], first, deltaSeconds);
            Move(_fighters[1], second, deltaSeconds);

            Fire(_fighters[0], first, deltaSeconds);
            Fire(_fighters[1], second, deltaSeconds);

            for (var i = 0; i < _projectiles.Count; i++)
            {
                Fly(_projectiles[i], deltaSeconds);
            }

            _projectiles.RemoveAll(_gone);
            _session.Tick(deltaSeconds);
        }

        private void Move(Fighter fighter, InputFrame input, float deltaSeconds)
        {
            fighter.Robot.Step(fighter.Down.IsDowned ? InputFrame.None : input, deltaSeconds, _candidates);
            fighter.Down.Tick(deltaSeconds);
        }

        private void Fire(Fighter fighter, InputFrame input, float deltaSeconds)
        {
            var robot = fighter.Robot;
            var canShoot = !fighter.Down.IsDowned && !robot.Health.IsDead;
            var muzzle = robot.AimPoint;
            var aim = AimOf(robot);
            for (var i = 0; i < _shooters.Length; i++)
            {
                fighter.Emitters[i].Tick(deltaSeconds, canShoot && input.Fires(_shooters[i]), muzzle, aim, _projectiles);
            }
        }

        // ロックしていれば相手の中心へ、していなければ機体の向きへ撃つ。
        private Vector3 AimOf(Robot robot)
        {
            var target = robot.TargetId;
            if (target.HasValue)
            {
                var toward = OpponentOf(robot.Id).Robot.AimPoint - robot.AimPoint;
                if (toward.LengthSquared() > 0f && WorldGeometry.IsFinite(toward))
                {
                    return toward;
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

            var owner = FighterOf(projectile.OwnerId).Robot;
            var opponent = OpponentOf(projectile.OwnerId);
            var body = Capsule(opponent.Robot);
            projectile.Advance(deltaSeconds, owner.TargetId == opponent.Robot.Id ? body : (BodyCapsule?)null);

            var blocked = TryBlock(projectile, out var wallDistance);
            var landed = false;
            if (projectile.TryHit(body, out var hit))
            {
                // 同じ刻みで壁にも当たるなら、壁より手前で当たったときだけ機体に入れる。
                if (!blocked || Vector3.Distance(projectile.PreviousPosition, hit.Point) <= wallDistance)
                {
                    Land(opponent, hit);
                    landed = true;
                }
            }

            if (blocked && !landed)
            {
                projectile.Expire();
                ShotBlocked?.Invoke(projectile);
            }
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

        private void Land(Fighter target, ShotHit hit)
        {
            var down = target.Down.Hit(hit.DownPower);
            if (down != DownHit.Missed)
            {
                var wasAlive = !target.Robot.Health.IsDead;
                target.Robot.Health.TakeDamage(hit.Damage);
                if (down == DownHit.KnockedDown)
                {
                    // 転んだ機体は撃てないので、まだ出していない弾を起き上がった後に出さない。
                    foreach (var emitter in target.Emitters)
                    {
                        emitter.Cancel();
                    }
                }

                if (wasAlive && target.Robot.Health.IsDead)
                {
                    _session.ReportKill(hit.OwnerId, hit.TargetId);
                }
            }

            ShotLanded?.Invoke(hit, down);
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

        private Fighter FighterOf(int robotId)
        {
            if (robotId == FirstId)
            {
                return _fighters[0];
            }

            if (robotId == SecondId)
            {
                return _fighters[1];
            }

            throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
        }

        private Fighter OpponentOf(int robotId)
        {
            return robotId == FirstId ? _fighters[1] : _fighters[0];
        }

        private sealed class Fighter
        {
            public Fighter(RobotSpec spec, Robot robot, Spec tuning)
            {
                Spec = spec;
                Robot = robot;
                Down = new DownMeter(tuning.Down, robot.Stats.DownResistance);
                Emitters = new ShotEmitter[_shooters.Length];
                for (var i = 0; i < _shooters.Length; i++)
                {
                    Emitters[i] = new ShotEmitter(robot.Stats.ShotOf(_shooters[i]), robot.Id);
                }
            }

            public RobotSpec Spec { get; }

            public Robot Robot { get; }

            public DownMeter Down { get; }

            public ShotEmitter[] Emitters { get; }
        }
    }
}
