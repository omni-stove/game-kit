using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityMesh = UnityEngine.Mesh;
using UnityObject = UnityEngine.Object;

namespace GameKit.Meshes.Editor
{
    // LOD を作ってアセットに書き、各段の三角形の数と誤差を [Mesh] の行で出す。メニューとコマンドラインの両方が使う。
    public static class MeshLodAssets
    {
        public const string AssetExtension = ".asset";
        public const string JsonExtension = ".json";
        public const string OutSuffix = "_LODs";

        // meshopt が使えなければ何も書かずに、元のメッシュだけの結果を返す (入れ方の行は MeshLodBuilder が出す)。
        public static MeshLodResult BuildAndSave(UnityMesh source, MeshLodSpec spec, string outPath)
        {
            if (!source)
            {
                throw new ArgumentNullException(nameof(source));
            }

            ValidateOutPath(outPath);
            var result = MeshLodBuilder.Build(source, spec);
            if (!result.Simplified)
            {
                return result;
            }

            var sourceTriangles = result.Levels[0].TriangleCount;
            foreach (var lod in result.Levels)
            {
                Debug.Log(MeshLog.Level(source.name, lod, sourceTriangles), source);
            }

            var saved = Save(result, outPath);
            Debug.Log(MeshLog.Saved(source.name, saved.Levels.Count, outPath), saved.Levels[0].Mesh);
            return saved;
        }

        // 1 つのアセットに LOD0 を主に、残りの段を子として入れ、書いた Mesh を指す結果を返す。
        // 既にあれば主の Mesh に写して GUID を残し、シーンやプレハブからの参照が切れないようにする。
        public static MeshLodResult Save(MeshLodResult result, string outPath)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (!result.Simplified)
            {
                throw new ArgumentException($"meshopt did not make these LODs ({result.Failure}); nothing to save", nameof(result));
            }

            ValidateOutPath(outPath);
            var folder = Path.GetDirectoryName(outPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder))
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
            }

            var main = AssetDatabase.LoadMainAssetAtPath(outPath);
            if (main != null && !(main is UnityMesh))
            {
                throw new ArgumentException($"'{outPath}' is a {main.GetType().Name}, not a mesh; choose another path", nameof(outPath));
            }

            var first = result.Levels[0].Mesh;
            UnityMesh saved;
            var oldChildren = new List<UnityMesh>();
            if (main is UnityMesh existing)
            {
                foreach (var child in AssetDatabase.LoadAllAssetRepresentationsAtPath(outPath))
                {
                    if (child is UnityMesh childMesh)
                    {
                        oldChildren.Add(childMesh);
                    }
                }

                EditorUtility.CopySerialized(first, existing);
                existing.name = first.name;
                UnityObject.DestroyImmediate(first);
                saved = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(first, outPath);
                saved = first;
            }

            var levels = new List<MeshLod> { new MeshLod(0, saved, result.Levels[0].TriangleCount, result.Levels[0].Error, result.Levels[0].TargetRatio) };
            for (var i = 1; i < result.Levels.Count; i++)
            {
                var level = result.Levels[i];
                // 読み込み順は段の順と一致しないので、名前 (_LOD{i}) で子を引き当てる。
                var matched = oldChildren.FindIndex(child => child.name == level.Mesh.name);
                if (matched >= 0)
                {
                    // 既にある子へ写して localFileID を残し、置いた LOD からの参照を切らない。
                    var target = oldChildren[matched];
                    oldChildren.RemoveAt(matched);
                    EditorUtility.CopySerialized(level.Mesh, target);
                    target.name = level.Mesh.name;
                    UnityObject.DestroyImmediate(level.Mesh);
                    EditorUtility.SetDirty(target);
                    levels.Add(new MeshLod(level.Level, target, level.TriangleCount, level.Error, level.TargetRatio));
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(level.Mesh, outPath);
                    levels.Add(level);
                }
            }

            foreach (var stale in oldChildren)
            {
                AssetDatabase.RemoveObjectFromAsset(stale);
                UnityObject.DestroyImmediate(stale, true);
            }

            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(outPath);
            return new MeshLodResult(levels, null);
        }

        // 主を LOD0 に、子を名前の _LOD{n} の番号順に並べて返す。
        public static IReadOnlyList<UnityMesh> Load(string path)
        {
            var meshes = new List<UnityMesh>();
            if (AssetDatabase.LoadMainAssetAtPath(path) is UnityMesh main)
            {
                meshes.Add(main);
            }

            var children = new List<UnityMesh>();
            foreach (var child in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (child is UnityMesh mesh)
                {
                    children.Add(mesh);
                }
            }

            children.Sort((a, b) => LodNumber(a.name).CompareTo(LodNumber(b.name)));
            meshes.AddRange(children);
            return meshes;
        }

        private static int LodNumber(string meshName)
        {
            const string marker = "_LOD";
            var at = meshName == null ? -1 : meshName.LastIndexOf(marker, StringComparison.Ordinal);
            return at >= 0 && int.TryParse(meshName.Substring(at + marker.Length), out var number) ? number : int.MaxValue;
        }

        public static string DefaultOutPath(UnityMesh source)
        {
            if (!source)
            {
                throw new ArgumentNullException(nameof(source));
            }

            // 作り直すたびに同じ場所へ書き、置いた LOD からの参照を保つ。モデルの中のメッシュは、同じフォルダーの別のモデルと名前がぶつからないようモデルの名前を前に付ける。
            var sourcePath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.StartsWith("Assets/", StringComparison.Ordinal))
            {
                return $"Assets/{SafeFileName(source.name)}{OutSuffix}{AssetExtension}";
            }

            var folder = Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            var name = AssetDatabase.IsMainAsset(source)
                ? SafeFileName(source.name)
                : SafeFileName(Path.GetFileNameWithoutExtension(sourcePath)) + "_" + SafeFileName(source.name);
            return $"{folder}/{name}{OutSuffix}{AssetExtension}";
        }

        // null なら既定の作り方。.json は MeshLodSpec の JSON、.asset は MeshLodSetting として読む。
        public static MeshLodSpec ReadSpec(string specPath)
        {
            if (specPath == null)
            {
                return new MeshLodSpec();
            }

            if (specPath.EndsWith(JsonExtension, StringComparison.OrdinalIgnoreCase))
            {
                if (!File.Exists(specPath))
                {
                    throw new ArgumentException($"there is no mesh LOD spec at '{specPath}'", nameof(specPath));
                }

                return MeshLodSpec.FromJson(File.ReadAllText(specPath), specPath);
            }

            if (specPath.EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase))
            {
                var setting = AssetDatabase.LoadAssetAtPath<MeshLodSetting>(specPath);
                if (setting == null)
                {
                    throw new ArgumentException($"there is no {nameof(MeshLodSetting)} at '{specPath}'", nameof(specPath));
                }

                var spec = setting.Spec.Clone();
                spec.Validate();
                return spec;
            }

            throw new ArgumentException($"the mesh LOD spec '{specPath}' must be a {JsonExtension} file or a {nameof(MeshLodSetting)} {AssetExtension}", nameof(specPath));
        }

        public static void ValidateOutPath(string outPath)
        {
            if (string.IsNullOrWhiteSpace(outPath))
            {
                throw new ArgumentException("the LOD output path is empty", nameof(outPath));
            }

            if (!outPath.StartsWith("Assets/", StringComparison.Ordinal) || !outPath.EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"the LOD output path must be an {AssetExtension} under Assets/: '{outPath}'", nameof(outPath));
            }
        }

        private static string SafeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = (string.IsNullOrEmpty(name) ? "Mesh" : name).ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0)
                {
                    chars[i] = '_';
                }
            }

            return new string(chars);
        }
    }
}
