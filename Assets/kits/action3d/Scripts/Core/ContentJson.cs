using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    // 3 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(ContentSource tuning, ContentSource enemies, ContentSource stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ReadOne(tuning, SpecJson.Parse, Spec.Default, problems);
            var enemyCatalog = ReadOne(enemies, EnemyJson.Parse, EnemyCatalog.Default, problems);
            var world = ReadOne(stages, WorldJson.Parse, WorldSpec.Default, problems);

            try
            {
                return new Content(spec, enemyCatalog, world);
            }
            catch (ArgumentException e)
            {
                problems.Add(Log.ContentRejected(e.Message));
                return Content.Default;
            }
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
