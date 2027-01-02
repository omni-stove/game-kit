using System;
using System.Collections.Generic;
using GameKit.Runtime;

namespace TopDown.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/TopDown にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FromResources で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "TopDown";
        public const string TuningFile = "tuning";
        public const string StaminaFile = "stamina";
        public const string EnemiesFile = "enemies";
        public const string BehaviorsFile = "behaviors";
        public const string RoomsFile = "rooms";
        public const string FeedbackFile = "feedback";
        public const string SoundsFile = "sounds";
        public const string TouchControlsFile = "touch-controls";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string StaminaPath = Folder + "/" + StaminaFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string BehaviorsPath = Folder + "/" + BehaviorsFile;
        public const string RoomsPath = Folder + "/" + RoomsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;

        public static IReadOnlyList<string> FileNames { get; } = new[]
        {
            TuningFile, StaminaFile, EnemiesFile, BehaviorsFile, RoomsFile, FeedbackFile, SoundsFile, TouchControlsFile, InputActionsFile,
        };

        // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/TopDown のファイルを読む。
        public static DataFileSet NewFiles()
        {
            return new DataFileSet(FileNames);
        }

        // 見つからないファイルは空の欄のままにし、キットのファイルを読ませる。
        public static DataFileSet FromResources(string folder)
        {
            return DataFileSet.FromResources(folder, FileNames);
        }

        // キットのファイル名が 1 つでも無い組は、欄を書き換える前に断る。
        public static DataFileSet RequireKitFiles(DataFileSet files, string paramName)
        {
            if (files == null)
            {
                throw new ArgumentNullException(paramName);
            }

            foreach (var name in FileNames)
            {
                if (!files.Contains(name))
                {
                    throw new ArgumentException("the data files have no '" + name + "'; make them with ResourcePaths.NewFiles or FromResources", paramName);
                }
            }

            return files;
        }
    }
}
