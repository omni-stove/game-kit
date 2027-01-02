using System.Collections.Generic;
using GameKit.Runtime;

namespace Platformer.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Platformer にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Platformer";
        public const string TuningFile = "tuning";
        public const string AbilitiesFile = "abilities";
        public const string EnemiesFile = "enemies";
        public const string BehaviorsFile = "behaviors";
        public const string RoomsFile = "rooms";
        public const string InputActionsFile = "input";
        public const string FeedbackFile = "feedback";
        public const string SoundsFile = "sounds";
        public const string TouchControlsFile = "touch-controls";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string AbilitiesPath = Folder + "/" + AbilitiesFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string BehaviorsPath = Folder + "/" + BehaviorsFile;
        public const string RoomsPath = Folder + "/" + RoomsFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, AbilitiesFile, EnemiesFile, BehaviorsFile, RoomsFile, InputActionsFile, FeedbackFile, SoundsFile,
        };

        // 記録の頭に入れる内容の値を作るファイル。同じ入力で進みが変わるものだけを入れ、操作の割り当て・手触り・音は入れない。
        public static IReadOnlyList<string> ContentFiles { get; } = new[]
        {
            TuningFile, AbilitiesFile, EnemiesFile, BehaviorsFile, RoomsFile,
        };

        // どの欄も空の組。空の欄は Play でキットの Resources/Platformer のファイルを読む。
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
