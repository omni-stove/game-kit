using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 1 つの試合。固定の刻み (rules の ticksPerSecond) でだけ進み、同じ内容・同じ setup・同じ命令の並びなら同じ結果になる。
    // 同じ結果にするため、乱数は種から回す BehaviorRandom だけを使い、ユニットや建物は Id の順の一覧で回し、命令は出した順に次の刻みの頭で入れる。
    public sealed class Game
    {
        private readonly List<Unit> _units = new List<Unit>();
        private readonly List<Building> _buildings = new List<Building>();
        private readonly List<ResourceSite> _sites = new List<ResourceSite>();
        private readonly List<FactionState> _factions = new List<FactionState>();
        private readonly Dictionary<int, Unit> _unitsById = new Dictionary<int, Unit>();
        private readonly Dictionary<int, Building> _buildingsById = new Dictionary<int, Building>();
        private readonly Dictionary<int, ResourceSite> _sitesById = new Dictionary<int, ResourceSite>();
        private readonly Dictionary<string, FactionState> _factionsById = new Dictionary<string, FactionState>(StringComparer.Ordinal);
        private readonly List<IDefeatCondition> _defeat = new List<IDefeatCondition>();
        private readonly List<Command> _pending = new List<Command>();
        private readonly List<MatchEvent> _events = new List<MatchEvent>();

        private int _nextId = 1;
        private int _lastStepEvents;
        private double _carrySeconds;
        private bool _stepping;

        public Game(Content content, MatchSetup setup)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Setup = setup ?? throw new ArgumentNullException(nameof(setup));
            Map = setup.MapId == null ? content.Maps[0] : content.FindMap(setup.MapId);
            Grid = Map.Terrain.Select((terrainId, _) => content.Terrain.Find(terrainId));
            Random = new BehaviorRandom(setup.Seed);

            foreach (var spec in content.Rules.Defeat)
            {
                _defeat.Add(setup.Defeats.Create(spec));
            }

            foreach (var site in Map.Sites)
            {
                var placed = new ResourceSite(_nextId++, site);
                _sites.Add(placed);
                _sitesById.Add(placed.Id, placed);
            }

            foreach (var start in Map.Starts)
            {
                var faction = new FactionState(content.Factions.Find(start.FactionId), content.Rules.StartingStock);
                _factions.Add(faction);
                _factionsById.Add(faction.Id, faction);
            }

            // 始めの配置は MapCheck が確かめ済みなので、PlaceBuilding・SpawnUnit の検査とイベントを通さずに置く。
            foreach (var start in Map.Starts)
            {
                foreach (var placement in start.Buildings)
                {
                    AddBuilding(new Building(_nextId++, content.Buildings.Find(placement.TypeId), start.FactionId, placement.Cell));
                }

                foreach (var placement in start.Units)
                {
                    AddUnit(new Unit(_nextId++, content.Units.Find(placement.TypeId), start.FactionId, placement.Cell.Center));
                }
            }
        }

        public Content Content { get; }

        public MatchSetup Setup { get; }

        public MapSpec Map { get; }

        // マップの地形をマスごとの種類に引いたもの。試合の間は変わらない。
        public CellGrid<TerrainSpec> Grid { get; }

        // 命令の種類や仕組みが使う乱数。System.Random は実行環境で並びが変わりうるので使わない。
        public BehaviorRandom Random { get; }

        // 進めた刻みの数。0 は始める前。
        public int Tick { get; private set; }

        public float TickSeconds => Content.Rules.TickSeconds;

        public bool Ended { get; private set; }

        // 勝った陣営。引き分けか、終わっていなければ null。
        public string WinnerId { get; private set; }

        public IReadOnlyList<Unit> Units => _units;

        public IReadOnlyList<Building> Buildings => _buildings;

        public IReadOnlyList<ResourceSite> Sites => _sites;

        public IReadOnlyList<FactionState> Factions => _factions;

        // 最後に進めた刻みのイベントと、その後に刻みの外 (Damage を直に呼んだときなど) で起きたイベント。
        // 次の刻みの頭で、前の刻みのイベントだけを外す。刻みの外で起きたことを、読まれる前に消さないため。
        public IReadOnlyList<MatchEvent> Events => _events;

        // 最後に前の刻みのイベントを外した刻み。Advance で進めた 2 刻み目以降は外さないので、ここは変わらない。
        // 自分のイベントを持つ仕組み (RtsEconomy など) が、Events と同じ刻みで前の刻みの分を外すために読む。
        public int EventsClearedTick { get; private set; }

        // 刻みを進めている途中か。刻みの外で起きたイベントを、次の刻みの頭で外さずに残すために、仕組みが読む。
        public bool Stepping => _stepping;

        // 次の刻みの頭で入れる。刻みの途中で出しても、その刻みの結果は変わらない。
        public void Issue(Command command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (!Setup.Orders.Contains(command.Order.KindId))
            {
                throw new ArgumentException(
                    "the order kind '" + command.Order.KindId + "' is not registered (known: " + string.Join(", ", Setup.Orders.Ids) + ")", nameof(command));
            }

            if (!_factionsById.ContainsKey(command.FactionId))
            {
                throw new ArgumentException("the faction '" + command.FactionId + "' is not in this match", nameof(command));
            }

            _pending.Add(command);
        }

        // 描画のフレームの長さを受け取り、溜まった分だけ刻みを進めて、進めた刻みの数を返す。
        public int Advance(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be a non-negative finite number");
            }

            _carrySeconds += seconds;
            var tick = (double)Content.Rules.TickSeconds;
            var steps = 0;
            while (_carrySeconds >= tick && steps < Content.Rules.MaxCatchUpTicks && !Ended)
            {
                _carrySeconds -= tick;
                // 2 刻み目以降は前の刻みのイベントを残す。呼ぶ側は Advance の後にまとめて Events を読むため。
                Step(steps == 0);
                steps++;
            }

            // 上限で止めた分を持ち越すと、次のフレームも上限まで回り続けるので捨てる。
            if (_carrySeconds >= tick)
            {
                _carrySeconds %= tick;
            }

            return steps;
        }

        public void Step()
        {
            Step(true);
        }

        private void Step(bool clearPrevious)
        {
            if (Ended)
            {
                return;
            }

            if (_stepping)
            {
                throw new InvalidOperationException("Step must not be called from inside a step");
            }

            _stepping = true;
            try
            {
                if (clearPrevious)
                {
                    _events.RemoveRange(0, _lastStepEvents);
                }

                Tick++;
                if (clearPrevious)
                {
                    EventsClearedTick = Tick;
                }

                ApplyCommands();
                StepOrders();
                foreach (var system in Setup.Systems)
                {
                    system.Advance(this);
                }

                RemoveDead();
                CheckDefeat();
            }
            finally
            {
                _lastStepEvents = _events.Count;
                _stepping = false;
            }
        }

        public bool TryFindUnit(int id, out Unit unit)
        {
            return _unitsById.TryGetValue(id, out unit);
        }

        public bool TryFindBuilding(int id, out Building building)
        {
            return _buildingsById.TryGetValue(id, out building);
        }

        public bool TryFindSite(int id, out ResourceSite site)
        {
            return _sitesById.TryGetValue(id, out site);
        }

        public FactionState FindFaction(string factionId)
        {
            if (factionId == null)
            {
                throw new ArgumentNullException(nameof(factionId));
            }

            if (!_factionsById.TryGetValue(factionId, out var faction))
            {
                throw new ArgumentOutOfRangeException(nameof(factionId), factionId, "the faction is not in this match");
            }

            return faction;
        }

        // 生きている建物が占めていれば、その建物。
        public Building BuildingAt(Cell cell)
        {
            foreach (var building in _buildings)
            {
                if (building.Alive && building.Covers(cell))
                {
                    return building;
                }
            }

            return null;
        }

        // 地形が通れて、建物が占めていないマス。
        public bool IsOpen(Cell cell)
        {
            return Grid.Is(cell, terrain => terrain.Passable) && BuildingAt(cell) == null;
        }

        public bool CanPlace(string buildingId, Cell origin)
        {
            var spec = Content.Buildings.Find(buildingId);
            for (var y = origin.Y; y < origin.Y + spec.Height; y++)
            {
                for (var x = origin.X; x < origin.X + spec.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!Grid.Is(cell, terrain => terrain.Buildable) || BuildingAt(cell) != null)
                    {
                        return false;
                    }
                }
            }

            foreach (var site in _sites)
            {
                if (!site.Depleted && spec.Covers(origin, site.Cell))
                {
                    return false;
                }
            }

            return true;
        }

        public Unit SpawnUnit(string unitId, string factionId, Vector2 position)
        {
            var spec = Content.Units.Find(unitId);
            CheckFaction(factionId);
            if (!IsOpen(Cell.Containing(position)))
            {
                throw new ArgumentException("the unit cannot stand at " + position + ", which is not open ground", nameof(position));
            }

            var unit = new Unit(_nextId++, spec, factionId, position);
            AddUnit(unit);
            Emit(MatchEventKind.UnitSpawned, unit.Id, factionId, spec.Id);
            return unit;
        }

        public Building PlaceBuilding(string buildingId, string factionId, Cell origin)
        {
            CheckFaction(factionId);
            if (!CanPlace(buildingId, origin))
            {
                throw new ArgumentException("the building '" + buildingId + "' cannot be placed at " + origin, nameof(origin));
            }

            var building = new Building(_nextId++, Content.Buildings.Find(buildingId), factionId, origin);
            AddBuilding(building);
            Emit(MatchEventKind.BuildingPlaced, building.Id, factionId, building.TypeId);
            return building;
        }

        // ユニットか建物の体力を減らす。体力が尽きたらそのときに壊れたイベントを出し、刻みの終わりに一覧から外す。
        // 相手が見つからないか既に壊れていれば何もせず false を返す。同じ刻みに 2 つの攻撃が重なっても、壊れたイベントを 1 度にするため。
        public bool Damage(int entityId, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            if (_unitsById.TryGetValue(entityId, out var unit))
            {
                if (!unit.Alive)
                {
                    return false;
                }

                unit.Health = Math.Max(0, unit.Health - amount);
                if (!unit.Alive)
                {
                    unit.ClearOrders();
                    Emit(MatchEventKind.UnitDestroyed, unit.Id, unit.FactionId, unit.TypeId);
                }

                return true;
            }

            if (_buildingsById.TryGetValue(entityId, out var building))
            {
                if (!building.Alive)
                {
                    return false;
                }

                building.Health = Math.Max(0, building.Health - amount);
                if (!building.Alive)
                {
                    Emit(MatchEventKind.BuildingDestroyed, building.Id, building.FactionId, building.TypeId);
                }

                return true;
            }

            return false;
        }

        // 体力を最大まで戻す範囲で足す。
        public bool Heal(int entityId, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            if (_unitsById.TryGetValue(entityId, out var unit) && unit.Alive)
            {
                unit.Health = (int)Math.Min(unit.Spec.MaxHealth, (long)unit.Health + amount);
                return true;
            }

            if (_buildingsById.TryGetValue(entityId, out var building) && building.Alive)
            {
                building.Health = (int)Math.Min(building.Spec.MaxHealth, (long)building.Health + amount);
                return true;
            }

            return false;
        }

        // 置き場から最大 amount を採り、採れた量を返す。尽きた刻みに SiteDepleted を出す。
        public int TakeFromSite(int siteId, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            if (!_sitesById.TryGetValue(siteId, out var site) || site.Depleted)
            {
                return 0;
            }

            var taken = Math.Min(amount, site.Remaining);
            site.Remaining -= taken;
            if (site.Depleted)
            {
                Emit(MatchEventKind.SiteDepleted, site.Id, null, site.ResourceId);
            }

            return taken;
        }

        public void AddStock(string factionId, string resourceId, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative; use TrySpend to take resources");
            }

            var faction = FindFaction(factionId);
            Content.Resources.Find(resourceId);
            faction.SetStock(resourceId, (int)Math.Min(int.MaxValue, (long)faction.StockOf(resourceId) + amount));
        }

        // 足りなければ何も減らさず false を返す。
        public bool TrySpend(string factionId, IReadOnlyDictionary<string, int> cost)
        {
            if (cost == null)
            {
                throw new ArgumentNullException(nameof(cost));
            }

            var faction = FindFaction(factionId);
            foreach (var entry in cost)
            {
                Content.Resources.Find(entry.Key);
                if (entry.Value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(cost), entry.Value, "the cost of '" + entry.Key + "' must not be negative");
                }

                if (faction.StockOf(entry.Key) < entry.Value)
                {
                    return false;
                }
            }

            foreach (var entry in cost)
            {
                faction.SetStock(entry.Key, faction.StockOf(entry.Key) - entry.Value);
            }

            return true;
        }

        private void ApplyCommands()
        {
            // 命令の種類が Accepts の中で別の命令を出しても、この刻みの並びを変えないよう写してから回す。
            var commands = _pending.ToArray();
            _pending.Clear();
            foreach (var command in commands)
            {
                var kind = Setup.Orders.Find(command.Order.KindId);
                foreach (var unitId in command.UnitIds)
                {
                    if (!_unitsById.TryGetValue(unitId, out var unit) || !unit.Alive || unit.FactionId != command.FactionId)
                    {
                        continue;
                    }

                    if (!kind.Accepts(this, unit, command.Order))
                    {
                        Emit(MatchEventKind.OrderRefused, unit.Id, unit.FactionId, kind.Id);
                        continue;
                    }

                    if (command.Queued)
                    {
                        unit.QueueOrder(command.Order);
                    }
                    else
                    {
                        unit.ReplaceOrders(command.Order);
                    }
                }
            }
        }

        private void StepOrders()
        {
            // この刻みに生まれたユニットは次の刻みから動かす。生まれた順で動く数が変わらないようにするため。
            var count = _units.Count;
            for (var i = 0; i < count; i++)
            {
                var unit = _units[i];
                var order = unit.CurrentOrder;
                if (!unit.Alive || order == null)
                {
                    continue;
                }

                var kind = Setup.Orders.Find(order.KindId);
                var status = kind.Advance(this, unit, order);

                // 種類が Step の中でユニットの列を入れ替えていたら、終わった命令は既に列に無い。
                if (!unit.Alive || unit.CurrentOrder != order)
                {
                    continue;
                }

                unit.OrderTicks++;
                if (status == OrderStatus.Running)
                {
                    continue;
                }

                unit.FinishOrder();
                Emit(status == OrderStatus.Done ? MatchEventKind.OrderDone : MatchEventKind.OrderFailed, unit.Id, unit.FactionId, kind.Id);
            }
        }

        private void RemoveDead()
        {
            for (var i = _units.Count - 1; i >= 0; i--)
            {
                if (!_units[i].Alive)
                {
                    _unitsById.Remove(_units[i].Id);
                    _units.RemoveAt(i);
                }
            }

            for (var i = _buildings.Count - 1; i >= 0; i--)
            {
                if (!_buildings[i].Alive)
                {
                    _buildingsById.Remove(_buildings[i].Id);
                    _buildings.RemoveAt(i);
                }
            }
        }

        // 同じ刻みに負けた陣営は、同時に負けたものとして扱う。調べる順で勝ち負けが変わらないよう、全部を調べてから終わりを決める。
        private void CheckDefeat()
        {
            foreach (var faction in _factions)
            {
                if (faction.Defeated)
                {
                    continue;
                }

                foreach (var condition in _defeat)
                {
                    if (condition.IsDefeated(this, faction.Id))
                    {
                        faction.DefeatedTick = Tick;
                        Emit(MatchEventKind.FactionDefeated, 0, faction.Id, null);
                        break;
                    }
                }
            }

            FactionState last = null;
            var standing = 0;
            foreach (var faction in _factions)
            {
                if (!faction.Defeated)
                {
                    standing++;
                    last = faction;
                }
            }

            if (standing <= 1)
            {
                Ended = true;
                WinnerId = last?.Id;
                Emit(MatchEventKind.Ended, 0, WinnerId, null);
            }
        }

        private void CheckFaction(string factionId)
        {
            FindFaction(factionId);
        }

        private void AddUnit(Unit unit)
        {
            _units.Add(unit);
            _unitsById.Add(unit.Id, unit);
        }

        private void AddBuilding(Building building)
        {
            _buildings.Add(building);
            _buildingsById.Add(building.Id, building);
        }

        private void Emit(MatchEventKind kind, int entityId, string factionId, string typeId)
        {
            _events.Add(new MatchEvent(kind, Tick, entityId, factionId, typeId));
        }
    }
}
