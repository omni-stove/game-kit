using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Resources.Load の拡張子を除いたパスを作る。ゲームやサンプルが自分の Resources の下の別のフォルダに、キットと同じ名前のファイルを置けるようにするため。
    // キットと同じフォルダに置かせないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
    public static class KitDataPaths
    {
        public const string ResourcesPrefix = "Resources/";
        public const string JsonExtension = ".json";

        // 前後の空白を除き、\ を / に替え、末尾の / を 1 つにそろえる。
        public static string Folder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the Resources folder must not be empty", nameof(folder));
            }

            var trimmed = folder.Trim().Replace('\\', '/').TrimEnd('/');
            if (trimmed.Length == 0)
            {
                throw new ArgumentException("the Resources folder must not be only slashes: '" + folder + "'", nameof(folder));
            }

            return trimmed + "/";
        }

        public static string PathIn(string folder, string file)
        {
            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("the file name must not be empty", nameof(file));
            }

            return Folder(folder) + file;
        }

        // 誤りを知らせるときに示す名前。作り手が開くファイルを探せるよう、Resources/ と拡張子まで付ける。
        public static string SourceName(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("the resource path must not be empty", nameof(resourcePath));
            }

            return ResourcesPrefix + resourcePath + JsonExtension;
        }

        // 欄が空なら中身の無い読み口を返し、JSON の読み手に既定を使わせる。TextAsset の壊れた参照も空とみなすよう、Unity の == で比べる。
        public static ContentSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new ContentSource(asset.text, asset.name) : new ContentSource(null, SourceName(resourcePath));
        }
    }
}
