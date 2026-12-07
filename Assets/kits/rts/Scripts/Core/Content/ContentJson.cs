using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 7 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ参照が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    // 参照される側 (陣営・地形・資源・ユニット・建物) を先に読み、参照する側 (ルール・マップ) にその一覧を渡して、知らない Id を書いた場所で断らせる。
    public static class ContentJson
    {
        public static Content Read(
            ContentSource rules,
            ContentSource factions,
            ContentSource terrain,
            ContentSource resources,
            ContentSource units,
            ContentSource buildings,
            ContentSource maps,
            DefeatKinds defeatKinds,
            ICollection<string> problems)
        {
            if (defeatKinds == null)
            {
                throw new ArgumentNullException(nameof(defeatKinds));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var factionCatalog = ReadOne(factions, FactionsJson.Parse, FactionSpec.Defaults, problems);
            var terrainCatalog = ReadOne(terrain, TerrainJson.Parse, TerrainSpec.Defaults, problems);
            var resourceCatalog = ReadOne(resources, ResourcesJson.Parse, ResourceSpec.Defaults, problems);
            var unitCatalog = ReadOne(units, UnitsJson.Parse, UnitSpec.Defaults, problems);
            var buildingCatalog = ReadOne(buildings, BuildingsJson.Parse, BuildingSpec.Defaults, problems);
            var rulesSpec = ReadOne(
                rules, (text, name) => RulesJson.Parse(text, name, resourceCatalog, unitCatalog, buildingCatalog, defeatKinds), RulesSpec.Default, problems);
            var mapList = ReadOne(
                maps,
                (text, name) => MapsJson.Parse(text, name, terrainCatalog, factionCatalog, resourceCatalog, unitCatalog, buildingCatalog),
                MapsJson.Defaults,
                problems);

            try
            {
                return new Content(rulesSpec, factionCatalog, terrainCatalog, resourceCatalog, unitCatalog, buildingCatalog, mapList);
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
