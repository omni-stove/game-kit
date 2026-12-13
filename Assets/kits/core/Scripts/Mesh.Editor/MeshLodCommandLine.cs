using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityMesh = UnityEngine.Mesh;

namespace GameKit.Meshes.Editor
{
    public sealed class MeshLodCommandLine
    {
        public const string TargetArgument = "-meshLodTarget";
        public const string SpecArgument = "-meshLodSpec";
        public const string OutArgument = "-meshLodOut";

        public MeshLodCommandLine(string targetPath, string specPath, string outPath)
        {
            TargetPath = targetPath;
            SpecPath = specPath;
            OutPath = outPath;
        }

        // メッシュを 1 つだけ持つアセット (.asset・.fbx・.prefab など) の path。
        public string TargetPath { get; }

        // MeshLodSpec の .json か MeshLodSetting の .asset。無ければ既定の作り方。
        public string SpecPath { get; }

        // 無ければ MeshLodAssets.DefaultOutPath。
        public string OutPath { get; }

        // -executeMethod GameKit.Meshes.Editor.MeshLodCommandLine.Run で呼べるよう、引数の無い public static にする。
        // meshopt が使えず何も書けなかったときは、バッチが成功したように見えないよう投げる。
        public static void Run()
        {
            var command = Parse(Environment.GetCommandLineArgs());
            var source = FindMesh(command.TargetPath);
            var result = MeshLodAssets.BuildAndSave(
                source,
                MeshLodAssets.ReadSpec(command.SpecPath),
                command.OutPath ?? MeshLodAssets.DefaultOutPath(source));
            if (!result.Simplified)
            {
                throw new InvalidOperationException(MeshLog.LibraryMissing(source.name, result.Failure));
            }
        }

        public static MeshLodCommandLine Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var outPath = ReadPath(args, OutArgument, false);
            if (outPath != null)
            {
                MeshLodAssets.ValidateOutPath(outPath);
            }

            return new MeshLodCommandLine(ReadPath(args, TargetArgument, true), ReadPath(args, SpecArgument, false), outPath);
        }

        public static UnityMesh FindMesh(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("the mesh LOD target path is empty", nameof(targetPath));
            }

            var meshes = new List<UnityMesh>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(targetPath))
            {
                switch (asset)
                {
                    case UnityMesh mesh when !meshes.Contains(mesh):
                        meshes.Add(mesh);
                        break;
                    case GameObject gameObject:
                        foreach (var found in MeshLodMenu.SelectedMeshes(new[] { gameObject }))
                        {
                            if (!meshes.Contains(found))
                            {
                                meshes.Add(found);
                            }
                        }

                        break;
                }
            }

            if (meshes.Count == 1)
            {
                return meshes[0];
            }

            if (meshes.Count == 0)
            {
                throw new ArgumentException($"'{targetPath}' has no mesh to make LODs of", nameof(targetPath));
            }

            throw new ArgumentException(
                $"'{targetPath}' has {meshes.Count} meshes; pass an asset that holds one, or select them in the Editor and use {MeshLodMenu.MenuPath}",
                nameof(targetPath));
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
