using System;
using UnityEngine;

namespace Arena.Runtime
{
    // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/Arena のファイルを読む。
    // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
    public sealed class Files
    {
        public TextAsset Tuning { get; set; }

        public TextAsset Parts { get; set; }

        public TextAsset Robots { get; set; }

        public TextAsset Stages { get; set; }

        public TextAsset Behaviors { get; set; }

        public TextAsset Starter { get; set; }

        public TextAsset Tournament { get; set; }

        public TextAsset InputActions { get; set; }

        // 見つからないファイルは空の欄のままにし、キットのファイルを読ませる。
        public static Files FromResources(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the Resources folder must not be empty", nameof(folder));
            }

            var root = folder.Replace('\\', '/').TrimEnd('/') + "/";
            return new Files
            {
                Tuning = Resources.Load<TextAsset>(root + ResourcePaths.TuningFile),
                Parts = Resources.Load<TextAsset>(root + ResourcePaths.PartsFile),
                Robots = Resources.Load<TextAsset>(root + ResourcePaths.RobotsFile),
                Stages = Resources.Load<TextAsset>(root + ResourcePaths.StagesFile),
                Behaviors = Resources.Load<TextAsset>(root + ResourcePaths.BehaviorsFile),
                Starter = Resources.Load<TextAsset>(root + ResourcePaths.StarterFile),
                Tournament = Resources.Load<TextAsset>(root + ResourcePaths.TournamentFile),
                InputActions = Resources.Load<TextAsset>(root + ResourcePaths.InputActionsFile),
            };
        }
    }
}
