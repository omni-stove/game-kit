using System.Collections.Generic;
using GameKit.Runtime;

namespace RailShooter.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/RailShooter にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "RailShooter";
        public const string TuningFile = "tuning";
        public const string PathsFile = "paths";
        public const string EnemiesFile = "enemies";
        public const string StagesFile = "stages";
        public const string ViewFile = "view";
        public const string InputActionsFile = "input";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TouchControlsFile = "touch-controls";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PathsPath = Folder + "/" + PathsFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string ViewPath = Folder + "/" + ViewFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, PathsFile, EnemiesFile, StagesFile, ViewFile, InputActionsFile, SoundsFile, FeedbackFile, TouchControlsFile,
        };

        // どの欄も空の組。空の欄は Play でキットの Resources/RailShooter のファイルを読む。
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
