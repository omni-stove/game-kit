using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // 機体 1 体の思考。木は Game の状態を見て「どう動くか」「跳ぶか・空中ダッシュするか」「どれを撃つか」を決め、Think がそれを毎フレームの InputFrame に直す。
    // 木そのもの (どの順にどれを使うか) は behaviors.json に置き、ここには使える条件と行動のキーと既定の木だけを持つ。
    // 動く向きは木の刻みで決めず、決めた動き方から毎フレーム今の位置で出し直す。木は既定で 10 回/秒しか回らず、刻みの間に古い向きへ進んでしまうため。
    public sealed class Brain
    {
        public const string InRange = "inRange";
        public const string Incoming = "incoming";
        public const string InSight = "inSight";

        public const string Approach = "approach";
        public const string Retreat = "retreat";
        public const string Strafe = "strafe";
        public const string Cover = "cover";
        public const string Evade = "evade";
        public const string Fire = "fire";
        public const string Hold = "hold";

        public const string SlotArg = "slot";
        public const string FractionArg = "fraction";
        public const string SecondsArg = "seconds";
        public const string MarginArg = "margin";

        public const string BrawlerId = "brawler";
        public const string SkirmisherId = "skirmisher";
        public const string DefaultTreeId = BrawlerId;

        public const PartSlot DefaultSlot = PartSlot.Gun;
        public const float DefaultRangeFraction = 1f;
        public const float DefaultIncomingSeconds = 0.5f;
        public const float DefaultIncomingMargin = 0.5f;
        public const float DefaultStrafeSeconds = 1.5f;
        public const float DefaultCoverMargin = 0.75f;

        // 陰の位置にこれより近ければ着いたとみなして止まる。止めないと、位置の前後で行き来して震える。
        public const float ArriveDistance = 0.3f;

        private const float _minDirectionLength = 1e-5f;

        private static readonly PartSlot[] _shooters = { PartSlot.Gun, PartSlot.Bomb, PartSlot.Pod };

        private static readonly Dictionary<string, IReadOnlyList<string>> _argsOf = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { InRange, new[] { SlotArg, FractionArg } },
            { Incoming, new[] { SecondsArg, MarginArg } },
            { InSight, Array.Empty<string>() },
            { Approach, Array.Empty<string>() },
            { Retreat, Array.Empty<string>() },
            { Strafe, new[] { SecondsArg } },
            { Cover, new[] { MarginArg } },
            { Evade, Array.Empty<string>() },
            { Fire, new[] { SlotArg } },
            { Hold, Array.Empty<string>() },
        };

        private readonly Game _game;
        private readonly Robot _robot;
        private readonly int _opponentId;
        private readonly bool[] _fire = new bool[_shooters.Length];

        private Steer _steer;
        private Vector3 _steerPoint;
        private Vector3 _steerDirection;
        private int _strafeSide = 1;
        private long _strafeUntilTick = -1;
        private bool _jumpWanted;
        private bool _jumpHeld;
        private bool _dashWanted;
        private bool _dashHeld;
        private Projectile _threat;
        private long _threatTick = -1;

        // 同じ種・同じ試合の進みなら同じ入力を返す。揺らぎ (横へ回る向きと長さ・木の Wait の randomSeconds) は種から引くため。
        public Brain(Game game, int robotId, int seed)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _robot = game.RobotOf(robotId);
            _opponentId = Game.OpponentIdOf(robotId);
            Tree = new BehaviorTree(game.Content.BehaviorOf(game.RobotSpecOf(robotId).Id), Handlers(), seed);
        }

        private enum Steer
        {
            Hold,
            Approach,
            Retreat,
            Strafe,
            Point,
            Direction,
        }

        public static IReadOnlyList<string> ConditionKeys { get; } = new[] { InRange, Incoming, InSight };

        public static IReadOnlyList<string> ActionKeys { get; } = new[] { Approach, Retreat, Strafe, Cover, Evade, Fire, Hold };

        public static IReadOnlyList<BehaviorTreeSpec> DefaultTrees { get; } = Array.AsReadOnly(new[]
        {
            // 間合いを詰めて、近くでボムと銃を当てにいく。
            new BehaviorTreeSpec(BrawlerId, Selector(
                Sequence(Condition(Incoming, Number(SecondsArg, 0.4f)), Action(Evade)),
                Sequence(Condition(InRange, Slot(PartSlot.Pod), Number(FractionArg, 0.8f)), Action(Fire, Slot(PartSlot.Pod))),
                Sequence(Condition(InSight), Condition(InRange, Slot(PartSlot.Bomb)), Action(Fire, Slot(PartSlot.Bomb))),
                Sequence(Condition(InSight), Condition(InRange, Slot(PartSlot.Gun), Number(FractionArg, 0.3f)), Action(Fire, Slot(PartSlot.Gun))),
                Sequence(Condition(InRange, Slot(PartSlot.Gun), Number(FractionArg, 0.12f)), Action(Strafe, Number(SecondsArg, 1.2f))),
                Action(Approach))),

            // ボムの届かない間を保って銃と子機で削り、避けきれない弾は障害物の陰でしのぐ。
            new BehaviorTreeSpec(SkirmisherId, Selector(
                Sequence(Condition(Incoming), Selector(Action(Evade), Action(Cover, Number(MarginArg, DefaultCoverMargin)))),
                Sequence(Condition(InRange, Slot(PartSlot.Pod), Number(FractionArg, 0.8f)), Action(Fire, Slot(PartSlot.Pod))),
                Sequence(Condition(InSight), Condition(InRange, Slot(PartSlot.Gun), Number(FractionArg, 0.3f)), Action(Fire, Slot(PartSlot.Gun))),
                Sequence(Condition(InSight), Condition(InRange, Slot(PartSlot.Bomb)), Action(Fire, Slot(PartSlot.Bomb))),
                Sequence(Condition(InRange, Slot(PartSlot.Bomb), Number(FractionArg, 1.6f)), Action(Retreat)),
                Sequence(Condition(InRange, Slot(PartSlot.Gun), Number(FractionArg, 0.25f)), Action(Strafe, Number(SecondsArg, 1f))),
                Action(Approach))),
        });

        public BehaviorTree Tree { get; }

        public int RobotId => _robot.Id;

        private Robot Opponent => _game.RobotOf(_opponentId);

        public static bool IsCondition(string key) => Contains(ConditionKeys, key);

        public static bool IsAction(string key) => Contains(ActionKeys, key);

        // 木を作る前に、知らないキー・知らない引数・使えない値をまとめて断る。BehaviorTree は動かして初めて引数の型の誤りに気付くので、
        // 調整値を読んだところで既定値に戻せるようにする。
        public static void Check(BehaviorTreeSpec tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            var problems = new List<string>();
            CheckNode(tree.Root, problems);
            if (problems.Count > 0)
            {
                throw new ArgumentException("behavior tree '" + tree.Id + "' cannot drive an arena robot: " + string.Join("; ", problems), nameof(tree));
            }
        }

        // 試合が進んでいない間と倒れた後は何もしない入力を返し、木も回さない。
        public InputFrame Think(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (_game.State != GameModeState.Playing || _robot.Health.IsDead)
            {
                _jumpWanted = false;
                _dashWanted = false;
                _jumpHeld = false;
                _dashHeld = false;
                Array.Clear(_fire, 0, _fire.Length);
                return InputFrame.None;
            }

            Tree.Advance(deltaSeconds);

            // Robot は押した刻みだけで跳ぶので、続けて頼まれても 1 フレーム離してから押し直す。
            var jump = _jumpWanted && !_jumpHeld;
            if (jump)
            {
                _jumpWanted = false;
            }

            _jumpHeld = jump;
            var dash = _dashWanted && !_dashHeld;
            if (dash)
            {
                _dashWanted = false;
            }

            _dashHeld = dash;
            var frame = new InputFrame(StickOf(SteerDirection()), jump, dash, _fire[0], _fire[1], _fire[2]);
            Array.Clear(_fire, 0, _fire.Length);
            return frame;
        }

        private BehaviorHandlers Handlers()
        {
            var handlers = new BehaviorHandlers();
            handlers.AddCondition(InRange, (context, args) =>
            {
                var shot = _robot.Stats.ShotOf(SlotOf(args));
                var reach = ShotReach.Of(shot, _robot.Mover.Center.Y) * args.GetFloat(FractionArg, DefaultRangeFraction);
                return Vector3.Distance(_robot.AimPoint, Opponent.AimPoint) <= reach;
            });
            handlers.AddCondition(Incoming, (context, args) =>
            {
                _threat = FindThreat(args.GetFloat(SecondsArg, DefaultIncomingSeconds), args.GetFloat(MarginArg, DefaultIncomingMargin));
                _threatTick = context.Tick;
                return _threat != null;
            });
            handlers.AddCondition(InSight, (context, args) => HasSight());

            handlers.AddAction(Approach, (context, args) => Go(Steer.Approach));
            handlers.AddAction(Retreat, (context, args) => Go(Steer.Retreat));
            handlers.AddAction(Hold, (context, args) => Go(Steer.Hold));
            handlers.AddAction(Strafe, (context, args) =>
            {
                if (context.Tick >= _strafeUntilTick)
                {
                    _strafeSide = context.Random.NextInt(2) == 0 ? -1 : 1;
                    var seconds = args.GetFloat(SecondsArg, DefaultStrafeSeconds) * (0.5f + context.Random.NextFloat());
                    _strafeUntilTick = context.Tick + Math.Max(1L, (long)Math.Ceiling(seconds * context.TicksPerSecond));
                }

                return Go(Steer.Strafe);
            });
            handlers.AddAction(Cover, (context, args) =>
            {
                if (!TryFindCover(args.GetFloat(MarginArg, DefaultCoverMargin), out var point))
                {
                    return BehaviorStatus.Failure;
                }

                _steerPoint = point;
                return Go(Steer.Point);
            });
            handlers.AddAction(Evade, (context, args) => TryEvade(context));
            handlers.AddAction(Fire, (context, args) =>
            {
                var slot = SlotOf(args);
                // ロックしていない間は機体の向きへ撃つので、相手から外れた向きに弾を使わないよう待つ。
                if (_game.DownOf(_robot.Id).IsDowned || _robot.TargetId != _opponentId || !_game.EmitterOf(_robot.Id, slot).IsReady)
                {
                    return BehaviorStatus.Failure;
                }

                _fire[IndexOf(slot)] = true;
                return BehaviorStatus.Success;
            });
            return handlers;
        }

        private BehaviorStatus Go(Steer steer)
        {
            _steer = steer;
            return BehaviorStatus.Success;
        }

        // 地上では跳び、空中では避ける向きへ空中ダッシュし、使い切っていればもう一度跳ぶ。どれもできなければ失敗にして、木に次の手を選ばせる。
        private BehaviorStatus TryEvade(BehaviorContext context)
        {
            if (_game.DownOf(_robot.Id).IsDowned || _robot.IsInLandingLag)
            {
                return BehaviorStatus.Failure;
            }

            // まだ出していない跳びやダッシュがあれば、出し終わるまで重ねて頼まない。
            if (_jumpWanted || _dashWanted)
            {
                return BehaviorStatus.Success;
            }

            var threat = _threatTick == context.Tick ? _threat : FindThreat(DefaultIncomingSeconds, DefaultIncomingMargin);
            if (_robot.IsGrounded)
            {
                if (_robot.JumpsLeft <= 0)
                {
                    return BehaviorStatus.Failure;
                }

                _jumpWanted = true;
            }
            else if (_robot.AirDashesLeft > 0 && !_robot.IsAirDashing)
            {
                _dashWanted = true;
            }
            else if (_robot.JumpsLeft > 0)
            {
                _jumpWanted = true;
            }
            else
            {
                return BehaviorStatus.Failure;
            }

            _steerDirection = DodgeFrom(threat);
            return Go(Steer.Direction);
        }

        // seconds 秒のうちに機体の当たりへ入りそうな相手の弾のうち、いちばん早く来るもの。無ければ null。
        private Projectile FindThreat(float seconds, float margin)
        {
            var body = _game.CapsuleOf(_robot.Id);
            Projectile found = null;
            var soonest = float.MaxValue;
            foreach (var projectile in _game.Projectiles)
            {
                if (projectile.OwnerId == _robot.Id || !projectile.IsAlive || projectile.IsBurst)
                {
                    continue;
                }

                float arrival;
                var spec = projectile.Spec;
                if (projectile.Kind == ShotKind.Pod)
                {
                    // 子機は曲がって寄ってくるので、今の向きの先ではなく、寄れば弾ける距離までの隔たりで見る。
                    var gap = Math.Max(0f, body.DistanceToSurface(projectile.Position) - spec.BurstRadius);
                    if (gap > (spec.Speed * seconds) + margin)
                    {
                        continue;
                    }

                    arrival = spec.Speed > 0f ? gap / spec.Speed : 0f;
                }
                else
                {
                    var velocity = projectile.Velocity;
                    var speed = velocity.Length();
                    if (!(speed > 0f))
                    {
                        continue;
                    }

                    var end = projectile.Position + (velocity * seconds);
                    if (projectile.Kind == ShotKind.Arc)
                    {
                        end -= new Vector3(0f, 0.5f * spec.Gravity * seconds * seconds, 0f);
                    }

                    var distanceSq = WorldGeometry.ClosestPointsSegmentSegment(projectile.Position, end, body.Bottom, body.Top, out var onPath, out _);
                    var reach = projectile.HitRadius + body.Radius + margin;
                    if (distanceSq > reach * reach)
                    {
                        continue;
                    }

                    arrival = Vector3.Distance(projectile.Position, onPath) / speed;
                }

                if (arrival < soonest)
                {
                    soonest = arrival;
                    found = projectile;
                }
            }

            return found;
        }

        // 弾の進む向きに対して横へ、今いる側へ外れる向き。弾が無ければ横へ回る向き。
        private Vector3 DodgeFrom(Projectile threat)
        {
            if (threat != null)
            {
                var away = Flat(_robot.Position - threat.Position);
                var path = Flat(threat.Velocity);
                if (path != Vector3.Zero)
                {
                    var side = new Vector3(path.Z, 0f, -path.X);
                    return Vector3.Dot(away, side) < 0f ? -side : side;
                }

                if (away != Vector3.Zero)
                {
                    return away;
                }
            }

            return StrafeDirection();
        }

        private bool HasSight()
        {
            var from = _robot.AimPoint;
            var offset = Opponent.AimPoint - from;
            var length = offset.Length();
            if (!(length > _minDirectionLength))
            {
                return true;
            }

            return !_game.World.Raycast(from, offset / length, length, Stage.LayerMask, out _);
        }

        // 相手から見て障害物の向こう側で、機体が収まるいちばん近い位置。狙う点より低い障害物は弾を止めないので使わない。
        private bool TryFindCover(float margin, out Vector3 point)
        {
            point = default;
            var stage = _game.Stage;
            var radius = _game.Content.Spec.RobotRadius;
            var aimHeight = _robot.Mover.Center.Y;
            var opponent = Opponent.Position;
            var here = new Vector3(_robot.Position.X, 0f, _robot.Position.Z);
            var nearest = float.MaxValue;
            foreach (var obstacle in stage.Obstacles)
            {
                if (obstacle.Max.Y < aimHeight)
                {
                    continue;
                }

                var away = Flat(obstacle.Center - opponent);
                if (away == Vector3.Zero)
                {
                    continue;
                }

                var half = obstacle.HalfExtents;
                var depth = (Math.Abs(away.X) * half.X) + (Math.Abs(away.Z) * half.Z);
                var spot = new Vector3(obstacle.Center.X, 0f, obstacle.Center.Z) + (away * (depth + radius + margin));
                if (!Fits(stage, spot, radius))
                {
                    continue;
                }

                var distanceSq = Vector3.DistanceSquared(here, spot);
                if (distanceSq < nearest)
                {
                    nearest = distanceSq;
                    point = spot;
                }
            }

            return nearest < float.MaxValue;
        }

        private bool Fits(Stage stage, Vector3 spot, float radius)
        {
            if (Math.Abs(spot.X) + radius > stage.Spec.Width * 0.5f || Math.Abs(spot.Z) + radius > stage.Spec.Depth * 0.5f)
            {
                return false;
            }

            var height = _game.Content.Spec.RobotHeight;
            foreach (var obstacle in stage.Obstacles)
            {
                var low = obstacle.Min;
                var high = obstacle.Max;
                if (low.Y < height && spot.X + radius > low.X && spot.X - radius < high.X && spot.Z + radius > low.Z && spot.Z - radius < high.Z)
                {
                    return false;
                }
            }

            return true;
        }

        private Vector3 SteerDirection()
        {
            switch (_steer)
            {
                case Steer.Approach:
                    return Flat(Opponent.Position - _robot.Position);
                case Steer.Retreat:
                    return Flat(_robot.Position - Opponent.Position);
                case Steer.Strafe:
                    return StrafeDirection();
                case Steer.Point:
                    var offset = _steerPoint - _robot.Position;
                    offset.Y = 0f;
                    return offset.LengthSquared() <= ArriveDistance * ArriveDistance ? Vector3.Zero : Flat(offset);
                case Steer.Direction:
                    return _steerDirection;
                default:
                    return Vector3.Zero;
            }
        }

        private Vector3 StrafeDirection()
        {
            var toward = Flat(Opponent.Position - _robot.Position);
            return new Vector3(toward.Z, 0f, -toward.X) * _strafeSide;
        }

        // Robot はスティックの上を機体の向き、右を機体の右として世界の向きに直すので、その逆に直す。
        private Vector2 StickOf(Vector3 world)
        {
            var facing = _robot.Facing;
            var right = new Vector3(facing.Z, 0f, -facing.X);
            return new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, facing));
        }

        private static Vector3 Flat(Vector3 direction)
        {
            var length = MathF.Sqrt((direction.X * direction.X) + (direction.Z * direction.Z));
            if (!(length > _minDirectionLength) || float.IsInfinity(length))
            {
                return Vector3.Zero;
            }

            return new Vector3(direction.X / length, 0f, direction.Z / length);
        }

        private static PartSlot SlotOf(BehaviorArgs args)
        {
            return args.Has(SlotArg) ? PartSlots.FromName(args.GetText(SlotArg, null)) : DefaultSlot;
        }

        private static int IndexOf(PartSlot slot)
        {
            return Array.IndexOf(_shooters, slot);
        }

        private static void CheckNode(BehaviorNodeSpec node, List<string> problems)
        {
            if (node.Kind == BehaviorNodeKind.Condition && !IsCondition(node.Key))
            {
                problems.Add("unknown condition '" + node.Key + "' (known: " + string.Join(", ", ConditionKeys) + ")");
            }
            else if (node.Kind == BehaviorNodeKind.Action && !IsAction(node.Key))
            {
                problems.Add("unknown action '" + node.Key + "' (known: " + string.Join(", ", ActionKeys) + ")");
            }
            else if (node.Kind == BehaviorNodeKind.Condition || node.Kind == BehaviorNodeKind.Action)
            {
                CheckArgs(node.Key, node.Args, problems);
            }

            foreach (var child in node.Children)
            {
                CheckNode(child, problems);
            }
        }

        private static void CheckArgs(string key, BehaviorArgs args, List<string> problems)
        {
            var known = _argsOf[key];
            foreach (var name in args.Keys)
            {
                if (!Contains(known, name))
                {
                    problems.Add("'" + key + "' has no arg '" + name + "'" + (known.Count == 0 ? string.Empty : " (known: " + string.Join(", ", known) + ")"));
                    continue;
                }

                if (!args.TryGet(name, out var value))
                {
                    continue;
                }

                if (string.Equals(name, SlotArg, StringComparison.Ordinal))
                {
                    if (value.Kind != BlackboardValueKind.Text || !IsShooterName(value.AsText()))
                    {
                        problems.Add("'" + key + "' arg '" + name + "' must be one of gun, bomb, pod, but is " + value);
                    }

                    continue;
                }

                if (value.Kind != BlackboardValueKind.Int && value.Kind != BlackboardValueKind.Float)
                {
                    problems.Add("'" + key + "' arg '" + name + "' must be a number, but is " + value);
                    continue;
                }

                var number = value.AsFloat();
                var margin = string.Equals(name, MarginArg, StringComparison.Ordinal);
                var valid = (margin ? number >= 0f : number > 0f) && !float.IsInfinity(number);
                if (!valid)
                {
                    problems.Add("'" + key + "' arg '" + name + "' must be " + (margin ? "0 or more" : "positive") + ", but is " + value);
                }
            }
        }

        private static bool IsShooterName(string name)
        {
            foreach (var slot in _shooters)
            {
                if (string.Equals(PartSlots.NameOf(slot), name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(IReadOnlyList<string> keys, string key)
        {
            foreach (var known in keys)
            {
                if (string.Equals(known, key, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static KeyValuePair<string, BlackboardValue> Number(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        private static KeyValuePair<string, BlackboardValue> Slot(PartSlot slot)
        {
            return new KeyValuePair<string, BlackboardValue>(SlotArg, BlackboardValue.FromText(PartSlots.NameOf(slot)));
        }

        private static BehaviorNodeSpec Condition(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Condition(key, new BehaviorArgs(args));
        }

        private static BehaviorNodeSpec Action(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Action(key, new BehaviorArgs(args));
        }

        private static BehaviorNodeSpec Sequence(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Sequence(children);
        }

        private static BehaviorNodeSpec Selector(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Selector(children);
        }
    }
}
