using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(
            ContentSource rules,
            ContentSource terrain,
            ContentSource units,
            ContentSource ai,
            ContentSource map,
            ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var rulesSpec = ReadOne(rules, RulesJson.Parse, RulesSpec.Default, problems);
            var terrainCatalog = ReadOne(terrain, TerrainJson.Parse, TerrainCatalog.Default, problems);
            var unitCatalog = ReadOne(units, UnitJson.Parse, UnitCatalog.Default, problems);
            var aiCatalog = ReadOne(ai, AiJson.Parse, AiCatalog.Default, problems);
            var mapSpec = ReadOne(map, MapJson.Parse, MapSpec.Default, problems);

            try
            {
                return new Content(rulesSpec, terrainCatalog, unitCatalog, aiCatalog, mapSpec);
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
