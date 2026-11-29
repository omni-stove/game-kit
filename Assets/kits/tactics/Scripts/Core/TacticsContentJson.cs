using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    // 5 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class TacticsContentJson
    {
        public static TacticsContent Read(
            TacticsSource rules,
            TacticsSource terrain,
            TacticsSource units,
            TacticsSource ai,
            TacticsSource map,
            ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var rulesSpec = ReadOne(rules, TacticsRulesJson.Parse, TacticsRulesSpec.Default, problems);
            var terrainCatalog = ReadOne(terrain, TacticsTerrainJson.Parse, TacticsTerrainCatalog.Default, problems);
            var unitCatalog = ReadOne(units, TacticsUnitJson.Parse, TacticsUnitCatalog.Default, problems);
            var aiCatalog = ReadOne(ai, TacticsAiJson.Parse, TacticsAiCatalog.Default, problems);
            var mapSpec = ReadOne(map, TacticsMapJson.Parse, TacticsMapSpec.Default, problems);

            try
            {
                return new TacticsContent(rulesSpec, terrainCatalog, unitCatalog, aiCatalog, mapSpec);
            }
            catch (ArgumentException e)
            {
                problems.Add(TacticsLog.ContentRejected(e.Message));
                return TacticsContent.Default;
            }
        }

        private static T ReadOne<T>(TacticsSource source, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            if (!source.Found)
            {
                problems.Add(TacticsLog.SourceMissing(source.Name));
                return fallback;
            }

            try
            {
                return parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(TacticsLog.SourceRejected(e.Message));
                return fallback;
            }
        }
    }
}
