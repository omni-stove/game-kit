using System.Collections.Generic;

namespace GameKit.Core
{
    public static class BackupSaveJson
    {
        public const string ResourcePath = "Tuning/save-backup";

        public const string GenerationsItem = "generations";

        private const string _kind = "save backup JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { GenerationsItem };

        public static BackupSaveSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var generations = fields.ReadInt(GenerationsItem, BackupSaveSpec.DefaultGenerations);
                return SpecJsonReader.Build(fields, ItemNames, () => new BackupSaveSpec(generations));
            });
        }
    }
}
