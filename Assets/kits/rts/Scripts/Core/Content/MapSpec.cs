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
