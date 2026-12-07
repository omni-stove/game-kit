using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 調整値の JSON の読み取りに共通する手順。各 *Json が同じ断り方 (TuningJsonException と項目のパス) をそろえるために置く。
    public static class SpecJsonReader
    {
        public const string IdItem = "id";

        public static T Read<T>(string text, string sourceName, string kind, IReadOnlyList<string> itemNames, Func<ServerDataJson.Fields, T> build)
        {
            return Read(text, sourceName, kind, itemNames, source => ServerDataJson.ParseDocument(text, source, kind), build);
        }

        public static T Read<T>(string text, string sourceName, string kind, int maxDepth, IReadOnlyList<string> itemNames, Func<ServerDataJson.Fields, T> build)
        {
            return Read(text, sourceName, kind, itemNames, source => ServerDataJson.ParseDocument(text, source, kind, maxDepth), build);
        }

        private static T Read<T>(
            string text, string sourceName, string kind, IReadOnlyList<string> itemNames, Func<string, JsonNode> parse, Func<ServerDataJson.Fields, T> build)
        {
            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var source = ServerDataJson.SourceOf(sourceName, kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, kind, parse(source), string.Empty, itemNames);
                return build(fields);
            }
            catch (ServerDataJsonException e)
            {
                // KitTuning は TuningJsonException だけを「読めないので既定値で続ける」と扱う。
                var inner = e.InnerException is ArgumentException rejected ? (Exception)rejected : e;
                throw new TuningJsonException(e.SourceName, e.Item, e.Message, inner);
            }
        }

        // Spec は引数名を ParamName に入れて投げ、引数名は項目名と同じなので、知っている名前ならその項目を、知らなければ囲みを示す。
        public static ServerDataJsonException Rejected(ServerDataJson.Fields fields, IReadOnlyList<string> known, ArgumentException e)
        {
            foreach (var name in known)
            {
                if (string.Equals(name, e.ParamName, StringComparison.Ordinal))
                {
                    return fields.Rejected(fields.ItemPath(name), e.Message, e);
                }
            }

            return fields.Rejected(fields.Path.Length == 0 ? null : fields.Path, e.Message, e);
        }

        public static T Build<T>(ServerDataJson.Fields fields, IReadOnlyList<string> known, Func<T> build)
        {
            try
            {
                return build();
            }
            catch (ArgumentException e)
            {
                throw Rejected(fields, known, e);
            }
        }

        // 一覧の項目は書かなければ null を返し、Spec の既定の一覧を使わせる。空の配列は「無し」と読む。
        public static List<T> ReadList<T>(ServerDataJson.Fields fields, string arrayName, IReadOnlyList<string> known, Func<ServerDataJson.Fields, T> read)
        {
            if (fields.Find(arrayName) == null)
            {
                return null;
            }

            var nodes = fields.Array(arrayName);
            var list = new List<T>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var entry = fields.Element(nodes[i], arrayName, i, known);
                list.Add(Build(entry, known, () => read(entry)));
            }

            return list;
        }

        // Id の重なりは 2 つ目の要素の id の場所で断る。読んだ後の型の検査に任せると、どの要素かが分からなくなるため。
        // what は誤りの文で何が重なったかを示す名前 (path・entry of units など)。UseDefault で一覧を書かなければ null を返す。
        public static List<T> ReadUniqueList<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            IReadOnlyList<string> known,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf,
            string what,
            MissingList missing)
        {
            return ReadUniqueList(fields, arrayName, IdItem, known, read, idOf, what, missing);
        }

        public static List<T> ReadUniqueList<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            string idItem,
            IReadOnlyList<string> known,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf,
            string what,
            MissingList missing)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            if (idOf == null)
            {
                throw new ArgumentNullException(nameof(idOf));
            }

            if (string.IsNullOrEmpty(idItem))
            {
                throw new ArgumentException("idItem must not be empty", nameof(idItem));
            }

            SpecGuard.Defined(missing, nameof(missing));
            if (missing == MissingList.Required)
            {
                fields.Require(arrayName);
            }

            var list = ReadList(fields, arrayName, known, read);
            if (list == null)
            {
                return missing == MissingList.UseDefault ? null : new List<T>();
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                var id = idOf(list[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + idItem, "id '" + id + "' is used by more than one " + what);
                }
            }

            return list;
        }

        public static bool Contains(IReadOnlyList<string> names, string name)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            foreach (var candidate in names)
            {
                if (string.Equals(candidate, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // Fields は知らない項目を断るので、項目名の組を選ぶ前に、書かれた鍵だけを生の節で確かめるときに使う。
        public static bool HasMember(JsonNode node, string name)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            foreach (var member in node.Members)
            {
                if (string.Equals(member.Key, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public static List<string> ReadStrings(ServerDataJson.Fields fields, string arrayName)
        {
            if (fields.Find(arrayName) == null)
            {
                return null;
            }

            var nodes = fields.Array(arrayName);
            var list = new List<string>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                list.Add(fields.ToText(fields.ElementPath(arrayName, i), nodes[i]));
            }

            return list;
        }

        public static string RequireText(ServerDataJson.Fields fields, string name)
        {
            return fields.ToText(fields.ItemPath(name), fields.Require(name));
        }
    }
}
