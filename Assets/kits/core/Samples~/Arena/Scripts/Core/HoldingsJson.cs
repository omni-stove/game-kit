using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // セーブと最初の所持 (starter.json) は同じ項目で書く。枠に着けたパーツは core の EquipmentSave と同じ形 ({slotId, itemId} の一覧) で書く。
    // セーブは版を持ち、読めなければ FormatException で断る。最初の所持は調整値として読み、書かなかった項目は Holdings.Starter を使い、
    // 誤りは TuningJsonException で場所付きで断る。
    public static class HoldingsJson
    {
        // 1 は枠を名前で固定していた頃の形 (parts と loadout) で、パーツの id も今の表と違うので読まない。
        public const int CurrentVersion = 2;

        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので '-' でつなぐ。
        public const string DefaultSlot = "arena-parts";

        public const string VersionItem = "version";
        public const string ItemsItem = "items";
        public const string EquippedListItem = EquipmentSave.EquippedListItem;
        public const string SlotIdItem = EquipmentSave.SlotIdItem;
        public const string ItemIdItem = EquipmentSave.ItemIdItem;

        private const string _saveKind = "arena owned parts save JSON";
        private const string _starterKind = "arena starter JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, ItemsItem, EquippedListItem };

        public static IReadOnlyList<string> StarterItemNames { get; } = new[] { ItemsItem, EquippedListItem };

        public static IReadOnlyList<string> EntryItemNames { get; } = new[] { SlotIdItem, ItemIdItem };

        public static string Write(Holdings owned)
        {
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.StringArray(ItemsItem, owned.Carried);
            WriteEquipped(writer, EquippedListItem, owned.Equipped);
            return writer.Finish();
        }

        // {slotId, itemId} の一覧を書く。robots.json の機体の組も同じ形で読む。
        public static void WriteEquipped(JsonWriter writer, string name, IReadOnlyList<EquippedItem> equipped)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            writer.BeginArray(name);
            foreach (var entry in equipped)
            {
                writer.BeginElement();
                writer.String(SlotIdItem, entry.SlotId);
                writer.String(ItemIdItem, entry.ItemId);
                writer.EndObject();
            }

            writer.EndArray();
        }

        // 一覧に無いパーツ・枠に合わないパーツ・同じパーツを 2 つ持つ所持は、項目の場所を付けた FormatException で断る。
        public static Holdings Read(string text, string sourceName, Armory armory)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            var source = ServerDataJson.SourceOf(sourceName, _saveKind);
            try
            {
                var node = ServerDataJson.ParseDocument(text, source, _saveKind);
                CheckVersion(node, source);
                var root = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, ItemNames);
                return ReadHoldings(root, armory, null);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        public static bool CanRead(string text, Armory armory)
        {
            if (text == null)
            {
                return false;
            }

            try
            {
                Read(text, null, armory);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static Holdings ParseStarter(string text, string sourceName, Armory armory)
        {
            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            return SpecJsonReader.Read(text, sourceName, _starterKind, StarterItemNames, fields => ReadHoldings(fields, armory, Holdings.Starter));
        }

        // 読める本体の判定に今のパーツの表を使い、表から消えたパーツを持つセーブは壊れたものとして前の世代から戻させる。
        public static SaveBundle OpenSaves(ISaveStorage storage, BackupSaveSpec spec, Armory armory, Action<string> log)
        {
            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            return new SaveBundle(storage, spec, text => CanRead(text, armory), log);
        }

        // 所持は場に置いた物の状態を持たないので、配置物の状態は空の台帳で書く。
        public static void Save(SaveBundle saves, Holdings owned, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            saves.Write(slot, Write(owned), new WorldStateLedger());
        }

        // セーブが無い・どの世代も読めないときは false を返し、呼ぶ側に最初の所持から始めさせる。
        // OpenSaves で開いていない SaveBundle が読めない本体を返したときは FormatException を投げる。
        public static bool TryLoad(SaveBundle saves, Armory armory, out Holdings owned, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            owned = null;
            if (!saves.TryRead(slot, out var text, out _))
            {
                return false;
            }

            owned = Read(text, slot, armory);
            return true;
        }

        // 書かなければ null を返す。組めない組は誤りの要素の場所で断る。
        public static List<EquippedItem> ReadEquipped(ServerDataJson.Fields parent, string name, Armory armory)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            var equipped = SpecJsonReader.ReadList(parent, name, EntryItemNames, ReadEntry);
            if (equipped == null)
            {
                return null;
            }

            var problem = armory.ProblemOf(equipped, out var index);
            if (problem != null)
            {
                throw parent.Rejected(parent.ElementPath(name, index), problem);
            }

            return equipped;
        }

        private static EquippedItem ReadEntry(ServerDataJson.Fields entry)
        {
            var slotId = SpecJsonReader.RequireText(entry, SlotIdItem);
            var itemId = SpecJsonReader.RequireText(entry, ItemIdItem);
            return new EquippedItem(slotId, itemId);
        }

        // 版の違うセーブは項目の名前も違いうるので、知らない項目として断る前に版を確かめる。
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

            var fields = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, known);
            var version = fields.ToInt(VersionItem, fields.Require(VersionItem));
            if (version != CurrentVersion)
            {
                throw fields.Rejected(VersionItem, "is " + version + ", but only version " + CurrentVersion + " can be read");
            }
        }

        // fallback が null なら (セーブ) どちらの項目も書かせる。
        private static Holdings ReadHoldings(ServerDataJson.Fields root, Armory armory, Holdings fallback)
        {
            if (fallback == null)
            {
                root.Require(ItemsItem);
                root.Require(EquippedListItem);
            }

            var items = ReadItems(root, armory);
            var equipped = ReadEquipped(root, EquippedListItem, armory);
            if (items == null || equipped == null)
            {
                // 書いていない既定の所持を項目のパスで示すと、ファイルに無い場所を探させるので、項目を書くよう促す。
                var builtIn = new Holdings(items == null ? fallback.Carried : null, equipped == null ? fallback.Equipped : null);
                var problem = ProblemOfBuiltIn(builtIn, armory);
                if (problem != null)
                {
                    throw root.Rejected(null, "the built-in starter parts do not fit (" + problem + "); write " + ItemsItem + " and " + EquippedListItem);
                }

                items ??= new List<string>(fallback.Carried);
                equipped ??= new List<EquippedItem>(fallback.Equipped);
            }

            try
            {
                return new Holdings(items, equipped);
            }
            catch (ArgumentException e)
            {
                throw root.Rejected(e.ParamName == nameof(items) ? root.ItemPath(ItemsItem) : root.ItemPath(EquippedListItem), e.Message, e);
            }
        }

        private static List<string> ReadItems(ServerDataJson.Fields root, Armory armory)
        {
            if (root.Find(ItemsItem) == null)
            {
                return null;
            }

            var nodes = root.Array(ItemsItem);
            var ids = new List<string>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var path = root.ElementPath(ItemsItem, i);
                var id = SpecGuard.ReferenceId(root.ToText(path, nodes[i]));
                if (!armory.Contains(id))
                {
                    throw root.Rejected(path, "no part with id '" + id + "'");
                }

                ids.Add(id);
            }

            return ids;
        }

        private static string ProblemOfBuiltIn(Holdings holdings, Armory armory)
        {
            foreach (var id in holdings.Carried)
            {
                if (!armory.Contains(id))
                {
                    return "no part with id '" + id + "'";
                }
            }

            return armory.ProblemOf(holdings.Equipped, out _);
        }
    }
}
