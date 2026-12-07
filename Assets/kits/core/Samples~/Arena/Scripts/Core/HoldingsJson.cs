using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // セーブは版を持ち、枠に着けたパーツを core の EquipmentSave の文書のまま equipment に入れる。読めなければ FormatException で断る。
    // 最初の所持 (starter.json) は調整値として読み、枠に着けたパーツを {slotId, itemId} の一覧で書かせる。書かなかった項目は Holdings.Starter を使い、
    // 誤りは TuningJsonException で場所付きで断る。
    public static class HoldingsJson
    {
        // 1 は枠を名前で固定していた頃の形 (parts と loadout) で、パーツの id も今の表と違うので読まない。
        public const int CurrentVersion = 3;

        // 枠に着けたパーツを equipped に直に並べていた頃の形。手元に残るセーブから所持を戻せるよう読む。次に書くときは今の形になる。
        public const int EquippedListVersion = 2;

        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので '-' でつなぐ。
        public const string DefaultSlot = "arena-parts";

        public const string VersionItem = "version";
        public const string ItemsItem = "items";
        public const string EquipmentItem = "equipment";
        public const string EquippedListItem = EquipmentSave.EquippedListItem;
        public const string SlotIdItem = EquipmentSave.SlotIdItem;
        public const string ItemIdItem = EquipmentSave.ItemIdItem;

        private const string _saveKind = "arena owned parts save JSON";
        private const string _starterKind = "arena starter JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, ItemsItem, EquipmentItem };

        public static IReadOnlyList<string> EquippedListItemNames { get; } = new[] { VersionItem, ItemsItem, EquippedListItem };

        public static IReadOnlyList<string> EquipmentItemNames { get; } = new[] { EquipmentSave.VersionItem, EquipmentSave.EquippedListItem };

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
            writer.Embed(EquipmentItem, EquipmentSave.ToJson(owned.Equipped));
            return writer.Finish();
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
                if (CheckVersion(node, source) == EquippedListVersion)
                {
                    var listed = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, EquippedListItemNames);
                    listed.Require(ItemsItem);
                    listed.Require(EquippedListItem);
                    return Create(listed, ReadItems(listed, armory), ReadEquipped(listed, EquippedListItem, armory), EquippedListItem);
                }

                var root = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, ItemNames);
                root.Require(ItemsItem);
                return Create(root, ReadItems(root, armory), ReadEquipment(root, armory), EquipmentItem);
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

            return SpecJsonReader.Read(text, sourceName, _starterKind, StarterItemNames, fields => ReadStarter(fields, armory, Holdings.Starter));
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

        // 中身の誤りは core の EquipmentSave の言葉で断り、パーツの表に合うかはそのあとで要素の場所を付けて断る。
        private static List<EquippedItem> ReadEquipment(ServerDataJson.Fields root, Armory armory)
        {
            var node = root.Require(EquipmentItem);
            var equipment = root.Object(EquipmentItem, EquipmentItemNames);
            var entries = EquipmentSave.FromJson(JsonWriter.NodeText(node), out var problem);
            if (entries == null)
            {
                throw root.Rejected(equipment.Path, problem);
            }

            var equipped = new List<EquippedItem>(entries);
            var unfit = armory.ProblemOf(equipped, out var index);
            if (unfit != null)
            {
                throw root.Rejected(equipment.ElementPath(EquippedListItem, index), unfit);
            }

            return equipped;
        }

        private static Holdings Create(ServerDataJson.Fields root, List<string> items, List<EquippedItem> equipped, string equippedItem)
        {
            try
            {
                return new Holdings(items, equipped);
            }
            catch (ArgumentException e)
            {
                throw root.Rejected(e.ParamName == nameof(items) ? root.ItemPath(ItemsItem) : root.ItemPath(equippedItem), e.Message, e);
            }
        }

        // 版の違うセーブは項目の名前も違いうるので、知らない項目として断る前に版を確かめる。
        private static int CheckVersion(JsonNode node, string source)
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
            if (version != CurrentVersion && version != EquippedListVersion)
            {
                throw fields.Rejected(
                    VersionItem, "is " + version + ", but only version " + CurrentVersion + " (or " + EquippedListVersion + ") can be read");
            }

            return version;
        }

        private static Holdings ReadStarter(ServerDataJson.Fields root, Armory armory, Holdings fallback)
        {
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

            return Create(root, items, equipped, EquippedListItem);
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
