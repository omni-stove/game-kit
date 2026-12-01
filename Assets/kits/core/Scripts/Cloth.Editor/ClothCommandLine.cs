using System;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothCommandLine
    {
        public const string TargetArgument = "-clothTarget";
        public const string PresetArgument = "-clothPreset";
        public const string OutArgument = "-clothOut";
        public const string RendererArgument = "-clothRenderer";

        public ClothCommandLine(string targetPath, string presetId, string outPath, string rendererPath)
        {
            TargetPath = targetPath;
            PresetId = presetId;
            OutPath = outPath;
            RendererPath = rendererPath;
        }

        public string TargetPath { get; }

        public string PresetId { get; }

        public string OutPath { get; }

        // 子に SkinnedMeshRenderer が複数あるプレハブで、どれを使うかを根からの Transform の path で選ぶ。無ければ 1 つだけのときに限りそれを使う。
        public string RendererPath { get; }

        public static ClothCommandLine Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var outPath = ReadPath(args, OutArgument, true);
            ClothAssetPaths.ValidateAssetPath(outPath);
            return new ClothCommandLine(
                ReadPath(args, TargetArgument, true),
                ReadOption(args, PresetArgument, true),
                outPath,
                ReadPath(args, RendererArgument, false));
        }

        // Windows のシェルから渡した path も AssetDatabase が読める区切りにそろえる。
        public static string ReadPath(string[] args, string option, bool required)
        {
            return ReadOption(args, option, required)?.Replace('\\', '/');
        }

        public static string ReadOption(string[] args, string option, bool required)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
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
                    throw new ArgumentException($"{option} is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"{option} needs a value after it", nameof(args));
                }

                value = args[i + 1];
                i++;
            }

            if (value == null && required)
            {
                throw new ArgumentException($"{option} is required", nameof(args));
            }

            return value;
        }
    }
}
