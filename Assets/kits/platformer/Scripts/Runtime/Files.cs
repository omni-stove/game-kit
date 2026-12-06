using System;
using UnityEngine;

namespace Platformer.Runtime
{
    // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/Platformer のファイルを読む。
    // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
    public sealed class Files
    {
        public TextAsset Tuning { get; set; }

        public TextAsset Abilities { get; set; }

        public TextAsset Enemies { get; set; }

        public TextAsset Behaviors { get; set; }

        public TextAsset Rooms { get; set; }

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
                Abilities = Resources.Load<TextAsset>(root + ResourcePaths.AbilitiesFile),
                Enemies = Resources.Load<TextAsset>(root + ResourcePaths.EnemiesFile),
                Behaviors = Resources.Load<TextAsset>(root + ResourcePaths.BehaviorsFile),
                Rooms = Resources.Load<TextAsset>(root + ResourcePaths.RoomsFile),
                InputActions = Resources.Load<TextAsset>(root + ResourcePaths.InputActionsFile),
            };
        }
    }
}
