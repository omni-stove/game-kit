using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Editor
{
    public static class NoisePreviewBaker
    {
        public const string MenuPath = "Tools/Game Kit/Noise/Bake Preview";
        public const string LogTag = NoiseSetting.LogTag;
        public const string SettingArgument = "-noiseSetting";
        public const string OutArgument = "-noiseOut";
        public const string PngExtension = ".png";

        [MenuItem(MenuPath)]
        public static void BakeFromMenu()
        {
            var settings = SelectedSettings(Selection.objects);
            if (settings.Count == 0)
            {
                settings = AllSettings();
            }

            if (settings.Count == 0)
            {
                Debug.LogWarning($"{LogTag} No {nameof(NoiseSetting)} asset to bake; create one from Assets > Create > Game Kit > Noise Setting");
                return;
            }

            // 複数を焼くとき、1 つの誤りで残りを止めないよう、1 つずつ受け止めて Console に出す。
            foreach (var setting in settings)
            {
                try
                {
                    var path = Bake(setting, DefaultOutPath(setting));
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                }
                catch (Exception e) when (e is TuningJsonException || e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogError($"{LogTag} Could not bake {AssetDatabase.GetAssetPath(setting)}: {e.Message}", setting);
                }
            }
        }

        // -executeMethod GameKit.Editor.NoisePreviewBaker.BakeFromCommandLine で呼べるよう、引数の無い public static にする。
        // -noiseSetting <asset path> で 1 つを、無ければすべての NoiseSetting を焼く。-noiseOut <png path> は -noiseSetting と一緒にだけ使える。
        public static void BakeFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            var settingPath = ReadOption(args, SettingArgument);
            var outPath = ReadOption(args, OutArgument);
            if (settingPath == null)
            {
                if (outPath != null)
                {
                    throw new ArgumentException($"{LogTag} {OutArgument} needs {SettingArgument} to say which setting to bake");
                }

                var settings = AllSettings();
                if (settings.Count == 0)
                {
                    throw new InvalidOperationException($"{LogTag} No {nameof(NoiseSetting)} asset in the project");
                }

                // batchmode で呼んだときに終了コードで失敗が分かるよう、ログだけで済ませず最後に投げる。
                var failed = new List<string>();
                foreach (var setting in settings)
                {
                    try
                    {
                        Bake(setting, DefaultOutPath(setting));
                    }
                    catch (Exception e) when (e is TuningJsonException || e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
                    {
                        Debug.LogError($"{LogTag} Could not bake {AssetDatabase.GetAssetPath(setting)}: {e.Message}", setting);
                        failed.Add(AssetDatabase.GetAssetPath(setting));
                    }
                }

                if (failed.Count > 0)
                {
                    throw new InvalidOperationException($"{LogTag} Failed to bake {string.Join(", ", failed)}");
                }

                return;
            }

            var target = AssetDatabase.LoadAssetAtPath<NoiseSetting>(settingPath);
            if (target == null)
            {
                throw new ArgumentException($"{LogTag} There is no {nameof(NoiseSetting)} at '{settingPath}'");
            }

            Bake(target, outPath ?? DefaultOutPath(target));
        }

        public static string Bake(NoiseSetting setting, string outPath)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            ValidateOutPath(outPath);
            var area = setting.PreviewArea;
            var pixels = NoiseImage.Gray(new NoiseField(setting.ReadSpec()), area);
            var png = EncodePng(pixels, area.Width, area.Height);

            var directory = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(outPath, png);
            if (IsAssetPath(outPath))
            {
                AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceSynchronousImport);
            }

            Debug.Log($"{LogTag} Wrote {outPath} ({area.Width}x{area.Height}) from {AssetDatabase.GetAssetPath(setting)}", setting);
            return outPath;
        }

        public static byte[] EncodePng(byte[] gray, int width, int height)
        {
            if (gray == null)
            {
                throw new ArgumentNullException(nameof(gray));
            }

            if (gray.Length != width * height)
            {
                throw new ArgumentException($"gray has {gray.Length} pixels, but {width}x{height} needs {width * height}", nameof(gray));
            }

            var colors = new Color32[gray.Length];
            for (var i = 0; i < gray.Length; i++)
            {
                colors[i] = new Color32(gray[i], gray[i], gray[i], 255);
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(colors);
                texture.Apply(false);
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        public static string DefaultOutPath(NoiseSetting setting)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            var assetPath = AssetDatabase.GetAssetPath(setting);
            if (string.IsNullOrEmpty(assetPath))
            {
                throw new ArgumentException($"{LogTag} '{setting.name}' is not saved as an asset, so it has no place to put the preview next to", nameof(setting));
            }

            return OutPathFor(assetPath);
        }

        public static string OutPathFor(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                throw new ArgumentException("the asset path must not be empty", nameof(assetPath));
            }

            var slash = assetPath.LastIndexOf('/');
            var dot = assetPath.LastIndexOf('.');
            var stem = dot > slash ? assetPath.Substring(0, dot) : assetPath;
            return stem + PngExtension;
        }

        public static void ValidateOutPath(string outPath)
        {
            if (string.IsNullOrWhiteSpace(outPath))
            {
                throw new ArgumentException($"{LogTag} the preview path must not be empty", nameof(outPath));
            }

            if (!outPath.EndsWith(PngExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{LogTag} the preview path must end with {PngExtension}: '{outPath}'", nameof(outPath));
            }

            if (Array.IndexOf(outPath.Replace('\\', '/').Split('/'), "..") >= 0)
            {
                throw new ArgumentException($"{LogTag} the preview path must not go up with '..': '{outPath}'", nameof(outPath));
            }
        }

        public static List<NoiseSetting> SelectedSettings(IEnumerable<Object> selection)
        {
            var settings = new List<NoiseSetting>();
            foreach (var selected in selection ?? Array.Empty<Object>())
            {
                if (selected is NoiseSetting setting && !settings.Contains(setting))
                {
                    settings.Add(setting);
                }
            }

            return settings;
        }

        // 値が - で始まれば断るので、- で始まる値 (負の数など) は渡せない。どちらの引数も path なので困らない。
        public static string ReadOption(string[] args, string option)
        {
            if (args == null)
            {
                return null;
            }

            string value = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] != option)
                {
                    continue;
                }

                if (value != null)
                {
                    throw new ArgumentException($"{LogTag} {option} is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"{LogTag} {option} needs a path after it", nameof(args));
                }

                value = args[i + 1].Replace('\\', '/');
                i++;
            }

            return value;
        }

        private static bool IsAssetPath(string path)
        {
            return path.Replace('\\', '/').StartsWith("Assets/", StringComparison.Ordinal);
        }

        private static List<NoiseSetting> AllSettings()
        {
            var settings = new List<NoiseSetting>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(NoiseSetting)))
            {
                var setting = AssetDatabase.LoadAssetAtPath<NoiseSetting>(AssetDatabase.GUIDToAssetPath(guid));
                if (setting != null)
                {
                    settings.Add(setting);
                }
            }

            return settings;
        }
    }
}
