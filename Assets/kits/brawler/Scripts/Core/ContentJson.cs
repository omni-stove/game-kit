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

            var readTuning = ReadOne(tuning, TuningJson.Parse, Tuning.Default, problems);
            var readMoves = ReadOne(moves, MoveJson.Parse, MoveCatalog.Default, problems);
            var readEnemies = ReadOne(enemies, EnemyJson.Parse, EnemyCatalog.Default, problems);
            var readStages = ReadOne(stages, StageJson.Parse, StageCatalog.Default, problems);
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

        internal static T ReadOne<T>(ContentSource source, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            return ContentSourceReader.ReadOr(source, parse, fallback, (problem, detail) => problems.Add(Describe(problem, detail)));
        }

        internal static string Describe(ContentSourceProblem problem, string detail)
        {
            return problem == ContentSourceProblem.Missing ? Log.SourceMissing(detail) : Log.SourceRejected(detail);
        }
    }
}
