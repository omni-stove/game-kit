using System;
using System.Collections.Generic;
using System.Linq;

namespace GameKit.Core.Tests
{
    internal static class RunFixture
    {
        public const string Merchant = "merchant";
        public const string Relics = "relics";

        public const string Text = "{"
            + "\"unlocks\": ["
            + "{\"id\": \"merchant\", \"cost\": 5},"
            + "{\"id\": \"relics\", \"cost\": 10, \"requires\": [\"merchant\"]}"
            + "],"
            + "\"map\": {\"layerCount\": 7, \"minRooms\": 2, \"maxRooms\": 4, \"maxLinks\": 2, \"kinds\": ["
            + "{\"id\": \"fight\", \"weight\": 6},"
            + "{\"id\": \"elite\", \"weight\": 2, \"minLayer\": 3},"
            + "{\"id\": \"rest\", \"weight\": 1, \"minLayer\": 2, \"maxLayer\": 4},"
            + "{\"id\": \"shop\", \"weight\": 2, \"unlock\": \"merchant\"}"
            + "]},"
            + "\"rewards\": {\"offerCount\": 3, \"rarities\": [\"common\", \"rare\"], \"candidates\": ["
            + "{\"id\": \"blade\", \"weight\": 4, \"rarity\": \"common\", \"maxCount\": 2},"
            + "{\"id\": \"shield\", \"weight\": 4, \"rarity\": \"common\"},"
            + "{\"id\": \"boots\", \"weight\": 3, \"rarity\": \"common\"},"
            + "{\"id\": \"blade-plus\", \"weight\": 2, \"rarity\": \"rare\", \"requires\": [\"blade\"]},"
            + "{\"id\": \"crown\", \"weight\": 1, \"rarity\": \"rare\", \"unlock\": \"relics\"},"
            + "{\"id\": \"charm\", \"weight\": 2},"
            + "{\"id\": \"cursed\", \"weight\": 0}"
            + "]}"
            + "}";

        public static RunSpec Spec()
        {
            return RunJson.Parse(Text, "run.json");
        }

        public static RunUnlockSet Unlocked(params string[] ids)
        {
            return new RunUnlockSet(ids);
        }

        public static string Describe(RunMap map)
        {
            return string.Join(" ", map.Rooms.Select(room => room.ToString()));
        }

        public static Func<string, int> Counts(Dictionary<string, int> counts)
        {
            return id => counts.TryGetValue(id, out var count) ? count : 0;
        }
    }
}
