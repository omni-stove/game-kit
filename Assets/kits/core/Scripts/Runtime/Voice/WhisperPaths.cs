using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GameKit.Runtime
{
    // whisper のライブラリとモデルを探す場所。make whisper (Tools~/whisper.sh) が置く場所と合わせる。
    public static class WhisperPaths
    {
        public static WhisperPlatform Current => Of(Application.platform);

        public static WhisperPlatform Of(RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.WindowsEditor:
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsServer:
                    return WhisperPlatform.Windows;
                case RuntimePlatform.OSXEditor:
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXServer:
                    return WhisperPlatform.MacOS;
                case RuntimePlatform.LinuxEditor:
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxServer:
                    return WhisperPlatform.Linux;
                default:
                    return WhisperPlatform.Unsupported;
            }
        }

        // whisper.sh が Assets/Plugins/Whisper/ の下に作るフォルダーの名前。
        public static string FolderName(WhisperPlatform platform)
        {
            switch (platform)
            {
                case WhisperPlatform.Windows:
                    return "Windows";
                case WhisperPlatform.MacOS:
                    return "macOS";
                case WhisperPlatform.Linux:
                    return "Linux";
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, "whisper has no library for " + platform);
            }
        }

        public static string LibraryFileName(string library, WhisperPlatform platform)
        {
            if (string.IsNullOrWhiteSpace(library))
            {
                throw new ArgumentException(nameof(library) + " must not be empty", nameof(library));
            }

            switch (platform)
            {
                case WhisperPlatform.Windows:
                    return library + ".dll";
                case WhisperPlatform.MacOS:
                    return "lib" + library + ".dylib";
                case WhisperPlatform.Linux:
                    return "lib" + library + ".so";
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, "whisper has no library for " + platform);
            }
        }

        // 探す順に並べる。dataPath は Application.dataPath (Editor では Assets)。
        public static IReadOnlyList<string> LibraryCandidates(WhisperSpec spec, WhisperPlatform platform, string dataPath, bool isEditor)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (dataPath == null)
            {
                throw new ArgumentNullException(nameof(dataPath));
            }

            var file = LibraryFileName(spec.Library, platform);
            var folder = Path.IsPathRooted(spec.LibraryFolder) ? spec.LibraryFolder : Path.Combine(dataPath, spec.LibraryFolder);
            var candidates = new List<string> { Path.GetFullPath(Path.Combine(folder, FolderName(platform), file)) };
            if (isEditor)
            {
                return candidates;
            }

            // ビルドでは Unity が Assets/Plugins の下のプラグインを OS ごとの決まったフォルダーへ平らに集めるので、そこも見る。
            switch (platform)
            {
                case WhisperPlatform.MacOS:
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "PlugIns", file)));
                    break;
                default:
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "Plugins", "x86_64", file)));
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "Plugins", file)));
                    break;
            }

            return candidates;
        }

        // streamingAssetsPath は Application.streamingAssetsPath。
        public static string ModelPath(WhisperSpec spec, string streamingAssetsPath)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (streamingAssetsPath == null)
            {
                throw new ArgumentNullException(nameof(streamingAssetsPath));
            }

            var folder = Path.IsPathRooted(spec.ModelFolder) ? spec.ModelFolder : Path.Combine(streamingAssetsPath, spec.ModelFolder);
            return Path.GetFullPath(Path.Combine(folder, spec.Model));
        }
    }
}
