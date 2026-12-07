using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 1 つの試合の経済 (作業員の荷・建てている建物・建物ごとの生産の列と集合地点)。
    // MatchSetup の systems に入れて刻みごとに生産を進め、RegisterOrders で採集と建設の命令を足す。1 つの試合にだけ使う。
    // 名前に Rts を付けるのは、GameKit.Core の Economy と両方の名前空間を使うファイルで取り違えないため。
    public sealed class RtsEconomy : IMatchSystem
    {
        public const string GatherKindId = "gather";
        public const string BuildKindId = "build";

        private readonly Dictionary<int, Construction> _construction = new Dictionary<int, Construction>();
        private readonly Dictionary<int, Production> _production = new Dictionary<int, Production>();
        private readonly Dictionary<int, Cargo> _cargo = new Dictionary<int, Cargo>();
        private readonly Dictionary<string, int> _committed = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<EconomyEvent> _events = new List<EconomyEvent>();
        private readonly List<int> _gone = new List<int>();

        private Game _game;
        private int _eventsTick = -1;
        private int _lastStepEvents;

        public RtsEconomy(Content content, RtsEconomySpec spec = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Spec = spec ?? RtsEconomySpec.Default;
            var problem = EconomyCheck.Find(Spec, content.Resources, content.Units, content.Buildings);
            if (problem != null)
            {
                throw new ArgumentException("economy " + problem.Item + ": " + problem.Problem, nameof(spec));
            }
        }

        public Content Content { get; }

        public RtsEconomySpec Spec { get; }

        // Game.Events と同じく、最後に進めた刻み (Advance で何刻みも進めたならそのすべて) のイベントと、その後に刻みの外で起きたイベント。
        // 次に Game が前の刻みのイベントを外す刻みで、前の刻みの分だけを外す。読まれる前に消さないため。
        public IReadOnlyList<EconomyEvent> Events => _events;

        public OrderKinds RegisterOrders(OrderKinds kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            return kinds.Register(new GatherKind(this)).Register(new BuildKind(this));
        }

        public void Advance(Game game)
        {
            Bind(game);
            Rotate(game);
            Forget(game);
            StepProduction(game);
        }

        public bool IsUnderConstruction(int buildingId)
        {
            return _construction.ContainsKey(buildingId);
        }

        // 建て終えた割合 (0〜1)。建てていない建物は 1。
        public float ConstructionProgress(int buildingId)
        {
            return _construction.TryGetValue(buildingId, out var construction) ? (float)construction.Progress / construction.Total : 1f;
        }

        public int CarriedAmount(int unitId)
        {
            return _cargo.TryGetValue(unitId, out var cargo) ? cargo.Amount : 0;
        }

        // 運んでいる資源の Id。何も持っていなければ null。
        public string CarriedResource(int unitId)
        {
            return _cargo.TryGetValue(unitId, out var cargo) ? cargo.ResourceId : null;
        }

        public IReadOnlyList<string> QueueOf(int buildingId)
        {
            return _production.TryGetValue(buildingId, out var production) ? production.Items.AsReadOnly() : (IReadOnlyList<string>)Array.Empty<string>();
        }

        // 列の先頭を作り終えた割合 (0〜1)。列が空なら 0。
        public float ProductionProgress(int buildingId)
        {
            if (!_production.TryGetValue(buildingId, out var production) || production.Items.Count == 0)
            {
                return 0f;
            }

            return (float)production.Progress / TicksOfUnit(production.Items[0]);
        }

        public OrderTarget RallyOf(int buildingId)
        {
            return _production.TryGetValue(buildingId, out var production) ? production.Rally : OrderTarget.None;
        }

        // 生きているユニットが使う人口。
        public int PopulationUsed(Game game, string factionId)
        {
            Bind(game);
            game.FindFaction(factionId);
            var used = 0;
            foreach (var unit in game.Units)
            {
                if (unit.Alive && unit.FactionId == factionId)
                {
                    used += PopulationOf(unit.TypeId);
                }
            }

            return used;
        }

        // 生産の列に入っているユニットが使う人口。
        public int PopulationQueued(Game game, string factionId)
        {
            Bind(game);
            game.FindFaction(factionId);
            var queued = 0;
            foreach (var building in game.Buildings)
            {
                if (building.Alive && building.FactionId == factionId && _production.TryGetValue(building.Id, out var production))
                {
                    foreach (var item in production.Items)
                    {
                        queued += PopulationOf(item);
                    }
                }
            }

            return queued;
        }

        // 建て終えた建物が足す人口の、MaxPopulation を超えない合計。
        public int PopulationCap(Game game, string factionId)
        {
            Bind(game);
            game.FindFaction(factionId);
            long cap = 0;
            foreach (var building in game.Buildings)
            {
                if (IsFinishedOf(building, factionId) && Spec.TryFindBuilding(building.TypeId, out var spec))
                {
                    cap += spec.Population;
                }
            }

            return (int)Math.Min(Spec.MaxPopulation, cap);
        }

        // 陣営が建て終えた形で持っていない、要る建物の最初の Id。全部あれば null。
        public string MissingRequirement(Game game, string factionId, IReadOnlyList<string> requires)
        {
            Bind(game);
            if (requires == null)
            {
                throw new ArgumentNullException(nameof(requires));
            }

            game.FindFaction(factionId);
            foreach (var id in requires)
            {
                var found = false;
                foreach (var building in game.Buildings)
                {
                    if (building.TypeId == id && IsFinishedOf(building, factionId))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    return id;
                }
            }

            return null;
        }

        // 作業員がその場所に建てられるか。払うのは作業員が着いて置いたとき。
        public EconomyRefusal CanBuild(Game game, string factionId, string buildingId, Cell origin)
        {
            return CanBuild(game, factionId, buildingId, origin, 0);
        }

        public EconomyRefusal CanProduce(Game game, string factionId, int buildingId, string unitId)
        {
            return CheckProduce(game, factionId, buildingId, unitId, out _, out _);
        }

        // 費用をすぐに払って列の後ろに入れる。断ったら何も払わない。
        public EconomyRefusal Produce(Game game, string factionId, int buildingId, string unitId)
        {
            var refusal = CheckProduce(game, factionId, buildingId, unitId, out var building, out var unit);
            if (refusal != EconomyRefusal.None)
            {
                return refusal;
            }

            if (!game.TrySpend(factionId, unit.Cost))
            {
                return EconomyRefusal.NotEnoughResources;
            }

            ProductionOf(building.Id).Items.Add(unit.UnitId);
            return EconomyRefusal.None;
        }

        // 列の最後のものを外し、払った費用を全部返す。先頭なら作りかけの分も捨てる。
        public EconomyRefusal CancelLast(Game game, string factionId, int buildingId)
        {
            var refusal = CheckOwned(game, factionId, buildingId, out _);
            if (refusal != EconomyRefusal.None)
            {
                return refusal;
            }

            if (!_production.TryGetValue(buildingId, out var production) || production.Items.Count == 0)
            {
                return EconomyRefusal.QueueEmpty;
            }

            var last = production.Items.Count - 1;
            Spec.TryFindUnit(production.Items[last], out var unit);
            production.Items.RemoveAt(last);
            if (last == 0)
            {
                production.Progress = 0;
                production.Blocked = false;
            }

            foreach (var entry in unit.Cost)
            {
                game.AddStock(factionId, entry.Key, entry.Value);
            }

            return EconomyRefusal.None;
        }

        // 作ったユニットを向かわせる先。None で消す。作業員を置き場へ向けると、作った作業員はそこで採集を始める。
        public EconomyRefusal SetRally(Game game, string factionId, int buildingId, OrderTarget rally)
        {
            var refusal = CheckOwned(game, factionId, buildingId, out _);
            if (refusal != EconomyRefusal.None)
            {
                return refusal;
            }

            ProductionOf(buildingId).Rally = rally;
            return EconomyRefusal.None;
        }

        internal void Bind(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (_game == null)
            {
                if (!ReferenceEquals(game.Content, Content))
                {
                    throw new ArgumentException("the game was built from other content than this economy", nameof(game));
                }

                _game = game;
            }
            else if (!ReferenceEquals(_game, game))
            {
                throw new ArgumentException("this economy already belongs to another game; make one economy per match", nameof(game));
            }
        }

        internal EconomyRefusal CanBuild(Game game, string factionId, string buildingId, Cell origin, int builderId)
        {
            Bind(game);
            game.FindFaction(factionId);
            if (!Content.Buildings.Contains(buildingId))
            {
                return EconomyRefusal.UnknownBuilding;
            }

            if (!Spec.TryFindBuilding(buildingId, out var spec))
            {
                return EconomyRefusal.CannotBuild;
            }

            if (MissingRequirement(game, factionId, spec.Requires) != null)
            {
                return EconomyRefusal.MissingRequirement;
            }

            var faction = game.FindFaction(factionId);
            foreach (var entry in spec.Cost)
            {
                if (faction.StockOf(entry.Key) < entry.Value)
                {
                    return EconomyRefusal.NotEnoughResources;
                }
            }

            return CanPlace(game, buildingId, origin, builderId) ? EconomyRefusal.None : EconomyRefusal.CannotPlace;
        }

        // 確かめ直してから払って置き、建てている途中にする。置いたばかりの建物は体力 1 から始まり、建てるにつれて増える。
        internal EconomyRefusal StartBuilding(Game game, Unit builder, string buildingId, Cell origin, out Building building)
        {
            building = null;
            var refusal = CanBuild(game, builder.FactionId, buildingId, origin, builder.Id);
            if (refusal != EconomyRefusal.None)
            {
                return refusal;
            }

            Spec.TryFindBuilding(buildingId, out var spec);
            if (!game.TrySpend(builder.FactionId, spec.Cost))
            {
                return EconomyRefusal.NotEnoughResources;
            }

            building = game.PlaceBuilding(buildingId, builder.FactionId, origin);
            var construction = new Construction(FixedStep.TicksFor(spec.Seconds, Content.Rules.TicksPerSecond));
            building.Health = construction.HealthAt(0, building.Spec.MaxHealth);
            _construction.Add(building.Id, construction);
            return EconomyRefusal.None;
        }

        // 作業員 1 人の 1 刻み分だけ建てる。建て終えたら true。
        internal bool Work(Game game, Building building)
        {
            if (!_construction.TryGetValue(building.Id, out var construction))
            {
                return true;
            }

            var max = building.Spec.MaxHealth;
            var before = construction.HealthAt(construction.Progress, max);
            construction.Progress++;
            var gain = construction.HealthAt(construction.Progress, max) - before;
            building.Health = (int)Math.Min(max, (long)building.Health + gain);
            if (construction.Progress < construction.Total)
            {
                return false;
            }

            _construction.Remove(building.Id);
            Emit(game, EconomyEventKind.Constructed, building.Id, 0, building.FactionId, building.TypeId, 0);
            return true;
        }

        internal int Load(Unit unit, string resourceId, int amount)
        {
            var carried = CarriedResource(unit.Id) == resourceId ? CarriedAmount(unit.Id) : 0;
            _cargo[unit.Id] = new Cargo(resourceId, carried + amount);
            return carried + amount;
        }

        internal void Deliver(Game game, Unit unit, Building dropOff)
        {
            if (!_cargo.TryGetValue(unit.Id, out var cargo))
            {
                return;
            }

            _cargo.Remove(unit.Id);
            game.AddStock(unit.FactionId, cargo.ResourceId, cargo.Amount);
            Emit(game, EconomyEventKind.Delivered, unit.Id, dropOff.Id, unit.FactionId, cargo.ResourceId, cargo.Amount);
        }

        // 作業員からいちばん近い、陣営の建て終えた受け取りの建物。同じ距離なら Id の小さい方。
        internal Building FindDropOff(Game game, Unit unit)
        {
            Building best = null;
            var bestDistance = float.MaxValue;
            foreach (var building in game.Buildings)
            {
                if (!IsFinishedOf(building, unit.FactionId) || !Spec.TryFindBuilding(building.TypeId, out var spec) || !spec.DropOff)
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(building.Center, unit.Position);
                if (distance < bestDistance)
                {
                    best = building;
                    bestDistance = distance;
                }
            }

            return best;
        }

        // 尽きた置き場から SearchRadius の中にある、同じ資源の尽きていない置き場のうちいちばん近いもの。同じ距離なら Id の小さい方。
        internal ResourceSite FindNextSite(Game game, string resourceId, Cell from)
        {
            ResourceSite best = null;
            var bestDistance = float.MaxValue;
            var limit = Spec.SearchRadius * Spec.SearchRadius;
            foreach (var site in game.Sites)
            {
                if (site.Depleted || site.ResourceId != resourceId)
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(site.Cell.Center, from.Center);
                if (distance <= limit && distance < bestDistance)
                {
                    best = site;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static bool IsUnitIn(Game game, Cell origin, BuildingSpec spec, int ignoreUnitId)
        {
            foreach (var unit in game.Units)
            {
                if (unit.Alive && unit.Id != ignoreUnitId && spec.Covers(origin, Cell.Containing(unit.Position)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanPlace(Game game, string buildingId, Cell origin, int builderId)
        {
            return game.CanPlace(buildingId, origin) && !IsUnitIn(game, origin, game.Content.Buildings.Find(buildingId), builderId);
        }

        private bool IsFinishedOf(Building building, string factionId)
        {
            return building.Alive && building.FactionId == factionId && !_construction.ContainsKey(building.Id);
        }

        private int PopulationOf(string unitId)
        {
            return Spec.TryFindUnit(unitId, out var unit) ? unit.Population : 0;
        }

        private int TicksOfUnit(string unitId)
        {
            Spec.TryFindUnit(unitId, out var unit);
            return FixedStep.TicksFor(unit.Seconds, Content.Rules.TicksPerSecond);
        }

        private Production ProductionOf(int buildingId)
        {
            if (!_production.TryGetValue(buildingId, out var production))
            {
                production = new Production();
                _production.Add(buildingId, production);
            }

            return production;
        }

        private EconomyRefusal CheckOwned(Game game, string factionId, int buildingId, out Building building)
        {
            Bind(game);
            game.FindFaction(factionId);
            if (!game.TryFindBuilding(buildingId, out building) || !building.Alive)
            {
                return EconomyRefusal.UnknownBuilding;
            }

            return building.FactionId == factionId ? EconomyRefusal.None : EconomyRefusal.NotOwned;
        }

        private EconomyRefusal CheckProduce(
            Game game, string factionId, int buildingId, string unitId, out Building building, out UnitEconomySpec unit)
        {
            unit = null;
            var refusal = CheckOwned(game, factionId, buildingId, out building);
            if (refusal != EconomyRefusal.None)
            {
                return refusal;
            }

            if (_construction.ContainsKey(buildingId))
            {
                return EconomyRefusal.UnderConstruction;
            }

            if (unitId == null || !Spec.TryFindBuilding(building.TypeId, out var spec) || !Contains(spec.Produces, unitId))
            {
                return EconomyRefusal.CannotProduce;
            }

            Spec.TryFindUnit(unitId, out unit);
            if (MissingRequirement(game, factionId, unit.Requires) != null)
            {
                return EconomyRefusal.MissingRequirement;
            }

            if (QueueOf(buildingId).Count >= spec.QueueLength)
            {
                return EconomyRefusal.QueueFull;
            }

            // 列に入っている分も数えるのは、払った後で上限に当たって作れないまま費用が残るのを防ぐため。
            if ((long)PopulationUsed(game, factionId) + PopulationQueued(game, factionId) + unit.Population > PopulationCap(game, factionId))
            {
                return EconomyRefusal.PopulationCapped;
            }

            var faction = game.FindFaction(factionId);
            foreach (var entry in unit.Cost)
            {
                if (faction.StockOf(entry.Key) < entry.Value)
                {
                    return EconomyRefusal.NotEnoughResources;
                }
            }

            return EconomyRefusal.None;
        }

        // 消えたユニットの荷と、消えた建物の建てかけ・列を捨てる。列の費用は返さない。
        private void Forget(Game game)
        {
            _gone.Clear();
            foreach (var id in _cargo.Keys)
            {
                if (!game.TryFindUnit(id, out var unit) || !unit.Alive)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _cargo.Remove(id);
            }

            _gone.Clear();
            foreach (var id in _construction.Keys)
            {
                if (!game.TryFindBuilding(id, out var building) || !building.Alive)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _production.Keys)
            {
                if (!game.TryFindBuilding(id, out var building) || !building.Alive)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _construction.Remove(id);
                _production.Remove(id);
            }
        }

        // 建物を Id の順に回し、列の先頭を 1 刻み進める。人口は陣営ごとに、先に進めた先頭の分を足しながら確かめる。
        // 同じ刻みに 2 つの建物が最後の 1 つ分の空きを取り合っても、Id の小さい方だけが進むようにするため。
        private void StepProduction(Game game)
        {
            _committed.Clear();
            foreach (var faction in game.Factions)
            {
                _committed[faction.Id] = PopulationUsed(game, faction.Id);
            }

            // 作ったユニットを一覧の後ろに足すので、回す数を先に決める。
            var count = game.Buildings.Count;
            for (var i = 0; i < count; i++)
            {
                var building = game.Buildings[i];
                if (!building.Alive || _construction.ContainsKey(building.Id)
                    || !_production.TryGetValue(building.Id, out var production) || production.Items.Count == 0)
                {
                    continue;
                }

                var unitId = production.Items[0];
                var population = PopulationOf(unitId);
                var committed = _committed[building.FactionId];
                if ((long)committed + population > PopulationCap(game, building.FactionId))
                {
                    if (!production.Blocked)
                    {
                        production.Blocked = true;
                        Emit(game, EconomyEventKind.ProductionBlocked, building.Id, 0, building.FactionId, unitId, 0);
                    }

                    continue;
                }

                production.Blocked = false;
                _committed[building.FactionId] = committed + population;
                if (production.Progress < TicksOfUnit(unitId))
                {
                    production.Progress++;
                }

                if (production.Progress < TicksOfUnit(unitId))
                {
                    continue;
                }

                // 周りが全部ふさがっていたら、作り終えた形のまま空くのを待つ。
                if (!TryFindExit(game, building, production.Rally, out var exit))
                {
                    continue;
                }

                var unit = game.SpawnUnit(unitId, building.FactionId, exit.Center);
                production.Items.RemoveAt(0);
                production.Progress = 0;
                Emit(game, EconomyEventKind.Produced, unit.Id, building.Id, building.FactionId, unitId, 0);
                SendToRally(game, unit, production.Rally);
            }
        }

        private void SendToRally(Game game, Unit unit, OrderTarget rally)
        {
            if (rally.Kind == OrderTargetKind.None)
            {
                return;
            }

            var orders = game.Setup.Orders;
            if (rally.Kind == OrderTargetKind.Entity && game.TryFindSite(rally.EntityId, out _)
                && Spec.TryFindWorker(unit.TypeId, out _) && orders.Contains(GatherKindId))
            {
                game.Issue(new Command(unit.FactionId, new[] { unit.Id }, new Order(GatherKindId, rally)));
                return;
            }

            if (Spec.RallyOrderKind.Length > 0 && orders.Contains(Spec.RallyOrderKind))
            {
                game.Issue(new Command(unit.FactionId, new[] { unit.Id }, new Order(Spec.RallyOrderKind, rally)));
            }
        }

        // 建物を囲む輪を内から順に見て、空いたマスのうち集合地点 (無ければ建物の中心) にいちばん近いもの。同じ距離なら Y、X の小さい方。
        private static bool TryFindExit(Game game, Building building, OrderTarget rally, out Cell exit)
        {
            var aim = AimOf(game, building, rally);
            var origin = building.Cell;
            var reach = Math.Max(game.Grid.Width, game.Grid.Height);
            for (var r = 1; r <= reach; r++)
            {
                var found = false;
                var bestDistance = float.MaxValue;
                exit = default;
                for (var y = origin.Y - r; y < origin.Y + building.Spec.Height + r; y++)
                {
                    for (var x = origin.X - r; x < origin.X + building.Spec.Width + r; x++)
                    {
                        var onRing = y == origin.Y - r || y == origin.Y + building.Spec.Height + r - 1
                            || x == origin.X - r || x == origin.X + building.Spec.Width + r - 1;
                        var cell = new Cell(x, y);
                        if (!onRing || !game.IsOpen(cell))
                        {
                            continue;
                        }

                        var distance = Vector2.DistanceSquared(cell.Center, aim);
                        if (distance < bestDistance)
                        {
                            exit = cell;
                            bestDistance = distance;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            exit = default;
            return false;
        }

        private static Vector2 AimOf(Game game, Building building, OrderTarget rally)
        {
            if (rally.Kind == OrderTargetKind.Point)
            {
                return rally.Point;
            }

            if (rally.Kind == OrderTargetKind.Entity)
            {
                if (game.TryFindSite(rally.EntityId, out var site))
                {
                    return site.Cell.Center;
                }

                if (game.TryFindUnit(rally.EntityId, out var unit))
                {
                    return unit.Position;
                }

                if (game.TryFindBuilding(rally.EntityId, out var other))
                {
                    return other.Center;
                }
            }

            return building.Center;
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

        private void Emit(Game game, EconomyEventKind kind, int entityId, int sourceId, string factionId, string typeId, int amount)
        {
            Rotate(game);
            _events.Add(new EconomyEvent(kind, game.Tick, entityId, sourceId, factionId, typeId, amount));
            if (game.Stepping)
            {
                _lastStepEvents = _events.Count;
            }
        }

        // 刻みが変わった最初の接触で、Game が前の刻みのイベントを外した刻みなら、前の刻みの終わりまでに出たものを外す。
        // 刻みの終わりを経済は知らないので、刻みの中で最後に出したところまでを前の刻みの分とみなし、その後に刻みの外で出たものは残す。
        private void Rotate(Game game)
        {
            if (game.Tick == _eventsTick)
            {
                return;
            }

            _eventsTick = game.Tick;
            if (game.EventsClearedTick == game.Tick)
            {
                _events.RemoveRange(0, _lastStepEvents);
            }

            _lastStepEvents = _events.Count;
        }

        private sealed class Construction
        {
            public Construction(int total)
            {
                Total = total;
            }

            public int Total { get; }

            public int Progress { get; set; }

            public int HealthAt(int progress, int maxHealth)
            {
                return (int)Math.Max(1L, (long)maxHealth * progress / Total);
            }
        }

        private sealed class Production
        {
            public List<string> Items { get; } = new List<string>();

            public int Progress { get; set; }

            public bool Blocked { get; set; }

            public OrderTarget Rally { get; set; }
        }

        private readonly struct Cargo
        {
            public Cargo(string resourceId, int amount)
            {
                ResourceId = resourceId;
                Amount = amount;
            }

            public string ResourceId { get; }

            public int Amount { get; }
        }
    }
}
