namespace Rts.Core.Tests
{
    internal static class Json
    {
        // テストの JSON を ' で書き、" に直す。C# の文字列の中で " を逃がし続けると読めなくなるため。
        public static string Of(string text)
        {
            return text.Replace('\'', '"');
        }

        // 既定の陣営・地形・資源・ユニット・建物で置ける、8x4 の小さなマップ 1 つ。parts で項目を足したり替えたりする。
        public static string Map(string starts = null, string extra = null)
        {
            var defaultStarts =
                "[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [0, 0] } ], 'units': [ { 'unitId': 'worker', 'cell': [3, 0] } ] }, "
                + "{ 'factionId': 'red', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [5, 0] } ], 'units': [ { 'unitId': 'worker', 'cell': [4, 2] } ] } ]";
            return Of(
                "{ 'maps': [ { 'id': 'small', 'nameKey': 'map.small', 'rows': [ '........', '........', '........', '...~~...' ], "
                + "'legend': { '.': 'ground', '~': 'water' }, "
                + "'starts': " + (starts ?? defaultStarts)
                + (extra == null ? string.Empty : ", " + extra)
                + " } ] }");
        }
    }
}
