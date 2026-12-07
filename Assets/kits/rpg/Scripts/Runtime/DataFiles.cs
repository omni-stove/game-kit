using System;
using System.Collections.Generic;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // ブートストラップと冒険が読む内容・フィールド・メニューの JSON と、入力の定義・文の表・セーブスロットの組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄は Resources/Rpg のファイルで埋める (WithResources)。
    public sealed class DataFiles
    {
        private readonly Dictionary<ContentFile, TextAsset> _content = new Dictionary<ContentFile, TextAsset>();
        private readonly Dictionary<FieldFile, TextAsset> _field = new Dictionary<FieldFile, TextAsset>();

        // フィールドを歩く入力 (Resources/Rpg/input)
        public TextAsset InputActions { get; set; }

        // 一覧を選ぶ入力 (Resources/Rpg/screen-input)
        public TextAsset ScreenInput { get; set; }

        public TextAsset Menu { get; set; }

        public TextAsset Strings { get; set; }

        public TextAsset SaveSlots { get; set; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            var files = new DataFiles();
            foreach (var file in ContentFiles.All)
            {
                files.Set(file, Load(folder, ContentFiles.NameOf(file)));
            }

            foreach (var file in FieldFiles.All)
            {
                files.Set(file, Load(folder, FieldFiles.NameOf(file)));
            }

            files.InputActions = Load(folder, ResourcePaths.InputActionsFile);
            files.ScreenInput = Load(folder, ResourcePaths.ScreenInputFile);
            files.Menu = Load(folder, ResourcePaths.MenuFile);
            files.Strings = Load(folder, ResourcePaths.StringsFile);
            files.SaveSlots = Load(folder, ResourcePaths.SaveSlotsFile);
            return files;
        }

        public TextAsset Get(ContentFile file)
        {
            return _content.TryGetValue(file, out var asset) && asset != null ? asset : null;
        }

        public TextAsset Get(FieldFile file)
        {
            return _field.TryGetValue(file, out var asset) && asset != null ? asset : null;
        }

        public DataFiles Set(ContentFile file, TextAsset asset)
        {
            Defined(file);
            _content[file] = asset;
            return this;
        }

        public DataFiles Set(FieldFile file, TextAsset asset)
        {
            Defined(file);
            _field[file] = asset;
            return this;
        }

        // ゲームが一部のファイルだけを替えたとき、残りを Resources/Rpg のもので遊べるようにする。Play の Awake と同じ埋め方。
        public DataFiles WithResources()
        {
            var found = FromResources(ResourcePaths.Folder);
            var files = new DataFiles();
            foreach (var file in ContentFiles.All)
            {
                files.Set(file, Get(file) ?? found.Get(file));
            }

            foreach (var file in FieldFiles.All)
            {
                files.Set(file, Get(file) ?? found.Get(file));
            }

            files.InputActions = Or(InputActions, found.InputActions);
            files.ScreenInput = Or(ScreenInput, found.ScreenInput);
            files.Menu = Or(Menu, found.Menu);
            files.Strings = Or(Strings, found.Strings);
            files.SaveSlots = Or(SaveSlots, found.SaveSlots);
            return files;
        }

        // ContentJson.Read に渡す読み口。空の欄は書いていないファイルとして、その分の既定を読ませる。
        public GameKit.Core.ContentSource Source(ContentFile file)
        {
            return SourceOf(Get(file), ContentFiles.ResourcePathOf(file));
        }

        public GameKit.Core.ContentSource Source(FieldFile file)
        {
            return SourceOf(Get(file), FieldFiles.ResourcePathOf(file));
        }

        public GameKit.Core.ContentSource MenuSource()
        {
            return SourceOf(Menu, MenuJson.ResourcePath);
        }

        private static TextAsset Load(string folder, string file)
        {
            return Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, file));
        }

        // TextAsset は壊れた参照を null と比べると等しくなるので、?? でなく == で選ぶ。
        private static TextAsset Or(TextAsset asset, TextAsset fallback)
        {
            return asset != null ? asset : fallback;
        }

        private static GameKit.Core.ContentSource SourceOf(TextAsset asset, string resourcePath)
        {
            return asset != null ? new GameKit.Core.ContentSource(asset.text, asset.name) : new GameKit.Core.ContentSource(null, "Resources/" + resourcePath + ".json");
        }

        private static void Defined<T>(T file)
            where T : struct, Enum
        {
            if (!Enum.IsDefined(typeof(T), file))
            {
                throw new ArgumentOutOfRangeException(nameof(file), file, "unknown " + typeof(T).Name);
            }
        }
    }
}
