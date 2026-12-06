using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // セーブと最初の所持 (starter.json) は同じ項目で書く。セーブは版を持ち、読めなければ FormatException で断る。
    // 最初の所持は調整値として読み、書かなかった項目は OwnedParts.Starter を使い、誤りは TuningJsonException で場所付きで断る。
    public static class OwnedPartsJson
    {
        public const int CurrentVersion = 1;

        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので '-' でつなぐ。
        public const string DefaultSlot = "arena-parts";

        public const string VersionItem = "version";
        public const string PartsItem = "parts";
        public const string LoadoutItem = "loadout";

        private const string _saveKind = "arena owned parts save JSON";
        private const string _starterKind = "arena starter JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, PartsItem, LoadoutItem };

        public static IReadOnlyList<string> StarterItemNames { get; } = new[] { PartsItem, LoadoutItem };

        // 項目名をスロットの綴りと同じにするのは、組めないスロットを LoadoutException の Slot から項目のパスへ戻すため。
        public static IReadOnlyList<string> LoadoutItemNames => PartSlots.Names;

        public static string Write(OwnedParts owned)
        {
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.StringArray(PartsItem, owned.PartIds);
            writer.BeginObject(LoadoutItem);
            foreach (var slot in PartSlots.All)
            {
                writer.String(PartSlots.NameOf(slot), owned.Loadout.IdOf(slot));
            }

            writer.EndObject();
            return writer.Finish();
        }

        // 一覧に無いパーツ・持っていないパーツを組んだ Loadout・組み切れていない Loadout は、項目の場所を付けた FormatException で断る。
        public static OwnedParts Read(string text, string sourceName, PartCatalog catalog)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var source = ServerDataJson.SourceOf(sourceName, _saveKind);
            try
            {
                var node = ServerDataJson.ParseDocument(text, source, _saveKind);
                CheckVersion(node, source);
                var root = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, ItemNames);
                return ReadOwned(root, catalog, null);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        public static bool CanRead(string text, PartCatalog catalog)
        {
            if (text == null)
            {
                return false;
            }

            try
            {
                Read(text, null, catalog);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static OwnedParts ParseStarter(string text, string sourceName, PartCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            return SpecJsonReader.Read(text, sourceName, _starterKind, StarterItemNames, fields => ReadOwned(fields, catalog, OwnedParts.Starter));
        }

        // 読める本体の判定に今のパーツの一覧を使い、一覧から消えたパーツを持つセーブは壊れたものとして前の世代から戻させる。
        public static SaveBundle OpenSaves(ISaveStorage storage, BackupSaveSpec spec, PartCatalog catalog, Action<string> log)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            return new SaveBundle(storage, spec, text => CanRead(text, catalog), log);
        }

        // 所持は場に置いた物の状態を持たないので、配置物の状態は空の台帳で書く。
        public static void Save(SaveBundle saves, OwnedParts owned, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            saves.Write(slot, Write(owned), new WorldStateLedger());
        }

        // セーブが無い・どの世代も読めないときは false を返し、呼ぶ側に最初の所持から始めさせる。
        // OpenSaves で開いていない SaveBundle が読めない本体を返したときは FormatException を投げる。
        public static bool TryLoad(SaveBundle saves, PartCatalog catalog, out OwnedParts owned, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            owned = null;
            if (!saves.TryRead(slot, out var text, out _))
            {
                return false;
            }

            owned = Read(text, slot, catalog);
            return true;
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
        private static OwnedParts ReadOwned(ServerDataJson.Fields root, PartCatalog catalog, OwnedParts fallback)
        {
            if (fallback == null)
            {
                root.Require(PartsItem);
                root.Require(LoadoutItem);
            }

            var ids = ReadPartIds(root, catalog, fallback);
            var owned = new HashSet<string>(ids, StringComparer.Ordinal);

            var loadoutFields = root.Object(LoadoutItem, LoadoutItemNames);
            var loadout = loadoutFields == null
                ? fallback.Loadout
                : new Loadout(
                    loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Frame), null),
                    loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Legs), null),
                    loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Gun), null),
                    loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Bomb), null),
                    loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Pod), null));

            // 組み切れていない Loadout も断るのは、読み込んだ直後に試合へ出せない所持を作らないため。
            foreach (var slot in PartSlots.All)
            {
                string problem = null;
                LoadoutException cause = null;
                try
                {
                    RobotStatsComposer.Resolve(loadout, catalog, slot);
                    var id = loadout.IdOf(slot);
                    if (!owned.Contains(id))
                    {
                        problem = "part '" + id + "' in the " + PartSlots.NameOf(slot) + " slot is not in " + PartsItem;
                    }
                }
                catch (LoadoutException e)
                {
                    problem = e.Message;
                    cause = e;
                }

                if (problem != null)
                {
                    // 書いていない既定の Loadout を項目のパスで示すと、ファイルに無い場所を探させるので、loadout を書くよう促す。
                    throw loadoutFields != null
                        ? root.Rejected(loadoutFields.ItemPath(PartSlots.NameOf(slot)), problem, cause)
                        : root.Rejected(null, "the built-in starter loadout does not fit (" + problem + "); write " + LoadoutItem, cause);
                }
            }

            return new OwnedParts(ids, loadout);
        }

        private static List<string> ReadPartIds(ServerDataJson.Fields root, PartCatalog catalog, OwnedParts fallback)
        {
            var ids = new List<string>();
            if (root.Find(PartsItem) == null)
            {
                foreach (var id in fallback.PartIds)
                {
                    if (!catalog.Contains(id))
                    {
                        throw root.Rejected(null, "the built-in starter part '" + id + "' is not in these parts; write " + PartsItem);
                    }

                    ids.Add(id);
                }

                return ids;
            }

            var nodes = root.Array(PartsItem);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
            {
                var path = root.ElementPath(PartsItem, i);
                var id = SpecGuard.ReferenceId(root.ToText(path, nodes[i]));
                if (id.Length == 0)
                {
                    throw root.Rejected(path, "must not be empty");
                }

                if (!catalog.Contains(id))
                {
                    throw root.Rejected(path, "no part with id '" + id + "'");
                }

                if (!seen.Add(id))
                {
                    throw root.Rejected(path, "part '" + id + "' is listed more than once");
                }

                ids.Add(id);
            }

            return ids;
        }
    }
}
