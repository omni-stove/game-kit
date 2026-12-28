using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 外の using System と並べると Action が System.Action と取り違えられるので、名前空間の内側で読む。
    using static GameKit.Core.BehaviorNodes;

    // 木そのもの (どの順にどれを使うか) はデータに置き、ここには使える条件と行動のキーと既定の木だけを持つ。
    // 動く向きは木の刻みで決めず、決めた動き方から毎 Think 今の位置で出し直す。木は既定で 10 回/秒しか回らず、刻みの間に古い向きへ進んでしまうため。
    public sealed class LockOnBrain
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
        public const string ArriveArg = "arrive";

        public const string BrawlerId = "brawler";
        public const string SkirmisherId = "skirmisher";
        public const string DefaultTreeId = BrawlerId;

        public const string GunSlotId = "gun";
        public const string BombSlotId = "bomb";
        public const string PodSlotId = "pod";

        public const string Subject = "a lock-on fighter";

        public const float DefaultRangeFraction = 1f;
        public const float DefaultIncomingSeconds = 0.5f;
        public const float DefaultIncomingMargin = 0.5f;
        public const float DefaultStrafeSeconds = 1.5f;
        public const float DefaultCoverMargin = 0.75f;

        // 陰の位置にこれより近ければ着いたとみなして止まる。止めないと、位置の前後で行き来して震える。
        public const float DefaultArriveDistance = 0.3f;

        private const float _minDirectionLength = 1e-5f;

        private readonly ILockOnView _view;
        private readonly string _defaultSlotId;

        private Steer _steer;
        private Vector3 _steerPoint;
        private float _arriveDistance = DefaultArriveDistance;
        private Vector3 _steerDirection;
        private int _strafeSide = 1;
        private long _strafeUntilTick = -1;
        private bool _jumpWanted;
        private bool _jumpHeld;
        private bool _dashWanted;
        private bool _dashHeld;
        private string _fireSlotId;
        private Projectile _threat;
        private long _threatTick = -1;

        // 同じ種・同じ見え方の進みなら同じ意図を返す。揺らぎ (横へ回る向きと長さ・木の Wait の randomSeconds) は種から引くため。
        // weaponSlotIds を受けるのは、どの枠が撃てるかを装備の枠のデータで決め、ここに固定しないため。先頭が slot を書かない節の枠になる。
        public LockOnBrain(ILockOnView view, BehaviorTreeSpec tree, int seed, IReadOnlyList<string> weaponSlotIds = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            Vocabulary = weaponSlotIds == null ? DefaultVocabulary : VocabularyOf(weaponSlotIds);
            Vocabulary.Check(tree);
            _defaultSlotId = (weaponSlotIds ?? DefaultWeaponSlotIds)[0];
            Tree = new BehaviorTree(tree, Handlers(), seed);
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

        public static IReadOnlyList<string> DefaultWeaponSlotIds { get; } = Array.AsReadOnly(new[] { GunSlotId, BombSlotId, PodSlotId });

        public static BehaviorVocabulary DefaultVocabulary { get; } = VocabularyOf(DefaultWeaponSlotIds);

        public static IReadOnlyList<BehaviorTreeSpec> DefaultTrees { get; } = Array.AsReadOnly(new[]
        {
            // 間合いを詰めて、近くでボムと銃を当てにいく。
            new BehaviorTreeSpec(BrawlerId, Selector(
                Sequence(Condition(Incoming, Arg(SecondsArg, 0.4f)), Action(Evade)),
                Sequence(Condition(InRange, Arg(SlotArg, PodSlotId), Arg(FractionArg, 0.8f)), Action(Fire, Arg(SlotArg, PodSlotId))),
                Sequence(Condition(InSight), Condition(InRange, Arg(SlotArg, BombSlotId)), Action(Fire, Arg(SlotArg, BombSlotId))),
                Sequence(Condition(InSight), Condition(InRange, Arg(SlotArg, GunSlotId), Arg(FractionArg, 0.3f)), Action(Fire, Arg(SlotArg, GunSlotId))),
                Sequence(Condition(InRange, Arg(SlotArg, GunSlotId), Arg(FractionArg, 0.12f)), Action(Strafe, Arg(SecondsArg, 1.2f))),
                Action(Approach))),

            // ボムの届かない間を保って銃と子機で削り、避けきれない弾は障害物の陰でしのぐ。
            new BehaviorTreeSpec(SkirmisherId, Selector(
                Sequence(Condition(Incoming), Selector(Action(Evade), Action(Cover, Arg(MarginArg, DefaultCoverMargin)))),
                Sequence(Condition(InRange, Arg(SlotArg, PodSlotId), Arg(FractionArg, 0.8f)), Action(Fire, Arg(SlotArg, PodSlotId))),
                Sequence(Condition(InSight), Condition(InRange, Arg(SlotArg, GunSlotId), Arg(FractionArg, 0.3f)), Action(Fire, Arg(SlotArg, GunSlotId))),
                Sequence(Condition(InSight), Condition(InRange, Arg(SlotArg, BombSlotId)), Action(Fire, Arg(SlotArg, BombSlotId))),
                Sequence(Condition(InRange, Arg(SlotArg, BombSlotId), Arg(FractionArg, 1.6f)), Action(Retreat)),
                Sequence(Condition(InRange, Arg(SlotArg, GunSlotId), Arg(FractionArg, 0.25f)), Action(Strafe, Arg(SecondsArg, 1f))),
                Action(Approach))),
        });

        public BehaviorVocabulary Vocabulary { get; }

        public BehaviorTree Tree { get; }

        public static BehaviorVocabulary VocabularyOf(IReadOnlyList<string> weaponSlotIds)
        {
            if (weaponSlotIds == null)
            {
                throw new ArgumentNullException(nameof(weaponSlotIds));
            }

            foreach (var id in weaponSlotIds)
            {
                if (id == null || id.Trim().Length == 0)
                {
                    throw new ArgumentException("weaponSlotIds must not list a null or blank id", nameof(weaponSlotIds));
                }
            }

            var slot = BehaviorArgRule.OneOf(SlotArg, weaponSlotIds);
            return new BehaviorVocabulary(
                Subject,
                new[]
                {
                    new BehaviorKeySpec(InRange, slot, BehaviorArgRule.Positive(FractionArg)),
                    new BehaviorKeySpec(Incoming, BehaviorArgRule.Positive(SecondsArg), BehaviorArgRule.AtLeastZero(MarginArg)),
                    new BehaviorKeySpec(InSight),
                },
                new[]
                {
                    new BehaviorKeySpec(Approach),
                    new BehaviorKeySpec(Retreat),
                    new BehaviorKeySpec(Strafe, BehaviorArgRule.Positive(SecondsArg)),
                    new BehaviorKeySpec(Cover, BehaviorArgRule.AtLeastZero(MarginArg), BehaviorArgRule.Positive(ArriveArg)),
                    new BehaviorKeySpec(Evade),
                    new BehaviorKeySpec(Fire, slot),
                    new BehaviorKeySpec(Hold),
                });
        }

        // 狙う敵。ロックしている敵が並んでいればそれを、いなければいちばん近い敵を選ぶ。撃つ弾はロックした敵へ向かうので、間合いもその敵で測るため。
        public bool TryGetFocus(out LockOnFoe focus)
        {
            focus = default;
            var self = _view.Self;
            var foes = _view.Foes;
            if (foes == null || foes.Count == 0)
            {
                return false;
            }

            var nearest = float.MaxValue;
            var found = false;
            foreach (var foe in foes)
            {
                if (self.TargetId.HasValue && foe.Id == self.TargetId.Value)
                {
                    focus = foe;
                    return true;
                }

                var distanceSq = Vector3.DistanceSquared(self.AimPoint, foe.AimPoint);
                if (distanceSq < nearest)
                {
                    nearest = distanceSq;
                    focus = foe;
                    found = true;
                }
            }

            return found;
        }

        // 試合の外にいる間は何もしない意図を返し、木も回さない。
        public LockOnIntent Think(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (!_view.IsInPlay)
            {
                _jumpWanted = false;
                _dashWanted = false;
                _jumpHeld = false;
                _dashHeld = false;
                _fireSlotId = null;
                return LockOnIntent.None;
            }

            Tree.Advance(deltaSeconds);

            // 押した刻みだけで跳ぶ・ダッシュする機体にも続けて頼めるよう、出した次の Think は 1 度離す。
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
            var intent = new LockOnIntent(SteerDirection(), jump, dash, _fireSlotId);
            _fireSlotId = null;
            return intent;
        }

        private BehaviorHandlers Handlers()
        {
            var handlers = new BehaviorHandlers();
            handlers.AddCondition(InRange, (context, args) =>
            {
                if (!TryGetFocus(out var focus) || !_view.TryGetWeapon(SlotOf(args), out var weapon))
                {
                    return false;
                }

                var self = _view.Self;
                var reach = ShotReach.Of(weapon.Shot, Math.Max(0f, self.AimPoint.Y - _view.FloorY)) * args.GetFloat(FractionArg, DefaultRangeFraction);
                return Vector3.Distance(self.AimPoint, focus.AimPoint) <= reach;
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
                _arriveDistance = args.GetFloat(ArriveArg, DefaultArriveDistance);
                return Go(Steer.Point);
            });
            handlers.AddAction(Evade, (context, args) => TryEvade(context));
            handlers.AddAction(Fire, (context, args) =>
            {
                var slotId = SlotOf(args);
                var self = _view.Self;

                // ロックしていない間は機体の向きへ撃つので、敵から外れた向きに弾を使わないよう待つ。
                if (self.IsDowned
                    || !TryGetFocus(out var focus)
                    || !self.TargetId.HasValue
                    || self.TargetId.Value != focus.Id
                    || !_view.TryGetWeapon(slotId, out var weapon)
                    || !weapon.IsReady)
                {
                    return BehaviorStatus.Failure;
                }

                // 1 度の Think の間に木が何度か回っても、先に決めた枠を後の枠で上書きしない。
                if (_fireSlotId == null)
                {
                    _fireSlotId = slotId;
                }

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
            var self = _view.Self;
            if (self.IsDowned || self.IsInLandingLag)
            {
                return BehaviorStatus.Failure;
            }

            // まだ出していない跳びやダッシュがあれば、出し終わるまで重ねて頼まない。
            if (_jumpWanted || _dashWanted)
            {
                return BehaviorStatus.Success;
            }

            var threat = _threatTick == context.Tick ? _threat : FindThreat(DefaultIncomingSeconds, DefaultIncomingMargin);
            if (self.IsGrounded)
            {
                if (self.JumpsLeft <= 0)
                {
                    return BehaviorStatus.Failure;
                }

                _jumpWanted = true;
            }
            else if (self.AirDashesLeft > 0 && !self.IsAirDashing)
            {
                _dashWanted = true;
            }
            else if (self.JumpsLeft > 0)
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

        // seconds 秒のうちに自機の当たりへ入りそうな弾のうち、いちばん早く来るもの。無ければ null。
        private Projectile FindThreat(float seconds, float margin)
        {
            var self = _view.Self;
            var body = self.Body;
            var projectiles = _view.Projectiles;
            if (projectiles == null)
            {
                return null;
            }

            Projectile found = null;
            var soonest = float.MaxValue;
            foreach (var projectile in projectiles)
            {
                if (projectile == null || projectile.OwnerId == self.Id || !projectile.IsAlive || projectile.IsBurst)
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
                var away = Heading(_view.Self.Position - threat.Position);
                var path = Heading(threat.Velocity);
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
            if (!TryGetFocus(out var focus))
            {
                return false;
            }

            var from = _view.Self.AimPoint;
            var offset = focus.AimPoint - from;
            var length = offset.Length();
            if (!(length > _minDirectionLength))
            {
                return true;
            }

            return !_view.Raycast(from, offset / length, length);
        }

        // 敵から見て障害物の向こう側で、自機が収まるいちばん近い位置。狙う点より低い障害物は弾を止めないので使わない。
        private bool TryFindCover(float margin, out Vector3 point)
        {
            point = default;
            var obstacles = _view.Obstacles;
            if (obstacles == null || !TryGetFocus(out var focus))
            {
                return false;
            }

            var self = _view.Self;
            var radius = self.Body.Radius;
            var aimHeight = self.MuzzleHeight;
            var nearest = float.MaxValue;
            foreach (var obstacle in obstacles)
            {
                if (obstacle.Size.Y < aimHeight)
                {
                    continue;
                }

                var away = Heading(obstacle.Center - focus.AimPoint);
                if (away == Vector3.Zero)
                {
                    continue;
                }

                var half = obstacle.HalfExtents;
                var depth = (Math.Abs(away.X) * half.X) + (Math.Abs(away.Z) * half.Z);
                var flat = obstacle.Center + (away * (depth + radius + margin));

                // 足元を障害物の底に置くのは、障害物が立つ床の高さで陰に立つため。
                var spot = new Vector3(flat.X, obstacle.Min.Y, flat.Z);
                if (!_view.CanStand(spot))
                {
                    continue;
                }

                var distance = WorldGeometry.HorizontalDistance(self.Position, spot);
                if (distance < nearest)
                {
                    nearest = distance;
                    point = spot;
                }
            }

            return nearest < float.MaxValue;
        }

        private Vector3 SteerDirection()
        {
            switch (_steer)
            {
                case Steer.Approach:
                    return TryGetFocus(out var approach) ? Heading(approach.AimPoint - _view.Self.Position) : Vector3.Zero;
                case Steer.Retreat:
                    return TryGetFocus(out var retreat) ? Heading(_view.Self.Position - retreat.AimPoint) : Vector3.Zero;
                case Steer.Strafe:
                    return StrafeDirection();
                case Steer.Point:
                    var offset = _steerPoint - _view.Self.Position;
                    offset.Y = 0f;
                    return offset.LengthSquared() <= _arriveDistance * _arriveDistance ? Vector3.Zero : Heading(offset);
                case Steer.Direction:
                    return _steerDirection;
                default:
                    return Vector3.Zero;
            }
        }

        private Vector3 StrafeDirection()
        {
            if (!TryGetFocus(out var focus))
            {
                return Vector3.Zero;
            }

            var toward = Heading(focus.AimPoint - _view.Self.Position);
            return new Vector3(toward.Z, 0f, -toward.X) * _strafeSide;
        }

        // 向きを決められない (重なっている・有限でない) ときに false でなく 0 を返すのは、呼ぶ側がそのまま止まる向きとして使えるようにするため。
        private static Vector3 Heading(Vector3 offset)
        {
            return WorldGeometry.TryHorizontalDirection(offset, out var direction) ? direction : Vector3.Zero;
        }

        private string SlotOf(BehaviorArgs args)
        {
            return args.GetText(SlotArg, _defaultSlotId);
        }
    }
}
