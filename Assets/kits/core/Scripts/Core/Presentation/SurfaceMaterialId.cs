namespace GameKit.Core.Surfaces
{
    // 材質は名前ではなく Id で引くので、床・壁・カタログのどこで書かれた Id も同じ形にそろえてから比べる。
    public static class SurfaceMaterialId
    {
        public const string DefaultId = "default";

        // 大文字と小文字は区別する。Inspector に書いた Id とカタログの Id がずれたら、黙って一致させずに既定へ落として気づけるようにするため。
        public static string Normalize(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();
        }

        public static bool IsDefault(string id)
        {
            return Normalize(id) == DefaultId;
        }
    }
}
