using System;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // 回ごとに作り直す中身 (持ち物・装備・レシピ) をまとめる。図鑑と探索は回をまたいで残すので MinimalDiscovery に置く。
    public sealed class MinimalContent
    {
        public static readonly MinimalContent Empty = new MinimalContent(MinimalItems.Empty, EquipmentSpec.Default, RecipeSpec.Default);

        public MinimalContent(MinimalItems items, EquipmentSpec equipment, RecipeSpec recipes)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        }

        public MinimalItems Items { get; }

        public EquipmentSpec Equipment { get; }

        public RecipeSpec Recipes { get; }
    }
}
