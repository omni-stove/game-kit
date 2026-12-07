using GameKit.Runtime;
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
            return new Files
            {
                Tuning = Load(folder, ResourcePaths.TuningFile),
                Enemies = Load(folder, ResourcePaths.EnemiesFile),
                Stages = Load(folder, ResourcePaths.StagesFile),
                Camera = Load(folder, ResourcePaths.CameraFile),
                InputActions = Load(folder, ResourcePaths.InputActionsFile),
            };
        }

        private static TextAsset Load(string folder, string file)
        {
            return Resources.Load<TextAsset>(KitDataPaths.PathIn(folder, file));
        }
    }
}
