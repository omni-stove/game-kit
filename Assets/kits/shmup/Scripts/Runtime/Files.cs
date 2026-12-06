using System;
using UnityEngine;

namespace Shmup.Runtime
{
    // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/Shmup のファイルを読む。
    // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
    public sealed class Files
    {
        public TextAsset Tuning { get; set; }

        public TextAsset Patterns { get; set; }

        public TextAsset Enemies { get; set; }

        public TextAsset Stage { get; set; }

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
                Patterns = Resources.Load<TextAsset>(root + ResourcePaths.PatternsFile),
                Enemies = Resources.Load<TextAsset>(root + ResourcePaths.EnemiesFile),
                Stage = Resources.Load<TextAsset>(root + ResourcePaths.StageFile),
                InputActions = Resources.Load<TextAsset>(root + ResourcePaths.InputActionsFile),
            };
        }
    }
}
