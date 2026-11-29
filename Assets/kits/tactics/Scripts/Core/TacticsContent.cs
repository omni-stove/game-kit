using System;

namespace Tactics.Core
{
    // 別々の JSON から読んだルール・地形・ユニットの種類・AI・地図を 1 つにまとめ、ファイルをまたぐ参照 (地図の地形・配置の種類・種類の AI) を
    // 遊び始める前に確かめる。どれか 1 つの誤りで途中から盤が描けない・敵が動かないのを、読んだ時点で既定値に戻して避けるため。
    public sealed class TacticsContent
    {
        public TacticsContent(
            TacticsRulesSpec rules,
            TacticsTerrainCatalog terrain,
            TacticsUnitCatalog units,
            TacticsAiCatalog ai,
            TacticsMapSpec map)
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
                        "map " + TacticsMapSpec.ElementPath(TacticsMapJson.UnitsItem, i) + " places unit kind '" + placement.UnitId + "', which is not in the units",
                        nameof(map));
                }

                var ground = terrain.Find(map.TerrainIdAt(placement.Cell));
                if (!ground.Passable)
                {
                    throw new ArgumentException(
                        "map " + TacticsMapSpec.ElementPath(TacticsMapJson.UnitsItem, i) + " is placed at " + placement.Cell + " on terrain '" + ground.Id + "', which cannot be passed",
                        nameof(map));
                }

                if (placement.Team == TacticsTeam.Player)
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

        public static TacticsContent Default { get; } = new TacticsContent(
            TacticsRulesSpec.Default, TacticsTerrainCatalog.Default, TacticsUnitCatalog.Default, TacticsAiCatalog.Default, TacticsMapSpec.Default);

        public TacticsRulesSpec Rules { get; }

        public TacticsTerrainCatalog Terrain { get; }

        public TacticsUnitCatalog Units { get; }

        public TacticsAiCatalog Ai { get; }

        public TacticsMapSpec Map { get; }

        public TacticsTerrainSpec TerrainAt(TacticsCell cell)
        {
            return Terrain.Find(Map.TerrainIdAt(cell));
        }

        public TacticsAiSpec AiOf(TacticsUnitSpec kind)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            return Ai.Find(kind.AiId);
        }
    }
}
