using System;
using System.Collections.Generic;
using GameKit.Core;

namespace RailShooter.Core
{
    // tuning.json・paths.json・enemies.json・stages.json をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。
    // ファイルをまたぐ参照 (ステージが引く道筋・敵・ボス) が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource paths, ContentSource enemies, ContentSource stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ContentSourceReader.ReadOr(tuning, SpecJson.Parse, Spec.Default, Log.Tag, problems);
            var pathCatalog = ContentSourceReader.ReadOr(paths, PathJson.Parse, PathCatalog.Default, Log.Tag, problems);
            var enemyCatalog = ContentSourceReader.ReadOr(enemies, EnemyJson.Parse, EnemyCatalog.Default, Log.Tag, problems);
            var stageCatalog = ContentSourceReader.ReadOr(stages, StageJson.Parse, StageCatalog.Default, Log.Tag, problems);

            try
            {
                return new Content(spec, pathCatalog, enemyCatalog, stageCatalog);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }
    }
}
