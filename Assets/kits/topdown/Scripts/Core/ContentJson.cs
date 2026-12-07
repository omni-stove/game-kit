using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(
            ContentSource tuning,
            ContentSource stamina,
            ContentSource enemies,
            ContentSource behaviors,
            ContentSource rooms,
            ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ReadOne(tuning, SpecJson.Parse, Spec.Default, problems);
            // core の StaminaJson は文書の最上位しか読めず tuning.json の入れ子から読めないので、スタミナだけ stamina.json に分ける。
            var staminaSpec = ReadOne(stamina, (text, name) => StaminaJson.Parse(text, name, Uses.DefaultCosts), Uses.DefaultStamina, problems);
            var catalog = ReadOne(enemies, EnemyJson.Parse, EnemyCatalog.Default, problems);
            var trees = ReadOne(behaviors, ParseTrees, Brain.DefaultTrees, problems);
            var layout = ReadOne(rooms, LayoutJson.Parse, LayoutSpec.Default, problems);

            try
            {
                return new Content(spec, staminaSpec, catalog, trees, layout);
            }
            catch (ArgumentException e)
            {
                problems.Add(Log.ContentRejected(e.Message));
                return Content.Default;
            }
        }

        // trees が無いか空のファイルは、空の一覧ではなく既定の木として読む。空のままだとどの敵の木も見つからず、内容ごと既定値に戻ってしまうため。
        public static IReadOnlyList<BehaviorTreeSpec> ParseTrees(string text, string sourceName)
        {
            var trees = BehaviorTreeJson.Parse(text, sourceName);
            return trees.Count == 0 ? Brain.DefaultTrees : trees;
        }

        private static T ReadOne<T>(ContentSource source, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            return ContentSourceReader.ReadOr(source, parse, fallback, (problem, detail) => problems.Add(Describe(problem, detail)));
        }

        internal static string Describe(ContentSourceProblem problem, string detail)
        {
            return problem == ContentSourceProblem.Missing ? Log.SourceMissing(detail) : Log.SourceRejected(detail);
        }
    }
}
