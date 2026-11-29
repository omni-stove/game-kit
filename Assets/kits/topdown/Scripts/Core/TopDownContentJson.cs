using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class TopDownContentJson
    {
        public static TopDownContent Read(
            TopDownSource tuning,
            TopDownSource stamina,
            TopDownSource enemies,
            TopDownSource behaviors,
            TopDownSource rooms,
            ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ReadOne(tuning, TopDownSpecJson.Parse, TopDownSpec.Default, problems);
            // core の StaminaJson は文書の最上位しか読めず tuning.json の入れ子から読めないので、スタミナだけ stamina.json に分ける。
            var staminaSpec = ReadOne(stamina, (text, name) => StaminaJson.Parse(text, name, TopDownUses.DefaultCosts), TopDownUses.DefaultStamina, problems);
            var catalog = ReadOne(enemies, TopDownEnemyJson.Parse, TopDownEnemyCatalog.Default, problems);
            var trees = ReadOne(behaviors, ParseTrees, TopDownBrain.DefaultTrees, problems);
            var layout = ReadOne(rooms, TopDownLayoutJson.Parse, TopDownLayoutSpec.Default, problems);

            try
            {
                return new TopDownContent(spec, staminaSpec, catalog, trees, layout);
            }
            catch (ArgumentException e)
            {
                problems.Add(TopDownLog.ContentRejected(e.Message));
                return TopDownContent.Default;
            }
        }

        // trees が無いか空のファイルは、空の一覧ではなく既定の木として読む。空のままだとどの敵の木も見つからず、内容ごと既定値に戻ってしまうため。
        public static IReadOnlyList<BehaviorTreeSpec> ParseTrees(string text, string sourceName)
        {
            var trees = BehaviorTreeJson.Parse(text, sourceName);
            return trees.Count == 0 ? TopDownBrain.DefaultTrees : trees;
        }

        private static T ReadOne<T>(TopDownSource source, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            if (!source.Found)
            {
                problems.Add(TopDownLog.SourceMissing(source.Name));
                return fallback;
            }

            try
            {
                return parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(TopDownLog.SourceRejected(e.Message));
                return fallback;
            }
        }
    }
}
