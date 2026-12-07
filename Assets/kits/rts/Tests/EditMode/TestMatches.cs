using System;
using GameKit.Navigation;
using Rts.Core;

namespace Rts.Tests
{
    // 画面のテストの試合。16x8 の地面に、青は左上に本部・作業員 2 人・兵 1 人、赤は右下に本部と、青の兵から見える兵 1 人と、見えない作業員 1 人を置く。
    // Id は資源の置き場 (1)、青の本部 (2)・作業員 (3, 4)・兵 (5)、赤の本部 (6)・兵 (7)・作業員 (8) の順になる。
    // Rts.Core.Tests の Skirmish と同じ形にするのは、Core で確かめた指し方を画面の操作からも同じ Id で確かめるため。
    internal static class TestMatches
    {
        public const int Width = 16;
        public const int Height = 8;
        public const int SiteId = 1;
        public const int BlueBaseId = 2;
        public const int BlueWorkerA = 3;
        public const int BlueWorkerB = 4;
        public const int BlueSoldier = 5;
        public const int RedBaseId = 6;
        public const int RedSoldier = 7;
        public const int RedWorker = 8;

        public static readonly Cell SiteCell = new Cell(3, 5);

        public static Content NewContent(LandmarkSpec[] landmarks = null)
        {
            var map = new MapSpec(
                "skirmish",
                null,
                Rows(Width, Height),
                null,
                new[] { new SiteSpec(ResourceSpec.OreId, SiteCell, 100) },
                new[]
                {
                    new StartSpec(
                        FactionSpec.BlueId,
                        new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(0, 0)) },
                        new[]
                        {
                            new PlacementSpec(UnitSpec.WorkerId, new Cell(4, 2)),
                            new PlacementSpec(UnitSpec.WorkerId, new Cell(4, 3)),
                            new PlacementSpec(UnitSpec.SoldierId, new Cell(5, 4)),
                        }),
                    new StartSpec(
                        FactionSpec.RedId,
                        new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(13, 5)) },
                        new[]
                        {
                            new PlacementSpec(UnitSpec.SoldierId, new Cell(8, 4)),
                            new PlacementSpec(UnitSpec.WorkerId, new Cell(14, 1)),
                        }),
                },
                landmarks ?? Array.Empty<LandmarkSpec>());
            return new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, new[] { map });
        }

        public static StandardMatch NewMatch(LandmarkSpec[] landmarks = null)
        {
            return new StandardMatch(NewContent(landmarks));
        }

        private static string[] Rows(int width, int height)
        {
            var rows = new string[height];
            for (var y = 0; y < height; y++)
            {
                rows[y] = new string('.', width);
            }

            return rows;
        }
    }
}
