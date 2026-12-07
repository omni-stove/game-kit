using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource abilities, ContentSource enemies, ContentSource behaviors, ContentSource rooms, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ContentSourceReader.ReadOr(tuning, SpecJson.Parse, Spec.Default, Log.Tag, problems);
            var abilityCatalog = ContentSourceReader.ReadOr(abilities, AbilityJson.Parse, AbilityCatalog.Default, Log.Tag, problems);
            var enemyCatalog = ContentSourceReader.ReadOr(enemies, EnemyJson.Parse, EnemyCatalog.Default, Log.Tag, problems);
            var trees = ContentSourceReader.ReadOr(behaviors, ParseTrees, Brain.DefaultTrees, Log.Tag, problems);
            var map = ContentSourceReader.ReadOr(rooms, MapJson.Parse, MapSpec.Default, Log.Tag, problems);

            try
            {
                return new Content(spec, abilityCatalog, enemyCatalog, trees, map);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }

        // trees が無いか空のファイルは、空の一覧ではなく既定の木として読む。空のままだとどの敵の木も見つからず、内容ごと既定値に戻ってしまうため。
        public static IReadOnlyList<BehaviorTreeSpec> ParseTrees(string text, string sourceName)
        {
            var trees = BehaviorTreeJson.Parse(text, sourceName);
            return trees.Count == 0 ? Brain.DefaultTrees : trees;
        }
    }
}
