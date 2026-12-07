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

            var rulesSpec = ContentSourceReader.ReadOr(rules, RulesJson.Parse, RulesSpec.Default, Log.Tag, problems);
            var terrainCatalog = ContentSourceReader.ReadOr(terrain, TerrainJson.Parse, TerrainCatalog.Default, Log.Tag, problems);
            var unitCatalog = ContentSourceReader.ReadOr(units, UnitJson.Parse, UnitCatalog.Default, Log.Tag, problems);
            var aiCatalog = ContentSourceReader.ReadOr(ai, AiJson.Parse, AiCatalog.Default, Log.Tag, problems);
            var mapSpec = ContentSourceReader.ReadOr(map, MapJson.Parse, MapSpec.Default, Log.Tag, problems);

            try
            {
                return new Content(rulesSpec, terrainCatalog, unitCatalog, aiCatalog, mapSpec);
            }
            catch (ArgumentException e)
            {
                problems.Add(ContentLog.ContentRejected(Log.Tag, e.Message));
                return Content.Default;
            }
        }
    }
}
