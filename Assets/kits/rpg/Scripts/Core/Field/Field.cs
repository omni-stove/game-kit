using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // フィールドのモード。位置とマップは進行 (Game) のものをそのまま使い、向きは進行のフラグに入れるので、進行の保存がそのまま載せる。
    // 出会いの乱数は種を受け取り、同じ種・同じ歩き方なら同じ歩数で出会うようにする。
    public sealed class Field : IMode<ModeKind, Game>
    {
        private readonly List<FieldNpc> _npcs = new List<FieldNpc>();
        private readonly BehaviorRandom _random;
        private readonly IStoryItems _items;
        private string _loadedMapId;

        public Field(Game game, FieldContent content, int seed)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Content = content ?? throw new ArgumentNullException(nameof(content));

            // 突き合わせた内容と遊んでいる内容が違うと、確かめていない Id でマップや群れを引くことになる。
            if (!ReferenceEquals(game.Content, content.Content))
            {
                throw new ArgumentException("the field content was checked against another content than the game's", nameof(content));
            }

            _random = new BehaviorRandom(seed);
            _items = new InventoryStoryItems(game.Inventory);
            Npcs = _npcs.AsReadOnly();
            game.Moved += SyncMap;
            SyncMap();
        }

        public event Action Turned;

        // 歩いたときも、向きだけ変えたときも知らせる。
        public event Action<FieldNpc> NpcChanged;

        // 走らせる前に知らせるので、受け手は最初の台詞より先に Runner の知らせを購読できる。
        public event Action<StoryScriptRunner> EventStarted;

        public event Action EventEnded;

        public event Action<FieldChestSpec> ChestOpened;

        public ModeKind Kind => ModeKind.Field;

        public Game Game { get; }

        public FieldContent Content { get; }

        public int Seed => _random.Seed;

        // 今のマップに地形が無ければ null
        public FieldMapSpec Map => Content.Field.FindMap(Game.MapId);

        public int X => Game.X;

        public int Y => Game.Y;

        public FieldDirection Facing
        {
            get
            {
                var value = Game.Flags.Get(Content.Field.FacingFlag);
                return Enum.IsDefined(typeof(FieldDirection), value) ? (FieldDirection)value : FieldDirection.Down;
            }
        }

        public IReadOnlyList<FieldNpc> Npcs { get; }

        // 流れていなければ null
        public StoryScriptRunner RunningEvent { get; private set; }

        // 前に出会ってから、出会いのある地域のマスを歩いた数。
        public int StepsSinceEncounter { get; private set; }

        public FieldNpc FindNpc(string id)
        {
            SyncMap();
            return SpecLists.FindById(_npcs, n => n.Id, id);
        }

        // 今のマップの宝箱だけを見る。別のマップの宝箱は FieldMapSpec.FlagOf のフラグで確かめる。
        public bool IsOpened(FieldChestSpec chest)
        {
            if (chest == null)
            {
                throw new ArgumentNullException(nameof(chest));
            }

            var map = Map;
            return map != null && ReferenceEquals(map.FindChest(chest.Id), chest) && Game.Flags.IsSet(map.FlagOf(chest));
        }

        // 進めなくても向きは変える。
        public FieldActionResult Move(FieldDirection direction)
        {
            SpecGuard.Defined(direction, nameof(direction));
            if (!TryGetReady(out var map, out var refusal))
            {
                return refusal;
            }

            SetFacing(direction);
            var x = Game.X + FieldDirections.Dx(direction);
            var y = Game.Y + FieldDirections.Dy(direction);
            if (!IsFree(map, x, y, null))
            {
                return FieldActionResult.Blocked;
            }

            Game.MoveTo(map.Id, x, y);

            var exit = map.ExitAt(x, y);
            if (exit != null)
            {
                Warp(exit.ToMapId, exit.ToEntranceId);
                return FieldActionResult.Transferred;
            }

            var thing = map.ThingAt(x, y);
            if (thing != null && thing.Trigger == FieldTrigger.Step)
            {
                StartEvent(thing.ScriptId);
                return FieldActionResult.EventStarted;
            }

            return TryEncounter(map.TileAt(x, y)) ? FieldActionResult.Encounter : FieldActionResult.Moved;
        }

        // 向いている先のマスを調べる。NPC は話しかけた側へ振り向く。
        public FieldActionResult Check()
        {
            if (!TryGetReady(out var map, out var refusal))
            {
                return refusal;
            }

            var facing = Facing;
            var x = Game.X + FieldDirections.Dx(facing);
            var y = Game.Y + FieldDirections.Dy(facing);

            var npc = NpcAt(x, y, null);
            if (npc != null)
            {
                var toward = FieldDirections.Opposite(facing);
                if (npc.Facing != toward)
                {
                    npc.Facing = toward;
                    NpcChanged?.Invoke(npc);
                }

                if (npc.Spec.ScriptId.Length == 0)
                {
                    return FieldActionResult.NothingFound;
                }

                StartEvent(npc.Spec.ScriptId);
                return FieldActionResult.EventStarted;
            }

            var chest = map.ChestAt(x, y);
            if (chest != null)
            {
                return Open(map, chest);
            }

            var thing = map.ThingAt(x, y);
            if (thing != null && thing.Trigger == FieldTrigger.Check)
            {
                StartEvent(thing.ScriptId);
                return FieldActionResult.EventStarted;
            }

            return FieldActionResult.NothingFound;
        }

        // イベントのスクリプトから呼ぶ移動にも使うので、モードやイベントの途中でも断らない。
        public bool Warp(string mapId, string entranceId)
        {
            var map = Content.Field.FindMap(mapId);
            var entrance = map?.FindEntrance(entranceId);
            if (entrance == null)
            {
                return false;
            }

            if (entrance.Facing.HasValue)
            {
                SetFacing(entrance.Facing.Value);
            }

            Game.MoveTo(map.Id, entrance.X, entrance.Y);
            return true;
        }

        public void Enter(Game game)
        {
            CheckGame(game);
            SyncMap();
        }

        public void Leave(Game game)
        {
            CheckGame(game);
        }

        public void Tick(Game game, float deltaSeconds)
        {
            CheckGame(game);
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SyncMap();

            // イベントの間は NPC を止め、話している相手が歩き去らないようにする。
            if (RunningEvent != null)
            {
                if (RunningEvent.State == StoryRunnerState.Waiting)
                {
                    RunningEvent.Tick(deltaSeconds);
                }

                return;
            }

            var map = Map;
            if (map == null)
            {
                return;
            }

            // 受け手が知らせの中でマップを移ると一覧が作り直されるので、写しを回し、マップが変わったら止める。
            var mapId = _loadedMapId;
            foreach (var npc in _npcs.ToArray())
            {
                if (!string.Equals(mapId, _loadedMapId, StringComparison.Ordinal))
                {
                    return;
                }

                var route = npc.Spec.Route;
                if (route.Count == 0)
                {
                    continue;
                }

                npc.Elapsed += deltaSeconds;
                var step = npc.Spec.StepSeconds;
                if (npc.Elapsed < step)
                {
                    continue;
                }

                // 長いフレームでも 1 度に 1 マスしか進めないのは、何マスも飛んで壁やプレイヤーを抜けたように見えないようにするため。
                npc.Elapsed = (npc.Elapsed - step) % step;
                WalkNpc(map, npc);
            }
        }

        private static bool IsEntrance(FieldMapSpec map, int x, int y)
        {
            foreach (var entrance in map.Entrances)
            {
                if (entrance.X == x && entrance.Y == y)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetReady(out FieldMapSpec map, out FieldActionResult refusal)
        {
            SyncMap();
            map = Map;
            if (map == null)
            {
                refusal = FieldActionResult.NoMap;
                return false;
            }

            if (Game.Modes.Current != ModeKind.Field)
            {
                refusal = FieldActionResult.NotInField;
                return false;
            }

            if (RunningEvent != null)
            {
                refusal = FieldActionResult.Busy;
                return false;
            }

            refusal = default;
            return true;
        }

        private void CheckGame(Game game)
        {
            if (!ReferenceEquals(game, Game))
            {
                throw new ArgumentException("this field belongs to another game", nameof(game));
            }
        }

        // 読み込みやイベントでマップが変わったら、NPC を置いた場所から始め直す。
        private void SyncMap()
        {
            var mapId = Game.MapId;
            if (string.Equals(mapId, _loadedMapId, StringComparison.Ordinal))
            {
                return;
            }

            _loadedMapId = mapId;
            _npcs.Clear();
            var map = Map;
            if (map == null)
            {
                return;
            }

            foreach (var spec in map.Npcs)
            {
                _npcs.Add(new FieldNpc(spec));
            }
        }

        private void SetFacing(FieldDirection direction)
        {
            if (Facing == direction)
            {
                return;
            }

            Game.Flags.Set(Content.Field.FacingFlag, (int)direction);
            Turned?.Invoke();
        }

        // NPC は出口と入口に入らない。入口に立つと、移ってきたプレイヤーと同じマスに重なるため。
        private bool IsFree(FieldMapSpec map, int x, int y, FieldNpc mover)
        {
            var tile = map.TileAt(x, y);
            if (tile == null || !tile.Passable || map.ChestAt(x, y) != null)
            {
                return false;
            }

            var thing = map.ThingAt(x, y);
            if (thing != null && thing.Solid)
            {
                return false;
            }

            if (NpcAt(x, y, mover) != null)
            {
                return false;
            }

            if (mover == null)
            {
                return true;
            }

            return !(Game.X == x && Game.Y == y) && map.ExitAt(x, y) == null && !IsEntrance(map, x, y);
        }

        private FieldNpc NpcAt(int x, int y, FieldNpc except)
        {
            foreach (var npc in _npcs)
            {
                if (npc != except && npc.X == x && npc.Y == y)
                {
                    return npc;
                }
            }

            return null;
        }

        private void WalkNpc(FieldMapSpec map, FieldNpc npc)
        {
            var route = npc.Spec.Route;
            var direction = route[npc.RouteIndex];
            npc.Facing = direction;
            var x = npc.X + FieldDirections.Dx(direction);
            var y = npc.Y + FieldDirections.Dy(direction);
            if (IsFree(map, x, y, npc))
            {
                npc.X = x;
                npc.Y = y;
                npc.RouteIndex = (npc.RouteIndex + 1) % route.Count;
            }

            NpcChanged?.Invoke(npc);
        }

        private FieldActionResult Open(FieldMapSpec map, FieldChestSpec chest)
        {
            var flag = map.FlagOf(chest);
            if (Game.Flags.IsSet(flag))
            {
                return FieldActionResult.ChestAlreadyOpened;
            }

            // 一部だけ入れて開けたことにすると残りを取り戻せないので、お金も道具も全部が入るときだけ開ける。
            if ((long)Game.Money + chest.Money > Game.Content.Rules.MaxMoney)
            {
                return FieldActionResult.WalletFull;
            }

            if (chest.Items.Count > 0 && !Game.Inventory.TryExchange(Array.Empty<ItemCount>(), chest.Items))
            {
                return FieldActionResult.NoRoom;
            }

            if (chest.Money > 0)
            {
                Game.AddMoney(chest.Money);
            }

            Game.Flags.Set(flag, 1);
            ChestOpened?.Invoke(chest);
            return FieldActionResult.ChestOpened;
        }

        private bool TryEncounter(FieldTileSpec tile)
        {
            if (tile.RegionId.Length == 0)
            {
                return false;
            }

            var region = Content.Field.FindRegion(tile.RegionId);
            if (region.Troops.Count == 0)
            {
                return false;
            }

            if (StepsSinceEncounter < int.MaxValue)
            {
                StepsSinceEncounter++;
            }

            var chance = region.ChanceAt(StepsSinceEncounter);
            if (chance <= 0f || _random.NextFloat() >= chance)
            {
                return false;
            }

            if (Game.StartBattle(PickTroop(region)) != ModeSwitchResult.Switched)
            {
                return false;
            }

            StepsSinceEncounter = 0;
            return true;
        }

        // 群れが 1 つなら乱数を引かない。群れの表を書き足さない限り、出会う歩数の並びが群れの選び方に左右されないようにするため。
        private string PickTroop(FieldRegionSpec region)
        {
            if (region.Troops.Count == 1)
            {
                return region.Troops[0].TroopId;
            }

            var roll = _random.NextInt(region.TotalWeight);
            foreach (var troop in region.Troops)
            {
                if (roll < troop.Weight)
                {
                    return troop.TroopId;
                }

                roll -= troop.Weight;
            }

            return region.Troops[region.Troops.Count - 1].TroopId;
        }

        private void StartEvent(string scriptId)
        {
            var runner = new StoryScriptRunner(Content.Scripts.Find(scriptId), Game.Flags, Content.Commands, Content.FlagRules, _items);
            RunningEvent = runner;
            runner.Finished += () => EndEvent(runner);
            EventStarted?.Invoke(runner);
            runner.Start();
        }

        private void EndEvent(StoryScriptRunner runner)
        {
            if (!ReferenceEquals(RunningEvent, runner))
            {
                return;
            }

            RunningEvent = null;
            EventEnded?.Invoke();
        }
    }
}
