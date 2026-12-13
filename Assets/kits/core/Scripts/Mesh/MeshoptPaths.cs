using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GameKit.Meshes
{
    // meshopt のライブラリを探す場所。make meshopt (Tools~/meshopt.sh) が置く場所と合わせる。
    public static class MeshoptPaths
    {
        public const string Library = "gamekit_meshopt";

        public static MeshoptPlatform Current => Of(Application.platform);

        public static MeshoptPlatform Of(RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.WindowsEditor:
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsServer:
                    return MeshoptPlatform.Windows;
                case RuntimePlatform.OSXEditor:
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXServer:
                    return MeshoptPlatform.MacOS;
                case RuntimePlatform.LinuxEditor:
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxServer:
                    return MeshoptPlatform.Linux;
                default:
                    return MeshoptPlatform.Unsupported;
            }
        }

        // meshopt.sh が Assets/Plugins/Meshopt/ の下に作るフォルダーの名前。
        public static string FolderName(MeshoptPlatform platform)
        {
            switch (platform)
            {
                case MeshoptPlatform.Windows:
                    return "Windows";
                case MeshoptPlatform.MacOS:
                    return "macOS";
                case MeshoptPlatform.Linux:
                    return "Linux";
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, "meshopt has no library for " + platform);
            }
        }

        public static string LibraryFileName(MeshoptPlatform platform)
        {
            switch (platform)
            {
                case MeshoptPlatform.Windows:
                    return Library + ".dll";
                case MeshoptPlatform.MacOS:
                    return "lib" + Library + ".dylib";
                case MeshoptPlatform.Linux:
                    return "lib" + Library + ".so";
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, "meshopt has no library for " + platform);
            }
        }

        // 探す順に並べる。libraryFolder は相対なら dataPath (Application.dataPath、Editor では Assets) から見る。
        public static IReadOnlyList<string> LibraryCandidates(string libraryFolder, MeshoptPlatform platform, string dataPath, bool isEditor)
        {
            if (string.IsNullOrWhiteSpace(libraryFolder))
            {
                throw new ArgumentException(nameof(libraryFolder) + " must not be empty", nameof(libraryFolder));
            }

            if (dataPath == null)
            {
                throw new ArgumentNullException(nameof(dataPath));
            }

            var file = LibraryFileName(platform);
            var folder = Path.IsPathRooted(libraryFolder) ? libraryFolder : Path.Combine(dataPath, libraryFolder);
            var candidates = new List<string> { Path.GetFullPath(Path.Combine(folder, FolderName(platform), file)) };
            if (isEditor)
            {
                return candidates;
            }

            // ビルドでは Unity が Assets/Plugins の下のプラグインを OS ごとの決まったフォルダーへ平らに集めるので、そこも見る。
            switch (platform)
            {
                case MeshoptPlatform.MacOS:
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "PlugIns", file)));
                    break;
                default:
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "Plugins", "x86_64", file)));
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "Plugins", file)));
                    break;
            }

            return candidates;
        }
    }
}
