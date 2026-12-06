using System;
using UnityEngine;

namespace Action3D.Runtime
{
    // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/Action3D のファイルを読む。
    // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
    public sealed class Files
    {
        public TextAsset Tuning { get; set; }

        public TextAsset Enemies { get; set; }

        public TextAsset Stages { get; set; }

        public TextAsset Camera { get; set; }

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
                Enemies = Resources.Load<TextAsset>(root + ResourcePaths.EnemiesFile),
                Stages = Resources.Load<TextAsset>(root + ResourcePaths.StagesFile),
                Camera = Resources.Load<TextAsset>(root + ResourcePaths.CameraFile),
                InputActions = Resources.Load<TextAsset>(root + ResourcePaths.InputActionsFile),
            };
        }
    }
}
