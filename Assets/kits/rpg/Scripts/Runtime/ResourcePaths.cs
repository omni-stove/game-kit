using System;
using Rpg.Core;

namespace Rpg.Runtime
{
    // Resources.Load の拡張子を除いたパス。内容とフィールドの JSON と同じ Resources/Rpg にある入力の定義を指す。
    public static class ResourcePaths
    {
        public const string Folder = ContentFiles.Folder;
        public const string InputActionsFile = "input";
        public const string ScreenInputFile = ScreenResources.InputFile;
        public const string MenuFile = MenuJson.FileName;
        public const string StringsFile = "strings";
        public const string SaveSlotsFile = "save-slots";

        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string StringsPath = Folder + "/" + StringsFile;
        public const string SaveSlotsPath = Folder + "/" + SaveSlotsFile;

        // ゲームやサンプルが自分の Resources の下の別のフォルダに同じ名前のファイルを置けるよう、フォルダを替えたパスを作る。
        // 同じ Rpg フォルダに置かせないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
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
