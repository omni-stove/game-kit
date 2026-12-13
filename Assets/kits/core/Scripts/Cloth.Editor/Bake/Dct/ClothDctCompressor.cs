using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;

namespace GameKit.Cloth.Editor
{
    public static class ClothDctCompressor
    {
        public const string LogTag = ClothPresetLibrary.LogTag;
        public const string OutSuffix = "Dct";

        // float で復元した値を m から mm へ直すときの丸めで、許容誤差ちょうどの所が超えたと出ないための幅。
        public const float MeasureSlackMillimeters = 1e-3f;

        // 保存はしない。どこへ置くかは呼ぶ側が決め、テストやほかのツールからも同じ中身を作れるようにする。
        public static ClothDctCompression Compress(ClothBakedClip source, IReadOnlyList<float[]> frames, ClothBakeSpec spec)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (frames == null)
            {
                throw new ArgumentNullException(nameof(frames));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            spec.Validate();
            source.Validate();
            if (frames.Count != source.FrameCount)
            {
                throw new ArgumentException($"holds {frames.Count} frames, but clip '{source.name}' has {source.FrameCount}", nameof(frames));
            }

            var size = source.BoundsMax - source.BoundsMin;
            var tolerances = ClothDctCodec.ChannelTolerances(spec.ToleranceMillimeters, size.x, size.y, size.z);
            var encoded = ClothDctCodec.Encode(source.TextureWidth, source.TextureHeight, frames, tolerances);

            var clip = ScriptableObject.CreateInstance<ClothDctClip>();
            try
            {
                clip.name = Path.GetFileNameWithoutExtension(ClothAssetPaths.FileNameFor(source.name, OutSuffix));
                clip.Set(source, encoded, spec.ToleranceMillimeters);
                var rawBytes = (long)source.TextureWidth * source.TextureHeight * source.FrameCount * ClothDctCompression.RawBytesPerTexel;
                return new ClothDctCompression(clip, rawBytes, encoded.ZeroRatio, MeasureMaxErrorMillimeters(source, frames, clip));
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(clip);
                throw;
            }
        }

        // 符号化側の見積もりには頼らず、実際に展開した値を頂点のテクセルごとに元の位置と比べ、ずれの長さの最大を mm で返す。
        public static float MeasureMaxErrorMillimeters(ClothBakedClip source, IReadOnlyList<float[]> frames, ClothDctClip compressed)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (frames == null)
            {
                throw new ArgumentNullException(nameof(frames));
            }

            if (compressed == null)
            {
                throw new ArgumentNullException(nameof(compressed));
            }

            var decoder = compressed.CreateDecoder();
            if (frames.Count != decoder.FrameCount)
            {
                throw new ArgumentException($"holds {frames.Count} frames, but the compressed clip has {decoder.FrameCount}", nameof(frames));
            }

            var size = source.BoundsMax - source.BoundsMin;
            var grid = decoder.Grid;
            var max = 0d;
            for (var f = 0; f < frames.Count; f++)
            {
                decoder.Seek(f);
                var frame = frames[f];
                foreach (var texel in source.Texels)
                {
                    var sum = 0d;
                    for (var c = 0; c < ClothDctCodec.ChannelCount; c++)
                    {
                        var diff = ((double)decoder.ValueAt(texel.x, texel.y, c) - frame[grid.TexelIndex(texel.x, texel.y, c)]) * size[c];
                        sum += diff * diff;
                    }

                    max = Math.Max(max, Math.Sqrt(sum));
                }
            }

            return (float)(max * 1000d);
        }

        public static ClothDctCompression CompressAsset(ClothBakedClip source, string outPath, float? toleranceMillimeters)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            ClothAssetPaths.ValidateAssetPath(outPath);
            var spec = new ClothBakeSpec { ToleranceMillimeters = toleranceMillimeters ?? ToleranceFor(outPath) };
            var compression = Compress(source, ClothBakedPositionReader.Read(source), spec);
            var saved = Save(compression.Clip, outPath);
            var result = new ClothDctCompression(saved, compression.RawByteCount, compression.ZeroRatio, compression.MaxErrorMillimeters);
            var message = result.Describe(AssetDatabase.GetAssetPath(source), AssetDatabase.GetAssetPath(saved));
            if (result.WithinTolerance)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogWarning(message);
            }

            return result;
        }

        // 同じ path に ClothDctClip があれば中身だけを入れ替え、そのアセットを指している参照を切らない。
        public static ClothDctClip Save(ClothDctClip clip, string outPath)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            ClothAssetPaths.ValidateAssetPath(outPath);
            try
            {
                CheckPersistent(clip.SourceMesh);
                var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(outPath);
                if (existing == null)
                {
                    SceneBuilderSteps.EnsureFolder(Path.GetDirectoryName(outPath)?.Replace('\\', '/'));
                    clip.name = Path.GetFileNameWithoutExtension(outPath);
                    AssetDatabase.CreateAsset(clip, outPath);
                    AssetDatabase.SaveAssets();
                    return clip;
                }

                if (!(existing is ClothDctClip target))
                {
                    throw new InvalidOperationException($"'{outPath}' already holds a {existing.GetType().Name}, not a {nameof(ClothDctClip)}");
                }

                Undo.RecordObject(target, "Compress Cloth Baked Clip");
                var shader = target.DecodeShader;
                target.CopyFrom(clip);
                // 保存先で差し替えておいた Compute Shader は、圧縮し直しても残す。
                if (shader != null)
                {
                    target.DecodeShader = shader;
                }

                target.name = Path.GetFileNameWithoutExtension(outPath);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssets();
                UnityEngine.Object.DestroyImmediate(clip);
                return target;
            }
            catch
            {
                if (clip != null && !EditorUtility.IsPersistent(clip))
                {
                    UnityEngine.Object.DestroyImmediate(clip);
                }

                throw;
            }
        }

        public static string DefaultOutPath(ClothBakedClip source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return ClothAssetPaths.DefaultFolderFor(source) + "/" + ClothAssetPaths.FileNameFor(source.name, OutSuffix);
        }

        // 圧縮し直すときは前に選んだ許容誤差を引き継ぎ、初めてのときは ClothBakeSpec の既定値を使う。
        public static float ToleranceFor(string outPath)
        {
            var existing = string.IsNullOrEmpty(outPath) ? null : AssetDatabase.LoadAssetAtPath<ClothDctClip>(outPath);
            return existing != null ? existing.ToleranceMillimeters : ClothBakeSpec.DefaultToleranceMillimeters;
        }

        // 保存した clip はメッシュを GUID で指すので、アセットでないメッシュは保存すると参照が切れる。
        private static void CheckPersistent(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (!EditorUtility.IsPersistent(mesh))
            {
                throw new InvalidOperationException(
                    $"mesh '{mesh.name}' is not saved as an asset, so a saved cloth dct clip could not point at it");
            }
        }
    }
}
