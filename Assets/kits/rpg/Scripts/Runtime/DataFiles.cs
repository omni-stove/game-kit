using System;
using System.Collections.Generic;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // ブートストラップが読む内容・フィールドの JSON と入力の定義の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄は Resources/Rpg のファイルで埋める (WithResources)。
    public sealed class DataFiles
    {
        private readonly Dictionary<ContentFile, TextAsset> _content = new Dictionary<ContentFile, TextAsset>();
        private readonly Dictionary<FieldFile, TextAsset> _field = new Dictionary<FieldFile, TextAsset>();

        public TextAsset InputActions { get; set; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            var files = new DataFiles();
            foreach (var file in ContentFiles.All)
            {
                files.Set(file, Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ContentFiles.NameOf(file))));
            }

            foreach (var file in FieldFiles.All)
            {
                files.Set(file, Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, FieldFiles.NameOf(file))));
            }

            files.InputActions = Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.InputActionsFile));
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

            files.InputActions = InputActions != null ? InputActions : found.InputActions;
            return files;
        }

        // ContentJson.Read に渡す読み口。空の欄は書いていないファイルとして、その分の既定を読ませる。
        public Source Source(ContentFile file)
        {
            return SourceOf(Get(file), ContentFiles.ResourcePathOf(file));
        }

        public Source Source(FieldFile file)
        {
            return SourceOf(Get(file), FieldFiles.ResourcePathOf(file));
        }

        private static Source SourceOf(TextAsset asset, string resourcePath)
        {
            return asset != null ? new Source(asset.text, asset.name) : new Source(null, "Resources/" + resourcePath + ".json");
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
