using System;

namespace GameKit.Runtime
{
    // カタログは Resources/<Folder>/<名前>Catalog に置く決まりにして、ゲームが置き場所を名前から言い当てられるようにする。
    public static class CatalogResourcePath
    {
        public const string DefaultFolder = "Presentation";

        public const string Suffix = "Catalog";

        public static string For(string name)
        {
            return For(DefaultFolder, name);
        }

        public static string For(string folder, string name)
        {
            RequirePart(folder, nameof(folder), "folder");
            RequirePart(name, nameof(name), "catalog name");
            if (name.EndsWith(Suffix, StringComparison.Ordinal))
            {
                throw new ArgumentException($"catalog name '{name}' must not end with '{Suffix}'; it is appended", nameof(name));
            }

            return folder + "/" + name + Suffix;
        }

        // Resources のパスは '/' で区切り、拡張子を付けないので、1 つの部分にそれらと空白を入れさせない。
        private static void RequirePart(string part, string parameter, string what)
        {
            if (string.IsNullOrEmpty(part))
            {
                throw new ArgumentException($"{what} must not be empty", parameter);
            }

            foreach (var c in part)
            {
                if (char.IsWhiteSpace(c) || c == '/' || c == '\\' || c == '.')
                {
                    throw new ArgumentException($"{what} '{part}' must not contain whitespace, '/', '\\' or '.'", parameter);
                }
            }
        }
    }
}
