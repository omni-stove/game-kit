using System;
using System.Globalization;
using UnityEditor;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothDctCommandLine
    {
        public const string SourceArgument = "-clothDctSource";
        public const string OutArgument = "-clothDctOut";
        public const string ToleranceArgument = "-clothDctToleranceMm";

        public ClothDctCommandLine(string sourcePath, string outPath, float? toleranceMillimeters)
        {
            SourcePath = sourcePath;
            OutPath = outPath;
            ToleranceMillimeters = toleranceMillimeters;
        }

        public string SourcePath { get; }

        public string OutPath { get; }

        // 省略したときは保存先の clip の許容誤差を引き継ぎ、無ければ ClothBakeSpec の既定値を使う。
        public float? ToleranceMillimeters { get; }

        public static ClothDctCommandLine Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var sourcePath = ClothCommandLine.ReadPath(args, SourceArgument, true);
            ClothAssetPaths.ValidateAssetPath(sourcePath);
            var outPath = ClothCommandLine.ReadPath(args, OutArgument, true);
            ClothAssetPaths.ValidateAssetPath(outPath);
            if (sourcePath == outPath)
            {
                throw new ArgumentException($"{OutArgument} would overwrite the source clip '{sourcePath}'", nameof(args));
            }

            return new ClothDctCommandLine(sourcePath, outPath, ReadTolerance(args));
        }

        // -executeMethod GameKit.Cloth.Editor.ClothDctCommandLine.Run で呼べるよう、引数の無い public static にする。
        public static void Run()
        {
            Run(Parse(Environment.GetCommandLineArgs()));
        }

        public static ClothDctCompression Run(ClothDctCommandLine command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var source = AssetDatabase.LoadAssetAtPath<ClothBakedClip>(command.SourcePath);
            if (source == null)
            {
                throw new ArgumentException($"there is no {nameof(ClothBakedClip)} at '{command.SourcePath}'", nameof(command));
            }

            return ClothDctCompressor.CompressAsset(source, command.OutPath, command.ToleranceMillimeters);
        }

        private static float? ReadTolerance(string[] args)
        {
            var text = ClothCommandLine.ReadOption(args, ToleranceArgument, false);
            if (text == null)
            {
                return null;
            }

            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                throw new ArgumentException($"{ToleranceArgument} needs a number of millimeters, not '{text}'", nameof(args));
            }

            // 範囲は ClothBakeSpec と同じ決まりで確かめる。
            return new ClothBakeSpec { ToleranceMillimeters = value }.ToleranceMillimeters;
        }
    }
}
