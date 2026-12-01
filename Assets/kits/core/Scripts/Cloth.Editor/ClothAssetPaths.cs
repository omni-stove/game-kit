using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothAssetPaths
    {
        public const string AssetsRoot = "Assets";
        public const string AssetExtension = ".asset";
        public const char NameSeparator = '_';

        public static void ValidateAssetPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("the cloth setting path is empty", nameof(path));
            }

            if (!path.EndsWith(AssetExtension, StringComparison.Ordinal) || !IsUnderAssets(path))
            {
                throw new ArgumentException(
                    $"the cloth setting path must be a {AssetExtension} file under {AssetsRoot}/ without '.', '..' or empty folders: '{path}'", nameof(path));
            }
        }

        public static void ValidateFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !(folder == AssetsRoot || IsUnderAssets(folder)))
            {
                throw new ArgumentException(
                    $"the folder must be {AssetsRoot} or under it without '.', '..' or empty folders: '{folder}'", nameof(folder));
            }
        }

        // Packages/ の下は読み取り専用で、そこへは書けないので Assets を使う。
        public static string DefaultFolderFor(UnityEngine.Object source)
        {
            var path = source != null ? AssetDatabase.GetAssetPath(source) : null;
            if (string.IsNullOrEmpty(path))
            {
                return AssetsRoot;
            }

            var folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            return folder != null && (folder == AssetsRoot || IsUnderAssets(folder)) ? folder : AssetsRoot;
        }

        public static string FileNameFor(string meshName, string presetId)
        {
            var name = (string.IsNullOrEmpty(meshName) ? "Cloth" : meshName) + NameSeparator + presetId;
            foreach (var invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, NameSeparator);
            }

            return name + AssetExtension;
        }

        public static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            if (slash <= 0)
            {
                throw new ArgumentException($"the folder must be under {AssetsRoot}: '{folder}'", nameof(folder));
            }

            var parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        private static bool IsUnderAssets(string path)
        {
            if (!path.StartsWith(AssetsRoot + "/", StringComparison.Ordinal) || path.EndsWith("/", StringComparison.Ordinal))
            {
                return false;
            }

            foreach (var segment in path.Split('/'))
            {
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    return false;
                }
            }

            return true;
        }
    }
}
