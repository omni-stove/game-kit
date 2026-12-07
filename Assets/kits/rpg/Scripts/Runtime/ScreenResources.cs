using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 戦闘とメニューの画面が Resources/Rpg から読む物。Resources.Load の拡張子を除いたパスで引く。
    public static class ScreenResources
    {
        public const string InputFile = "screen-input";

        public static string InputPath => DataFiles.ResourcePathOf(InputFile);

        // 読めなければ TuningJsonException か ArgumentException で断る。見つからないファイルは書いていないものとする。
        public static Content LoadContent()
        {
            return ContentJson.Read(file => Load(DataFiles.ResourcePathOf(file)));
        }

        public static MenuSpec LoadMenu(Content content)
        {
            return MenuJson.Read(content, Load(DataFiles.ResourcePathOf(DataFiles.MenuFile)));
        }

        public static TextAsset LoadInput()
        {
            return Resources.Load<TextAsset>(InputPath);
        }

        private static GameKit.Core.ContentSource Load(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            return new GameKit.Core.ContentSource(asset != null ? asset.text : null, path + ".json");
        }
    }
}
