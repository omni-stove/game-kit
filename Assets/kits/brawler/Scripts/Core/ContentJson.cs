using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    // 読めないファイルはそのファイルだけ既定に戻す。ファイル同士の Id が合わないときは、どれを戻せば合うか決められないので全部を既定に戻す。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource moves, ContentSource enemies, ContentSource stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var readTuning = ContentSourceReader.ReadOr(tuning, TuningJson.Parse, Tuning.Default, Log.Tag, problems);
            var readMoves = ContentSourceReader.ReadOr(moves, MoveJson.Parse, MoveCatalog.Default, Log.Tag, problems);
            var readEnemies = ContentSourceReader.ReadOr(enemies, EnemyJson.Parse, EnemyCatalog.Default, Log.Tag, problems);
            var readStages = ContentSourceReader.ReadOr(stages, StageJson.Parse, StageCatalog.Default, Log.Tag, problems);
            try
            {
                return new Content(readTuning, readMoves, readEnemies, readStages);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }
    }
}
