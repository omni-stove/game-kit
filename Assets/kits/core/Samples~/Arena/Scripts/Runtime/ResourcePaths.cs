using System.Collections.Generic;
using GameKit.Runtime;

namespace GameKit.Samples.Arena.Runtime
{
    // Resources.Load の拡張子を除いたパス。サンプルの Resources/GameKitArena にある JSON を指す。
    // 他のサンプルと同じプロジェクトに入れても Resources のパスが重ならないよう、サンプルの名前のフォルダーの下に置く。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "GameKitArena";
        public const string TuningFile = "tuning";
        public const string PartsFile = "parts";
        public const string RobotsFile = "robots";
        public const string StarterFile = "starter";
        public const string StagesFile = "stages";
        public const string InputActionsFile = "input";
        public const string BehaviorsFile = "behaviors";
        public const string TournamentFile = "tournament";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PartsPath = Folder + "/" + PartsFile;
        public const string RobotsPath = Folder + "/" + RobotsFile;
        public const string StarterPath = Folder + "/" + StarterFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string BehaviorsPath = Folder + "/" + BehaviorsFile;
        public const string TournamentPath = Folder + "/" + TournamentFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, PartsFile, RobotsFile, StagesFile, BehaviorsFile, StarterFile, TournamentFile, InputActionsFile, SoundsFile, FeedbackFile,
        };

        // どの欄も空の組。空の欄は Play でサンプルの Resources/GameKitArena のファイルを読む。
        public static DataFileSet NewFiles()
        {
            return new DataFileSet(DataFiles);
        }

        // 見つからないファイルは空の欄のままにし、サンプルのファイルを読ませる。
        public static DataFileSet FilesIn(string folder)
        {
            return DataFileSet.FromResources(folder, DataFiles);
        }
    }
}
