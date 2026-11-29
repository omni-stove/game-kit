using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class ClientBuildOptions
    {
        public const string PlatformFlag = "-clientPlatform";

        public const string OutputRoot = "Builds";

        // OS ごとに変わる Path.GetInvalidFileNameChars ではなく固定の一覧にするのは、Windows 向けのビルドを macOS で作っても同じ名前を弾くため。
        private static readonly char[] _invalidExecutableNameChars = { '/', '\\', ':', '*', '?', '"', '<', '>', '|', '\0' };

        public ClientPlatform Platform { get; }

        public string ExecutableName { get; }

        public string OutputDirectory => OutputRoot + "/client-" + PlatformName(Platform);

        public string ExecutablePath => OutputDirectory + "/" + ExecutableName + ExecutableExtension(Platform);

        // 名前を受け取るのは、Windows で実行ファイルの横にできる <名前>_Data とそろえるには、ゲームごとの PlayerSettings.productName を渡すしかないため。
        public ClientBuildOptions(ClientPlatform platform, string executableName)
        {
            if (!Enum.IsDefined(typeof(ClientPlatform), platform))
            {
                throw new ArgumentOutOfRangeException(nameof(platform), platform, "unknown platform");
            }

            RequireExecutableName(executableName);
            Platform = platform;
            ExecutableName = executableName;
        }

        // 知らない引数を拒まないのは、Unity 自身の -batchmode なども同じ引数に並ぶため。
        public static bool TryParse(
            IReadOnlyList<string> args,
            ClientPlatform defaultPlatform,
            string executableName,
            out ClientBuildOptions options,
            out string error)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            RequireExecutableName(executableName);

            if (!Enum.IsDefined(typeof(ClientPlatform), defaultPlatform))
            {
                throw new ArgumentOutOfRangeException(nameof(defaultPlatform), defaultPlatform, "unknown platform");
            }

            options = null;
            string platformText = null;
            for (var i = 0; i < args.Count; i++)
            {
                if (!string.Equals(args[i], PlatformFlag, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (i + 1 >= args.Count || string.IsNullOrEmpty(args[i + 1]) || args[i + 1][0] == '-')
                {
                    error = PlatformFlag + " requires a value";
                    return false;
                }

                if (platformText != null)
                {
                    error = PlatformFlag + " is given more than once";
                    return false;
                }

                platformText = args[++i];
            }

            var platform = defaultPlatform;
            if (platformText != null && !TryParsePlatform(platformText, out platform))
            {
                error = PlatformFlag + " must be windows, macos or webgl (got '" + platformText + "')";
                return false;
            }

            options = new ClientBuildOptions(platform, executableName);
            error = null;
            return true;
        }

        public static string PlatformName(ClientPlatform platform)
        {
            switch (platform)
            {
                case ClientPlatform.Windows:
                    return "windows";
                case ClientPlatform.MacOS:
                    return "macos";
                case ClientPlatform.WebGL:
                    return "webgl";
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, "unknown platform");
            }
        }

        public override string ToString()
        {
            return PlatformName(Platform) + " -> " + ExecutablePath;
        }

        private static string ExecutableExtension(ClientPlatform platform)
        {
            switch (platform)
            {
                case ClientPlatform.Windows:
                    return ".exe";
                case ClientPlatform.MacOS:
                    return ".app";
                default:
                    return string.Empty;
            }
        }

        // 実行ファイルの名前は出力先のパスにそのまま足すので、空のときやディレクトリを含むときは出力先から外れないよう弾く。
        private static void RequireExecutableName(string executableName)
        {
            if (executableName == null)
            {
                throw new ArgumentNullException(nameof(executableName));
            }

            if (executableName.Trim().Length == 0)
            {
                throw new ArgumentException("executable name must not be empty", nameof(executableName));
            }

            if (executableName == "." || executableName == ".."
                || executableName.IndexOfAny(_invalidExecutableNameChars) >= 0)
            {
                throw new ArgumentException(
                    "executable name must be a file name without a directory (got '" + executableName + "')", nameof(executableName));
            }
        }

        private static bool TryParsePlatform(string text, out ClientPlatform platform)
        {
            foreach (ClientPlatform candidate in Enum.GetValues(typeof(ClientPlatform)))
            {
                if (string.Equals(text, PlatformName(candidate), StringComparison.OrdinalIgnoreCase))
                {
                    platform = candidate;
                    return true;
                }
            }

            platform = default;
            return false;
        }
    }
}
