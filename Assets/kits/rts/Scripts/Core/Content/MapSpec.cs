using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using GameKit.Core;

namespace Rts.Core
{
    // マップは地形を行の文字列と凡例 (1 文字 → 地形 Id) で書く。マスごとに地形を並べさせないのは、JSON を見ただけで形が読めるようにするため。
    // 1 つを断るときは、引数名に項目のパス (rows[3]・starts[0].units[1].cell など) を入れる。引数名だけでは長いマップで直す場所を探させるため。
    // 地形・陣営・資源・ユニット・建物の Id が一覧にあるかと、置いた場所の地形は他のファイルを見ないと分からないので、MapCheck が確かめる。
    public sealed class MapSpec
    {
        public const string DefaultId = "crossing";

        public static readonly IReadOnlyList<string> DefaultRows = Array.AsReadOnly(new[]
        {
            "........................",
            "........................",
            "........................",
            "....................##..",
            "........##..........##..",
            "........##..............",
            "........................",
            "~~~~~~~~~~~..~~~~~~~~~~~",
            "~~~~~~~~~~~..~~~~~~~~~~~",
            "........................",
            "..............##........",
            "..##..........##........",
            "..##....................",
            "........................",
            "........................",
            "........................",
        });

        public static readonly IReadOnlyDictionary<char, string> DefaultLegend = new ReadOnlyDictionary<char, string>(new Dictionary<char, string>
        {
            { '.', TerrainSpec.GroundId },
            { '#', TerrainSpec.RockId },
            { '~', TerrainSpec.WaterId },
        });

        public static readonly IReadOnlyList<SiteSpec> DefaultSites = Array.AsReadOnly(new[]
        {
            new SiteSpec(ResourceSpec.OreId, new Cell(1, 6)),
            new SiteSpec(ResourceSpec.OreId, new Cell(22, 9)),
            new SiteSpec(ResourceSpec.OreId, new Cell(12, 3), 1000),
            new SiteSpec(ResourceSpec.OreId, new Cell(11, 12), 1000),
        });

        public static readonly IReadOnlyList<StartSpec> DefaultStarts = Array.AsReadOnly(new[]
        {
            new StartSpec(
                FactionSpec.BlueId,
                new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(2, 1)) },
                new[]
                {
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(6, 1)),
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(6, 2)),
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(6, 3)),
                    new PlacementSpec(UnitSpec.SoldierId, new Cell(6, 4)),
                }),
            new StartSpec(
                FactionSpec.RedId,
                new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(19, 13)) },
                new[]
                {
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(17, 13)),
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(17, 14)),
                    new PlacementSpec(UnitSpec.WorkerId, new Cell(17, 15)),
                    new PlacementSpec(UnitSpec.SoldierId, new Cell(17, 12)),
                }),
        });

        public static readonly IReadOnlyList<LandmarkSpec> DefaultLandmarks = Array.AsReadOnly(new[]
        {
            new LandmarkSpec("bridge", new Cell(11, 7), "はし", new[] { "橋", "ブリッジ" }, "rts.landmark.bridge"),
            new LandmarkSpec("north_rocks", new Cell(9, 4), "きたのいわば", new[] { "北の岩場", "きたのいわ" }, "rts.landmark.north_rocks"),
            new LandmarkSpec("south_rocks", new Cell(14, 10), "みなみのいわば", new[] { "南の岩場", "みなみのいわ" }, "rts.landmark.south_rocks"),
        });

        public static readonly MapSpec Default = new MapSpec(DefaultId, "rts.map.crossing");

        // 1 対 1 の戦場。川を北と南の橋で渡り、両陣営が本部・兵舎・作業員と 3 種類の兵で始め、鉱石と木材を採る。
        // 先頭の crossing は試合の Id の並びを決める既定のマップなので、この戦場は 2 つ目に置き、シーンビルダーが Id で選ぶ。
        public const string FrontierId = "frontier";

        public static readonly MapSpec Frontier = new MapSpec(
            FrontierId,
            "rts.map.frontier",
            Array.AsReadOnly(new[]
            {
                "...............~~...............",
                "...............~~...............",
                "......##.......~~...............",
                "......##........................",
                "................................",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "...............~~...............",
                "................................",
                "........................##......",
                "...............~~.......##......",
                "...............~~...............",
                "...............~~...............",
            }),
            DefaultLegend,
            Array.AsReadOnly(new[]
            {
                new SiteSpec(ResourceSpec.OreId, new Cell(1, 5), 1500),
                new SiteSpec(ResourceSpec.WoodId, new Cell(7, 14), 1000),
                new SiteSpec(ResourceSpec.WoodId, new Cell(8, 15), 1000),
                new SiteSpec(ResourceSpec.OreId, new Cell(30, 14), 1500),
                new SiteSpec(ResourceSpec.WoodId, new Cell(24, 5), 1000),
                new SiteSpec(ResourceSpec.WoodId, new Cell(23, 4), 1000),
                new SiteSpec(ResourceSpec.OreId, new Cell(12, 10), 800),
                new SiteSpec(ResourceSpec.OreId, new Cell(19, 9), 800),
            }),
            Array.AsReadOnly(new[]
            {
                new StartSpec(
                    FactionSpec.BlueId,
                    new[]
                    {
                        new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(2, 8)),
                        new PlacementSpec(BuildingSpec.BarracksId, new Cell(6, 6)),
                    },
                    new[]
                    {
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(6, 9)),
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(6, 10)),
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(7, 9)),
                        new PlacementSpec(UnitSpec.SoldierId, new Cell(9, 8)),
                        new PlacementSpec(UnitSpec.SoldierId, new Cell(9, 9)),
                        new PlacementSpec(UnitSpec.ArcherId, new Cell(9, 10)),
                        new PlacementSpec(UnitSpec.RiderId, new Cell(10, 9)),
                    }),
                new StartSpec(
                    FactionSpec.RedId,
                    new[]
                    {
                        new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(27, 9)),
                        new PlacementSpec(BuildingSpec.BarracksId, new Cell(24, 12)),
                    },
                    new[]
                    {
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(25, 10)),
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(25, 9)),
                        new PlacementSpec(UnitSpec.WorkerId, new Cell(24, 10)),
                        new PlacementSpec(UnitSpec.SoldierId, new Cell(22, 11)),
                        new PlacementSpec(UnitSpec.SoldierId, new Cell(22, 10)),
                        new PlacementSpec(UnitSpec.ArcherId, new Cell(22, 9)),
                        new PlacementSpec(UnitSpec.RiderId, new Cell(21, 10)),
                    }),
            }),
            Array.AsReadOnly(new[]
            {
                new LandmarkSpec("north_bridge", new Cell(15, 3), "きたのはし", new[] { "北の橋", "北橋" }, "rts.landmark.north_bridge"),
                new LandmarkSpec("south_bridge", new Cell(16, 16), "みなみのはし", new[] { "南の橋", "南橋" }, "rts.landmark.south_bridge"),
                new LandmarkSpec("east_hill", new Cell(23, 16), "ひがしのおか", new[] { "東の丘" }, "rts.landmark.east_hill"),
                new LandmarkSpec("west_woods", new Cell(6, 15), "にしのもり", new[] { "西の森" }, "rts.landmark.west_woods"),
                new LandmarkSpec("west_mine", new Cell(2, 5), "にしのこうざん", new[] { "西の鉱山" }, "rts.landmark.west_mine"),
                new LandmarkSpec("center_mine", new Cell(12, 11), "ちゅうおうのこうざん", new[] { "中央の鉱山", "真ん中の鉱山" }, "rts.landmark.center_mine"),
                new LandmarkSpec("home_base", new Cell(5, 12), "みかたのほんきょ", new[] { "味方の本拠", "本陣", "自陣" }, "rts.landmark.home_base"),
                new LandmarkSpec("enemy_base", new Cell(26, 10), "てきのほんきょ", new[] { "敵の本拠", "敵陣", "敵の基地" }, "rts.landmark.enemy_base"),
            }));

        private readonly string[] _terrain;
        private readonly Dictionary<string, LandmarkSpec> _landmarks = new Dictionary<string, LandmarkSpec>(StringComparer.Ordinal);

        public MapSpec(
            string id,
            string nameKey = null,
            IReadOnlyList<string> rows = null,
            IReadOnlyDictionary<char, string> legend = null,
            IReadOnlyList<SiteSpec> sites = null,
            IReadOnlyList<StartSpec> starts = null,
            IReadOnlyList<LandmarkSpec> landmarks = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);

            var legendCopy = new Dictionary<char, string>();
            foreach (var entry in legend ?? DefaultLegend)
            {
                var terrainId = SpecGuard.ReferenceId(entry.Value);
                if (terrainId.Length == 0)
                {
                    throw new ArgumentException("legend '" + entry.Key + "' must name a terrain id", LegendPath(entry.Key));
                }

                legendCopy.Add(entry.Key, terrainId);
            }

            Legend = new ReadOnlyDictionary<char, string>(legendCopy);

            var rowList = new List<string>();
            foreach (var row in rows ?? DefaultRows)
            {
                rowList.Add(row ?? throw new ArgumentException("rows must not contain null", ElementPath(MapsJson.RowsItem, rowList.Count)));
            }

            if (rowList.Count == 0)
            {
                throw new ArgumentException("rows must list at least one row", MapsJson.RowsItem);
            }

            Width = rowList[0].Length;
            Height = rowList.Count;
            if (Width == 0)
            {
                throw new ArgumentException("rows[0] must not be empty", ElementPath(MapsJson.RowsItem, 0));
            }

            _terrain = new string[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                var row = rowList[y];
                if (row.Length != Width)
                {
                    throw new ArgumentException(
                        "rows[" + Text(y) + "] is " + Text(row.Length) + " cells wide, but rows[0] is " + Text(Width) + "; every row must be as wide",
                        ElementPath(MapsJson.RowsItem, y));
                }

                for (var x = 0; x < Width; x++)
                {
                    if (!legendCopy.TryGetValue(row[x], out var terrainId))
                    {
                        throw new ArgumentException(
                            "rows[" + Text(y) + "] has '" + row[x] + "' at x " + Text(x) + ", which is not in the legend (" + string.Join(", ", legendCopy.Keys) + ")",
                            ElementPath(MapsJson.RowsItem, y));
                    }

                    _terrain[(y * Width) + x] = terrainId;
                }
            }

            Rows = rowList.AsReadOnly();

            var siteList = new List<SiteSpec>();
            foreach (var site in sites ?? DefaultSites)
            {
                var path = ElementPath(MapsJson.SitesItem, siteList.Count);
                if (site == null)
                {
                    throw new ArgumentException("sites must not contain null", path);
                }

                CheckInside(site.Cell, path + "." + RtsJson.CellItem);
                siteList.Add(site);
            }

            Sites = siteList.AsReadOnly();

            var startList = new List<StartSpec>();
            var factions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var start in starts ?? DefaultStarts)
            {
                var path = ElementPath(MapsJson.StartsItem, startList.Count);
                if (start == null)
                {
                    throw new ArgumentException("starts must not contain null", path);
                }

                if (!factions.Add(start.FactionId))
                {
                    throw new ArgumentException(
                        "faction '" + start.FactionId + "' has more than one start", path + "." + MapsJson.FactionIdItem);
                }

                for (var i = 0; i < start.Buildings.Count; i++)
                {
                    CheckInside(start.Buildings[i].Cell, path + "." + ElementPath(MapsJson.BuildingsItem, i) + "." + RtsJson.CellItem);
                }

                for (var i = 0; i < start.Units.Count; i++)
                {
                    CheckInside(start.Units[i].Cell, path + "." + ElementPath(MapsJson.UnitsItem, i) + "." + RtsJson.CellItem);
                }

                startList.Add(start);
            }

            // 陣営が 1 つだと、始めた刻みで勝ちが決まってしまう。
            if (startList.Count < 2)
            {
                throw new ArgumentException("starts must list at least two factions", MapsJson.StartsItem);
            }

            Starts = startList.AsReadOnly();

            var landmarkList = new List<LandmarkSpec>();
            var forms = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var landmark in landmarks ?? DefaultLandmarks)
            {
                var path = ElementPath(MapsJson.LandmarksItem, landmarkList.Count);
                if (landmark == null)
                {
                    throw new ArgumentException("landmarks must not contain null", path);
                }

                if (!_landmarks.TryAdd(landmark.Id, landmark))
                {
                    throw new ArgumentException("landmark id '" + landmark.Id + "' is used by more than one landmark", path + "." + RtsJson.IdItem);
                }

                CheckInside(landmark.Cell, path + "." + RtsJson.CellItem);

                // 同じ言い方で 2 つの目印を呼べると、声の命令がどちらを指すか決まらない。
                foreach (var form in landmark.Voice.Forms)
                {
                    if (forms.TryGetValue(form, out var other))
                    {
                        throw new ArgumentException(
                            "landmark '" + landmark.Id + "' is called '" + form + "', as landmark '" + other + "' is", path + "." + MapsJson.AliasesItem);
                    }

                    forms.Add(form, landmark.Id);
                }

                landmarkList.Add(landmark);
            }

            Landmarks = landmarkList.AsReadOnly();
        }

        public string Id { get; }

        public string NameKey { get; }

        public IReadOnlyList<string> Rows { get; }

        public IReadOnlyDictionary<char, string> Legend { get; }

        public int Width { get; }

        public int Height { get; }

        public IReadOnlyList<SiteSpec> Sites { get; }

        public IReadOnlyList<StartSpec> Starts { get; }

        public IReadOnlyList<LandmarkSpec> Landmarks { get; }

        public static string ElementPath(string arrayName, int index)
        {
            return arrayName + "[" + Text(index) + "]";
        }

        public static string LegendPath(char symbol)
        {
            return MapsJson.LegendItem + "." + symbol;
        }

        public bool Contains(Cell cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public string TerrainIdAt(Cell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the map");
            }

            return _terrain[(cell.Y * Width) + cell.X];
        }

        public bool TryFindLandmark(string landmarkId, out LandmarkSpec landmark)
        {
            if (landmarkId == null)
            {
                landmark = null;
                return false;
            }

            return _landmarks.TryGetValue(landmarkId, out landmark);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private void CheckInside(Cell cell, string path)
        {
            if (!Contains(cell))
            {
                throw new ArgumentException(path + " is " + cell + ", outside the " + Text(Width) + "x" + Text(Height) + " map", path);
            }
        }
    }
}
