using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class EaseJson
    {
        public const string ResourcePath = "Tuning/ease";

        public const string BackOvershootItem = "backOvershoot";
        public const string ElasticPeriodItem = "elasticPeriod";

        public const string LinearKey = "linear";

        public const EaseKind UnknownKeyFallback = EaseKind.Linear;

        private const string _kind = "ease JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { BackOvershootItem, ElasticPeriodItem };

        // 列挙の名前をそのまま書かせると名前を変えたときにデータが読めなくなるので、データ用のキーを別に持つ。並びは EaseKind の値の順。
        public static IReadOnlyList<string> Keys { get; } = new[]
        {
            LinearKey,
            "easeInQuad",
            "easeOutQuad",
            "easeInOutQuad",
            "easeInCubic",
            "easeOutCubic",
            "easeInOutCubic",
            "easeOutBack",
            "easeOutElastic",
            "easeOutBounce",
        };

        public static EaseSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var backOvershoot = fields.ReadFloat(BackOvershootItem, EaseSpec.DefaultBackOvershoot);
                var elasticPeriod = fields.ReadFloat(ElasticPeriodItem, EaseSpec.DefaultElasticPeriod);
                return SpecJsonReader.Build(fields, ItemNames, () => new EaseSpec(backOvershoot, elasticPeriod));
            });
        }

        public static string Key(EaseKind kind)
        {
            return Keys[(int)SpecGuard.Defined(kind, nameof(kind))];
        }

        public static bool TryKind(string key, out EaseKind kind)
        {
            for (var i = 0; i < Keys.Count; i++)
            {
                if (string.Equals(Keys[i], key, StringComparison.Ordinal))
                {
                    kind = (EaseKind)i;
                    return true;
                }
            }

            kind = UnknownKeyFallback;
            return false;
        }

        // 曲線の書き間違いで画面が動かなくなるほどではないので、ファイルごと既定値に戻さず、その項目だけ Linear にして problems に残す。
        public static EaseKind ReadKind(string key, string item, string tag, ICollection<string> problems)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (tag == null)
            {
                throw new ArgumentNullException(nameof(tag));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (TryKind(key, out var kind))
            {
                return kind;
            }

            problems.Add(ContentLog.UnknownKey(tag, item, key, Key(UnknownKeyFallback)));
            return UnknownKeyFallback;
        }

        // 項目が無ければ fallback を返す。文字列でない値は書き方の誤りなので、知らないキーとは違い ServerDataJsonException で断る。
        public static EaseKind ReadKind(ServerDataJson.Fields fields, string name, EaseKind fallback, string tag, ICollection<string> problems)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            SpecGuard.Defined(fallback, nameof(fallback));
            var node = fields.Find(name);
            if (node == null)
            {
                return fallback;
            }

            var item = fields.ItemPath(name);
            return ReadKind(fields.ToText(item, node), item, tag, problems);
        }
    }
}
