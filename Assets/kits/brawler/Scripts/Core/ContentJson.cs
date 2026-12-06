using System;
using System.Collections.Generic;

namespace Brawler.Core
{
    // 読めないファイルはそのファイルだけ既定に戻す。ファイル同士の Id が合わないときは、どれを戻せば合うか決められないので全部を既定に戻す。
    public static class ContentJson
    {
        public static Content Read(Source tuning, Source moves, Source enemies, Source stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var readTuning = TuningJson.Read(tuning.Text, tuning.Name, problems);
            var readMoves = MoveJson.Read(moves.Text, moves.Name, problems);
            var readEnemies = EnemyJson.Read(enemies.Text, enemies.Name, problems);
            var readStages = StageJson.Read(stages.Text, stages.Name, problems);
            try
            {
                return new Content(readTuning, readMoves, readEnemies, readStages);
            }
            catch (ArgumentException e)
            {
                problems.Add(Log.ContentRejected(e.Message));
                return Content.Default;
            }
        }
    }
}
