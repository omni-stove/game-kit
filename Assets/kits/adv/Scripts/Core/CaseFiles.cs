using System;

namespace Adv.Core
{
    // Resources.Load に渡す拡張子を除いたパス。キットを使うゲームの Resources/Adv にある JSON を指す。
    public static class CaseFiles
    {
        public const string Folder = "Adv";
        public const string CharactersFile = "characters";
        public const string PlacesFile = "places";
        public const string EvidenceFile = "evidence";
        public const string ScriptsFile = "scripts";
        public const string ChaptersFile = "chapters";

        public const string Extension = ".json";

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

        // 誤りを知らせるときに示す名前。作り手が開くファイルを探せるよう、拡張子まで付ける。
        public static string SourceName(string path)
        {
            return path + Extension;
        }
    }
}
