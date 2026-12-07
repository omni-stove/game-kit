using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    // 4 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource patterns, ContentSource enemies, ContentSource stage, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ContentSourceReader.ReadOr(tuning, SpecJson.Parse, Spec.Default, Log.Tag, problems);
            var catalog = ContentSourceReader.ReadOr(patterns, PatternJson.Parse, PatternCatalog.Default, Log.Tag, problems);
            var kinds = ContentSourceReader.ReadOr(enemies, EnemyJson.Parse, EnemyCatalog.Default, Log.Tag, problems);
            var stageSpec = ContentSourceReader.ReadOr(stage, StageJson.Parse, StageSpec.Default, Log.Tag, problems);

            try
            {
                return new Content(spec, catalog, kinds, stageSpec);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }
    }
}
