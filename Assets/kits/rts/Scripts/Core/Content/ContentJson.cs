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

            var factionCatalog = ContentSourceReader.ReadOr(factions, FactionsJson.Parse, FactionSpec.Defaults, Log.Tag, problems);
            var terrainCatalog = ContentSourceReader.ReadOr(terrain, TerrainJson.Parse, TerrainSpec.Defaults, Log.Tag, problems);
            var resourceCatalog = ContentSourceReader.ReadOr(resources, ResourcesJson.Parse, ResourceSpec.Defaults, Log.Tag, problems);
            var unitCatalog = ContentSourceReader.ReadOr(units, UnitsJson.Parse, UnitSpec.Defaults, Log.Tag, problems);
            var buildingCatalog = ContentSourceReader.ReadOr(buildings, BuildingsJson.Parse, BuildingSpec.Defaults, Log.Tag, problems);
            var rulesSpec = ContentSourceReader.ReadOr(
                rules,
                (text, name) => RulesJson.Parse(text, name, resourceCatalog, unitCatalog, buildingCatalog, defeatKinds),
                RulesSpec.Default,
                Log.Tag,
                problems);
            var mapList = ContentSourceReader.ReadOr(
                maps,
                (text, name) => MapsJson.Parse(text, name, terrainCatalog, factionCatalog, resourceCatalog, unitCatalog, buildingCatalog),
                MapsJson.Defaults,
                Log.Tag,
                problems);

            try
            {
                return new Content(rulesSpec, factionCatalog, terrainCatalog, resourceCatalog, unitCatalog, buildingCatalog, mapList);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }
    }
}
