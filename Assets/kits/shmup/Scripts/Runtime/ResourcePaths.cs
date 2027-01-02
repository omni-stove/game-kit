using System.Collections.Generic;
using GameKit.Runtime;

namespace Shmup.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Shmup にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Shmup";
        public const string TuningFile = "tuning";
        public const string PatternsFile = "patterns";
        public const string EnemiesFile = "enemies";
        public const string StageFile = "stage";
        public const string InputActionsFile = "input";
        public const string FeedbackFile = "feedback";
        public const string SoundsFile = "sounds";
        public const string TouchControlsFile = "touch-controls";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PatternsPath = Folder + "/" + PatternsFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagePath = Folder + "/" + StageFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, PatternsFile, EnemiesFile, StageFile, InputActionsFile, FeedbackFile, SoundsFile, TouchControlsFile,
        };

        // どの欄も空の組。空の欄は Play でキットの Resources/Shmup のファイルを読む。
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
