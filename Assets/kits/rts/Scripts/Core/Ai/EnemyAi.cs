using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 1 つの陣営を動かす AI。人と同じ口 (Game.Issue と RtsEconomy の Produce・SetRally) だけで動かす。
    // 敵のユニットと建物は、Battle がその陣営に見せているものと、見たことを覚えているものしか使わない。霧の中の敵を狙わないようにするため。
    // マップに書いた始めの場所は、遊ぶ人もマップを見て知っているので、偵察と攻める先の当てに使う。
    // MatchSetup の systems で Battle と RtsEconomy の後に入れる。1 つの試合の 1 つの陣営にだけ使う。
    public sealed class EnemyAi : IMatchSystem
    {
        // 兵がすでにこの距離の内へ向かっていれば、命令を出し直さない。考えるたびに組の並びを作り直させないため。
        private const float _sameSpot = 3f;

        private readonly SortedDictionary<int, KnownBuilding> _known = new SortedDictionary<int, KnownBuilding>();
        private readonly Dictionary<int, int> _lastHealth = new Dictionary<int, int>();
        private readonly HashSet<int> _attackers = new HashSet<int>();
        private readonly HashSet<int> _retreating = new HashSet<int>();
        private readonly List<EnemyStart> _starts = new List<EnemyStart>();
        private readonly List<Command> _commands = new List<Command>();
        private readonly List<Unit> _own = new List<Unit>();
        private readonly List<Building> _ownBuildings = new List<Building>();
        private readonly List<Unit> _group = new List<Unit>();
        private readonly List<int> _gone = new List<int>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _reserve = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _producible = new HashSet<string>(StringComparer.Ordinal);

        private Game _game;
        private int _reactionTicks;
        private int _attackIntervalTicks;
        private int _scoutTick;
        private int _nextThinkTick;
        private int _nextAttackTick;
        private int _scoutId;
        private bool _scoutDone;
        private int _builderId;
        private bool _hasLastSeenEnemy;

        // 最後に考えたときに、採りに行ける置き場が無かったか。
        private bool _nothingToGather;
        private Vector2 _lastSeenEnemy;

        public EnemyAi(string factionId, AiDifficultySpec difficulty, Battle battle, RtsEconomy economy = null)
        {
            FactionId = SpecLists.Id(factionId, nameof(factionId));
            Difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            Battle = battle ?? throw new ArgumentNullException(nameof(battle));
            Economy = economy;
            if (economy != null)
            {
                var problem = AiCheck.Find(difficulty, economy.Content.Units, economy.Content.Buildings, economy.Spec);
                if (problem != null)
                {
                    throw new ArgumentException("ai " + problem.Item + ": " + problem.Problem, nameof(difficulty));
                }
            }
        }

        public string FactionId { get; }

        public AiDifficultySpec Difficulty { get; }

        public Battle Battle { get; }

        // null なら採集・建設・生産をせず、兵だけを動かす。
        public RtsEconomy Economy { get; }

        // 最後に考えた刻みに出した命令。
        public IReadOnlyList<Command> Commands => _commands;

        // 攻めに出た兵が残っているか。
        public bool Attacking => _attackers.Count > 0;

        // 最後に考えた刻みに、自分の建物の近くに敵を見たか、建物が削られていたか。
        public bool Defending { get; private set; }

        // 兵を集める場所。最初に考えるまでは原点。
        public Vector2 Rally { get; private set; }

        // 敵の建物を見たことがあり、それが壊れたのをまだ見ていないか。
        public bool Remembers(int buildingId)
        {
            return _known.ContainsKey(buildingId);
        }

        public void Advance(Game game)
        {
            Bind(game);
            if (game.Tick < _nextThinkTick || game.FindFaction(FactionId).Defeated)
            {
                return;
            }

            _nextThinkTick = game.Tick + _reactionTicks;
            Think(game);
        }

        private static float GapTo(Vector2 point, Building building)
        {
            var nearest = new Vector2(
                Clamp(point.X, building.Cell.X, building.Cell.X + building.Spec.Width),
                Clamp(point.Y, building.Cell.Y, building.Cell.Y + building.Spec.Height));
            return Vector2.Distance(point, nearest);
        }

        private static int RectGap(int x, int y, int width, int height, Building building)
        {
            var gapX = Math.Max(0, Math.Max(building.Cell.X - (x + width), x - (building.Cell.X + building.Spec.Width)));
            var gapY = Math.Max(0, Math.Max(building.Cell.Y - (y + height), y - (building.Cell.Y + building.Spec.Height)));
            return Math.Max(gapX, gapY);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        private static bool Heading(Unit unit, string kindId, Vector2 point)
        {
            var order = unit.CurrentOrder;
            return order != null
                && order.KindId == kindId
                && order.Target.Kind == OrderTargetKind.Point
                && Vector2.Distance(order.Target.Point, point) <= _sameSpot;
        }

        private void Bind(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (_game != null)
            {
                if (!ReferenceEquals(_game, game))
                {
                    throw new InvalidOperationException("this ai already plays another match; make a new EnemyAi for each match");
                }

                return;
            }

            game.FindFaction(FactionId);
            var problem = AiCheck.Find(Difficulty, game.Content.Units, game.Content.Buildings, Economy?.Spec);
            if (problem != null)
            {
                throw new ArgumentException("ai " + problem.Item + ": " + problem.Problem, nameof(game));
            }

            Economy?.Bind(game);
            var ticksPerSecond = game.Content.Rules.TicksPerSecond;
            _reactionTicks = FixedStep.TicksFor(Difficulty.ReactionSeconds, ticksPerSecond);
            _attackIntervalTicks = FixedStep.TicksFor(Difficulty.AttackIntervalSeconds, ticksPerSecond);
            _scoutTick = FixedStep.TicksFor(Difficulty.ScoutSeconds, ticksPerSecond);
            _nextAttackTick = _attackIntervalTicks;

            foreach (var start in game.Map.Starts)
            {
                if (start.FactionId == FactionId)
                {
                    continue;
                }

                if (start.Buildings.Count > 0)
                {
                    var placement = start.Buildings[0];
                    var spec = game.Content.Buildings.Find(placement.TypeId);
                    _starts.Add(new EnemyStart(new Vector2(placement.Cell.X + (spec.Width * 0.5f), placement.Cell.Y + (spec.Height * 0.5f))));
                }
                else
                {
                    _starts.Add(new EnemyStart(start.Units[0].Cell.Center));
                }
            }

            _game = game;
        }

        private void Think(Game game)
        {
            _commands.Clear();
            Battle.Sync(game);
            CollectOwn(game);
            var home = Home();
            if (home == null)
            {
                return;
            }

            Rally = RallyFor(game, home);
            Observe(game, home);
            var threat = FindThreat(game, home, out var threatened);

            if (Economy != null)
            {
                var builderBusy = Build(game, home);
                Produce(game);
                Gather(game, home, builderBusy);
                SetRallies(game);
            }

            Scout(game, home);
            LeadArmy(game, home, threatened, threat);
        }

        private void CollectOwn(Game game)
        {
            _own.Clear();
            foreach (var unit in game.Units)
            {
                if (unit.Alive && unit.FactionId == FactionId)
                {
                    _own.Add(unit);
                }
            }

            _ownBuildings.Clear();
            foreach (var building in game.Buildings)
            {
                if (building.Alive && building.FactionId == FactionId)
                {
                    _ownBuildings.Add(building);
                }
            }
        }

        // Id のいちばん小さい拠点。拠点が無ければ Id のいちばん小さい建物。
        private Building Home()
        {
            Building first = null;
            foreach (var building in _ownBuildings)
            {
                if (building.Spec.IsBase)
                {
                    return building;
                }

                first = first ?? building;
            }

            return first;
        }

        private Vector2 RallyFor(Game game, Building home)
        {
            var middle = new Vector2(game.Grid.Width * 0.5f, game.Grid.Height * 0.5f);
            var toward = middle - home.Center;
            var length = toward.Length();
            if (length < 1e-3f)
            {
                return home.Center;
            }

            var reach = (Math.Max(home.Spec.Width, home.Spec.Height) * 0.5f) + Difficulty.RallyDistance;
            var point = home.Center + (toward / length * Math.Min(reach, length));
            return new Vector2(Clamp(point.X, 0.5f, game.Grid.Width - 0.5f), Clamp(point.Y, 0.5f, game.Grid.Height - 0.5f));
        }

        // 見えている敵の建物を覚え、覚えた建物のあった場所が見えているのに建物が見えなければ忘れる。
        private void Observe(Game game, Building home)
        {
            foreach (var building in game.Buildings)
            {
                if (building.Alive && building.FactionId != FactionId && Battle.CanSee(FactionId, building.Id))
                {
                    _known[building.Id] = new KnownBuilding(building.Id, building.Spec, building.Cell);
                }
            }

            _gone.Clear();
            foreach (var known in _known.Values)
            {
                if (!Battle.CanSee(FactionId, known.Id) && AnyVisible(known))
                {
                    _gone.Add(known.Id);
                }
            }

            foreach (var id in _gone)
            {
                _known.Remove(id);
            }

            var seen = false;
            var bestDistance = float.MaxValue;
            foreach (var unit in game.Units)
            {
                if (!unit.Alive || unit.FactionId == FactionId || !Battle.CanSee(FactionId, unit.Id))
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(unit.Position, home.Center);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    _lastSeenEnemy = unit.Position;
                    seen = true;
                }
            }

            if (seen)
            {
                _hasLastSeenEnemy = true;
            }
            else if (_hasLastSeenEnemy && Battle.VisibilityAt(FactionId, Cell.Containing(_lastSeenEnemy)) == CrowdVisibility.Visible)
            {
                _hasLastSeenEnemy = false;
            }

            foreach (var start in _starts)
            {
                if (!start.Checked && Battle.VisibilityAt(FactionId, Cell.Containing(start.Point)) == CrowdVisibility.Visible)
                {
                    start.Checked = true;
                }
            }
        }

        private bool AnyVisible(KnownBuilding known)
        {
            for (var y = known.Cell.Y; y < known.Cell.Y + known.Spec.Height; y++)
            {
                for (var x = known.Cell.X; x < known.Cell.X + known.Spec.Width; x++)
                {
                    if (Battle.VisibilityAt(FactionId, new Cell(x, y)) == CrowdVisibility.Visible)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // 自分の建物の近くに見えている敵のうち拠点にいちばん近い者の位置。見えなくても、前に考えたときより体力の減った建物があればその建物の中心。
        private Vector2 FindThreat(Game game, Building home, out bool threatened)
        {
            threatened = false;
            var threat = Vector2.Zero;
            var bestDistance = float.MaxValue;
            foreach (var unit in game.Units)
            {
                if (!unit.Alive || unit.FactionId == FactionId || !Battle.CanSee(FactionId, unit.Id))
                {
                    continue;
                }

                foreach (var building in _ownBuildings)
                {
                    if (GapTo(unit.Position, building) > Difficulty.DefendRadius)
                    {
                        continue;
                    }

                    var distance = Vector2.DistanceSquared(unit.Position, home.Center);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        threat = unit.Position;
                        threatened = true;
                    }

                    break;
                }
            }

            if (!threatened)
            {
                foreach (var building in _ownBuildings)
                {
                    if (_lastHealth.TryGetValue(building.Id, out var before) && building.Health < before)
                    {
                        threat = building.Center;
                        threatened = true;
                        break;
                    }
                }
            }

            _lastHealth.Clear();
            foreach (var building in _ownBuildings)
            {
                _lastHealth[building.Id] = building.Health;
            }

            return threat;
        }

        // 建てる順番のうち、まだ持っていない最初の建物へ作業員を向かわせる。建てに向かっている間は、その費用を生産に使わせない。
        // 作業員が建てに向かっているか、建て始めた建物を建てていれば true。
        private bool Build(Game game, Building home)
        {
            _reserve.Clear();
            var step = CurrentStep();
            if (step == null || !Economy.Spec.TryFindBuilding(step, out var spec))
            {
                return BuilderWorking(game, null);
            }

            if (BuilderWorking(game, step))
            {
                // 払うのは作業員が着いて置いたときなので、置くまでは取り置く。
                var target = game.TryFindUnit(_builderId, out var builder) ? builder.CurrentOrder.Target : OrderTarget.None;
                if (target.Kind == OrderTargetKind.Point && game.BuildingAt(Cell.Containing(target.Point)) == null)
                {
                    Reserve(spec.Cost);
                }

                return true;
            }

            if (Economy.MissingRequirement(game, FactionId, spec.Requires) != null || !game.Setup.Orders.Contains(RtsEconomy.BuildKindId))
            {
                return false;
            }

            var worker = PickWorker();
            if (!Affordable(game, spec.Cost))
            {
                // 建てる作業員がいないのに取り置くと、作業員を作る費用まで塞いで二度と動けなくなる。
                if (worker != null)
                {
                    Reserve(spec.Cost);
                }

                return false;
            }

            if (worker == null || !TryFindPlace(game, home, step, out var origin))
            {
                return false;
            }

            _group.Clear();
            _group.Add(worker);
            Issue(game, _group, new Order(RtsEconomy.BuildKindId, OrderTarget.AtCell(origin), step));
            _builderId = worker.Id;
            Reserve(spec.Cost);
            return true;
        }

        // 同じ Id の建物を 2 度書いた順番は 2 つ目を求めるので、段ごとに要る数を数えながら、持っている数と比べる。
        private string CurrentStep()
        {
            _counts.Clear();
            foreach (var building in _ownBuildings)
            {
                _counts.TryGetValue(building.TypeId, out var have);
                _counts[building.TypeId] = have + 1;
            }

            var needed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var id in Difficulty.BuildOrder)
            {
                needed.TryGetValue(id, out var count);
                needed[id] = count + 1;
                _counts.TryGetValue(id, out var have);
                if (have < count + 1)
                {
                    return id;
                }
            }

            return null;
        }

        private bool BuilderWorking(Game game, string step)
        {
            if (_builderId == 0)
            {
                return false;
            }

            if (!game.TryFindUnit(_builderId, out var builder) || !builder.Alive || builder.CurrentOrder == null
                || builder.CurrentOrder.KindId != RtsEconomy.BuildKindId)
            {
                _builderId = 0;
                return false;
            }

            // 建て始めた建物の続きは、順番の段が先へ進んでいても建て終えさせる。
            return step == null || builder.CurrentOrder.Target.Kind == OrderTargetKind.Entity || builder.CurrentOrder.TypeId == step
                || game.BuildingAt(Cell.Containing(builder.CurrentOrder.Target.Point)) != null;
        }

        private Unit PickWorker()
        {
            Unit best = null;
            foreach (var unit in _own)
            {
                if (!IsWorker(unit) || unit.Id == _scoutId)
                {
                    continue;
                }

                // 荷を持たない者を先に選ぶ。運んでいる荷を受け取りの建物へ届けずに止めないため。
                if (best == null || (Economy.CarriedAmount(best.Id) > 0 && Economy.CarriedAmount(unit.Id) == 0))
                {
                    best = unit;
                }
            }

            return best;
        }

        // 自分が見ているマスのうち、拠点との間を 1 マス以上空けられるいちばん近い場所。建物と資源の置き場のまわりも 1 マス空ける。
        // 作業員とユニットが建物の間を通れなくならないようにするため。
        private bool TryFindPlace(Game game, Building home, string buildingId, out Cell origin)
        {
            var spec = game.Content.Buildings.Find(buildingId);
            origin = default;
            var bestGap = int.MaxValue;
            for (var y = 0; y + spec.Height <= game.Grid.Height; y++)
            {
                for (var x = 0; x + spec.Width <= game.Grid.Width; x++)
                {
                    var gap = RectGap(x, y, spec.Width, spec.Height, home);
                    if (gap < 1 || gap >= bestGap)
                    {
                        continue;
                    }

                    var cell = new Cell(x, y);
                    if (Battle.VisibilityAt(FactionId, cell) != CrowdVisibility.Visible
                        || !RoomAround(game, x, y, spec.Width, spec.Height)
                        || Economy.CanBuild(game, FactionId, buildingId, cell) != EconomyRefusal.None)
                    {
                        continue;
                    }

                    origin = cell;
                    bestGap = gap;
                }
            }

            return bestGap != int.MaxValue;
        }

        private static bool RoomAround(Game game, int x, int y, int width, int height)
        {
            for (var cy = y - 1; cy <= y + height; cy++)
            {
                for (var cx = x - 1; cx <= x + width; cx++)
                {
                    if (game.BuildingAt(new Cell(cx, cy)) != null)
                    {
                        return false;
                    }
                }
            }

            foreach (var site in game.Sites)
            {
                if (!site.Depleted && site.Cell.X >= x - 1 && site.Cell.X <= x + width && site.Cell.Y >= y - 1 && site.Cell.Y <= y + height)
                {
                    return false;
                }
            }

            return true;
        }

        // 列の空いた建物ごとに、数を重みで割った値がいちばん小さい種類を 1 つ入れる。
        // その建物が作れる種類が、作れる見込みのある種類の中でいちばん足りないのでなければ、その建物には入れずに待つ。
        // 作る建物を建てている途中か建てる順番に残っている種類も数えるのは、建つ前に他の種類で人口の上限を埋めてしまわないため。
        private void Produce(Game game)
        {
            _counts.Clear();
            foreach (var unit in _own)
            {
                _counts.TryGetValue(unit.TypeId, out var have);
                _counts[unit.TypeId] = have + 1;
            }

            _producible.Clear();
            foreach (var building in _ownBuildings)
            {
                foreach (var item in Economy.QueueOf(building.Id))
                {
                    _counts.TryGetValue(item, out var have);
                    _counts[item] = have + 1;
                }

                if (Economy.Spec.TryFindBuilding(building.TypeId, out var spec))
                {
                    _producible.UnionWith(spec.Produces);
                }
            }

            foreach (var buildingId in Difficulty.BuildOrder)
            {
                if (Economy.Spec.TryFindBuilding(buildingId, out var planned))
                {
                    _producible.UnionWith(planned.Produces);
                }
            }

            foreach (var building in _ownBuildings)
            {
                if (Economy.IsUnderConstruction(building.Id) || Economy.QueueOf(building.Id).Count > 0
                    || !Economy.Spec.TryFindBuilding(building.TypeId, out var spec))
                {
                    continue;
                }

                var lowest = float.MaxValue;
                AiMixSpec pick = null;
                var pickRatio = float.MaxValue;
                foreach (var mix in Difficulty.UnitMix)
                {
                    if (!_producible.Contains(mix.UnitId))
                    {
                        continue;
                    }

                    var ratio = Ratio(mix);
                    lowest = Math.Min(lowest, ratio);
                    if (ratio < pickRatio && Contains(spec.Produces, mix.UnitId))
                    {
                        pick = mix;
                        pickRatio = ratio;
                    }
                }

                if (pick == null || pickRatio > lowest || !Economy.Spec.TryFindUnit(pick.UnitId, out var unit) || !Affordable(game, unit.Cost))
                {
                    continue;
                }

                if (Economy.Produce(game, FactionId, building.Id, pick.UnitId) == EconomyRefusal.None)
                {
                    _counts.TryGetValue(pick.UnitId, out var have);
                    _counts[pick.UnitId] = have + 1;
                }
            }
        }

        private float Ratio(AiMixSpec mix)
        {
            _counts.TryGetValue(mix.UnitId, out var count);
            return count / mix.Weight;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            foreach (var each in ids)
            {
                if (each == id)
                {
                    return true;
                }
            }

            return false;
        }

        // 建てるために取り置いた分を除いて払えるか。
        private bool Affordable(Game game, IReadOnlyDictionary<string, int> cost)
        {
            var faction = game.FindFaction(FactionId);
            foreach (var entry in cost)
            {
                _reserve.TryGetValue(entry.Key, out var kept);
                if ((long)faction.StockOf(entry.Key) - kept < entry.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private void Reserve(IReadOnlyDictionary<string, int> cost)
        {
            foreach (var entry in cost)
            {
                _reserve.TryGetValue(entry.Key, out var kept);
                _reserve[entry.Key] = kept + entry.Value;
            }
        }

        // 命令の無い作業員を、見たことのある尽きていない置き場のうち拠点にいちばん近いものへ採りに行かせる。
        private void Gather(Game game, Building home, bool builderBusy)
        {
            if (!game.Setup.Orders.Contains(RtsEconomy.GatherKindId))
            {
                return;
            }

            ResourceSite best = null;
            var bestDistance = float.MaxValue;
            foreach (var site in game.Sites)
            {
                if (site.Depleted || Battle.VisibilityAt(FactionId, site.Cell) == CrowdVisibility.Unseen)
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(site.Cell.Center, home.Center);
                if (distance < bestDistance)
                {
                    best = site;
                    bestDistance = distance;
                }
            }

            _nothingToGather = best == null;
            if (best == null)
            {
                return;
            }

            _group.Clear();
            foreach (var unit in _own)
            {
                if (IsWorker(unit) && unit.CurrentOrder == null && unit.Id != _scoutId && !(builderBusy && unit.Id == _builderId))
                {
                    _group.Add(unit);
                }
            }

            Issue(game, _group, new Order(RtsEconomy.GatherKindId, OrderTarget.Entity(best.Id)));
        }

        // 兵を作る建物の集合地点を、兵を集める場所にそろえる。
        private void SetRallies(Game game)
        {
            foreach (var building in _ownBuildings)
            {
                if (!Economy.Spec.TryFindBuilding(building.TypeId, out var spec) || !ProducesFighters(spec))
                {
                    continue;
                }

                var rally = Economy.RallyOf(building.Id);
                if (rally.Kind != OrderTargetKind.Point || Vector2.Distance(rally.Point, Rally) > 0.5f)
                {
                    Economy.SetRally(game, FactionId, building.Id, OrderTarget.At(Rally));
                }
            }
        }

        private bool ProducesFighters(BuildingEconomySpec spec)
        {
            foreach (var unitId in spec.Produces)
            {
                if (!Economy.Spec.TryFindWorker(unitId, out _))
                {
                    return true;
                }
            }

            return false;
        }

        // 偵察のユニットを、まだ見ていない敵の始めの場所へ近い順に回らせ、兵を集める場所へ戻す。戻るか倒されたら、もう偵察しない。
        private void Scout(Game game, Building home)
        {
            if (Difficulty.ScoutUnitId.Length == 0 || _scoutDone)
            {
                return;
            }

            if (_scoutId != 0)
            {
                if (!game.TryFindUnit(_scoutId, out var scout) || !scout.Alive || scout.CurrentOrder == null)
                {
                    _scoutDone = true;
                    _scoutId = 0;
                }

                return;
            }

            if (game.Tick < _scoutTick || !game.Setup.Orders.Contains(BattleOrders.MoveId))
            {
                return;
            }

            Unit picked = null;
            foreach (var unit in _own)
            {
                if (unit.TypeId != Difficulty.ScoutUnitId || _attackers.Contains(unit.Id) || unit.Id == _builderId)
                {
                    continue;
                }

                if (picked == null || (picked.CurrentOrder != null && unit.CurrentOrder == null))
                {
                    picked = unit;
                }
            }

            if (picked == null)
            {
                return;
            }

            var route = new List<EnemyStart>();
            foreach (var start in _starts)
            {
                if (!start.Checked)
                {
                    route.Add(start);
                }
            }

            if (route.Count == 0)
            {
                _scoutDone = true;
                return;
            }

            route.Sort((a, b) => Vector2.DistanceSquared(a.Point, home.Center).CompareTo(Vector2.DistanceSquared(b.Point, home.Center)));
            _group.Clear();
            _group.Add(picked);
            for (var i = 0; i < route.Count; i++)
            {
                Issue(game, _group, BattleOrders.Move(route[i].Point), i > 0);
            }

            Issue(game, _group, BattleOrders.Move(Rally), true);
            _scoutId = picked.Id;
            _retreating.Remove(picked.Id);
        }

        private void LeadArmy(Game game, Building home, bool threatened, Vector2 threat)
        {
            // 採る置き場の無い作業員も兵に入れる。命令の無いまま立つ作業員は押しのけられず、兵の通り道を塞いで攻めを止めるため。
            var army = new List<Unit>();
            foreach (var unit in _own)
            {
                if (unit.Id != _scoutId && (!IsWorker(unit) || (_nothingToGather && unit.Id != _builderId)) && Battle.Combat.ForUnit(unit.TypeId).Weapon != null)
                {
                    army.Add(unit);
                }
            }

            Prune(_attackers, army);
            Prune(_retreating, army);

            // 弱った兵を攻めから外し、兵を集める場所へ引かせる。
            _group.Clear();
            foreach (var unit in army)
            {
                if (_attackers.Contains(unit.Id) && Weak(unit))
                {
                    _attackers.Remove(unit.Id);
                    _retreating.Add(unit.Id);
                    _group.Add(unit);
                }
                else if (_retreating.Contains(unit.Id) && !Weak(unit))
                {
                    _retreating.Remove(unit.Id);
                }
            }

            Issue(game, _group, BattleOrders.Move(Rally));

            if (threatened)
            {
                // 攻めに出た兵も呼び戻す。拠点を失うと負けるため。
                Defending = true;
                _attackers.Clear();
                _group.Clear();
                foreach (var unit in army)
                {
                    if (!Heading(unit, BattleOrders.AttackMoveId, threat))
                    {
                        _group.Add(unit);
                    }
                }

                Issue(game, _group, BattleOrders.AttackMove(threat));
                return;
            }

            Defending = false;
            if (_attackers.Count > 0)
            {
                Press(game, home, army);
            }
            else if (game.Tick >= _nextAttackTick)
            {
                Launch(game, home, army);
            }

            // 命令の無い残りの兵を、兵を集める場所へ集める。
            _group.Clear();
            foreach (var unit in army)
            {
                if (!_attackers.Contains(unit.Id) && unit.CurrentOrder == null && Vector2.Distance(unit.Position, Rally) > _sameSpot)
                {
                    _group.Add(unit);
                }
            }

            Issue(game, _group, BattleOrders.Move(Rally));
        }

        private void Launch(Game game, Building home, List<Unit> army)
        {
            _group.Clear();
            foreach (var unit in army)
            {
                if (!_retreating.Contains(unit.Id) && !Weak(unit))
                {
                    _group.Add(unit);
                }
            }

            // 人口が上限に達していれば、決めた数に届かなくても攻める。弱った兵が人口を埋めたまま、攻めに出られなくならないようにするため。
            var full = Economy != null
                && Economy.PopulationUsed(game, FactionId) + Economy.PopulationQueued(game, FactionId) >= Economy.PopulationCap(game, FactionId);
            if (_group.Count == 0 || (_group.Count < Difficulty.AttackArmySize && !full) || !TryPickTarget(home, out var target))
            {
                return;
            }

            foreach (var unit in _group)
            {
                _attackers.Add(unit.Id);
            }

            Issue(game, _group, BattleOrders.AttackMove(target));
            _nextAttackTick = game.Tick + _attackIntervalTicks;
        }

        // 攻めに出た兵を、いま選んだ攻める先へ向け直す。攻める先が無くなれば兵を集める場所へ戻す。
        private void Press(Game game, Building home, List<Unit> army)
        {
            _group.Clear();
            if (!TryPickTarget(home, out var target))
            {
                foreach (var unit in army)
                {
                    if (_attackers.Contains(unit.Id))
                    {
                        _group.Add(unit);
                    }
                }

                _attackers.Clear();
                Issue(game, _group, BattleOrders.Move(Rally));
                return;
            }

            // 後から生まれた兵も攻めに加える。加えないと、攻めに出た兵が残っている間は新しい兵が集まる場所で遊び、攻めが細っていくため。
            foreach (var unit in army)
            {
                if (!_attackers.Contains(unit.Id) && !_retreating.Contains(unit.Id) && !Weak(unit))
                {
                    _attackers.Add(unit.Id);
                }
            }

            foreach (var unit in army)
            {
                if (_attackers.Contains(unit.Id) && !Heading(unit, BattleOrders.AttackMoveId, target))
                {
                    _group.Add(unit);
                }
            }

            Issue(game, _group, BattleOrders.AttackMove(target));
        }

        // 覚えている敵の建物、まだ見ていない敵の始めの場所、最後に見た敵の順に探す。
        private bool TryPickTarget(Building home, out Vector2 target)
        {
            KnownBuilding best = null;
            var bestDistance = float.MaxValue;
            foreach (var known in _known.Values)
            {
                var distance = Vector2.DistanceSquared(known.Center, home.Center);
                bool better;
                if (best == null)
                {
                    better = true;
                }
                else if (Difficulty.AttackTarget == AiAttackTarget.Base && known.Spec.IsBase != best.Spec.IsBase)
                {
                    better = known.Spec.IsBase;
                }
                else
                {
                    better = distance < bestDistance;
                }

                if (better)
                {
                    best = known;
                    bestDistance = distance;
                }
            }

            if (best != null)
            {
                target = best.Center;
                return true;
            }

            var found = false;
            target = default;
            bestDistance = float.MaxValue;
            foreach (var start in _starts)
            {
                var distance = Vector2.DistanceSquared(start.Point, home.Center);
                if (!start.Checked && distance < bestDistance)
                {
                    target = start.Point;
                    bestDistance = distance;
                    found = true;
                }
            }

            if (!found && _hasLastSeenEnemy)
            {
                target = _lastSeenEnemy;
                found = true;
            }

            return found;
        }

        private bool Weak(Unit unit)
        {
            return unit.Health < Difficulty.RetreatHealth * unit.Spec.MaxHealth;
        }

        private bool IsWorker(Unit unit)
        {
            return Economy != null && Economy.Spec.TryFindWorker(unit.TypeId, out _);
        }

        private void Prune(HashSet<int> ids, List<Unit> army)
        {
            _gone.Clear();
            foreach (var id in ids)
            {
                var found = false;
                foreach (var unit in army)
                {
                    if (unit.Id == id)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                ids.Remove(id);
            }
        }

        private void Issue(Game game, List<Unit> units, Order order, bool queued = false)
        {
            if (units.Count == 0 || !game.Setup.Orders.Contains(order.KindId))
            {
                return;
            }

            var ids = new int[units.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = units[i].Id;
            }

            var command = new Command(FactionId, ids, order, queued);
            game.Issue(command);
            _commands.Add(command);
        }

        private sealed class KnownBuilding
        {
            public KnownBuilding(int id, BuildingSpec spec, Cell cell)
            {
                Id = id;
                Spec = spec;
                Cell = cell;
            }

            public int Id { get; }

            public BuildingSpec Spec { get; }

            public Cell Cell { get; }

            public Vector2 Center => new Vector2(Cell.X + (Spec.Width * 0.5f), Cell.Y + (Spec.Height * 0.5f));
        }

        private sealed class EnemyStart
        {
            public EnemyStart(Vector2 point)
            {
                Point = point;
            }

            public Vector2 Point { get; }

            // 始めの場所を見たか。見て建物が無ければ、そこは攻める先にしない。
            public bool Checked { get; set; }
        }
    }
}
