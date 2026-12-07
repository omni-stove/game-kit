using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // キットが読む JSON の組を、Resources の下のファイル名 (拡張子を除く) をキーに持つ。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 名前は作るときに決め、後から知らない名前を渡されたら断る。綴りの誤りで黙って既定のファイルを読むと、差し替えたつもりの JSON が使われないため。
    public sealed class DataFileSet
    {
        private readonly string[] _names;
        private readonly Dictionary<string, TextAsset> _files;

        public DataFileSet(IEnumerable<string> names)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            var list = new List<string>();
            _files = new Dictionary<string, TextAsset>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("a data file name must not be empty", nameof(names));
                }

                if (_files.ContainsKey(name))
                {
                    throw new ArgumentException("the data file '" + name + "' is named more than once", nameof(names));
                }

                _files.Add(name, null);
                list.Add(name);
            }

            _names = list.ToArray();
        }

        public IReadOnlyList<string> Names => _names;

        public TextAsset this[string name]
        {
            get => Get(name);
            set => Set(name, value);
        }

        // folder は Resources の下のフォルダ。無いファイルの欄は空のまま返す。
        public static DataFileSet FromResources(string folder, IEnumerable<string> names)
        {
            var files = new DataFileSet(names);
            var root = KitDataPaths.Folder(folder);
            foreach (var name in files._names)
            {
                files._files[name] = Resources.Load<TextAsset>(root + name);
            }

            return files;
        }

        // TextAsset は壊れた参照を null と比べると等しくなるので、?? でなく == で選ぶ。
        public static TextAsset Or(TextAsset asset, TextAsset fallback)
        {
            if (asset != null)
            {
                return asset;
            }

            return fallback != null ? fallback : null;
        }

        public bool Contains(string name)
        {
            return name != null && _files.ContainsKey(name);
        }

        // 壊れた参照も空として null を返す。
        public TextAsset Get(string name)
        {
            Known(name);
            var asset = _files[name];
            return asset != null ? asset : null;
        }

        public DataFileSet Set(string name, TextAsset asset)
        {
            Known(name);
            _files[name] = asset;
            return this;
        }

        public bool IsSet(string name)
        {
            return Get(name) != null;
        }

        // 空の欄を fallback の同じ名前の欄で埋めた新しい組を返す。fallback が null か、その名前を持たなければ埋めない。
        public DataFileSet Or(DataFileSet fallback)
        {
            var files = new DataFileSet(_names);
            foreach (var name in _names)
            {
                files._files[name] = Or(Get(name), fallback != null && fallback.Contains(name) ? fallback.Get(name) : null);
            }

            return files;
        }

        // ゲームが一部のファイルだけを替えたとき、残りをキットの Resources のもので遊べるようにする。
        public DataFileSet WithResources(string kitFolder)
        {
            return Or(FromResources(kitFolder, _names));
        }

        // JSON の読み手に渡す読み口。空の欄は書いていないファイルとして、resourceFolder のファイルの名前を出どころにして既定を読ませる。
        public ContentSource Source(string name, string resourceFolder)
        {
            return KitDataPaths.Source(Get(name), KitDataPaths.PathIn(resourceFolder, name));
        }

        private void Known(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (!_files.ContainsKey(name))
            {
                throw new ArgumentException("'" + name + "' is not one of the data files: " + string.Join(", ", _names), nameof(name));
            }
        }
    }
}
