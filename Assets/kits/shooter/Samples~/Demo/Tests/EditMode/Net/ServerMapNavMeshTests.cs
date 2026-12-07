using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Navigation;
using GameKit.Navigation.Editor;
using NUnit.Framework;
using Shooter.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using LadderComponent = Shooter.Runtime.Traversal.Ladder;

namespace Shooter.Net.Tests
{
    public sealed class ServerMapNavMeshTests
    {
        private const int PairCount = 500;
        private const int Seed = 584;
        private const float LengthRatio = 0.05f;
        private const float LengthSlack = 0.5f;

        private readonly List<LadderComponent> _ladders = new List<LadderComponent>();

        private Scene _scene;
        private bool _opened;

        public static IEnumerable<string> Maps => BuildSceneList.ServerScenes;

        [TearDown]
        public void TearDown()
        {
            foreach (var ladder in _ladders.Where(l => l != null))
            {
                ladder.Unregister();
            }

            _ladders.Clear();

            // 開いたマップの NavMesh が残ると、後のテストの NavMesh に混ざる。
            if (_opened)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                _opened = false;
            }
        }

        [TestCaseSource(nameof(Maps))]
        public void TheCommittedFileIsTheSceneNavMeshAndCoreFindsTheSamePathsAsUnity(string scenePath)
        {
            OpenAlone(scenePath);
            var file = ReadCommitted(scenePath);

            var captured = NavMeshExporter.Capture(_scene);
            Assert.That(file.Vertices, Is.EqualTo(captured.Vertices), "run make export-server-data and commit the result");
            Assert.That(file.Triangles, Is.EqualTo(captured.Triangles), "run make export-server-data and commit the result");
            Assert.That(file.AreaCosts, Is.EqualTo(captured.AreaCosts), "run make export-server-data and commit the result");
            Assert.That(file.Links, Is.EqualTo(captured.Links), "run make export-server-data and commit the result");

            // .fpsnav ははしごのリンクを持つが、Edit Mode でははしごの OnEnable が走らず Unity の NavMesh にリンクが張られない
            RegisterLadders();
            var report = NavMeshParity.Compare(file, PairCount, Seed, LengthRatio, LengthSlack);

            TestContext.WriteLine(scenePath + ": " + report);
            Assert.That(report.Pairs, Is.EqualTo(PairCount));
            Assert.That(report.Mismatches, Is.Empty, report + "\n" + string.Join("\n", report.Mismatches));
        }

        private void RegisterLadders()
        {
            foreach (var ladder in _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LadderComponent>()))
            {
                if (ladder.isActiveAndEnabled)
                {
                    ladder.Register();
                    _ladders.Add(ladder);
                }
            }

            Assert.That(_ladders, Is.Not.Empty, "every net map has a ladder tower");
        }

        private static NavMeshFile ReadCommitted(string scenePath)
        {
            var path = Path.Combine(MapCollisionExporter.OutputDirectory, MapCollisionExporter.MapName(scenePath) + NavMeshFile.Extension);
            Assert.That(File.Exists(path), Is.True, path + " is missing; run make export-server-data and commit it");
            using (var stream = File.OpenRead(path))
            {
                return NavMeshFile.Read(stream);
            }
        }

        // 生成物のマップ (NetArena01 など) は make build-server か make export-server-data が作るまで無いので、その間は比べられない。
        private void OpenAlone(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Assert.Ignore(scenePath + " has not been generated; run make export-server-data");
            }

            _scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            _opened = true;
        }
    }
}
