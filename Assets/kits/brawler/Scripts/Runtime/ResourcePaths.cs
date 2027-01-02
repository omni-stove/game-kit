using System.Collections.Generic;
using GameKit.Runtime;

namespace Brawler.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Brawler にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Brawler";
        public const string TuningFile = "tuning";
        public const string MovesFile = "moves";
        public const string EnemiesFile = "enemies";
        public const string StagesFile = "stages";
        public const string ViewFile = "view";
        public const string InputActionsFile = "input";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TouchControlsFile = "touch-controls";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string MovesPath = Folder + "/" + MovesFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string ViewPath = Folder + "/" + ViewFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。
        // タッチ操作の並べ方を入れないのは、ボタンの置き場所が遊びの中身でなく機器で決まり、別のゲームにしても同じ並べ方を使えるため。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, MovesFile, EnemiesFile, StagesFile, ViewFile, InputActionsFile, SoundsFile, FeedbackFile,
        };

        // どの欄も空の組。空の欄は Play でキットの Resources/Brawler のファイルを読む。
        // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
        public static DataFileSet NewFiles()
        {
            return new DataFileSet(DataFiles);
        }

        // 見つからないファイルは空の欄のままにし、キットのファイルを読ませる。
        public static DataFileSet FilesIn(string folder)
        {
            return DataFileSet.FromResources(folder, DataFiles);
        }
    }
}
