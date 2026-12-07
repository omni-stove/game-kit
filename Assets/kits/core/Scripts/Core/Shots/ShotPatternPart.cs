using System;

namespace GameKit.Core
{
    // 撃ち方を ItemSpec の項目にせず部品にするのは、撃たない装備品 (防具・チップなど) に撃ち方の欄を持たせないため。
    public sealed class ShotPatternPart : IItemPart
    {
        public ShotPatternPart(ShotPatternSpec shot)
        {
            Shot = shot ?? throw new ArgumentNullException(nameof(shot));
        }

        public ShotPatternSpec Shot { get; }

        public static ShotPatternSpec ShotOf(ItemSpec item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            return item.PartOf<ShotPatternPart>()?.Shot;
        }

        public void Check(ItemSpec item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }
        }

        public void CheckIn(ItemSpec item, ItemCatalog catalog)
        {
        }
    }
}
