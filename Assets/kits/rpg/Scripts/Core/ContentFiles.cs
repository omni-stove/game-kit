using System;
using System.Collections.Generic;

namespace Rpg.Core
{
    // Resources の下のパスを組む KitDataPaths は Unity の側にあるので、ここはファイル名の表だけを持ち、パスは Rpg.Runtime の DataFiles で組む。
    public static class ContentFiles
    {
        public const string Folder = "Rpg";

        public static IReadOnlyList<ContentFile> All { get; } = Array.AsReadOnly((ContentFile[])Enum.GetValues(typeof(ContentFile)));

        public static string NameOf(ContentFile file)
        {
            switch (file)
            {
                case ContentFile.Stats:
                    return "stats";
                case ContentFile.LevelCurve:
                    return "level-curve";
                case ContentFile.Members:
                    return "members";
                case ContentFile.Enemies:
                    return "enemies";
                case ContentFile.Skills:
                    return "skills";
                case ContentFile.Items:
                    return "items";
                case ContentFile.Gear:
                    return "gear";
                case ContentFile.Maps:
                    return "maps";
                case ContentFile.Troops:
                    return "troops";
                case ContentFile.Rules:
                    return "rules";
                default:
                    throw new ArgumentOutOfRangeException(nameof(file), file, "unknown content file");
            }
        }
    }
}
