using System;
using System.Text.RegularExpressions;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.TestTools;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothDctCommandLineTests
    {
        private const string TempFolderName = "ClothDctCommandLineTestsTemp";
        private const string TempFolder = "Assets/" + TempFolderName;
        private const string SourcePath = TempFolder + "/Flag.asset";
        private const string MeshPath = TempFolder + "/FlagMesh.asset";
        private const string OutPath = TempFolder + "/Out/Flag_Dct.asset";
        private const int Size = 16;
        private const int FrameCount = 8;

        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.IsValidFolder(TempFolder))
            {
                AssetDatabase.DeleteAsset(TempFolder);
            }
        }

        [Test]
        public void TheSourceOutAndToleranceAreRead()
        {
            var command = ClothDctCommandLine.Parse(new[]
            {
                "Unity", "-batchmode",
                "-clothDctSource", "Assets\\Cloth\\Flag.asset",
                "-clothDctOut", "Assets/Cloth/Flag_Dct.asset",
                "-clothDctToleranceMm", "2.5",
            });

            Assert.That(command.SourcePath, Is.EqualTo("Assets/Cloth/Flag.asset"));
            Assert.That(command.OutPath, Is.EqualTo("Assets/Cloth/Flag_Dct.asset"));
            Assert.That(command.ToleranceMillimeters, Is.EqualTo(2.5f));
        }

        [Test]
        public void TheToleranceIsOptional()
        {
            var command = ClothDctCommandLine.Parse(new[]
            {
                "-clothDctSource", "Assets/Flag.asset", "-clothDctOut", "Assets/Flag_Dct.asset",
            });

            Assert.That(command.ToleranceMillimeters, Is.Null);
        }

        [Test]
        public void AMissingSourceOrOutIsAnError()
        {
            Assert.Catch<ArgumentException>(() => ClothDctCommandLine.Parse(new[] { "-clothDctOut", "Assets/Flag_Dct.asset" }));
            Assert.Catch<ArgumentException>(() => ClothDctCommandLine.Parse(new[] { "-clothDctSource", "Assets/Flag.asset" }));
        }

        [TestCase("abc")]
        [TestCase("NaN")]
        [TestCase("Infinity")]
        [TestCase("-1")]
        public void AToleranceThatIsNotAFiniteNonNegativeNumberIsAnError(string tolerance)
        {
            Assert.Catch<ArgumentException>(() => ClothDctCommandLine.Parse(new[]
            {
                "-clothDctSource", "Assets/Flag.asset", "-clothDctOut", "Assets/Flag_Dct.asset", "-clothDctToleranceMm", tolerance,
            }));
        }

        [Test]
        public void WritingOverTheSourceIsAnError()
        {
            Assert.Catch<ArgumentException>(() => ClothDctCommandLine.Parse(new[]
            {
                "-clothDctSource", "Assets/Flag.asset", "-clothDctOut", "Assets/Flag.asset",
            }));
        }

        [TestCase("Flag_Dct.asset")]
        [TestCase("Assets/Flag_Dct.prefab")]
        [TestCase("Assets/../Flag_Dct.asset")]
        public void AnOutPathOutsideAssetsOrNotAnAssetIsAnError(string outPath)
        {
            Assert.Catch<ArgumentException>(() => ClothDctCommandLine.Parse(new[]
            {
                "-clothDctSource", "Assets/Flag.asset", "-clothDctOut", outPath,
            }));
        }

        [Test]
        public void RunSavesTheCompressedClipAndLogsTheRatioZerosAndError()
        {
            CreateSource(withTexture: true);
            LogAssert.Expect(LogType.Log, new Regex(
                @"^\[Cloth\] compressed '" + Regex.Escape(SourcePath) + "' into '" + Regex.Escape(OutPath)
                + @"': ratio [0-9.]+x \([0-9]+ -> [0-9]+ bytes\), zero coefficients [0-9.]+%, max error [0-9.]+ mm \(tolerance 5 mm\)$"));

            var result = ClothDctCommandLine.Run(ClothDctCommandLine.Parse(new[]
            {
                "-clothDctSource", SourcePath, "-clothDctOut", OutPath, "-clothDctToleranceMm", "5",
            }));

            var saved = AssetDatabase.LoadAssetAtPath<ClothDctClip>(OutPath);
            Assert.That(saved, Is.Not.Null);
            Assert.That(result.Clip, Is.SameAs(saved));
            Assert.That(saved.FrameCount, Is.EqualTo(FrameCount));
            Assert.That(saved.VertexCount, Is.EqualTo(Size * Size));
            Assert.That(saved.SourceMesh, Is.SameAs(AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath)));
            Assert.That(saved.ToleranceMillimeters, Is.EqualTo(5f));
            Assert.That(result.MaxErrorMillimeters, Is.LessThanOrEqualTo(5f + ClothDctCompressor.MeasureSlackMillimeters));
            Assert.That(result.WithinTolerance, Is.True);
            Assert.That(result.RawByteCount, Is.EqualTo((long)Size * Size * FrameCount * ClothDctCompression.RawBytesPerTexel));
            Assert.That(result.Ratio, Is.GreaterThan(1d));
            Assert.That(result.ZeroRatio, Is.GreaterThan(0d).And.LessThanOrEqualTo(1d));
        }

        [Test]
        public void RunningAgainWithoutAToleranceKeepsTheSavedClipAndItsTolerance()
        {
            CreateSource(withTexture: true);
            var first = ClothDctCommandLine.Run(new ClothDctCommandLine(SourcePath, OutPath, 3f)).Clip;

            var second = ClothDctCommandLine.Run(new ClothDctCommandLine(SourcePath, OutPath, null)).Clip;

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.ToleranceMillimeters, Is.EqualTo(3f));
        }

        [Test]
        public void ALargerToleranceSavesASmallerClip()
        {
            CreateSource(withTexture: true);

            var fine = ClothDctCommandLine.Run(new ClothDctCommandLine(SourcePath, TempFolder + "/Fine.asset", 1f));
            var coarse = ClothDctCommandLine.Run(new ClothDctCommandLine(SourcePath, TempFolder + "/Coarse.asset", 10f));

            Assert.That(coarse.CompressedByteCount, Is.LessThan(fine.CompressedByteCount));
            Assert.That(fine.MaxErrorMillimeters, Is.LessThanOrEqualTo(1f + ClothDctCompressor.MeasureSlackMillimeters));
            Assert.That(coarse.MaxErrorMillimeters, Is.LessThanOrEqualTo(10f + ClothDctCompressor.MeasureSlackMillimeters));
        }

        [Test]
        public void TheMenuSavesNextToTheSourceWithTheDefaultTolerance()
        {
            var source = CreateSource(withTexture: true);
            var expectedPath = TempFolder + "/Flag_Dct.asset";
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Cloth\] compressed .* into '" + Regex.Escape(expectedPath) + "'"));

            var result = ClothDctMenu.Compress(source);

            Assert.That(ClothDctCompressor.DefaultOutPath(source), Is.EqualTo(expectedPath));
            Assert.That(AssetDatabase.GetAssetPath(result.Clip), Is.EqualTo(expectedPath));
            Assert.That(result.ToleranceMillimeters, Is.EqualTo(ClothBakeSpec.DefaultToleranceMillimeters));
            Assert.That(result.MaxErrorMillimeters, Is.LessThanOrEqualTo(ClothBakeSpec.DefaultToleranceMillimeters + ClothDctCompressor.MeasureSlackMillimeters));
        }

        [Test]
        public void AClipWithoutAPositionTextureIsAnError()
        {
            CreateSource(withTexture: false);

            Assert.Throws<InvalidOperationException>(() => ClothDctCommandLine.Run(new ClothDctCommandLine(SourcePath, OutPath, 5f)));
            Assert.That(AssetDatabase.LoadAssetAtPath<ClothDctClip>(OutPath), Is.Null);
        }

        [Test]
        public void ASourcePathWithoutAClipIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothDctCommandLine.Run(new ClothDctCommandLine(TempFolder + "/Missing.asset", OutPath, 5f)));
        }

        [Test]
        public void ThePositionsAreReadFromTheStackedTextureFrameByFrame()
        {
            var source = CreateSource(withTexture: true);
            var cloth = ClothDctTestFrames.SineCloth(Size, FrameCount);

            var frames = ClothBakedPositionReader.Read(source);

            Assert.That(frames.Length, Is.EqualTo(FrameCount));
            for (var f = 0; f < FrameCount; f++)
            {
                for (var i = 0; i < frames[f].Length; i++)
                {
                    // half で保存した分だけずれてよい。
                    Assert.That(frames[f][i], Is.EqualTo(cloth.Frames[f][i]).Within(1e-3f), $"frame {f} value {i}");
                }
            }
        }

        private static ClothBakedClip CreateSource(bool withTexture)
        {
            AssetDatabase.CreateFolder("Assets", TempFolderName);
            var cloth = ClothDctTestFrames.SineCloth(Size, FrameCount);
            var mesh = new Mesh { name = "FlagMesh", vertices = new Vector3[Size * Size] };
            AssetDatabase.CreateAsset(mesh, MeshPath);

            var clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            clip.Set(30f, FrameCount, cloth.BoundsMin, cloth.BoundsMax, new ClothLinearTexelLayout().Place(mesh), mesh);
            AssetDatabase.CreateAsset(clip, SourcePath);

            if (withTexture)
            {
                var texture = new Texture2D(Size, Size * FrameCount, ClothBakedClip.PositionFormat, TextureCreationFlags.None)
                {
                    name = "FlagPositions",
                };
                var pixels = new Color[Size * Size * FrameCount];
                for (var f = 0; f < FrameCount; f++)
                {
                    for (var i = 0; i < Size * Size; i++)
                    {
                        var frame = cloth.Frames[f];
                        pixels[f * Size * Size + i] = new Color(frame[i * 3], frame[i * 3 + 1], frame[i * 3 + 2], 1f);
                    }
                }

                texture.SetPixels(pixels);
                texture.Apply(false, false);
                AssetDatabase.AddObjectToAsset(texture, clip);
            }

            AssetDatabase.SaveAssets();
            return clip;
        }
    }
}
