using System;

namespace Rts.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Rts にある JSON を指す。
    public static class ResourcePaths
    {
        public const string Folder = "Rts";

        // ゲームやサンプルが自分の Resources の下の別のフォルダに同じ名前のファイルを置けるよう、フォルダを替えたパスを作る。
        // 同じ Rts フォルダに置かせないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
        public static string PathIn(string folder, string file)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the Resources folder must not be empty", nameof(folder));
            }

            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("the file name must not be empty", nameof(file));
            }

            return folder.Trim().Replace('\\', '/').TrimEnd('/') + "/" + file;
        }
    }
}
