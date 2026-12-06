using System;
using System.Collections.Generic;

namespace Rpg.Core
{
    // フィールドのファイルは内容のファイルと同じ Resources/Rpg に置く。
    public static class FieldFiles
    {
        public static IReadOnlyList<FieldFile> All { get; } = Array.AsReadOnly((FieldFile[])Enum.GetValues(typeof(FieldFile)));

        public static string NameOf(FieldFile file)
        {
            switch (file)
            {
                case FieldFile.Field:
                    return "field";
                case FieldFile.Scripts:
                    return "field-scripts";
                default:
                    throw new ArgumentOutOfRangeException(nameof(file), file, "unknown field file");
            }
        }

        public static string ResourcePathOf(FieldFile file)
        {
            return ContentFiles.Folder + "/" + NameOf(file);
        }
    }
}
