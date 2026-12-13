using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameKit.Meshes;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;

namespace GameKit.Cloth.Editor
{
    public static class ClothBaker
    {
        public const string LogTag = ClothDeformer.LogTag;
        public const string BakedFileSuffix = "baked";
        public const string PositionsNameSuffix = "_positions";
        public const TextureFormat PositionTextureFormat = TextureFormat.RGBAHalf;
        public const int ChannelsPerTexel = 4;
        public const float FilledAlpha = 1f;

        public static IClothTexelLayout LayoutFor(ClothTexelLayoutKind kind)
        {
            switch (kind)
            {
                case ClothTexelLayoutKind.Linear:
                    return new ClothLinearTexelLayout();
                case ClothTexelLayoutKind.GeometryImage:
                    return new ClothGeometryImageLayout();
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "is not a texel layout");
            }
        }

        // Texture2DArray にしないのは、層の数の上限が GPU ごとに違い、焼いたフレーム数で読めない環境が出るため。
        public static int PixelIndex(int textureWidth, int textureHeight, int frame, int x, int y)
        {
            return (((frame * textureHeight) + y) * textureWidth) + x;
        }

        public static string DefaultPathFor(ClothDeformer deformer)
        {
            if (deformer == null)
            {
                throw new ArgumentNullException(nameof(deformer));
            }

            var mesh = deformer.GetComponent<SkinnedMeshRenderer>().sharedMesh;
            return ClothAssetPaths.DefaultFolderFor(mesh) + "/" + ClothAssetPaths.FileNameFor(mesh != null ? mesh.name : null, BakedFileSuffix);
        }

        public static ClothBakeResult Bake(ClothDeformer deformer, ClothBakeSpec spec, Action<int, Mesh> frameBaked = null)
        {
            if (deformer == null)
            {
                throw new ArgumentNullException(nameof(deformer));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            // Play 中は LateUpdate が同じ布を進めるので、焼く間の時刻が固定の deltaTime からずれる。
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before baking the cloth");
            }

            spec.Validate();
            var layout = LayoutFor(spec.TexelLayout);
            var source = deformer.GetComponent<SkinnedMeshRenderer>().sharedMesh;
            if (source == null)
            {
                throw new InvalidOperationException($"'{deformer.name}' has no mesh on its skinned mesh renderer to bake");
            }

            var placement = layout.Place(source);
            if (placement.VertexCount != source.vertexCount)
            {
                throw new InvalidOperationException(
                    $"the {layout.Kind} texel layout placed {placement.VertexCount} vertices, but mesh '{source.name}' has {source.vertexCount}");
            }

            var frameCount = spec.FrameCount;
            if ((long)placement.Height * frameCount > ClothLinearTexelLayout.MaxTextureSize)
            {
                throw new ArgumentException(
                    $"{frameCount} frames of {placement.Width}x{placement.Height} need a texture taller than {ClothLinearTexelLayout.MaxTextureSize}; shorten the duration or lower the frame rate",
                    nameof(spec));
            }

            var frames = Simulate(deformer, spec.FrameRate, spec.WarmUpFrameCount, frameCount, source.vertexCount, frameBaked);
            var result = Encode(frames, spec.FrameRate, placement, source);
            if (!spec.MakesLods)
            {
                return result;
            }

            try
            {
                result.Clip.SetLods(BuildLods(source, spec.Lod));
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        // 頂点は元のメッシュのまま index だけを減らした段を作る。meshopt が使えなければ入れ方を [Cloth] の行で出し、空を返して LOD なしで焼かせる。
        public static IReadOnlyList<ClothBakedLod> BuildLods(Mesh source, MeshLodSpec spec)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (spec.IsEmpty)
            {
                return Array.Empty<ClothBakedLod>();
            }

            ClothBakeSpec.ValidateLod(spec);
            var built = MeshLodBuilder.Build(source, spec);
            if (!built.Simplified)
            {
                Debug.LogWarning(NoLodLine(source.name, built.Failure), source);
                return Array.Empty<ClothBakedLod>();
            }

            try
            {
                return ToBakedLods(built, source);
            }
            finally
            {
                foreach (var level in built.Levels)
                {
                    if (level.Mesh != source)
                    {
                        UnityEngine.Object.DestroyImmediate(level.Mesh);
                    }
                }
            }
        }

        public static ClothBakedLod[] ToBakedLods(MeshLodResult result, Mesh source)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var lods = new ClothBakedLod[result.Levels.Count];
            for (var level = 0; level < lods.Length; level++)
            {
                var mesh = result.Levels[level].Mesh;
                if (mesh.vertexCount != source.vertexCount || mesh.subMeshCount != source.subMeshCount)
                {
                    throw new InvalidOperationException(
                        $"LOD{level} of '{source.name}' has {mesh.vertexCount} vertices in {mesh.subMeshCount} sub-meshes, "
                        + $"but the baked mesh has {source.vertexCount} in {source.subMeshCount}; the LOD must share the vertices of the baked mesh");
                }

                var indices = new int[mesh.subMeshCount][];
                for (var subMesh = 0; subMesh < indices.Length; subMesh++)
                {
                    indices[subMesh] = mesh.GetIndices(subMesh, true);
                }

                var lod = result.Levels[level];
                lods[level] = new ClothBakedLod(indices, lod.TriangleCount, lod.Error, lod.TargetRatio);
            }

            return lods;
        }

        public static string LodLine(string clipName, int level, ClothBakedLod lod, int sourceTriangles)
        {
            if (lod == null)
            {
                throw new ArgumentNullException(nameof(lod));
            }

            var percent = sourceTriangles == 0 ? 100f : 100f * lod.TriangleCount / sourceTriangles;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} '{1}' LOD{2}: {3} triangles ({4:0.#}% of {5}, target {6:0.#}%), error {7:0.#####}",
                LogTag,
                clipName,
                level,
                lod.TriangleCount,
                percent,
                sourceTriangles,
                lod.TargetRatio * 100f,
                lod.Error);
        }

        public static string NoLodLine(string meshName, string failure)
        {
            var reason = string.IsNullOrEmpty(failure) ? "meshopt is unavailable" : failure;
            var hint = reason.Contains(MeshoptLibrary.InstallHint) ? string.Empty : "; " + MeshoptLibrary.InstallHint;
            return $"{LogTag} '{meshName}' is baked without LODs because meshopt is unavailable: {reason}{hint}, then bake again to add the LODs";
        }

        public static ClothBakedClip Save(ClothBakeResult result, string outPath)
        {
            if (result == null || result.Clip == null || result.Positions == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            ClothAssetPaths.ValidateAssetPath(outPath);
            var clip = result.Clip;
            if (clip.SourceMesh == null || !EditorUtility.IsPersistent(clip.SourceMesh))
            {
                throw new ArgumentException("the baked clip points at a mesh that is not saved as an asset; save the mesh before baking", nameof(result));
            }

            var name = Path.GetFileNameWithoutExtension(outPath);
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(outPath);
            if (existing == null)
            {
                SceneBuilderSteps.EnsureFolder(Path.GetDirectoryName(outPath)?.Replace('\\', '/'));
                clip.name = name;
                result.Positions.name = name + PositionsNameSuffix;
                AssetDatabase.CreateAsset(clip, outPath);
                AssetDatabase.AddObjectToAsset(result.Positions, clip);
                AssetDatabase.SaveAssets();
                return clip;
            }

            if (!(existing is ClothBakedClip target))
            {
                throw new InvalidOperationException($"'{outPath}' already holds a {existing.GetType().Name}, not a {nameof(ClothBakedClip)}");
            }

            // 焼き直しても clip と位置テクスチャを指している参照が切れないよう、同じアセットの中身だけを入れ替える。
            var positions = FindPositions(target);
            if (positions == null)
            {
                Undo.RecordObject(target, "Bake Cloth");
            }
            else
            {
                Undo.RecordObjects(new UnityEngine.Object[] { target, positions }, "Bake Cloth");
            }

            EditorUtility.CopySerialized(clip, target);
            target.name = name;
            if (positions == null)
            {
                result.Positions.name = name + PositionsNameSuffix;
                AssetDatabase.AddObjectToAsset(result.Positions, target);
            }
            else
            {
                CopyPixels(result.Positions, positions);
                positions.name = name + PositionsNameSuffix;
                EditorUtility.SetDirty(positions);
                // CopySerialized は保存していない方の位置テクスチャを指したまま写すので、中身を入れ替えた保存先のテクスチャへ指し直す。
                PointAt(target, positions);
            }

            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            return target;
        }

        public static Texture2D FindPositions(ClothBakedClip clip)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            var path = AssetDatabase.GetAssetPath(clip);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            foreach (var asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is Texture2D texture)
                {
                    return texture;
                }
            }

            return null;
        }

        public static ClothBakedClip BakeAndSave(ClothDeformer deformer, ClothBakeSpec spec, string outPath, Action<int, Mesh> frameBaked = null)
        {
            ClothAssetPaths.ValidateAssetPath(outPath);
            using var result = Bake(deformer, spec, frameBaked);
            var saved = Save(result, outPath);
            Debug.Log(
                $"{LogTag} baked {saved.FrameCount} frames of {saved.VertexCount} vertices from '{deformer.name}' to '{AssetDatabase.GetAssetPath(saved)}'",
                saved);
            var lods = saved.Lods;
            for (var level = 0; level < lods.Count; level++)
            {
                Debug.Log(LodLine(saved.name, level, lods[level], lods[0].TriangleCount), saved);
            }

            return saved;
        }

        private static Vector3[][] Simulate(
            ClothDeformer deformer, float frameRate, int warmUpFrames, int frameCount, int vertexCount, Action<int, Mesh> frameBaked)
        {
            var wasSimulating = deformer.IsSimulating;
            var solverKind = deformer.SolverKind;
            var motion = ClothBakeMotion.Find(deformer);
            var frames = new Vector3[frameCount][];
            var deltaTime = 1f / frameRate;
            var vertices = new List<Vector3>(vertexCount);
            try
            {
                deformer.Deactivate();
                // GPU で解くと布の頂点は頂点バッファにだけ書かれ、DeformedMesh から読めないので CPU で解く。
                deformer.SolverKind = ClothSolverKind.Cpu;
                motion?.Begin();
                if (!deformer.Activate())
                {
                    throw new InvalidOperationException($"'{deformer.name}' could not start the cloth to bake; see the {LogTag} warning above");
                }

                var stepCount = warmUpFrames + frameCount;
                for (var tick = 0; tick < stepCount; tick++)
                {
                    // 最初の刻みは時刻 0 の姿勢なので、進めずに骨に付いた位置へ置くだけにする。
                    var step = tick == 0 ? 0f : deltaTime;
                    if (tick > 0)
                    {
                        motion?.MoveTo((float)(tick / (double)frameRate), step);
                    }

                    deformer.Advance(step);
                    var frame = tick - warmUpFrames;
                    if (!deformer.IsSimulating)
                    {
                        throw new InvalidOperationException(
                            frame < 0
                                ? $"'{deformer.name}' stopped the cloth while warming up at step {tick}; see the {LogTag} warning above"
                                : $"'{deformer.name}' stopped the cloth at frame {frame}; see the {LogTag} warning above");
                    }

                    if (frame < 0)
                    {
                        continue;
                    }

                    var mesh = deformer.DeformedMesh;
                    mesh.GetVertices(vertices);
                    if (vertices.Count != vertexCount)
                    {
                        throw new InvalidOperationException($"'{deformer.name}' wrote {vertices.Count} vertices at frame {frame}, but its mesh has {vertexCount}");
                    }

                    frames[frame] = vertices.ToArray();
                    frameBaked?.Invoke(frame, mesh);
                }
            }
            finally
            {
                deformer.Deactivate();
                motion?.Restore();
                deformer.SolverKind = solverKind;
                if (wasSimulating)
                {
                    deformer.Activate();
                }
            }

            return frames;
        }

        private static ClothBakeResult Encode(Vector3[][] frames, float frameRate, ClothTexelPlacement placement, Mesh source)
        {
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (var frame = 0; frame < frames.Length; frame++)
            {
                var positions = frames[frame];
                for (var v = 0; v < positions.Length; v++)
                {
                    var p = positions[v];
                    if (!IsFinite(p))
                    {
                        throw new InvalidOperationException($"the cloth moved vertex {v} to {p} at frame {frame}; check the cloth setting");
                    }

                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }

            var clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            Texture2D texture = null;
            try
            {
                clip.name = source.name;
                clip.Set(frameRate, frames.Length, min, max, placement, source);

                var width = placement.Width;
                var height = placement.Height;
                var pixels = new NativeArray<ushort>(width * height * frames.Length * ChannelsPerTexel, Allocator.Temp, NativeArrayOptions.ClearMemory);
                try
                {
                    var alpha = Mathf.FloatToHalf(FilledAlpha);
                    for (var frame = 0; frame < frames.Length; frame++)
                    {
                        var positions = frames[frame];
                        for (var v = 0; v < positions.Length; v++)
                        {
                            var texel = placement.Texels[v];
                            var normalized = clip.Normalize(positions[v]);
                            var at = PixelIndex(width, height, frame, texel.x, texel.y) * ChannelsPerTexel;
                            pixels[at] = Mathf.FloatToHalf(normalized.x);
                            pixels[at + 1] = Mathf.FloatToHalf(normalized.y);
                            pixels[at + 2] = Mathf.FloatToHalf(normalized.z);
                            pixels[at + 3] = alpha;
                        }

                        Fill(pixels, placement, frame);
                    }

                    texture = new Texture2D(width, height * frames.Length, PositionTextureFormat, false, true)
                    {
                        name = source.name + PositionsNameSuffix,
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                    };
                    texture.SetPixelData(pixels, 0);
                    texture.Apply(false, false);
                }
                finally
                {
                    pixels.Dispose();
                }

                // 再生や圧縮が保存先を探さずに位置を読めるよう、clip から位置テクスチャを指しておく。
                clip.Set(frameRate, frames.Length, min, max, placement, source, texture);
                return new ClothBakeResult(clip, texture);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(clip);
                if (texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }

                throw;
            }
        }

        // 頂点の無いテクセルを 0 のまま残すと、圧縮したときに頂点の値との段差が高い周波数になって誤差が隣の頂点へ漏れる。
        private static void Fill(NativeArray<ushort> pixels, ClothTexelPlacement placement, int frame)
        {
            var fills = placement.Fills;
            for (var i = 0; i < fills.Count; i++)
            {
                var fill = fills[i];
                var to = PixelIndex(placement.Width, placement.Height, frame, fill.Target.x, fill.Target.y) * ChannelsPerTexel;
                var from = PixelIndex(placement.Width, placement.Height, frame, fill.Source.x, fill.Source.y) * ChannelsPerTexel;
                for (var c = 0; c < ChannelsPerTexel; c++)
                {
                    pixels[to + c] = pixels[from + c];
                }
            }
        }

        private static void PointAt(ClothBakedClip clip, Texture2D positions)
        {
            var texels = new int2[clip.Texels.Count];
            for (var i = 0; i < texels.Length; i++)
            {
                texels[i] = clip.Texels[i];
            }

            clip.Set(
                clip.FrameRate,
                clip.FrameCount,
                clip.VertexCount,
                clip.TextureWidth,
                clip.TextureHeight,
                clip.BoundsMin,
                clip.BoundsMax,
                texels,
                clip.SourceMesh,
                positions);
        }

        private static void CopyPixels(Texture2D from, Texture2D to)
        {
            to.Reinitialize(from.width, from.height, from.format, false);
            to.filterMode = from.filterMode;
            to.wrapMode = from.wrapMode;
            to.SetPixelData(from.GetPixelData<ushort>(0), 0);
            to.Apply(false, false);
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }
    }
}
