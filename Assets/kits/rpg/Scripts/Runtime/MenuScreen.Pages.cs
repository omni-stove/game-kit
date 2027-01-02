using System.Collections.Generic;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    public sealed partial class MenuScreen
    {
        public const string StatusRow = "status";
        public const string GearRow = "gear";
        public const string ItemsRow = "items";
        public const string ShopRow = "shop";
        public const string InnRow = "inn";
        public const string CloseRow = "close";
        public const string SettingsRow = "settings";
        public const string BuyRow = "buy";
        public const string SellRow = "sell";
        public const string StayRow = "stay";

        // 装備の候補の「外す」の行の Id
        public const string UnequipRow = "";

        public const string EquipGroup = "equip";
        public const string ItemGroup = "item";
        public const string TradeGroup = "trade";
        public const string InnGroup = "inn";

        private void BuildRows()
        {
            _rows.Clear();
            _rowIds.Clear();
            switch (Page)
            {
                case MenuPage.Top:
                    AddRow(StatusRow, _text.Get(_keys.Status));
                    AddRow(GearRow, _text.Get(_keys.Gear));
                    AddRow(ItemsRow, _text.Get(_keys.Items));
                    if (Mode.Shop != null)
                    {
                        AddRow(ShopRow, _text.Get(_keys.Shop));
                    }

                    if (Mode.Inn != null)
                    {
                        AddRow(InnRow, _text.Get(_keys.Inn));
                    }

                    if (SettingsOpener != null)
                    {
                        AddRow(SettingsRow, _text.Get(_keys.Settings));
                    }

                    AddRow(CloseRow, _text.Get(_keys.Close));
                    break;
                case MenuPage.Status:
                    foreach (var member in Game.Party.Members)
                    {
                        AddRow(member.Id, MemberNameOf(member), Number(member.Level));
                    }

                    break;
                case MenuPage.Gear:
                    BuildSlots();
                    break;
                case MenuPage.GearPick:
                    BuildCandidates();
                    break;
                case MenuPage.Items:
                    foreach (var itemId in OwnedIds())
                    {
                        if (Game.Content.FindItem(itemId) != null)
                        {
                            AddRow(itemId, ItemNameOf(itemId), Number(Game.Inventory.CountOf(itemId)), Mode.Spec.FindItem(itemId) != null);
                        }
                    }

                    break;
                case MenuPage.ItemTarget:
                    foreach (var member in Game.Party.Members)
                    {
                        AddRow(
                            member.Id,
                            MemberNameOf(member),
                            Number(member.Hp) + "/" + Number(member.MaxHp),
                            Mode.CanUseItem(ItemId, member.Id) == ItemUseResult.Done);
                    }

                    break;
                case MenuPage.Shop:
                    AddRow(BuyRow, _text.Get(_keys.Buy));
                    AddRow(SellRow, _text.Get(_keys.Sell));
                    break;
                case MenuPage.Buy:
                    if (Mode.Shop != null)
                    {
                        foreach (var itemId in Mode.Shop.Stock)
                        {
                            var price = Mode.PriceOf(itemId);
                            AddRow(itemId, ItemNameOf(itemId), Number(price), price >= 0 && price <= Game.Money);
                        }
                    }

                    break;
                case MenuPage.Sell:
                    foreach (var itemId in OwnedIds())
                    {
                        if (Mode.PriceOf(itemId) > 0)
                        {
                            AddRow(itemId, ItemNameOf(itemId), Number(Mode.SellPriceOf(itemId)));
                        }
                    }

                    break;
                case MenuPage.Inn:
                    if (Mode.Inn != null)
                    {
                        AddRow(StayRow, _text.Get(_keys.Stay), Number(Mode.Inn.Price), Mode.Inn.Price <= Game.Money);
                    }

                    break;
            }
        }

        private void BuildSlots()
        {
            var member = Member;
            if (member == null)
            {
                return;
            }

            foreach (var slot in member.Gear.Spec.Slots)
            {
                var itemId = member.Gear.ItemIn(slot.Id);
                AddRow(
                    slot.Id,
                    _text.Get(string.IsNullOrEmpty(slot.NameKey) ? slot.Id : slot.NameKey),
                    itemId == null ? _text.Get(_keys.Empty) : ItemNameOf(itemId));
            }
        }

        // 先頭に「外す」を置き、続けてこのスロットに付けられる持ち物を並べる。付けられない仲間の装備も薄くして見せ、なぜ選べないかを分かるようにする。
        private void BuildCandidates()
        {
            var member = Member;
            if (member == null)
            {
                return;
            }

            AddRow(UnequipRow, _text.Get(_keys.Unequip), null, member.Gear.ItemIn(SlotId) != null);
            var slot = member.Gear.Spec.FindSlot(SlotId);
            foreach (var itemId in OwnedIds())
            {
                var gear = Game.Content.FindGear(itemId);
                if (gear == null || slot == null || !slot.Accepts(gear.Kind))
                {
                    continue;
                }

                AddRow(itemId, ItemNameOf(itemId), Number(Game.Inventory.CountOf(itemId)), Mode.CanWear(member.Id, itemId));
            }
        }

        private void Confirm()
        {
            if (Selected < 0 || Selected >= _rows.Count)
            {
                return;
            }

            if (!_rows[Selected].Enabled)
            {
                PlaySound(SoundKeys.Refuse);
                return;
            }

            var id = SelectedId;
            switch (Page)
            {
                case MenuPage.Top:
                    ConfirmTop(id);
                    break;
                case MenuPage.Gear:
                    SlotId = id;
                    PlaySound(SoundKeys.Confirm);
                    Go(MenuPage.GearPick, 0);
                    break;
                case MenuPage.GearPick:
                    Equip(id);
                    break;
                case MenuPage.Items:
                    ItemId = id;
                    if (Mode.Spec.FindItem(id).Target == ItemTarget.All)
                    {
                        UseItem(null);
                    }
                    else
                    {
                        PlaySound(SoundKeys.Confirm);
                        Go(MenuPage.ItemTarget, MemberIndex);
                    }

                    break;
                case MenuPage.ItemTarget:
                    UseItem(id);
                    break;
                case MenuPage.Shop:
                    PlaySound(SoundKeys.Confirm);
                    Go(id == BuyRow ? MenuPage.Buy : MenuPage.Sell, 0);
                    break;
                case MenuPage.Buy:
                    Trade(id, true);
                    break;
                case MenuPage.Sell:
                    Trade(id, false);
                    break;
                case MenuPage.Inn:
                    Stay();
                    break;
            }
        }

        private void ConfirmTop(string id)
        {
            if (id == CloseRow)
            {
                CloseMenu();
                return;
            }

            if (id == SettingsRow)
            {
                OpenSettings();
                return;
            }

            PlaySound(SoundKeys.Confirm);
            switch (id)
            {
                case StatusRow:
                    Go(MenuPage.Status, MemberIndex);
                    break;
                case GearRow:
                    Go(MenuPage.Gear, 0);
                    break;
                case ItemsRow:
                    Go(MenuPage.Items, 0);
                    break;
                case ShopRow:
                    Go(MenuPage.Shop, 0);
                    break;
                case InnRow:
                    Go(MenuPage.Inn, 0);
                    break;
            }
        }

        private void Equip(string gearId)
        {
            var member = Member;
            var unequip = gearId == UnequipRow;
            var result = unequip ? Mode.Unequip(member.Id, SlotId) : Mode.Equip(member.Id, SlotId, gearId);
            Debug.Log(Log.Equipped(member.Id, SlotId, unequip ? null : gearId, result), this);
            if (result == EquipResult.Done)
            {
                Go(MenuPage.Gear, 0);
                Selected = Mathf.Max(0, _rowIds.IndexOf(SlotId));
            }

            Feedback(result == EquipResult.Done, EquipGroup, result);
        }

        private void UseItem(string memberId)
        {
            var result = Mode.UseItem(ItemId, memberId);
            Debug.Log(Log.ItemUsed(ItemId, memberId, result), this);
            if (result == ItemUseResult.Done && Game.Inventory.CountOf(ItemId) == 0)
            {
                var index = Selected;
                Go(MenuPage.Items, Page == MenuPage.Items ? index : 0);
            }
            else
            {
                Rebuild();
            }

            Feedback(result == ItemUseResult.Done, ItemGroup, result);
        }

        private void Trade(string itemId, bool buying)
        {
            var result = buying ? Mode.Buy(itemId) : Mode.Sell(itemId);
            Debug.Log(buying ? Log.Bought(itemId, result, Game.Money) : Log.Sold(itemId, result, Game.Money), this);
            Rebuild();
            Feedback(result == TradeResult.Done, TradeGroup, result);
        }

        private void Stay()
        {
            var result = Mode.Stay();
            Debug.Log(Log.Stayed(Mode.Inn?.Id ?? string.Empty, result, Game.Money), this);
            Rebuild();
            Feedback(result == InnResult.Done, InnGroup, result);
        }

        private void Back()
        {
            switch (Page)
            {
                case MenuPage.Top:
                    CloseMenu();
                    return;
                case MenuPage.Status:
                    Go(MenuPage.Top, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(StatusRow));
                    break;
                case MenuPage.Gear:
                    Go(MenuPage.Top, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(GearRow));
                    break;
                case MenuPage.Items:
                    Go(MenuPage.Top, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(ItemsRow));
                    break;
                case MenuPage.Shop:
                    Go(MenuPage.Top, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(ShopRow));
                    break;
                case MenuPage.Inn:
                    Go(MenuPage.Top, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(InnRow));
                    break;
                case MenuPage.GearPick:
                    Go(MenuPage.Gear, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(SlotId));
                    break;
                case MenuPage.ItemTarget:
                    Go(MenuPage.Items, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(ItemId));
                    break;
                case MenuPage.Buy:
                case MenuPage.Sell:
                    var row = Page == MenuPage.Buy ? BuyRow : SellRow;
                    Go(MenuPage.Shop, 0);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(row));
                    break;
                default:
                    return;
            }

            PlaySound(SoundKeys.Cancel);
        }

        // メニューを閉じずに設定の画面を重ねるのは、設定を閉じたときに同じ行から続けられるようにするため。
        private void OpenSettings()
        {
            var opened = SettingsOpener != null && SettingsOpener();
            PlaySound(opened ? SoundKeys.Confirm : SoundKeys.Refuse);
            Debug.Log(Log.Tag + " settings " + (opened ? "opened" : "could not be opened") + " from the menu", this);
        }

        private MenuScreenState StateNow()
        {
            return new MenuScreenState(Page, TitleNow(), _rows, Selected, FactsNow(), StatsNow(), DetailNow(), Message);
        }

        private string TitleNow()
        {
            switch (Page)
            {
                case MenuPage.Status:
                case MenuPage.Gear:
                case MenuPage.GearPick:
                case MenuPage.Buy:
                    return MemberNameOf(Member);
                case MenuPage.Items:
                    return _text.Get(_keys.Items);
                case MenuPage.ItemTarget:
                    return ItemNameOf(ItemId);
                case MenuPage.Shop:
                case MenuPage.Sell:
                    return Mode.Shop == null ? string.Empty : _text.Get(string.IsNullOrEmpty(Mode.Shop.NameKey) ? Mode.Shop.Id : Mode.Shop.NameKey);
                case MenuPage.Inn:
                    return Mode.Inn == null ? string.Empty : _text.Get(string.IsNullOrEmpty(Mode.Inn.NameKey) ? Mode.Inn.Id : Mode.Inn.NameKey);
                default:
                    return string.Empty;
            }
        }

        private List<ListMenuRow> FactsNow()
        {
            var facts = new List<ListMenuRow>();
            var member = Member;
            if (member != null && (Page == MenuPage.Status || Page == MenuPage.Gear || Page == MenuPage.GearPick))
            {
                facts.Add(new ListMenuRow(_text.Get(_keys.Level), Number(member.Level)));
                facts.Add(new ListMenuRow(_text.Get(_keys.Hp), Number(member.Hp) + "/" + Number(member.MaxHp)));
                facts.Add(new ListMenuRow(_text.Get(_keys.Mp), Number(member.Mp) + "/" + Number(member.MaxMp)));
                facts.Add(new ListMenuRow(_text.Get(_keys.NextLevel), Number(member.Progress.ExperienceToNextLevel)));
            }

            facts.Add(new ListMenuRow(_text.Get(_keys.Money), Number(Game.Money)));
            return facts;
        }

        // 装備の候補や店の装備を指している間は、付け替えた後の値を After に入れて差を見せる。
        private List<StatRow> StatsNow()
        {
            var stats = new List<StatRow>();
            var member = Member;
            if (member == null)
            {
                return stats;
            }

            IReadOnlyList<StatChange> changes = null;
            switch (Page)
            {
                case MenuPage.Status:
                case MenuPage.Gear:
                    break;
                case MenuPage.GearPick:
                    var gearId = SelectedId;
                    if (Mode.PreviewEquip(member.Id, SlotId, gearId == UnequipRow ? null : gearId, out var preview) == EquipResult.Done)
                    {
                        changes = preview;
                    }

                    break;
                case MenuPage.Buy:
                    changes = PreviewPurchase(member, SelectedId);
                    if (changes == null)
                    {
                        return stats;
                    }

                    break;
                default:
                    return stats;
            }

            foreach (var stat in member.Stats.Spec.Stats)
            {
                var before = member.Stats.Value(stat.Id);
                var after = before;
                if (changes != null)
                {
                    foreach (var change in changes)
                    {
                        if (change.StatId == stat.Id)
                        {
                            after = change.After;
                        }
                    }
                }

                stats.Add(new StatRow(_text.Get(_keys.Stat(stat.Id)), before, after));
            }

            return stats;
        }

        // 店の装備は、見ている仲間が付けられるなら、受け入れる最初のスロットに付けたときの差を見せる。
        private IReadOnlyList<StatChange> PreviewPurchase(PartyMember member, string itemId)
        {
            var gear = Game.Content.FindGear(itemId);
            if (gear == null || !Mode.CanWear(member.Id, itemId))
            {
                return null;
            }

            var slots = member.Gear.Spec.SlotsFor(gear.Kind);
            if (slots.Count == 0)
            {
                return null;
            }

            return Mode.PreviewEquip(member.Id, slots[0].Id, itemId, out var changes) == EquipResult.Done ? changes : null;
        }

        private string DetailNow()
        {
            switch (Page)
            {
                case MenuPage.Items:
                case MenuPage.GearPick:
                case MenuPage.Buy:
                case MenuPage.Sell:
                    return ItemDescriptionOf(SelectedId);
                default:
                    return string.Empty;
            }
        }

        // 同じ品が所持品の何か所かに分かれていても 1 行にする。
        private List<string> OwnedIds()
        {
            var ids = new List<string>();
            var seen = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var stack in Game.Inventory.Stacks)
            {
                if (stack.Count > 0 && seen.Add(stack.ItemId))
                {
                    ids.Add(stack.ItemId);
                }
            }

            return ids;
        }

        private void AddRow(string id, string label, string value = null, bool enabled = true)
        {
            _rowIds.Add(id);
            _rows.Add(new ListMenuRow(label, value, enabled));
        }
    }
}
