using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rpg.Core
{
    // 進行の状態を保存用の JSON にする。モードと戦っている群れは書かず、読み戻すとフィールドから続ける。戦闘の途中の状態は戦闘のモードが持ち、
    // 進行からは書き出せないため。
    // 壊れた保存や今の内容に無い Id は、項目の場所を付けた FormatException で断り、読み込む前の状態を変えない。
    public static class GameSaveJson
    {
        public const int CurrentVersion = 1;

        public const string VersionItem = "version";
        public const string MoneyItem = "money";
        public const string LocationItem = "location";
        public const string PartyItem = "party";
        public const string InventoryItem = "inventory";
        public const string FlagsItem = "flags";

        public const string MapIdItem = "mapId";
        public const string XItem = "x";
        public const string YItem = "y";

        public const string MemberIdItem = "memberId";
        public const string ExperienceItem = "experience";
        public const string HpItem = "hp";
        public const string MpItem = "mp";
        public const string EquipmentItem = "equipment";
        public const string AilmentsItem = "ailments";

        public const string StatusIdItem = "statusId";
        public const string TurnsItem = "turns";

        public const string KeyItem = "key";
        public const string ValueItem = "value";

        private const string _kind = "rpg save JSON";

        private static readonly char[] _nonIntegerMarks = { '.', 'e', 'E' };

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, MoneyItem, LocationItem, PartyItem, InventoryItem, FlagsItem };

        public static IReadOnlyList<string> LocationItemNames { get; } = new[] { MapIdItem, XItem, YItem };

        public static IReadOnlyList<string> MemberItemNames { get; } = new[] { MemberIdItem, ExperienceItem, HpItem, MpItem, EquipmentItem, AilmentsItem };

        public static IReadOnlyList<string> AilmentItemNames { get; } = new[] { StatusIdItem, TurnsItem };

        public static IReadOnlyList<string> FlagItemNames { get; } = new[] { KeyItem, ValueItem };

        public static string Write(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.Int(MoneyItem, game.Money);

            writer.BeginObject(LocationItem);
            writer.String(MapIdItem, game.MapId);
            writer.Int(XItem, game.X);
            writer.Int(YItem, game.Y);
            writer.EndObject();

            writer.BeginArray(PartyItem);
            foreach (var member in game.Party.Members)
            {
                writer.BeginElement();
                writer.String(MemberIdItem, member.Id);

                // 経験値は int を超えうるが JsonWriter は int しか書かないので、数の字句をそのまま埋める。
                writer.Embed(ExperienceItem, member.Experience.ToString(CultureInfo.InvariantCulture));
                writer.Int(HpItem, member.Hp);
                writer.Int(MpItem, member.Mp);
                writer.BeginArray(EquipmentItem);
                foreach (var equipped in member.Gear.Equipped)
                {
                    writer.BeginElement();
                    writer.String(ContentJsonParts.SlotIdItem, equipped.SlotId);
                    writer.String(ContentJsonParts.ItemIdItem, equipped.ItemId);
                    writer.EndObject();
                }

                writer.EndArray();
                writer.BeginArray(AilmentsItem);
                foreach (var effect in game.Ailments.ActiveOf(member.Id))
                {
                    writer.BeginElement();
                    writer.String(StatusIdItem, effect.KindId);
                    writer.Int(TurnsItem, BattleStatusSpec.TurnsOf(effect.RemainingSeconds));
                    writer.EndObject();
                }

                writer.EndArray();
                writer.EndObject();
            }

            writer.EndArray();

            // 山ごとに書くのは、読み戻したときに山の分け方と並びを同じにするため。数をまとめて足し直すと、減らした山に後の山が詰まって並びが変わる。
            writer.BeginArray(InventoryItem);
            foreach (var stack in game.Inventory.Stacks)
            {
                writer.BeginElement();
                writer.String(ContentJsonParts.ItemIdItem, stack.ItemId);
                writer.Int(ContentJsonParts.CountItem, stack.Count);
                writer.EndObject();
            }

            writer.EndArray();

            writer.BeginArray(FlagsItem);
            foreach (var key in game.Flags.Keys)
            {
                writer.BeginElement();
                writer.String(KeyItem, key);
                writer.Int(ValueItem, game.Flags.Get(key));
                writer.EndObject();
            }

            writer.EndArray();
            return writer.Finish();
        }

        public static void Read(Game game, string text, string sourceName)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var node = ServerDataJson.ParseDocument(text, source, _kind);
                CheckVersion(node, source);
                var root = new ServerDataJson.Fields(source, _kind, node, string.Empty, ItemNames);
                var content = game.Content;

                var money = ReadCount(root, MoneyItem);
                if (money > content.Rules.MaxMoney)
                {
                    throw root.Rejected(MoneyItem, "is " + money + ", above the max money " + content.Rules.MaxMoney);
                }

                root.Require(LocationItem);
                var location = root.Object(LocationItem, LocationItemNames);
                var mapId = SpecJsonReader.RequireText(location, MapIdItem);
                if (mapId.Length > 0 && content.FindMap(mapId) == null)
                {
                    throw location.Rejected(location.ItemPath(MapIdItem), "the map '" + mapId + "' is not in the maps");
                }

                var x = location.ToInt(location.ItemPath(XItem), location.Require(XItem));
                var y = location.ToInt(location.ItemPath(YItem), location.Require(YItem));

                var ailments = new List<KeyValuePair<string, StatusEffectSpec>>();
                var members = ReadParty(root, content, ailments);
                var stacks = ReadInventory(root, content);
                var flags = ReadFlags(root);

                game.Restore(money, mapId, x, y, members, stacks, flags, ailments);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        // 版の違う保存は項目の名前も違いうるので、知らない項目として断る前に版を確かめる。
        private static void CheckVersion(JsonNode node, string source)
        {
            var known = new List<string>();
            if (node.Kind == JsonNodeKind.Object)
            {
                foreach (var member in node.Members)
                {
                    known.Add(member.Key);
                }
            }

            var fields = new ServerDataJson.Fields(source, _kind, node, string.Empty, known);
            var version = fields.ToInt(VersionItem, fields.Require(VersionItem));
            if (version != CurrentVersion)
            {
                throw fields.Rejected(VersionItem, "is " + version + ", but only version " + CurrentVersion + " can be read");
            }
        }

        private static List<PartyMember> ReadParty(ServerDataJson.Fields root, Content content, List<KeyValuePair<string, StatusEffectSpec>> ailments)
        {
            root.Require(PartyItem);
            var nodes = root.Array(PartyItem);
            if (nodes.Count > content.Rules.MaxPartySize)
            {
                throw root.Rejected(PartyItem, "has " + nodes.Count + " members, above the max party size " + content.Rules.MaxPartySize);
            }

            var members = new List<PartyMember>(nodes.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
            {
                var entry = root.Element(nodes[i], PartyItem, i, MemberItemNames);
                var memberId = SpecJsonReader.RequireText(entry, MemberIdItem);
                var spec = content.FindMember(memberId);
                if (spec == null)
                {
                    throw entry.Rejected(entry.ItemPath(MemberIdItem), "the member '" + memberId + "' is not in the members");
                }

                if (!ids.Add(memberId))
                {
                    throw entry.Rejected(entry.ItemPath(MemberIdItem), "the member '" + memberId + "' is in the party twice");
                }

                var experience = ReadExperience(entry);
                var hp = ReadCount(entry, HpItem);
                var mp = ReadCount(entry, MpItem);
                entry.Require(EquipmentItem);
                var equipment = ContentJsonParts.ReadEquipped(entry, EquipmentItem);

                var member = new PartyMember(content, spec, experience);
                var refused = member.Gear.Restore(equipment);
                if (refused.Count > 0)
                {
                    throw entry.Rejected(
                        entry.ElementPath(EquipmentItem, IndexOf(equipment, refused[0])), "the member cannot wear " + refused[0] + " with the current gear slots and items");
                }

                member.RestorePoints(hp, mp);
                members.Add(member);
                ReadAilments(entry, content, memberId, ailments);
            }

            return members;
        }

        // 状態異常を足す前の保存には ailments が無いので、書いていなければ何もかかっていないものとして読む。
        private static void ReadAilments(ServerDataJson.Fields member, Content content, string memberId, List<KeyValuePair<string, StatusEffectSpec>> ailments)
        {
            if (member.Find(AilmentsItem) == null)
            {
                return;
            }

            var nodes = member.Array(AilmentsItem);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
            {
                var entry = member.Element(nodes[i], AilmentsItem, i, AilmentItemNames);
                var statusId = SpecJsonReader.RequireText(entry, StatusIdItem);
                var status = content.BattleSpec.FindStatus(statusId);
                if (status == null)
                {
                    throw entry.Rejected(entry.ItemPath(StatusIdItem), "the status '" + statusId + "' is not in the battle statuses of the rules");
                }

                if (!ids.Add(statusId))
                {
                    throw entry.Rejected(entry.ItemPath(StatusIdItem), "the status '" + statusId + "' is listed twice");
                }

                var turns = ReadCount(entry, TurnsItem);
                if (turns < 1)
                {
                    throw entry.Rejected(entry.ItemPath(TurnsItem), "must be at least 1");
                }

                ailments.Add(new KeyValuePair<string, StatusEffectSpec>(memberId, status.EffectFor(turns)));
            }
        }

        private static List<InventoryEntry> ReadInventory(ServerDataJson.Fields root, Content content)
        {
            root.Require(InventoryItem);
            var nodes = root.Array(InventoryItem);
            var rule = content.ItemCatalog.Rule;
            if (nodes.Count > rule.StackCapacity)
            {
                throw root.Rejected(InventoryItem, "has " + nodes.Count + " stacks, above the limit of " + rule.StackCapacity);
            }

            var stacks = new List<InventoryEntry>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var entry = root.Element(nodes[i], InventoryItem, i, ContentJsonParts.ItemCountNames);
                var itemId = SpecJsonReader.RequireText(entry, ContentJsonParts.ItemIdItem);
                if (!content.ItemCatalog.TryFind(itemId, out var item))
                {
                    throw entry.Rejected(entry.ItemPath(ContentJsonParts.ItemIdItem), "the item '" + itemId + "' is in neither the items nor the gear items");
                }

                var count = ReadCount(entry, ContentJsonParts.CountItem);
                if (count < 1 || count > item.MaxStack)
                {
                    throw entry.Rejected(entry.ItemPath(ContentJsonParts.CountItem), "is " + count + ", but a stack of '" + itemId + "' holds 1 to " + item.MaxStack);
                }

                // 所持品の決まりはキットが格子を使わない既定に決めているので、どの山も左上に置いて並びだけで持つ。
                stacks.Add(new InventoryEntry(i + 1, itemId, count, 0, 0, false));
            }

            return stacks;
        }

        private static Dictionary<string, int> ReadFlags(ServerDataJson.Fields root)
        {
            root.Require(FlagsItem);
            var nodes = root.Array(FlagsItem);
            var flags = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
            {
                var entry = root.Element(nodes[i], FlagsItem, i, FlagItemNames);
                var key = SpecJsonReader.RequireText(entry, KeyItem);
                if (string.IsNullOrWhiteSpace(key))
                {
                    throw entry.Rejected(entry.ItemPath(KeyItem), "must not be empty");
                }

                key = key.Trim();
                if (flags.ContainsKey(key))
                {
                    throw entry.Rejected(entry.ItemPath(KeyItem), "the flag '" + key + "' is listed twice");
                }

                flags.Add(key, entry.ToInt(entry.ItemPath(ValueItem), entry.Require(ValueItem)));
            }

            return flags;
        }

        private static int ReadCount(ServerDataJson.Fields fields, string name)
        {
            var value = fields.ToInt(fields.ItemPath(name), fields.Require(name));
            if (value < 0)
            {
                throw fields.Rejected(fields.ItemPath(name), "must not be negative");
            }

            return value;
        }

        private static long ReadExperience(ServerDataJson.Fields fields)
        {
            var item = fields.ItemPath(ExperienceItem);
            var node = fields.Require(ExperienceItem);
            if (node.Kind != JsonNodeKind.Number || node.Text.IndexOfAny(_nonIntegerMarks) >= 0)
            {
                throw fields.Invalid(item, node, "must be a whole number, but is " + node.Describe());
            }

            if (!long.TryParse(node.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
            {
                throw fields.Invalid(item, node, "is out of the 64-bit integer range");
            }

            if (value < 0L)
            {
                throw fields.Invalid(item, node, "must not be negative");
            }

            return value;
        }

        private static int IndexOf(List<EquippedItem> list, EquippedItem item)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], item))
                {
                    return i;
                }
            }

            return 0;
        }
    }
}
