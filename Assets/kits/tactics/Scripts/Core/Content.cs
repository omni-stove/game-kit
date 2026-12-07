using System;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 別々の JSON から読んだルール・地形・ユニットの種類・AI・地図を 1 つにまとめ、ファイルをまたぐ参照 (地図の地形・配置の種類・種類の AI) を
    // 遊び始める前に確かめる。どれか 1 つの誤りで途中から盤が描けない・敵が動かないのを、読んだ時点で既定値に戻して避けるため。
    public sealed class Content
    {
        public Content(
            RulesSpec rules,
            TerrainCatalog terrain,
            UnitCatalog units,
            AiCatalog ai,
            MapSpec map)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            Units = units ?? throw new ArgumentNullException(nameof(units));
            Ai = ai ?? throw new ArgumentNullException(nameof(ai));
            Map = map ?? throw new ArgumentNullException(nameof(map));

            foreach (var kind in units.Kinds)
            {
                if (!ai.Contains(kind.AiId))
                {
                    throw new ArgumentException("unit kind '" + kind.Id + "' uses ai '" + kind.AiId + "', which is not in the ai profiles", nameof(ai));
                }
            }

            foreach (var entry in map.Legend)
            {
                if (!terrain.Contains(entry.Value))
                {
                    throw new ArgumentException("map legend '" + entry.Key + "' uses terrain '" + entry.Value + "', which is not in the terrain", nameof(map));
                }
            }

            var players = 0;
            var enemies = 0;
            for (var i = 0; i < map.Units.Count; i++)
            {
                var placement = map.Units[i];
                if (!units.Contains(placement.UnitId))
                {
                    throw new ArgumentException(
                        "map " + MapSpec.ElementPath(MapJson.UnitsItem, i) + " places unit kind '" + placement.UnitId + "', which is not in the units",
                        nameof(map));
                }

                var ground = terrain.Find(map.TerrainIdAt(placement.Cell));
                if (!ground.Passable)
                {
                    throw new ArgumentException(
                        "map " + MapSpec.ElementPath(MapJson.UnitsItem, i) + " is placed at " + placement.Cell + " on terrain '" + ground.Id + "', which cannot be passed",
                        nameof(map));
                }

                if (placement.Team == Faction.Player)
                {
                    players++;
                }
                else
                {
                    enemies++;
                }
            }

            // どちらかの陣営が空だと、始めた時点で勝ち負けが決まってしまう。
            if (players == 0 || enemies == 0)
            {
                throw new ArgumentException("the map must place at least one Player and one Enemy unit", nameof(map));
            }
        }

        public static Content Default { get; } = new Content(
            RulesSpec.Default, TerrainCatalog.Default, UnitCatalog.Default, AiCatalog.Default, MapSpec.Default);

        public RulesSpec Rules { get; }

        public TerrainCatalog Terrain { get; }

        public UnitCatalog Units { get; }

        public AiCatalog Ai { get; }

        public MapSpec Map { get; }

        public TerrainSpec TerrainAt(Cell cell)
        {
            return Terrain.Find(Map.TerrainIdAt(cell));
        }

        public AiSpec AiOf(UnitSpec kind)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            return Ai.Find(kind.AiId);
        }
    }
}
