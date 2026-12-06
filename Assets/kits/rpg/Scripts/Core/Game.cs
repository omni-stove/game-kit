using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class Game
    {
        public Game(Content content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Party = new Party(content);
            Inventory = new Inventory(content.ItemCatalog);
            Flags = new StoryFlags();
            Modes = new ModeSwitcher(this);

            var start = content.Rules.Start;
            foreach (var memberId in start.Members)
            {
                Party.TryAdd(memberId);
            }

            foreach (var entry in start.Items)
            {
                if (Inventory.Add(entry.ItemId, entry.Count) < entry.Count)
                {
                    throw new ArgumentException("the start items do not fit in the inventory (" + entry.ItemId + " x" + entry.Count + ")", nameof(content));
                }
            }

            Money = start.Money;
            MapId = start.MapId;
            X = start.X;
            Y = start.Y;
        }

        public event Action MoneyChanged;

        public event Action Moved;

        public Content Content { get; }

        public Party Party { get; }

        public Inventory Inventory { get; }

        public StoryFlags Flags { get; }

        public ModeSwitcher Modes { get; }

        public int Money { get; private set; }

        public string MapId { get; private set; }

        public int X { get; private set; }

        public int Y { get; private set; }

        public TroopSpec Encounter { get; private set; }

        public MapSpec Map => MapId.Length == 0 ? null : Content.FindMap(MapId);

        // 上限で止めて実際に増えた分を返し、溢れた分を捨てたことを呼ぶ側が知れるようにする。
        public int AddMoney(int amount)
        {
            SpecGuard.NonNegative(amount, nameof(amount));
            var added = Math.Min(amount, Content.Rules.MaxMoney - Money);
            if (added > 0)
            {
                Money += added;
                MoneyChanged?.Invoke();
            }

            return added;
        }

        public bool TrySpendMoney(int amount)
        {
            SpecGuard.NonNegative(amount, nameof(amount));
            if (amount > Money)
            {
                return false;
            }

            if (amount > 0)
            {
                Money -= amount;
                MoneyChanged?.Invoke();
            }

            return true;
        }

        public bool MoveTo(string mapId, int x, int y)
        {
            var id = SpecGuard.ReferenceId(mapId);
            if (id.Length > 0 && Content.FindMap(id) == null)
            {
                return false;
            }

            if (string.Equals(MapId, id, StringComparison.Ordinal) && X == x && Y == y)
            {
                return true;
            }

            MapId = id;
            X = x;
            Y = y;
            Moved?.Invoke();
            return true;
        }

        public ModeSwitchResult StartBattle(string troopId)
        {
            var troop = Content.FindTroop(troopId);
            if (troop == null)
            {
                return ModeSwitchResult.UnknownTroop;
            }

            // 入ってから戦闘が作れずに例外になると戦闘モードのまま止まるので、全員倒れているときは切り替える前に断る。
            var canFight = false;
            foreach (var member in Party.Members)
            {
                canFight |= !member.IsDown;
            }

            if (!canFight)
            {
                return ModeSwitchResult.NotAllowed;
            }

            return Modes.Switch(ModeKind.Battle, null, () => Encounter = troop);
        }

        public ModeSwitchResult EndBattle()
        {
            return Leave(ModeKind.Battle);
        }

        public ModeSwitchResult OpenMenu()
        {
            return Modes.Switch(ModeKind.Menu);
        }

        public ModeSwitchResult CloseMenu()
        {
            return Leave(ModeKind.Menu);
        }

        public void Tick(float deltaSeconds)
        {
            Modes.Tick(deltaSeconds);
        }

        // 保存から読み直した値に入れ替える。値は GameSaveJson が確かめ終えてから渡すので、途中で失敗して半端な状態にならない。
        internal void Restore(
            int money, string mapId, int x, int y, IReadOnlyList<PartyMember> members, IReadOnlyList<InventoryEntry> stacks, IReadOnlyDictionary<string, int> flags)
        {
            Modes.ResetToField(() => Encounter = null, () =>
            {
                Party.Replace(members);
                Inventory.Replace(stacks);
                Flags.Clear();
                foreach (var pair in flags)
                {
                    Flags.Set(pair.Key, pair.Value);
                }

                Money = money;
                MapId = mapId;
                X = x;
                Y = y;
            });
            MoneyChanged?.Invoke();
            Moved?.Invoke();
        }

        private ModeSwitchResult Leave(ModeKind kind)
        {
            if (Modes.Current != kind)
            {
                return ModeSwitchResult.NotAllowed;
            }

            return Modes.Switch(ModeKind.Field, () => Encounter = null);
        }
    }
}
