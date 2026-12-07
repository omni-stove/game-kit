using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ合わせが取れなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource parts, ContentSource robots, ContentSource stages, ContentSource behaviors, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ContentSourceReader.ReadOr(tuning, SpecJson.Parse, Spec.Default, Log.Tag, problems);
            var partCatalog = ContentSourceReader.ReadOr(parts, PartsJson.Parse, PartCatalog.Default, Log.Tag, problems);
            var robotCatalog = ContentSourceReader.ReadOr(
                robots, (text, name) => RobotsJson.Parse(text, name, partCatalog), RobotCatalog.Default, Log.Tag, problems);
            var stageList = ContentSourceReader.ReadOr(stages, StageJson.Parse, StageSpec.Defaults, Log.Tag, problems);
            var trees = ContentSourceReader.ReadOr(behaviors, ParseTrees, Brain.DefaultTrees, Log.Tag, problems);

            try
            {
                return new Content(spec, partCatalog, robotCatalog, stageList, trees);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }

        // trees が無いか空のファイルは、空の一覧ではなく既定の木として読む。空のままだとどの機体の木も見つからず、内容ごと既定値に戻ってしまうため。
        public static IReadOnlyList<BehaviorTreeSpec> ParseTrees(string text, string sourceName)
        {
            var trees = BehaviorTreeJson.Parse(text, sourceName);
            return trees.Count == 0 ? Brain.DefaultTrees : trees;
        }

    }
}
