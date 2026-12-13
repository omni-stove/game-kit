using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.World;

namespace Rts.Core
{
    // 移動・攻撃・攻撃しながらの移動・その場を守る・巡回・止まるの命令と、命令の無いユニットや武器を持つ建物が近くの見える敵を撃つ仕組みを試合に足す。
    // Register で命令の種類を登録し、Battle 自身を MatchSetup の systems に入れて使う。
    // 流れ場・霧・撃つ間隔を試合の状態として持つので、1 つの Battle は 1 つの試合にだけ使う。
    public sealed class Battle : IMatchSystem
    {
        // UnitSpec が体の半径を半マスまでに抑えるので、近さの格子を引く半径にこれを足せば、縁が届く相手を漏らさない。
        private const float _maxBodyRadius = 0.5f;

        private const float _sampleStep = 0.25f;

        // 斜めより先に上下左右のマスから押し出す。角のマスから先に押すと、壁に沿って滑らずに引っかかるため。
        private static readonly int[] _aroundX = { 0, 0, -1, 1, -1, 1, -1, 1 };
        private static readonly int[] _aroundY = { -1, 1, 0, 0, -1, -1, 1, 1 };

        private readonly ConditionalWeakTable<Order, MovePlan> _plans = new ConditionalWeakTable<Order, MovePlan>();
        private readonly Dictionary<int, Fighter> _fighters = new Dictionary<int, Fighter>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<TargetCandidate> _candidates = new List<TargetCandidate>();
        private readonly List<int> _gone = new List<int>();

        private Game _game;
        private CrowdGrid _crowd;
        private FlowFieldCache _flows;
        private ProximityGrid _proximity;
        private CrowdSeparation _separation;
        private VisionGrid _vision;

        // 一巡の間の見る側の番号表。巡の始めに生きているユニット、建物の順で並べ、巡の途中は並びを動かさず、死んだものは見る時に飛ばす。
        private readonly List<object> _eyes = new List<object>();
        private ProximityHit[] _hits;
        private bool[] _covered;
        // 最も速いユニットが 1 刻みに動ける距離。刻みの頭に作った近さの格子から、その後に動いた相手も拾えるよう、引く半径に足す。
        private float _queryMargin;
        private int _syncedTick = -1;
        private int _stuckTicks;
        private int _giveUpTicks;

        public Battle(MovementSpec movement = null, CombatSpec combat = null, TargetPickers pickers = null)
        {
            Movement = movement ?? MovementSpec.Default;
            Combat = combat ?? CombatSpec.Default;
            Pickers = pickers ?? TargetPickers.Standard();
            CheckTargeting(Combat.Units, nameof(combat));
            CheckTargeting(Combat.Buildings, nameof(combat));
        }

        public MovementSpec Movement { get; }

        public CombatSpec Combat { get; }

        public TargetPickers Pickers { get; }

        // 撃った弾。Game.Advance が 1 度に何刻みも進めても読み落とさないよう溜め、読み終えた呼ぶ側が ClearShots で消す。
        public IReadOnlyList<Shot> Shots => _shots;

        public void ClearShots()
        {
            _shots.Clear();
        }

        public OrderKinds Register(OrderKinds kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            return kinds
                .Register(new MoveKind(this))
                .Register(new AttackKind(this))
                .Register(new AttackMoveKind(this))
                .Register(new HoldKind(this))
                .Register(new PatrolKind(this))
                .Register(new StopKind());
        }

        public void Advance(Game game)
        {
            Sync(game);

            // 命令の無いユニットは動かずに射程の内の敵だけを撃つ。勝手に追いかけて、置いた場所から離れないようにするため。
            var units = game.Units;
            for (var i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!unit.Alive || unit.CurrentOrder != null)
                {
                    continue;
                }

                var weapon = WeaponOf(unit);
                if (weapon == null)
                {
                    continue;
                }

                var target = Acquire(unit.Id, unit.FactionId, unit.Position, unit.Spec.Radius, weapon, weapon.Range);
                if (target.Exists)
                {
                    Fire(unit.Id, weapon, target);
                }
            }

            var buildings = game.Buildings;
            for (var i = 0; i < buildings.Count; i++)
            {
                var building = buildings[i];
                var weapon = building.Alive ? Combat.ForBuilding(building.TypeId).Weapon : null;
                if (weapon == null)
                {
                    continue;
                }

                var radius = BodyRadius(building);
                var target = Acquire(building.Id, building.FactionId, building.Center, radius, weapon, weapon.Range);
                if (target.Exists)
                {
                    Fire(building.Id, weapon, target);
                }
            }
        }

        // その刻みの位置で、通れるマス・近さの格子・陣営ごとの霧を作り直す。同じ刻みに何度呼んでも 1 度だけ作る。
        // 命令の種類と Advance が刻みごとに呼ぶ。刻みを 1 つも進めていない試合の霧を読むときだけ、呼ぶ側が先に呼ぶ。
        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (_game == null)
            {
                Bind(game);
            }
            else if (!ReferenceEquals(_game, game))
            {
                throw new InvalidOperationException("this battle already serves another match; make a new Battle for each match");
            }

            if (_syncedTick == game.Tick)
            {
                return;
            }

            _syncedTick = game.Tick;
            SyncPassable();
            _flows.BeginUpdate();
            SyncNeighbors();
            SyncSight();
            ForgetGone();
        }

        public CrowdVisibility VisibilityAt(string factionId, Cell cell)
        {
            var faction = FactionIndex(factionId);
            return _crowd.Contains(cell.X, cell.Y) ? _vision.VisibilityAt(faction, cell.X, cell.Y) : CrowdVisibility.Unseen;
        }

        // 陣営がいまユニットか建物を見ているか。自分の陣営のものは見えている。
        public bool CanSee(string factionId, int entityId)
        {
            var faction = FactionIndex(factionId);
            return TryFindBody(entityId, out var body) && SeenBy(faction, factionId, body);
        }

        // ユニットか建物を最後に撃った者の Id。撃たれていなければ 0。
        public int LastAttackerOf(int entityId)
        {
            return _fighters.TryGetValue(entityId, out var fighter) ? fighter.LastAttackerId : 0;
        }

        internal WeaponSpec WeaponOf(Unit unit)
        {
            return Combat.ForUnit(unit.TypeId).Weapon;
        }

        // 攻撃しながら動くときに相手を探す距離。見える範囲より遠くは見えないが、視界より射程が長い武器は射程まで探す。
        internal float ReachOf(Unit unit, WeaponSpec weapon)
        {
            return Math.Max(weapon.Range, Combat.ForUnit(unit.TypeId).Sight);
        }

        internal bool AcceptsPoint(Game game, Order order)
        {
            var target = order.Target;
            if (target.Kind != OrderTargetKind.Point
                || !WorldGeometry.IsFinite(target.Point.X)
                || !WorldGeometry.IsFinite(target.Point.Y)
                || !game.Grid.Contains(Cell.Containing(target.Point)))
            {
                return false;
            }

            return order.TypeId.Length == 0 || Movement.Formations.Contains(order.TypeId);
        }

        internal bool CanSeeFrom(string factionId, Body body)
        {
            return SeenBy(FactionIndex(factionId), factionId, body);
        }

        internal bool TryFindBody(int entityId, out Body body)
        {
            if (_game.TryFindUnit(entityId, out var unit) && unit.Alive)
            {
                body = Body.Of(unit);
                return true;
            }

            if (_game.TryFindBuilding(entityId, out var building) && building.Alive)
            {
                body = Body.Of(building);
                return true;
            }

            body = default;
            return false;
        }

        // 命令を受けたユニットを組に入れる。組の場所は、組の誰かが命令を始めた刻みに決める。
        internal void Join(Unit unit, Order order)
        {
            _plans.GetOrCreateValue(order).Members.Add(unit);
        }

        internal Trip TripFor(Unit unit, Order order)
        {
            var plan = _plans.GetOrCreateValue(order);
            if (!plan.Built)
            {
                Lay(plan, order);
            }

            // 組の場所を決めた後に同じ命令を受けたユニットは、組に場所が無いので目的地そのものへ向かう。
            return plan.Slots.TryGetValue(unit.Id, out var slot) ? new Trip(slot, plan.Anchor) : new Trip(order.Target.Point, plan.Anchor);
        }

        internal Trip TripTo(Vector2 point)
        {
            var anchor = NearestOpen(Cell.Containing(point), point);
            return new Trip(IsOpen(Cell.Containing(point)) ? point : anchor.Center, anchor);
        }

        // 1 刻みぶん道のりを進め、着いたら Done、諦めたら Failed を返す。
        internal OrderStatus Travel(Unit unit, Trip trip)
        {
            if (Vector2.Distance(unit.Position, trip.Goal) <= Movement.ArriveDistance)
            {
                return OrderStatus.Done;
            }

            var stride = StepToward(unit, trip.Goal, trip.Anchor);
            if (stride == Stride.Blocked)
            {
                return OrderStatus.Failed;
            }

            var distance = Vector2.Distance(unit.Position, trip.Goal);
            if (distance <= Movement.ArriveDistance)
            {
                return OrderStatus.Done;
            }

            if (stride == Stride.Waiting)
            {
                return OrderStatus.Running;
            }

            var remaining = stride == Stride.Direct ? distance : Remaining(unit, trip, distance);
            if (float.IsNaN(remaining))
            {
                return OrderStatus.Running;
            }

            if (remaining < trip.Best - Movement.ProgressStep)
            {
                trip.Best = remaining;
                trip.Stalled = 0;
                return OrderStatus.Running;
            }

            trip.Stalled++;
            if (trip.Stalled >= _stuckTicks && distance <= Movement.SettleDistance)
            {
                return OrderStatus.Done;
            }

            return trip.Stalled >= _giveUpTicks ? OrderStatus.Failed : OrderStatus.Running;
        }

        // 撃ち合う相手を選び直して撃つか追いかける。撃ち合っていれば true を返し、呼ぶ側は道のりを進めない。
        // center と reach は相手を探す場所と距離で、その場を守るときは守る場所を、それ以外はユニットの位置を渡す。
        internal bool Skirmish(Unit unit, Sortie sortie, Vector2 center, float reach, bool mayChase)
        {
            var weapon = WeaponOf(unit);
            if (weapon == null)
            {
                return false;
            }

            Body target;
            if (sortie.TargetId == 0
                || !TryFindBody(sortie.TargetId, out target)
                || !CanSeeFrom(unit.FactionId, target)
                || Gap(center, unit.Spec.Radius, target) > reach)
            {
                target = Acquire(unit.Id, unit.FactionId, center, unit.Spec.Radius, weapon, reach);
                sortie.TargetId = target.Exists ? target.Id : 0;
            }

            if (!target.Exists)
            {
                return false;
            }

            if (Gap(unit.Position, unit.Spec.Radius, target) <= weapon.Range)
            {
                Fire(unit.Id, weapon, target);
                return true;
            }

            if (!mayChase || !Chase(unit, target))
            {
                // 追いつけない相手を選び続けて動けなくならないよう、この刻みは道のりを進めさせる。
                sortie.TargetId = 0;
                return false;
            }

            return true;
        }

        // 射程の内なら撃ち、外なら近づく。近づけなければ false。
        internal bool Engage(Unit unit, WeaponSpec weapon, Body target)
        {
            if (Gap(unit.Position, unit.Spec.Radius, target) <= weapon.Range)
            {
                Fire(unit.Id, weapon, target);
                return true;
            }

            return Chase(unit, target);
        }

        private static float Gap(Vector2 start, float radius, Body target)
        {
            if (target.Unit != null)
            {
                return Vector2.Distance(start, target.Unit.Position) - radius - target.Unit.Spec.Radius;
            }

            var building = target.Building;
            var nearest = new Vector2(
                Clamp(start.X, building.Cell.X, building.Cell.X + building.Spec.Width),
                Clamp(start.Y, building.Cell.Y, building.Cell.Y + building.Spec.Height));
            return Vector2.Distance(start, nearest) - radius;
        }

        private static float BodyRadius(Building building)
        {
            return Math.Min(building.Spec.Width, building.Spec.Height) * 0.5f;
        }

        private static Vector3 To3(Vector2 point)
        {
            return new Vector3(point.X, 0f, point.Y);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        private static bool Holds(Unit unit, Order order)
        {
            var orders = unit.Orders;
            for (var i = 0; i < orders.Count; i++)
            {
                if (ReferenceEquals(orders[i], order))
                {
                    return true;
                }
            }

            return false;
        }

        private void CheckTargeting(IdTable<CombatantSpec> combatants, string paramName)
        {
            foreach (var combatant in combatants.Items)
            {
                if (combatant.Weapon != null && !Pickers.Contains(combatant.Weapon.TargetingId))
                {
                    throw new ArgumentException(
                        "'" + combatant.Id + "' aims by '" + combatant.Weapon.TargetingId + "', which is not a registered targeting (known: "
                        + string.Join(", ", Pickers.Ids) + ")",
                        paramName);
                }
            }
        }

        private void Bind(Game game)
        {
            var grid = game.Grid;
            var spec = new CrowdSpec(
                cellSize: 1f,
                originX: 0f,
                originZ: 0f,
                columns: grid.Width,
                rows: grid.Height,
                maxFlowFields: Movement.MaxFlowFields,
                maxUnits: Movement.MaxUnits,
                separationRadius: Movement.SeparationRadius,
                separationStrength: Movement.SeparationStrength,
                maxNeighbors: Movement.MaxNeighbors,
                maxFlowFieldBuildsPerUpdate: Movement.MaxFlowFieldBuildsPerUpdate,
                maxSightLooksPerUpdate: Movement.MaxSightLooksPerUpdate);
            _crowd = new CrowdGrid(spec);
            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    if (Combat.BlocksSight(grid.At(new Cell(x, y)).Id))
                    {
                        _crowd.SetBlocksSight(x, y, true);
                    }
                }
            }

            _flows = new FlowFieldCache(_crowd);
            _proximity = new ProximityGrid(spec);
            _separation = new CrowdSeparation(spec);
            var factionIds = new string[game.Factions.Count];
            for (var i = 0; i < factionIds.Length; i++)
            {
                factionIds[i] = game.Factions[i].Id;
            }

            _vision = new VisionGrid(_crowd, factionIds);
            var fastest = 0f;
            foreach (var unit in game.Content.Units.Items)
            {
                fastest = Math.Max(fastest, unit.Speed);
            }

            _queryMargin = fastest * game.TickSeconds;
            _hits = new ProximityHit[Movement.MaxUnits];
            _covered = new bool[grid.Width * grid.Height];
            _stuckTicks = FixedStep.TicksFor(Movement.StuckSeconds, game.Content.Rules.TicksPerSecond);
            _giveUpTicks = FixedStep.TicksFor(Movement.GiveUpSeconds, game.Content.Rules.TicksPerSecond);
            _game = game;
        }

        private void SyncPassable()
        {
            var grid = _game.Grid;
            Array.Clear(_covered, 0, _covered.Length);
            foreach (var building in _game.Buildings)
            {
                if (!building.Alive)
                {
                    continue;
                }

                for (var y = building.Cell.Y; y < building.Cell.Y + building.Spec.Height; y++)
                {
                    for (var x = building.Cell.X; x < building.Cell.X + building.Spec.Width; x++)
                    {
                        if (grid.Contains(new Cell(x, y)))
                        {
                            _covered[(y * grid.Width) + x] = true;
                        }
                    }
                }
            }

            // CrowdGrid は変わらないマスの書き換えを数えないので、毎刻み全部を書いても流れ場は作り直されない。
            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    _crowd.SetPassable(x, y, grid.Is(new Cell(x, y), terrain => terrain.Passable) && !_covered[(y * grid.Width) + x]);
                }
            }
        }

        private void SyncNeighbors()
        {
            _proximity.Clear();
            foreach (var unit in _game.Units)
            {
                if (unit.Alive)
                {
                    _proximity.Add(unit.Id, To3(unit.Position));
                }
            }
        }

        // 巡の始めに見る側の番号を振り直し、VisionGrid が選んだ番号の範囲だけを見る。
        // 巡の途中は番号を振り直さない。毎刻み振り直すと、ユニットが死んだり生まれたりした分だけ後ろの番号がずれ、見る側が飛ばされたり二度見られたりするため。
        private void SyncSight()
        {
            if (!_vision.SightPassOpen)
            {
                _eyes.Clear();
                foreach (var unit in _game.Units)
                {
                    if (unit.Alive)
                    {
                        _eyes.Add(unit);
                    }
                }

                foreach (var building in _game.Buildings)
                {
                    if (building.Alive)
                    {
                        _eyes.Add(building);
                    }
                }
            }

            var count = _vision.BeginUpdate(_eyes.Count, out var first);
            for (var eye = first; eye < first + count; eye++)
            {
                if (_eyes[eye] is Unit unit)
                {
                    if (unit.Alive)
                    {
                        _vision.Look(_vision.FactionIndexOf(unit.FactionId), To3(unit.Position), Combat.ForUnit(unit.TypeId).Sight);
                    }
                }
                else if (_eyes[eye] is Building building && building.Alive)
                {
                    _vision.Look(_vision.FactionIndexOf(building.FactionId), To3(building.Center), Combat.ForBuilding(building.TypeId).Sight);
                }
            }

            _vision.EndUpdate();
        }

        private void ForgetGone()
        {
            _gone.Clear();
            foreach (var id in _fighters.Keys)
            {
                if (!TryFindBody(id, out _))
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _fighters.Remove(id);
            }
        }

        private int FactionIndex(string factionId)
        {
            if (_game == null)
            {
                throw new InvalidOperationException("the battle has not seen its match yet; call Sync with the game first");
            }

            var index = _vision.FactionIndexOf(factionId);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(factionId), factionId, "the faction is not in this match");
            }

            return index;
        }

        private bool SeenBy(int faction, string factionId, Body body)
        {
            if (body.FactionId == factionId)
            {
                return true;
            }

            if (body.Unit != null)
            {
                return _vision.VisibilityAt(faction, To3(body.Unit.Position)) == CrowdVisibility.Visible;
            }

            var building = body.Building;
            for (var y = building.Cell.Y; y < building.Cell.Y + building.Spec.Height; y++)
            {
                for (var x = building.Cell.X; x < building.Cell.X + building.Spec.Width; x++)
                {
                    if (_crowd.Contains(x, y) && _vision.VisibilityAt(faction, x, y) == CrowdVisibility.Visible)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // reach の内にいる、見えている敵から 1 つを選ぶ。ユニットがいれば建物は選ばない。撃ち返してくる相手を先に減らすため。
        private Body Acquire(int selfId, string factionId, Vector2 center, float radius, WeaponSpec weapon, float reach)
        {
            var faction = _vision.FactionIndexOf(factionId);
            var self = _fighters.TryGetValue(selfId, out var known) ? known : null;
            _candidates.Clear();
            var count = _proximity.Query(To3(center), reach + radius + _maxBodyRadius + _queryMargin, _hits, selfId);
            for (var i = 0; i < count; i++)
            {
                if (!_game.TryFindUnit(_hits[i].Id, out var unit) || !unit.Alive || unit.FactionId == factionId)
                {
                    continue;
                }

                var body = Body.Of(unit);
                AddCandidate(body, Gap(center, radius, body), reach, faction, factionId, self);
            }

            if (_candidates.Count == 0)
            {
                foreach (var building in _game.Buildings)
                {
                    if (building.Alive && building.FactionId != factionId)
                    {
                        var body = Body.Of(building);
                        AddCandidate(body, Gap(center, radius, body), reach, faction, factionId, self);
                    }
                }
            }

            if (_candidates.Count == 0)
            {
                return default;
            }

            var index = Pickers.Find(weapon.TargetingId).Pick(_candidates);
            if (index < 0 || index >= _candidates.Count)
            {
                throw new InvalidOperationException("the targeting '" + weapon.TargetingId + "' picked a candidate that is not in the list");
            }

            return TryFindBody(_candidates[index].EntityId, out var picked) ? picked : default;
        }

        private void AddCandidate(Body body, float gap, float reach, int faction, string factionId, Fighter self)
        {
            if (gap > reach || !SeenBy(faction, factionId, body))
            {
                return;
            }

            var hitTick = self != null && self.LastAttackerId == body.Id ? self.LastHitTick : 0;
            _candidates.Add(new TargetCandidate(body.Id, Math.Max(0f, gap), body.Health, hitTick));
        }

        private void Fire(int attackerId, WeaponSpec weapon, Body target)
        {
            var shooter = FighterOf(attackerId);
            if (_game.Tick < shooter.ReadyTick)
            {
                return;
            }

            var armorId = target.Unit != null ? Combat.ForUnit(target.Unit.TypeId).ArmorId : Combat.ForBuilding(target.Building.TypeId).ArmorId;
            var damage = weapon.DamageAgainst(armorId);
            if (!_game.Damage(target.Id, damage))
            {
                return;
            }

            shooter.ReadyTick = _game.Tick + weapon.CooldownTicks(_game.Content.Rules.TicksPerSecond);
            var victim = FighterOf(target.Id);
            victim.LastAttackerId = attackerId;
            victim.LastHitTick = _game.Tick;
            _shots.Add(new Shot(_game.Tick, attackerId, target.Id, damage));
        }

        private Fighter FighterOf(int entityId)
        {
            if (!_fighters.TryGetValue(entityId, out var fighter))
            {
                fighter = new Fighter();
                _fighters.Add(entityId, fighter);
            }

            return fighter;
        }

        private bool Chase(Unit unit, Body target)
        {
            if (target.Unit != null)
            {
                var goal = target.Unit.Position;
                return StepToward(unit, goal, NearestOpen(Cell.Containing(goal), goal)) != Stride.Blocked;
            }

            var approach = ApproachCell(target.Building, unit.Position);
            return StepToward(unit, approach.Center, approach) != Stride.Blocked;
        }

        // 1 刻みぶん goal へ動かす。goal へたどり着ける道が無ければ動かさずに Blocked を返す。
        private Stride StepToward(Unit unit, Vector2 goal, Cell anchor)
        {
            var position = unit.Position;
            var offset = goal - position;
            var distance = offset.Length();
            if (distance <= 1e-5f)
            {
                return Stride.Direct;
            }

            var cell = Cell.Containing(position);
            if (!_crowd.Contains(cell.X, cell.Y))
            {
                return Stride.Blocked;
            }

            Vector2 heading;
            Stride stride;
            if (distance <= Movement.DirectRange && ClearLine(position, goal, unit.Spec.Radius))
            {
                heading = offset / distance;
                stride = Stride.Direct;
            }
            else
            {
                var field = FieldToward(anchor, Cell.Containing(goal), cell);
                if (field != null && field.TryNextCell(cell.X, cell.Y, out var nextX, out var nextY))
                {
                    var toward = new Cell(nextX, nextY).Center - position;
                    var length = toward.Length();
                    heading = length > 1e-5f ? toward / length : offset / distance;
                    stride = Stride.Flowing;
                }
                else if (field != null && cell.X == field.GoalColumn && cell.Y == field.GoalRow)
                {
                    heading = offset / distance;
                    stride = Stride.Flowing;
                }
                else if (field == null || field.IsStale)
                {
                    // 流れ場がまだ無いか、古い流れ場で道が無いだけなら、作り直されるまでまっすぐ向かって待つ。
                    // 止めると、上限で待つ刻みを前に進めなかった刻みに数えて諦めやすくなり、Blocked を返すと着けない命令として打ち切るため。
                    heading = offset / distance;
                    stride = Stride.Waiting;
                }
                else
                {
                    return Stride.Blocked;
                }
            }

            var velocity = heading + _separation.Push(_proximity, unit.Id, To3(position));
            var speed = velocity.Length();
            if (speed > 1f)
            {
                velocity /= speed;
            }

            var step = Math.Min(unit.Spec.Speed * _game.TickSeconds, distance);
            unit.Position = Resolve(unit, position, position + (velocity * step));
            return stride;
        }

        // 建物のまわりの通れるマスのうち、start に最も近いもの。
        private Cell ApproachCell(Building building, Vector2 start)
        {
            var best = Cell.Containing(building.Center);
            var bestDistance = float.PositiveInfinity;
            for (var y = building.Cell.Y - 1; y <= building.Cell.Y + building.Spec.Height; y++)
            {
                for (var x = building.Cell.X - 1; x <= building.Cell.X + building.Spec.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (building.Covers(cell) || !IsOpen(cell))
                    {
                        continue;
                    }

                    var distance = Vector2.DistanceSquared(cell.Center, start);
                    if (distance < bestDistance)
                    {
                        best = cell;
                        bestDistance = distance;
                    }
                }
            }

            return best;
        }

        // 組の目的地の流れ場をたどり、自分の場所が目的地より手前にあるときだけ、自分の場所の流れ場に替える。
        // 全員が自分の場所の流れ場を持つと、組の数だけ流れ場を作り直し続けるため。
        // 自分の場所の流れ場がまだ作れていなければ組の目的地の流れ場をたどり、それも無ければ null を返す。
        private FlowField FieldToward(Cell anchor, Cell goalCell, Cell start)
        {
            var field = FieldAt(anchor);
            if (field == null || goalCell == anchor || !IsOpen(goalCell) || !IsOpen(start))
            {
                return field;
            }

            var there = field.DistanceAt(goalCell.X, goalCell.Y);
            if (float.IsPositiveInfinity(there) || field.DistanceAt(start.X, start.Y) > there + 0.5f)
            {
                return field;
            }

            return FieldAt(goalCell) ?? field;
        }

        // 1 刻みに作る流れ場の数の上限でまだ作れていなければ、同じ目的地の前の流れ場を、それも無ければ null を返す。
        private FlowField FieldAt(Cell goal)
        {
            _flows.TryRequest(goal.X, goal.Y, out var field);
            return field;
        }

        // 流れ場をたどる間は、回り道で目的地から一度離れても進んだと数えるよう、流れ場の道のりを重く足す。
        private float Remaining(Unit unit, Trip trip, float distance)
        {
            var cell = Cell.Containing(unit.Position);
            if (!_crowd.Contains(cell.X, cell.Y))
            {
                return float.PositiveInfinity;
            }

            var field = FieldAt(trip.Anchor);
            if (field == null)
            {
                // 尺度の違うまっすぐな距離で Best を縮めないよう、NaN で測れないと伝える。
                return float.NaN;
            }

            var path = field.DistanceAt(cell.X, cell.Y);
            return float.IsPositiveInfinity(path) ? distance : (2f * path) + distance;
        }

        private bool ClearLine(Vector2 start, Vector2 goal, float radius)
        {
            // 壁にちょうど触れている体を、塞がれているとみなさないよう少し縮める。
            var reach = Math.Max(0f, radius - 0.01f);
            var delta = goal - start;
            var samples = Math.Max(1, (int)Math.Ceiling(delta.Length() / _sampleStep));
            for (var i = 0; i <= samples; i++)
            {
                var point = start + (delta * (i / (float)samples));
                var minX = (int)Math.Floor(point.X - reach);
                var maxX = (int)Math.Floor(point.X + reach);
                var minY = (int)Math.Floor(point.Y - reach);
                var maxY = (int)Math.Floor(point.Y + reach);
                for (var y = minY; y <= maxY; y++)
                {
                    for (var x = minX; x <= maxX; x++)
                    {
                        if (!IsOpen(x, y))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        // 他のユニットと壁から体を押し出す。押し出した先が壁の中なら、軸ごとに動きを試し、どちらも駄目なら動かない。
        private Vector2 Resolve(Unit unit, Vector2 start, Vector2 wanted)
        {
            var radius = unit.Spec.Radius;
            var point = wanted;
            var count = _proximity.Query(To3(point), radius + _maxBodyRadius + _queryMargin, _hits, unit.Id);
            for (var i = 0; i < count; i++)
            {
                if (!_game.TryFindUnit(_hits[i].Id, out var other) || !other.Alive)
                {
                    continue;
                }

                var apart = point - other.Position;
                var least = radius + other.Spec.Radius;
                var squared = apart.LengthSquared();
                if (squared >= least * least)
                {
                    continue;
                }

                var distance = (float)Math.Sqrt(squared);

                // 同じ位置に重なると離れる向きが決まらないので、Id の大小で左右に振り分ける。
                point = distance > 1e-5f
                    ? other.Position + (apart / distance * least)
                    : other.Position + new Vector2(unit.Id < other.Id ? -least : least, 0f);
            }

            point = PushOutOfWalls(point, radius);
            if (IsOpen(Cell.Containing(point)))
            {
                return point;
            }

            var alongX = PushOutOfWalls(new Vector2(point.X, start.Y), radius);
            if (IsOpen(Cell.Containing(alongX)))
            {
                return alongX;
            }

            var alongY = PushOutOfWalls(new Vector2(start.X, point.Y), radius);
            return IsOpen(Cell.Containing(alongY)) ? alongY : start;
        }

        private Vector2 PushOutOfWalls(Vector2 point, float radius)
        {
            var cellX = (int)Math.Floor(point.X);
            var cellY = (int)Math.Floor(point.Y);
            for (var i = 0; i < _aroundX.Length; i++)
            {
                var x = cellX + _aroundX[i];
                var y = cellY + _aroundY[i];
                if (IsOpen(x, y))
                {
                    continue;
                }

                var nearest = new Vector2(Clamp(point.X, x, x + 1), Clamp(point.Y, y, y + 1));
                var apart = point - nearest;
                var squared = apart.LengthSquared();
                if (squared >= radius * radius || squared <= 1e-10f)
                {
                    continue;
                }

                point = nearest + (apart / (float)Math.Sqrt(squared) * radius);
            }

            return point;
        }

        private bool IsOpen(Cell cell)
        {
            return IsOpen(cell.X, cell.Y);
        }

        private bool IsOpen(int x, int y)
        {
            return _crowd.Contains(x, y) && _crowd.IsPassable(x, y);
        }

        // point に最も近い通れるマス。point のマスが通れればそのマス。
        private Cell NearestOpen(Cell cell, Vector2 point)
        {
            if (IsOpen(cell))
            {
                return cell;
            }

            var limit = Math.Max(_crowd.Columns, _crowd.Rows);
            for (var ring = 1; ring <= limit; ring++)
            {
                var found = false;
                var best = cell;
                var bestDistance = float.PositiveInfinity;
                for (var y = cell.Y - ring; y <= cell.Y + ring; y++)
                {
                    for (var x = cell.X - ring; x <= cell.X + ring; x++)
                    {
                        if (Math.Max(Math.Abs(x - cell.X), Math.Abs(y - cell.Y)) != ring || !IsOpen(x, y))
                        {
                            continue;
                        }

                        var candidate = new Cell(x, y);
                        var distance = Vector2.DistanceSquared(candidate.Center, point);
                        if (distance < bestDistance)
                        {
                            best = candidate;
                            bestDistance = distance;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return best;
                }
            }

            return new Cell(
                Math.Min(Math.Max(cell.X, 0), _crowd.Columns - 1),
                Math.Min(Math.Max(cell.Y, 0), _crowd.Rows - 1));
        }

        private void Lay(MovePlan plan, Order order)
        {
            plan.Built = true;
            var target = order.Target.Point;
            plan.Anchor = NearestOpen(Cell.Containing(target), target);

            var members = new List<Unit>();
            foreach (var member in plan.Members)
            {
                if (member.Alive && Holds(member, order) && !members.Contains(member))
                {
                    members.Add(member);
                }
            }

            plan.Members.Clear();
            if (members.Count == 0)
            {
                return;
            }

            members.Sort((a, b) => a.Id.CompareTo(b.Id));
            var formation = Movement.Formations.Find(order.TypeId.Length == 0 ? Movement.DefaultFormation : order.TypeId);
            // 流れ場がまだ作れていなければ、道のりの代わりにまっすぐな距離で隊形を決める。命令を受けた刻みに組の全員の場所を決めるため、待てない。
            var field = FieldAt(plan.Anchor);
            var heading = HeadingOf(members, target, field);
            var side = new Vector2(-heading.Y, heading.X);
            var radius = 0f;
            foreach (var member in members)
            {
                radius = Math.Max(radius, member.Spec.Radius);
            }

            var layout = formation.Layout(members.Count);
            var slots = new List<Vector2>(layout.Count);
            HashSet<int> near = null;
            if (field == null)
            {
                // 流れ場が無い間は、anchor から歩いてたどり着けるマスを、場所が振られうる範囲だけ数えて代わりにする。
                var extent = 0f;
                foreach (var place in layout)
                {
                    extent = Math.Max(extent, Math.Max(Math.Abs(place.X), Math.Abs(place.Y)));
                }

                near = ReachableNear(plan.Anchor, (int)Math.Ceiling(extent) + Movement.SlotSearchRadius + 1);
            }

            foreach (var place in layout)
            {
                slots.Add(Place(target + (side * place.X) + (heading * place.Y), slots, field, near, formation.Spacing, radius, plan.Anchor));
            }

            // 流れ場の道のりが短いユニットほど先に着くので、前の列から順に渡し、着いた者が後から来る者の道を塞がないようにする。
            members.Sort((a, b) =>
            {
                var byPath = PathDistance(field, a.Position, target).CompareTo(PathDistance(field, b.Position, target));
                return byPath != 0 ? byPath : a.Id.CompareTo(b.Id);
            });

            // 同じ列の中では横の並びをそろえ、列の中で行き違わないようにする。
            var files = formation.FilesFor(members.Count);
            var rank = new List<Unit>(files);
            for (var first = 0; first < members.Count; first += files)
            {
                var inRank = Math.Min(files, members.Count - first);
                rank.Clear();
                for (var i = 0; i < inRank; i++)
                {
                    rank.Add(members[first + i]);
                }

                rank.Sort((a, b) =>
                {
                    var bySide = Vector2.Dot(a.Position - target, side).CompareTo(Vector2.Dot(b.Position - target, side));
                    return bySide != 0 ? bySide : a.Id.CompareTo(b.Id);
                });

                for (var i = 0; i < inRank; i++)
                {
                    plan.Slots[rank[i].Id] = slots[first + i];
                }
            }
        }

        // anchor から radius マスの四角の内で、通れるマスだけをたどってたどり着けるマスの番号を返す。
        private HashSet<int> ReachableNear(Cell anchor, int radius)
        {
            var seen = new HashSet<int>();
            if (!IsOpen(anchor))
            {
                return seen;
            }

            var queue = new Queue<Cell>();
            seen.Add(anchor.Y * _crowd.Columns + anchor.X);
            queue.Enqueue(anchor);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var x = cell.X + dx;
                        var y = cell.Y + dy;
                        if ((dx == 0 && dy == 0) || Math.Abs(x - anchor.X) > radius || Math.Abs(y - anchor.Y) > radius
                            || !IsOpen(x, y) || (dx != 0 && dy != 0 && (!IsOpen(cell.X + dx, cell.Y) || !IsOpen(cell.X, cell.Y + dy))))
                        {
                            continue;
                        }

                        if (seen.Add(y * _crowd.Columns + x))
                        {
                            queue.Enqueue(new Cell(x, y));
                        }
                    }
                }
            }

            return seen;
        }

        // 流れ場が無ければ target までのまっすぐな距離を返す。
        private float PathDistance(FlowField field, Vector2 position, Vector2 target)
        {
            if (field == null)
            {
                return Vector2.Distance(position, target);
            }

            var cell = Cell.Containing(position);
            return _crowd.Contains(cell.X, cell.Y) ? field.DistanceAt(cell.X, cell.Y) : float.PositiveInfinity;
        }

        // 組が目的地へ入ってくる向き。流れ場の道を組の中心からたどり、目的地の数マス手前から目的地への向きにする。
        // 組の中心から目的地へのまっすぐな向きにしないのは、壁を回って入るときに、隊形が入ってくる向きと食い違うため。
        private Vector2 HeadingOf(List<Unit> members, Vector2 target, FlowField field)
        {
            var centroid = Vector2.Zero;
            foreach (var member in members)
            {
                centroid += member.Position;
            }

            centroid /= members.Count;
            var start = Cell.Containing(centroid);
            if (float.IsPositiveInfinity(PathDistance(field, centroid, target)))
            {
                foreach (var member in members)
                {
                    if (!float.IsPositiveInfinity(PathDistance(field, member.Position, target)))
                    {
                        start = Cell.Containing(member.Position);
                        break;
                    }
                }
            }

            var origin = centroid;
            if (field != null && _crowd.Contains(start.X, start.Y) && !float.IsPositiveInfinity(field.DistanceAt(start.X, start.Y)))
            {
                var path = new List<Cell> { start };
                var cell = start;
                var limit = _crowd.Spec.CellCount;
                while (path.Count <= limit && field.TryNextCell(cell.X, cell.Y, out var nextX, out var nextY))
                {
                    cell = new Cell(nextX, nextY);
                    path.Add(cell);
                }

                var approach = Movement.ApproachCells;
                if (path.Count - 1 >= approach)
                {
                    origin = path[path.Count - 1 - approach].Center;
                }
            }

            var heading = target - origin;
            var length = heading.Length();
            return length > 1e-4f ? heading / length : new Vector2(1f, 0f);
        }

        // wanted が通れて、目的地からたどり着け、置いた場所と間隔を空けられればそこに、駄目なら近くの通れるマスの中心に置く。
        private Vector2 Place(Vector2 wanted, List<Vector2> placed, FlowField field, HashSet<int> near, float spacing, float radius, Cell anchor)
        {
            var pushed = PushOutOfWalls(wanted, radius);
            if (Fits(pushed, placed, field, near, spacing))
            {
                return pushed;
            }

            var center = Cell.Containing(wanted);
            var best = anchor.Center;
            var bestDistance = float.PositiveInfinity;
            var reach = Movement.SlotSearchRadius;
            for (var y = center.Y - reach; y <= center.Y + reach; y++)
            {
                for (var x = center.X - reach; x <= center.X + reach; x++)
                {
                    if (!IsOpen(x, y))
                    {
                        continue;
                    }

                    var candidate = PushOutOfWalls(new Cell(x, y).Center, radius);
                    var distance = Vector2.DistanceSquared(candidate, wanted);
                    if (distance < bestDistance && Fits(candidate, placed, field, near, spacing))
                    {
                        best = candidate;
                        bestDistance = distance;
                    }
                }
            }

            return best;
        }

        private bool Fits(Vector2 point, List<Vector2> placed, FlowField field, HashSet<int> near, float spacing)
        {
            var cell = Cell.Containing(point);
            if (!IsOpen(cell) || (field != null && !field.IsReachable(cell.X, cell.Y)))
            {
                return false;
            }

            if (field == null && near != null && !near.Contains((cell.Y * _crowd.Columns) + cell.X))
            {
                return false;
            }

            // 浮動小数の誤差で、ちょうど間隔だけ離れた場所を断らないよう少し緩める。
            var least = spacing * 0.99f;
            foreach (var other in placed)
            {
                if (Vector2.DistanceSquared(point, other) < least * least)
                {
                    return false;
                }
            }

            return true;
        }

        private enum Stride
        {
            Blocked,

            // 目的地へまっすぐ向かった。
            Direct,

            // 流れ場をたどった。
            Flowing,

            // 流れ場が作り直されるのを待つ間、まっすぐ向かった。Best は流れ場の道のりの尺度なので、この間は進み具合を測らない。
            Waiting,
        }

        private sealed class Fighter
        {
            // 次に撃てる刻み。
            public int ReadyTick { get; set; }

            public int LastAttackerId { get; set; }

            public int LastHitTick { get; set; }
        }
    }
}
