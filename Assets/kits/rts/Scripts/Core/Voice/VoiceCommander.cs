using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using GameKit.Core;

namespace Rts.Core
{
    // 1 つの陣営の声の命令。照合した命令を移動・戦闘 (Battle) と経済 (RtsEconomy) の命令に変えて Game に出し、ユニットの返事を文言キーで溜める。
    // 呼ぶ側は Game を進めるたび (Advance か Step の後) に Update を呼ぶ。着いたことを、その間の Game.Events から拾うため。
    public sealed class VoiceCommander
    {
        private readonly Dictionary<string, Trek> _awaiting = new Dictionary<string, Trek>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _alertTicks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<int, int> _health = new Dictionary<int, int>();
        private readonly List<VoiceReply> _replies = new List<VoiceReply>();
        private readonly List<int> _gone = new List<int>();
        private readonly int _gapTicks;
        private readonly int _alertTicksApart;

        private int _lastReplyTick = int.MinValue;
        private int _seenTick = -1;

        public VoiceCommander(
            Game game,
            string factionId,
            RtsVoiceSpec spec,
            GameLanguage language,
            Squads squads = null,
            Battle battle = null,
            RtsEconomy economy = null)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            game.FindFaction(factionId);
            FactionId = factionId;
            Language = spec.FindLanguage(language)
                ?? throw new ArgumentException("the voice spec has no grammar for the language '" + language.Code + "'", nameof(language));
            Squads = squads ?? new Squads(factionId, spec.Squads);
            if (Squads.FactionId != factionId)
            {
                throw new ArgumentException("the squads belong to the faction '" + Squads.FactionId + "', not '" + factionId + "'", nameof(squads));
            }

            Battle = battle;
            Economy = economy;
            Matcher = new VoiceMatcher(Language.Grammar);
            _gapTicks = TicksFor(spec.ReplyGapSeconds, game.Content.Rules.TicksPerSecond);
            _alertTicksApart = TicksFor(spec.AlertRepeatSeconds, game.Content.Rules.TicksPerSecond);
            foreach (var unit in game.Units)
            {
                if (unit.FactionId == factionId)
                {
                    _health[unit.Id] = unit.Health;
                }
            }
        }

        public Game Game { get; }

        public string FactionId { get; }

        public RtsVoiceSpec Spec { get; }

        public RtsVoiceLanguage Language { get; }

        public Squads Squads { get; }

        // 見えている敵だけを対象の候補にするのに使う。null なら敵を全部見えているとみなす。
        public Battle Battle { get; }

        // null なら生産の命令を断る。
        public RtsEconomy Economy { get; }

        public VoiceMatcher Matcher { get; }

        // 枠の値の候補。RefreshCandidates が試合の状態から登録し直す。LLM に回すときも、これを渡す。
        public VoiceCandidates Candidates { get; } = new VoiceCandidates();

        // 「さっきの班」が指す班。声で班を言うか、NoteSquad で選んだときに変わる。
        public string LastSquadId { get; private set; }

        // 「あれ」が指す目印か相手。
        public OrderTarget LastTarget { get; private set; }

        // 「あそこで」が指す建物の Id。無ければ 0。
        public int LastBuildingId { get; private set; }

        // まだ取り出していない返事。古い順。
        public IReadOnlyList<VoiceReply> Replies => _replies;

        // マウスや Ctrl+数字で班を選んだときに呼ぶ。
        public void NoteSquad(string squadId)
        {
            if (Squads.Find(squadId) == null)
            {
                throw new ArgumentOutOfRangeException(nameof(squadId), squadId, "no squad with this id");
            }

            LastSquadId = squadId;
        }

        // マウスで地点や相手を指したときに呼ぶ。
        public void NoteTarget(OrderTarget target)
        {
            LastTarget = target;
        }

        // マウスで建物を選んだときに呼ぶ。
        public void NoteBuilding(int buildingId)
        {
            LastBuildingId = buildingId;
        }

        public IReadOnlyList<VoiceReply> TakeReplies()
        {
            var taken = _replies.ToArray();
            _replies.Clear();
            return taken;
        }

        // 班の名前・目印・見えている敵の種類・建物とユニットの種類・数を、枠の候補に登録し直す。
        public void RefreshCandidates()
        {
            var squads = new List<VoiceCandidate>();
            foreach (var squad in Squads.Specs)
            {
                var reading = Language.FindSquad(squad.Id);
                if (reading != null)
                {
                    squads.Add(reading);
                }
            }

            AddIfAny(squads, Language.AllSquads);
            AddIfAny(squads, Language.LastSquad);
            Candidates.Set(VoiceSlots.Squad, squads);

            var targets = new List<VoiceCandidate>();
            foreach (var landmark in Game.Map.Landmarks)
            {
                var reading = Language.FindLandmark(landmark.Id) ?? landmark.Voice;
                if (reading == null)
                {
                    continue;
                }

                targets.Add(new VoiceCandidate(VoiceSlots.LandmarkPrefix + landmark.Id, reading.Reading, reading.Aliases));
            }

            SyncSight();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var unit in Game.Units)
            {
                if (IsVisibleEnemy(unit.Id, unit.FactionId, unit.Alive) && seen.Add(VoiceSlots.UnitPrefix + unit.TypeId))
                {
                    AddPrefixed(targets, Language.FindUnit(unit.TypeId), VoiceSlots.UnitPrefix);
                }
            }

            foreach (var building in Game.Buildings)
            {
                if (IsVisibleEnemy(building.Id, building.FactionId, building.Alive) && seen.Add(VoiceSlots.BuildingPrefix + building.TypeId))
                {
                    AddPrefixed(targets, Language.FindBuilding(building.TypeId), VoiceSlots.BuildingPrefix);
                }
            }

            AddIfAny(targets, Language.LastTarget);
            Candidates.Set(VoiceSlots.Target, targets);

            var buildings = new List<VoiceCandidate>();
            foreach (var building in Game.Content.Buildings.Items)
            {
                AddIfAny(buildings, Language.FindBuilding(building.Id));
            }

            AddIfAny(buildings, Language.LastBuilding);
            Candidates.Set(VoiceSlots.Building, buildings);

            var units = new List<VoiceCandidate>();
            foreach (var unit in Game.Content.Units.Items)
            {
                AddIfAny(units, Language.FindUnit(unit.Id));
            }

            Candidates.Set(VoiceSlots.Unit, units);

            var counts = new List<VoiceCandidate>(Spec.MaxCount);
            for (var count = 1; count <= Spec.MaxCount; count++)
            {
                var digits = count.ToString(CultureInfo.InvariantCulture);
                var aliases = count <= Language.Numbers.Count ? new[] { Language.Numbers[count - 1] } : null;
                counts.Add(new VoiceCandidate(digits, digits, aliases));
            }

            Candidates.Set(VoiceSlots.Count, counts);
        }

        public VoiceMatch Match(string text)
        {
            RefreshCandidates();
            return Matcher.Match(text, Candidates);
        }

        // 認識した文を照らし、試合に命令を出す。
        public VoiceOrderResult Hear(string text)
        {
            return Execute(Match(text));
        }

        // 照らした結果 (文法か LLM のどちらでもよい) を試合の命令にし、受けたかできないかの返事を出す。
        public VoiceOrderResult Execute(VoiceMatch match)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match));
            }

            if (!match.IsAccepted)
            {
                return Refuse(match.IntentId, null, VoiceOrderRefusal.NotUnderstood, Spec.CommanderKey);
            }

            SyncSight();
            return match.IntentId == VoiceSlots.ProduceIntent ? Produce(match) : CommandSquad(match);
        }

        // Game を進めた後に呼び、着いた班と攻撃されている班の返事を出す。
        public void Update()
        {
            Squads.Prune(Game);
            CollectDone();
            ReportArrivals();
            ReportAttacks();
            _seenTick = Game.Tick;
        }

        // 0 秒は間を空けないと読む。FixedStep.TicksFor は 0 秒でも 1 刻み待たせるので、そのまま渡さない。
        private static int TicksFor(float seconds, int ticksPerSecond)
        {
            return seconds <= 0f ? 0 : FixedStep.TicksFor(seconds, ticksPerSecond);
        }

        private static void AddIfAny(List<VoiceCandidate> list, VoiceCandidate candidate)
        {
            if (candidate != null)
            {
                list.Add(candidate);
            }
        }

        private static void AddPrefixed(List<VoiceCandidate> list, VoiceCandidate reading, string prefix)
        {
            if (reading != null)
            {
                list.Add(new VoiceCandidate(prefix + reading.Id, reading.Reading, reading.Aliases));
            }
        }

        private static bool Holds(Unit unit, Order order)
        {
            foreach (var each in unit.Orders)
            {
                if (ReferenceEquals(each, order))
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector2 Centroid(IReadOnlyList<Unit> units)
        {
            var sum = Vector2.Zero;
            foreach (var unit in units)
            {
                sum += unit.Position;
            }

            return sum / units.Count;
        }

        // 名前の文言キーを書いていない班や建物は、指揮官の声で返す。
        private string SpeakerOr(string nameKey)
        {
            return string.IsNullOrEmpty(nameKey) ? Spec.CommanderKey : nameKey;
        }

        private void SyncSight()
        {
            Battle?.Sync(Game);
        }

        private bool IsVisibleEnemy(int entityId, string factionId, bool alive)
        {
            return alive && factionId != FactionId && (Battle == null || Battle.CanSee(FactionId, entityId));
        }

        private VoiceOrderResult CommandSquad(VoiceMatch match)
        {
            var intent = match.IntentId;
            var squadValue = match.ValueOf(VoiceSlots.Squad) ?? VoiceSlots.LastId;
            string squadId = null;
            string speaker;
            IReadOnlyList<Unit> units;
            if (squadValue == VoiceSlots.AllId)
            {
                speaker = Spec.CommanderKey;
                units = AllUnits();
            }
            else
            {
                squadId = squadValue == VoiceSlots.LastId ? LastSquadId : squadValue;
                if (squadId == null || Squads.Find(squadId) == null)
                {
                    return Refuse(intent, null, VoiceOrderRefusal.NoLastSquad, Spec.CommanderKey);
                }

                LastSquadId = squadId;
                speaker = SpeakerOr(Squads.Find(squadId).NameKey);
                units = Squads.UnitsOf(Game, squadId);
            }

            if (units.Count == 0)
            {
                return Refuse(intent, squadId, VoiceOrderRefusal.NoUnits, speaker);
            }

            // 採集は作業員にしかできないので、班の兵には出さず、作業員だけに出す。
            if (intent == VoiceSlots.GatherIntent)
            {
                if (Economy == null)
                {
                    return Refuse(intent, squadId, VoiceOrderRefusal.Unavailable, speaker);
                }

                units = WorkersOf(units);
                if (units.Count == 0)
                {
                    return Refuse(intent, squadId, VoiceOrderRefusal.NoWorkers, speaker);
                }
            }

            var refusal = BuildOrder(match, units, out var order, out var argKey);
            if (refusal != VoiceOrderRefusal.None)
            {
                return Refuse(intent, squadId, refusal, speaker, argKey);
            }

            if (!Game.Setup.Orders.Contains(order.KindId))
            {
                return Refuse(intent, squadId, VoiceOrderRefusal.Unavailable, speaker);
            }

            var ids = new int[units.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = units[i].Id;
            }

            var command = new Command(FactionId, ids, order);
            Game.Issue(command);
            if (squadId != null)
            {
                // 巡回と守りは終わらない命令なので、着いたとは言わせない。
                if (order.Target.Kind == OrderTargetKind.Point && intent != VoiceSlots.PatrolIntent && intent != VoiceSlots.HoldIntent)
                {
                    _awaiting[squadId] = new Trek(order, Game.Tick);
                }
                else
                {
                    _awaiting.Remove(squadId);
                }
            }

            Reply(VoiceReplyKind.Accepted, speaker, Spec.AcceptedKey, squadId, VoiceOrderRefusal.None, null);
            return new VoiceOrderResult(intent, VoiceOrderRefusal.None, squadId, new[] { command });
        }

        private VoiceOrderRefusal BuildOrder(VoiceMatch match, IReadOnlyList<Unit> units, out Order order, out string argKey)
        {
            order = null;
            argKey = null;
            switch (match.IntentId)
            {
                case VoiceSlots.StopIntent:
                    order = BattleOrders.Stop();
                    return VoiceOrderRefusal.None;
                case VoiceSlots.RetreatIntent:
                    var home = FindHome();
                    if (home == null)
                    {
                        return VoiceOrderRefusal.NoHome;
                    }

                    order = BattleOrders.Move(home.Center);
                    return VoiceOrderRefusal.None;
                case VoiceSlots.GatherIntent:
                    return BuildGather(match, units, out order, out argKey);
            }

            var value = match.ValueOf(VoiceSlots.Target);
            if (value == null)
            {
                if (match.IntentId != VoiceSlots.HoldIntent)
                {
                    return VoiceOrderRefusal.NoTarget;
                }

                order = BattleOrders.Hold();
                return VoiceOrderRefusal.None;
            }

            var refusal = ResolveTarget(value, Centroid(units), out var target, out argKey);
            if (refusal != VoiceOrderRefusal.None)
            {
                return refusal;
            }

            LastTarget = target;
            if (target.Kind == OrderTargetKind.Entity && match.IntentId == VoiceSlots.AttackIntent)
            {
                order = BattleOrders.Attack(target.EntityId);
                return VoiceOrderRefusal.None;
            }

            var point = PointOf(target);
            switch (match.IntentId)
            {
                case VoiceSlots.AttackIntent:
                    order = BattleOrders.AttackMove(point);
                    break;
                case VoiceSlots.PatrolIntent:
                    order = BattleOrders.Patrol(point);
                    break;
                case VoiceSlots.HoldIntent:
                    order = BattleOrders.HoldAt(point);
                    break;
                default:
                    order = BattleOrders.Move(point);
                    break;
            }

            return VoiceOrderRefusal.None;
        }

        // 目印を言えばそこに、言わなければ作業員の居る所にいちばん近い置き場を選ぶ。「あれ」が置き場を指していれば、その置き場にする。
        private VoiceOrderRefusal BuildGather(VoiceMatch match, IReadOnlyList<Unit> workers, out Order order, out string argKey)
        {
            order = null;
            argKey = null;
            var from = Centroid(workers);
            var value = match.ValueOf(VoiceSlots.Target);
            if (value != null)
            {
                var refusal = ResolveTarget(value, from, out var target, out argKey);
                if (refusal != VoiceOrderRefusal.None)
                {
                    return refusal;
                }

                LastTarget = target;
                if (target.Kind == OrderTargetKind.Entity && Game.TryFindSite(target.EntityId, out var named) && !named.Depleted)
                {
                    order = new Order(RtsEconomy.GatherKindId, target);
                    return VoiceOrderRefusal.None;
                }

                from = PointOf(target);
            }

            var site = NearestSite(from);
            if (site == null)
            {
                return VoiceOrderRefusal.NoResource;
            }

            order = new Order(RtsEconomy.GatherKindId, OrderTarget.Entity(site.Id));
            return VoiceOrderRefusal.None;
        }

        // 尽きていない置き場のうち、陣営が一度は見たもの。霧の中のまだ見ていない置き場へは行かせない。
        private ResourceSite NearestSite(Vector2 from)
        {
            ResourceSite best = null;
            var bestDistance = float.MaxValue;
            foreach (var site in Game.Sites)
            {
                if (site.Depleted || (Battle != null && Battle.VisibilityAt(FactionId, site.Cell) == CrowdVisibility.Unseen))
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(site.Cell.Center, from);
                if (distance < bestDistance)
                {
                    best = site;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private List<Unit> WorkersOf(IReadOnlyList<Unit> units)
        {
            var workers = new List<Unit>();
            foreach (var unit in units)
            {
                if (Economy.Spec.TryFindWorker(unit.TypeId, out _))
                {
                    workers.Add(unit);
                }
            }

            return workers;
        }

        private VoiceOrderRefusal ResolveTarget(string value, Vector2 from, out OrderTarget target, out string argKey)
        {
            target = OrderTarget.None;
            argKey = null;
            if (value == VoiceSlots.LastId)
            {
                if (LastTarget.Kind == OrderTargetKind.None || (LastTarget.Kind == OrderTargetKind.Entity && !IsAlive(LastTarget.EntityId)))
                {
                    return VoiceOrderRefusal.NoLastTarget;
                }

                target = LastTarget;
                return VoiceOrderRefusal.None;
            }

            if (value.StartsWith(VoiceSlots.LandmarkPrefix, StringComparison.Ordinal))
            {
                if (!Game.Map.TryFindLandmark(value.Substring(VoiceSlots.LandmarkPrefix.Length), out var landmark))
                {
                    return VoiceOrderRefusal.NoTarget;
                }

                target = OrderTarget.AtCell(landmark.Cell);
                return VoiceOrderRefusal.None;
            }

            if (value.StartsWith(VoiceSlots.UnitPrefix, StringComparison.Ordinal))
            {
                var typeId = value.Substring(VoiceSlots.UnitPrefix.Length);
                argKey = Game.Content.Units.TryFind(typeId, out var spec) ? spec.NameKey : null;
                var nearest = NearestEnemyUnit(typeId, from);
                if (nearest == 0)
                {
                    return VoiceOrderRefusal.TargetNotVisible;
                }

                target = OrderTarget.Entity(nearest);
                return VoiceOrderRefusal.None;
            }

            if (value.StartsWith(VoiceSlots.BuildingPrefix, StringComparison.Ordinal))
            {
                var typeId = value.Substring(VoiceSlots.BuildingPrefix.Length);
                argKey = Game.Content.Buildings.TryFind(typeId, out var spec) ? spec.NameKey : null;
                var nearest = NearestEnemyBuilding(typeId, from);
                if (nearest == 0)
                {
                    return VoiceOrderRefusal.TargetNotVisible;
                }

                target = OrderTarget.Entity(nearest);
                return VoiceOrderRefusal.None;
            }

            return VoiceOrderRefusal.NoTarget;
        }

        private int NearestEnemyUnit(string typeId, Vector2 from)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            foreach (var unit in Game.Units)
            {
                if (unit.TypeId != typeId || !IsVisibleEnemy(unit.Id, unit.FactionId, unit.Alive))
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(unit.Position, from);
                if (distance < bestDistance)
                {
                    best = unit.Id;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private int NearestEnemyBuilding(string typeId, Vector2 from)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            foreach (var building in Game.Buildings)
            {
                if (building.TypeId != typeId || !IsVisibleEnemy(building.Id, building.FactionId, building.Alive))
                {
                    continue;
                }

                var distance = Vector2.DistanceSquared(building.Center, from);
                if (distance < bestDistance)
                {
                    best = building.Id;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private bool IsAlive(int entityId)
        {
            if (Game.TryFindUnit(entityId, out var unit))
            {
                return unit.Alive;
            }

            if (Game.TryFindBuilding(entityId, out var building))
            {
                return building.Alive;
            }

            return Game.TryFindSite(entityId, out var site) && !site.Depleted;
        }

        private Vector2 PointOf(OrderTarget target)
        {
            if (target.Kind == OrderTargetKind.Point)
            {
                return target.Point;
            }

            if (Game.TryFindUnit(target.EntityId, out var unit))
            {
                return unit.Position;
            }

            if (Game.TryFindBuilding(target.EntityId, out var building))
            {
                return building.Center;
            }

            Game.TryFindSite(target.EntityId, out var site);
            return site.Cell.Center;
        }

        // 退く先。陣営の拠点 (IsBase) のうち Id の小さいもの、無ければ建物のうち Id の小さいもの。
        private Building FindHome()
        {
            Building any = null;
            foreach (var building in Game.Buildings)
            {
                if (!building.Alive || building.FactionId != FactionId)
                {
                    continue;
                }

                if (building.Spec.IsBase)
                {
                    return building;
                }

                any = any ?? building;
            }

            return any;
        }

        private List<Unit> AllUnits()
        {
            var units = new List<Unit>();
            foreach (var unit in Game.Units)
            {
                if (unit.Alive && unit.FactionId == FactionId)
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private VoiceOrderResult Produce(VoiceMatch match)
        {
            var intent = match.IntentId;
            var unitId = match.ValueOf(VoiceSlots.Unit);
            var buildingValue = match.ValueOf(VoiceSlots.Building);
            var countValue = match.ValueOf(VoiceSlots.Count);
            var count = 1;
            if (countValue != null && (!int.TryParse(countValue, NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 1 || count > Spec.MaxCount))
            {
                return Refuse(intent, null, VoiceOrderRefusal.NotUnderstood, Spec.CommanderKey);
            }

            var unitKey = unitId != null && Game.Content.Units.TryFind(unitId, out var unitSpec) ? unitSpec.NameKey : null;

            var buildings = new List<Building>();
            string buildingKey;
            if (buildingValue == null || buildingValue == VoiceSlots.LastId)
            {
                if (Game.TryFindBuilding(LastBuildingId, out var last) && last.Alive && last.FactionId == FactionId)
                {
                    buildings.Add(last);
                }

                buildingKey = buildings.Count > 0 ? buildings[0].Spec.NameKey : null;
            }
            else
            {
                buildingKey = Game.Content.Buildings.TryFind(buildingValue, out var buildingSpec) ? buildingSpec.NameKey : null;
                foreach (var building in Game.Buildings)
                {
                    if (building.Alive && building.FactionId == FactionId && building.TypeId == buildingValue)
                    {
                        buildings.Add(building);
                    }
                }
            }

            var speaker = SpeakerOr(buildingKey);
            if (Economy == null || unitId == null)
            {
                return Refuse(intent, null, VoiceOrderRefusal.Unavailable, speaker, unitKey, buildingKey);
            }

            if (buildings.Count == 0)
            {
                return Refuse(intent, null, buildingValue == null || buildingValue == VoiceSlots.LastId ? VoiceOrderRefusal.NoLastTarget : VoiceOrderRefusal.NoBuilding, speaker, buildingKey);
            }

            // 列の短い建物から入れ、同じ種類の建物が並んでいれば分けて作らせる。
            var made = 0;
            var firstRefusal = EconomyRefusal.None;
            Building used = null;
            for (var i = 0; i < count; i++)
            {
                buildings.Sort((a, b) =>
                {
                    var byQueue = Economy.QueueOf(a.Id).Count.CompareTo(Economy.QueueOf(b.Id).Count);
                    return byQueue != 0 ? byQueue : a.Id.CompareTo(b.Id);
                });

                var placed = false;
                foreach (var building in buildings)
                {
                    var refusal = Economy.Produce(Game, FactionId, building.Id, unitId);
                    if (refusal == EconomyRefusal.None)
                    {
                        placed = true;
                        used = used ?? building;
                        break;
                    }

                    if (firstRefusal == EconomyRefusal.None)
                    {
                        firstRefusal = refusal;
                    }
                }

                if (!placed)
                {
                    break;
                }

                made++;
            }

            if (made == 0)
            {
                return Refuse(intent, null, VoiceOrderRefusals.FromEconomy(firstRefusal), speaker, unitKey, buildingKey);
            }

            LastBuildingId = used.Id;
            Reply(VoiceReplyKind.Accepted, SpeakerOr(used.Spec.NameKey), Spec.AcceptedKey, null, VoiceOrderRefusal.None, new[] { unitKey ?? unitId });
            return new VoiceOrderResult(intent, VoiceOrderRefusal.None, null, null, made, used.Id);
        }

        private VoiceOrderResult Refuse(string intentId, string squadId, VoiceOrderRefusal refusal, string speaker, params string[] argKeys)
        {
            var args = new List<string>();
            foreach (var key in argKeys ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(key))
                {
                    args.Add(key);
                }
            }

            Reply(VoiceReplyKind.Refused, speaker, Spec.RefusedKeyPrefix + VoiceOrderRefusals.KeyOf(refusal), squadId, refusal, args);
            return new VoiceOrderResult(intentId, refusal, squadId);
        }

        private void Reply(VoiceReplyKind kind, string speaker, string textKey, string squadId, VoiceOrderRefusal refusal, IReadOnlyList<string> argKeys)
        {
            _replies.Add(new VoiceReply(kind, Game.Tick, speaker, textKey, squadId, refusal, argKeys));
            _lastReplyTick = Game.Tick;
        }

        // 命令への返事でない、ユニットから話しかける返事。前の返事から間が空いていなければ出さない。
        private bool MaySpeak()
        {
            return _lastReplyTick == int.MinValue || Game.Tick - _lastReplyTick >= _gapTicks;
        }

        private void CollectDone()
        {
            if (_awaiting.Count == 0)
            {
                return;
            }

            foreach (var e in Game.Events)
            {
                if (e.Kind != MatchEventKind.OrderDone || e.Tick <= _seenTick)
                {
                    continue;
                }

                var squadId = Squads.SquadOf(e.EntityId);
                if (squadId != null && _awaiting.TryGetValue(squadId, out var trek) && e.Tick > trek.IssuedTick && trek.Order.KindId == e.TypeId)
                {
                    trek.Done = true;
                }
            }
        }

        private void ReportArrivals()
        {
            if (_awaiting.Count == 0)
            {
                return;
            }

            var finished = new List<string>();
            foreach (var entry in _awaiting)
            {
                // 命令は出した次の刻みの頭で入るので、それまでは誰も持っていなくても終わったとみなさない。
                if (Game.Tick <= entry.Value.IssuedTick)
                {
                    continue;
                }

                var holding = false;
                foreach (var unit in Squads.UnitsOf(Game, entry.Key))
                {
                    holding |= Holds(unit, entry.Value.Order);
                }

                if (!holding)
                {
                    finished.Add(entry.Key);
                }
            }

            // 班の Id の順に返事を出し、同じ刻みに着いた班の並びが辞書の順で変わらないようにする。
            finished.Sort(StringComparer.Ordinal);
            foreach (var squadId in finished)
            {
                var arrived = _awaiting[squadId].Done;
                _awaiting.Remove(squadId);
                if (arrived && MaySpeak())
                {
                    Reply(VoiceReplyKind.Arrived, SpeakerOr(Squads.Find(squadId).NameKey), Spec.ArrivedKey, squadId, VoiceOrderRefusal.None, null);
                }
            }
        }

        private void ReportAttacks()
        {
            foreach (var squad in Squads.Specs)
            {
                var hit = false;
                foreach (var unit in Squads.UnitsOf(Game, squad.Id))
                {
                    hit |= _health.TryGetValue(unit.Id, out var before) && unit.Health < before;
                }

                if (!hit || !MaySpeak())
                {
                    continue;
                }

                if (_alertTicks.TryGetValue(squad.Id, out var said) && Game.Tick - said < _alertTicksApart)
                {
                    continue;
                }

                _alertTicks[squad.Id] = Game.Tick;
                Reply(VoiceReplyKind.UnderAttack, SpeakerOr(squad.NameKey), Spec.UnderAttackKey, squad.Id, VoiceOrderRefusal.None, null);
            }

            _gone.Clear();
            foreach (var id in _health.Keys)
            {
                if (!Game.TryFindUnit(id, out var unit) || !unit.Alive)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _health.Remove(id);
            }

            foreach (var unit in Game.Units)
            {
                if (unit.Alive && unit.FactionId == FactionId)
                {
                    _health[unit.Id] = unit.Health;
                }
            }
        }

        private sealed class Trek
        {
            public Trek(Order order, int issuedTick)
            {
                Order = order;
                IssuedTick = issuedTick;
            }

            public Order Order { get; }

            public int IssuedTick { get; }

            // 班の誰かがこの命令をやり遂げた。
            public bool Done { get; set; }
        }
    }
}
