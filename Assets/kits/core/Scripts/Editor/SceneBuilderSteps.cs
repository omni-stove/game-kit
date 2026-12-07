using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace GameKit.Editor
{
    // キットのシーンビルダーが組む前と後に踏む手順。kind はログと例外に出すシーンの種類 (例: "platformer")。
    public static class SceneBuilderSteps
    {
        public const string AssetsFolder = "Assets";

        // Play 中に組むと、Play を止めたときに組んだシーンが消えるので断る。
        public static void RefuseInPlayMode(string kind)
        {
            RefuseInPlayMode(kind, EditorApplication.isPlayingOrWillChangePlaymode);
        }

        public static void RefuseInPlayMode(string kind, bool playing)
        {
            var name = Kind(kind);
            if (playing)
            {
                throw new InvalidOperationException("leave Play Mode before building the " + name + " scene");
            }
        }

        // folder は Assets から始まる / 区切りのフォルダ。無い親のフォルダから順に作る。
        public static void EnsureFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the folder must not be empty", nameof(folder));
            }

            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (folder != AssetsFolder && !folder.StartsWith(AssetsFolder + "/", StringComparison.Ordinal))
            {
                throw new ArgumentException("the folder must be under Assets: '" + folder + "'", nameof(folder));
            }

            var parts = folder.Split('/');
            if (Array.IndexOf(parts, string.Empty) >= 0 || Array.IndexOf(parts, "..") >= 0 || Array.IndexOf(parts, ".") >= 0)
            {
                throw new ArgumentException("the folder must not have '.', '..' or empty folders: '" + folder + "'", nameof(folder));
            }

            CreateMissing(folder);
        }

        public static string FolderOf(string scenePath)
        {
            ScenePathArgument.Validate(scenePath);
            return Path.GetDirectoryName(scenePath)?.Replace('\\', '/');
        }

        public static Scene NewEmptyScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // 組み始めの手順をまとめる。保存先を確かめ、Play 中なら断り、保存先のフォルダを作ってから空のシーンを開く。
        // 確かめる順を変えないのは、誤った保存先でフォルダを作ったり、開いているシーンを閉じたりしないため。
        public static Scene Begin(string scenePath, string kind)
        {
            var folder = FolderOf(scenePath);
            RefuseInPlayMode(kind);
            EnsureFolder(folder);
            return NewEmptyScene();
        }

        public static void RequireLoaded(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("scene must be a valid, loaded scene", nameof(scene));
            }
        }

        public static void Save(Scene scene, string scenePath, string kind)
        {
            ScenePathArgument.Validate(scenePath);
            if (!scene.IsValid())
            {
                throw new ArgumentException("the scene must be valid", nameof(scene));
            }

            if (!EditorSceneManager.SaveScene(scene, scenePath))
            {
                throw new IOException("the " + Kind(kind) + " scene could not be saved to '" + scenePath + "'");
            }
        }

        private static void CreateMissing(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            var parent = folder.Substring(0, slash);
            CreateMissing(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        private static string Kind(string kind)
        {
            if (string.IsNullOrWhiteSpace(kind))
            {
                throw new ArgumentException("the kind of scene must not be empty", nameof(kind));
            }

            return kind;
        }
    }
}
