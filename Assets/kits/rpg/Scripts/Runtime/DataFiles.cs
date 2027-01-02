using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // ブートストラップと冒険が読む JSON の名前を 1 か所にまとめ、シーンビルダーがキットの外 (ゲームやサンプル) の JSON を DataFileSet で 1 度に渡せるようにする。
    public static class DataFiles
    {
        public const string Folder = ContentFiles.Folder;

        // フィールドを歩く入力
        public const string InputActionsFile = "input";

        // 一覧を選ぶ入力
        public const string ScreenInputFile = ScreenResources.InputFile;

        public const string MenuFile = MenuJson.FileName;
        public const string StringsFile = "strings";
        public const string SaveSlotsFile = "save-slots";

        // 効果音のキーごとのクリップ・音量・間引き
        public const string SoundsFile = "sounds";

        // 戦闘の被弾・撃破とエンカウントの振動
        public const string FeedbackFile = "feedback";

        // Touchscreen のある機器で出すタッチ操作の並べ方
        public const string TouchControlsFile = "touch-controls";

        public static IReadOnlyList<string> Names { get; } = AllNames();

        public static DataFileSet Create()
        {
            return new DataFileSet(Names);
        }

        // folder は Resources の下のフォルダ。無いファイルの欄は空のまま返す。
        public static DataFileSet FromResources(string folder)
        {
            return DataFileSet.FromResources(folder, Names);
        }

        // Resources.Load の拡張子を除いたパス。
        public static string ResourcePathOf(string file)
        {
            return KitDataPaths.PathIn(Folder, file);
        }

        public static string ResourcePathOf(ContentFile file)
        {
            return ResourcePathOf(ContentFiles.NameOf(file));
        }

        public static string ResourcePathOf(FieldFile file)
        {
            return ResourcePathOf(FieldFiles.NameOf(file));
        }

        public static TextAsset Get(this DataFileSet data, ContentFile file)
        {
            return data.Get(ContentFiles.NameOf(file));
        }

        public static TextAsset Get(this DataFileSet data, FieldFile file)
        {
            return data.Get(FieldFiles.NameOf(file));
        }

        public static DataFileSet Set(this DataFileSet data, ContentFile file, TextAsset asset)
        {
            return data.Set(ContentFiles.NameOf(file), asset);
        }

        public static DataFileSet Set(this DataFileSet data, FieldFile file, TextAsset asset)
        {
            return data.Set(FieldFiles.NameOf(file), asset);
        }

        // ゲームが一部のファイルだけを替えたとき、残りを Resources/Rpg のもので遊べるようにする。Play の Awake と同じ埋め方。
        public static DataFileSet WithResources(this DataFileSet data)
        {
            return data.WithResources(Folder);
        }

        // ContentJson.Read に渡す読み口。空の欄は書いていないファイルとして、その分の既定を読ませる。
        public static ContentSource Source(this DataFileSet data, ContentFile file)
        {
            return data.Source(ContentFiles.NameOf(file), Folder);
        }

        public static ContentSource Source(this DataFileSet data, FieldFile file)
        {
            return data.Source(FieldFiles.NameOf(file), Folder);
        }

        public static ContentSource MenuSource(this DataFileSet data)
        {
            return data.Source(MenuFile, Folder);
        }

        private static IReadOnlyList<string> AllNames()
        {
            var names = new List<string>();
            foreach (var file in ContentFiles.All)
            {
                names.Add(ContentFiles.NameOf(file));
            }

            foreach (var file in FieldFiles.All)
            {
                names.Add(FieldFiles.NameOf(file));
            }

            names.Add(InputActionsFile);
            names.Add(ScreenInputFile);
            names.Add(MenuFile);
            names.Add(StringsFile);
            names.Add(SaveSlotsFile);
            names.Add(SoundsFile);
            names.Add(FeedbackFile);
            names.Add(TouchControlsFile);
            return names.AsReadOnly();
        }
    }
}
