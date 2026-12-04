using System.Collections.Generic;

namespace GameKit.Core
{
    public static class SaveThumbnailJson
    {
        public const string ResourcePath = "Tuning/save-thumbnail";

        public const string WidthItem = "width";
        public const string HeightItem = "height";

        private const string _kind = "save thumbnail JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { WidthItem, HeightItem };

        public static SaveThumbnailSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var width = fields.ReadInt(WidthItem, SaveThumbnailSpec.DefaultWidth);
                var height = fields.ReadInt(HeightItem, SaveThumbnailSpec.DefaultHeight);
                return SpecJsonReader.Build(fields, ItemNames, () => new SaveThumbnailSpec(width, height));
            });
        }
    }
}
