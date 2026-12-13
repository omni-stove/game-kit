using System;
using GameKit.Meshes.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Meshes.Tests
{
    public sealed class MeshLodCommandLineTests
    {
        [Test]
        public void ParseReadsEveryOption()
        {
            var command = MeshLodCommandLine.Parse(new[]
            {
                "Unity", "-batchmode",
                "-meshLodTarget", "Assets\\Models\\Rock.fbx",
                "-meshLodSpec", "Assets/Lod/rock.json",
                "-meshLodOut", "Assets/Lod/Rock_LODs.asset",
            });

            Assert.AreEqual("Assets/Models/Rock.fbx", command.TargetPath);
            Assert.AreEqual("Assets/Lod/rock.json", command.SpecPath);
            Assert.AreEqual("Assets/Lod/Rock_LODs.asset", command.OutPath);
        }

        [Test]
        public void ParseLeavesTheOptionalOptionsEmpty()
        {
            var command = MeshLodCommandLine.Parse(new[] { "-meshLodTarget", "Assets/Rock.asset" });

            Assert.IsNull(command.SpecPath);
            Assert.IsNull(command.OutPath);
        }

        [Test]
        public void ParseNeedsATarget()
        {
            var e = Assert.Throws<ArgumentException>(() => MeshLodCommandLine.Parse(new[] { "-meshLodOut", "Assets/A.asset" }));

            StringAssert.Contains("-meshLodTarget is required", e.Message);
        }

        [TestCase("-meshLodTarget")]
        [TestCase("-meshLodTarget", "-meshLodOut", "Assets/A.asset")]
        public void ParseNeedsAValueAfterAnOption(params string[] args)
        {
            var e = Assert.Throws<ArgumentException>(() => MeshLodCommandLine.Parse(args));

            StringAssert.Contains("-meshLodTarget needs a value after it", e.Message);
        }

        [Test]
        public void ParseRejectsARepeatedOption()
        {
            var e = Assert.Throws<ArgumentException>(() => MeshLodCommandLine.Parse(new[] { "-meshLodTarget", "Assets/A.asset", "-meshLodTarget", "Assets/B.asset" }));

            StringAssert.Contains("-meshLodTarget is given more than once", e.Message);
        }

        [TestCase("Rock_LODs.asset")]
        [TestCase("Assets/Rock_LODs.prefab")]
        [TestCase("Packages/com.example/Rock_LODs.asset")]
        public void ParseRejectsAnOutPathOutsideAssets(string outPath)
        {
            Assert.Throws<ArgumentException>(() => MeshLodCommandLine.Parse(new[] { "-meshLodTarget", "Assets/Rock.asset", "-meshLodOut", outPath }));
        }

        [Test]
        public void ReadSpecWithoutAPathIsTheDefault()
        {
            var spec = MeshLodAssets.ReadSpec(null);

            Assert.AreEqual(new MeshLodSpec().Levels.Count, spec.Levels.Count);
        }

        [TestCase("Assets/missing.json")]
        [TestCase("Assets/missing.asset")]
        [TestCase("Assets/spec.txt")]
        public void ReadSpecRejectsWhatItCannotRead(string path)
        {
            Assert.Throws<ArgumentException>(() => MeshLodAssets.ReadSpec(path));
        }

        [Test]
        public void FindMeshRejectsAPathWithNoMesh()
        {
            var e = Assert.Throws<ArgumentException>(() => MeshLodCommandLine.FindMesh("Assets/there-is-nothing-here.asset"));

            StringAssert.Contains("has no mesh to make LODs of", e.Message);
        }

        [Test]
        public void TheMenuPicksMeshesFromGameObjectsOnce()
        {
            var mesh = MeshTestShapes.Sphere(8, 4);
            var first = new GameObject("first");
            var second = new GameObject("second");
            try
            {
                first.AddComponent<MeshFilter>().sharedMesh = mesh;
                second.AddComponent<MeshFilter>().sharedMesh = mesh;
                second.transform.SetParent(first.transform);

                var meshes = MeshLodMenu.SelectedMeshes(new UnityEngine.Object[] { first, second, mesh, null });

                Assert.AreEqual(1, meshes.Count);
                Assert.AreSame(mesh, meshes[0]);
            }
            finally
            {
                // second は first の子なので、first と一緒に消える
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheMenuUsesASelectedSetting()
        {
            var setting = ScriptableObject.CreateInstance<MeshLodSetting>();
            try
            {
                setting.Spec.SetLevels(new[] { new MeshLodLevel(0.7f, 0.002f) });

                var spec = MeshLodMenu.SelectedSpec(new UnityEngine.Object[] { setting });

                Assert.AreEqual(1, spec.Levels.Count);
                Assert.AreEqual(0.7f, spec.Levels[0].Ratio);
                Assert.AreNotSame(setting.Spec, spec);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }

        [Test]
        public void ADefaultOutPathForAMeshOutsideAssetsIsUnderAssets()
        {
            var mesh = MeshTestShapes.Sphere(8, 4);
            try
            {
                Assert.AreEqual("Assets/TestSphere_LODs.asset", MeshLodAssets.DefaultOutPath(mesh));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}
