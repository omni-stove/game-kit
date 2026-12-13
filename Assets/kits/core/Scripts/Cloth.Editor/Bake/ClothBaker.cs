using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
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
                    throw new NotSupportedException($"the {kind} texel layout cannot be baked yet; use {ClothTexelLayoutKind.Linear}");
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

            var frames = Simulate(deformer, spec.FrameRate, frameCount, source.vertexCount, frameBaked);
            return Encode(frames, spec.FrameRate, placement, source);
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
            return saved;
        }

        private static Vector3[][] Simulate(ClothDeformer deformer, float frameRate, int frameCount, int vertexCount, Action<int, Mesh> frameBaked)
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

                for (var frame = 0; frame < frameCount; frame++)
                {
                    // 最初のフレームは時刻 0 の姿勢を焼くので、進めずに骨に付いた位置へ置くだけにする。
                    var step = frame == 0 ? 0f : deltaTime;
                    if (frame > 0)
                    {
                        motion?.MoveTo((float)(frame / (double)frameRate), step);
                    }

                    deformer.Advance(step);
                    if (!deformer.IsSimulating)
                    {
                        throw new InvalidOperationException($"'{deformer.name}' stopped the cloth at frame {frame}; see the {LogTag} warning above");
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
