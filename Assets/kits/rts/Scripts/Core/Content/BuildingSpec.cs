using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 建物の種類。費用・生産・技術の値は、それを足す仕組みが自分のデータで持つ。
    public sealed class BuildingSpec
    {
        public const string HeadquartersId = "headquarters";
        public const string BarracksId = "barracks";

        public const int DefaultMaxHealth = 500;
        public const int DefaultWidth = 2;
        public const int DefaultHeight = 2;
        public const bool DefaultIsBase = false;

        public BuildingSpec(
            string id,
            string nameKey = null,
            string visualId = null,
            int maxHealth = DefaultMaxHealth,
            int width = DefaultWidth,
            int height = DefaultHeight,
            bool isBase = DefaultIsBase)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Width = SpecGuard.AtLeast(width, 1, nameof(width));
            Height = SpecGuard.AtLeast(height, 1, nameof(height));
            IsBase = isBase;
        }

        public static IdTable<BuildingSpec> Defaults { get; } = Create(new[]
        {
            new BuildingSpec(HeadquartersId, "rts.building.headquarters", "rts.building.headquarters", maxHealth: 1500, width: 3, height: 3, isBase: true),
            new BuildingSpec(BarracksId, "rts.building.barracks", "rts.building.barracks", maxHealth: 800, width: 2, height: 2),
        });

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int MaxHealth { get; }

        // 左上のマスから X 方向に占めるマスの数。
        public int Width { get; }

        // 左上のマスから Y 方向に占めるマスの数。
        public int Height { get; }

        // 拠点。既定の負けの条件 (basesLost) は、陣営がこれを 1 つも持たなくなったときに負けとする。
        public bool IsBase { get; }

        public bool Covers(Cell origin, Cell cell)
        {
            return cell.X >= origin.X && cell.X < origin.X + Width && cell.Y >= origin.Y && cell.Y < origin.Y + Height;
        }

        public static IdTable<BuildingSpec> Create(IReadOnlyList<BuildingSpec> buildings)
        {
            return new IdTable<BuildingSpec>(buildings, building => building.Id, BuildingsJson.BuildingsItem, false);
        }
    }
}
