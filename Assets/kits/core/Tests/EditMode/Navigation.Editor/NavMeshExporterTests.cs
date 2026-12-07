using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Navigation.Editor.Tests
{
    public sealed class NavMeshExporterTests
    {
        private const int PairCount = 120;
        private const int Seed = 311;
        private const float LengthRatio = 0.05f;
        private const float LengthSlack = 0.5f;

        private Scene _scene;
        private NavMeshSurface _surface;
        private NavMeshLink _walkLink;
        private GameObject _kitPart;
        private string _temp;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            SceneManager.MoveGameObjectToScene(floor, _scene);
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
            _surface = floor.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.All;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            var linkObject = new GameObject("Gap Link");
            SceneManager.MoveGameObjectToScene(linkObject, _scene);
            linkObject.transform.SetPositionAndRotation(new Vector3(10f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            linkObject.transform.localScale = new Vector3(3f, 3f, 3f);
            _walkLink = linkObject.AddComponent<NavMeshLink>();
            _walkLink.startPoint = new Vector3(0f, 0f, -1f);
            _walkLink.endPoint = new Vector3(0f, 0f, 1f);
            _walkLink.bidirectional = false;
            _walkLink.area = 2;

            _kitPart = new GameObject("Kit Part");
            SceneManager.MoveGameObjectToScene(_kitPart, _scene);
            var partLink = new GameObject("Part Link");
            partLink.transform.SetParent(_kitPart.transform, false);
            partLink.transform.localPosition = new Vector3(-10f, 0f, 0f);
            partLink.AddComponent<NavMeshLink>().endPoint = new Vector3(0f, 0f, 2f);

            _surface.BuildNavMesh();
            _temp = Path.Combine(Path.GetTempPath(), "gamekit-navmesh-exporter-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_surface != null)
            {
                _surface.RemoveData();
            }

            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }

            if (Directory.Exists(_temp))
            {
                Directory.Delete(_temp, true);
            }
        }

        [Test]
        public void TheTrianglesAndAreasAreThoseOfTheBakedNavMesh()
        {
            var triangulation = NavMesh.CalculateTriangulation();

            var file = NavMeshExporter.Capture(_scene, new INavMeshLinkSource[0]);

            Assert.That(file.Vertices.Count, Is.EqualTo(triangulation.vertices.Length));
            Assert.That(file.Triangles.Count, Is.EqualTo(triangulation.indices.Length / 3));
            for (var i = 0; i < file.Triangles.Count; i++)
            {
                Assert.That(file.Triangles[i].A, Is.EqualTo(triangulation.indices[i * 3]));
                Assert.That(file.Triangles[i].Area, Is.EqualTo(triangulation.areas[i]));
            }

            Assert.That(file.Vertices[0], Is.EqualTo(triangulation.vertices[0].ToNumerics()));
            for (var i = 0; i < NavMeshFile.AreaCount; i++)
            {
                Assert.That(file.AreaCosts[i], Is.EqualTo(NavMesh.GetAreaCost(i)), "area " + i);
            }
        }

        [Test]
        public void ANavMeshLinkKeepsItsDirectionAreaAndUnscaledWorldEnds()
        {
            var link = NavMeshExporter.Capture(_scene, new INavMeshLinkSource[0]).Links.First();

            AssertNear(link.Start, new NumericsVector3(9f, 0f, 0f));
            AssertNear(link.End, new NumericsVector3(11f, 0f, 0f));
            Assert.That(link.Bidirectional, Is.False);
            Assert.That(link.Area, Is.EqualTo(2));
            Assert.That(link.Kind, Is.EqualTo(NavLinkKind.Walk));
        }

        [Test]
        public void AKitPartNamesItsOwnLinksAndAddsTheLinksItMakesInPlay()
        {
            var source = new PartLinks(_kitPart);

            var links = NavMeshExporter.Capture(_scene, new INavMeshLinkSource[] { source }).Links;

            Assert.That(links.Select(l => l.Kind), Is.EqualTo(new[] { NavLinkKind.Walk, NavLinkKind.Ladder, NavLinkKind.Ladder }));
            Assert.That(source.AgentRadius, Is.EqualTo(NavMesh.GetSettingsByID(NavMeshExporter.AgentTypeOf(_scene)).agentRadius));
            AssertNear(links[2].Start, PartLinks.Bottom);
            AssertNear(links[2].End, PartLinks.Top);
            Assert.That(links[2].Bidirectional, Is.True);
        }

        [Test]
        public void DisabledLinksAreLeftOut()
        {
            _walkLink.enabled = false;
            _kitPart.SetActive(false);

            Assert.That(NavMeshExporter.Capture(_scene, new INavMeshLinkSource[0]).Links, Is.Empty);
        }

        [Test]
        public void TheWrittenFileReadsBackTheSame()
        {
            var file = NavMeshExporter.Capture(_scene, new INavMeshLinkSource[] { new PartLinks(_kitPart) });
            var path = Path.Combine(_temp, "maps", "Test" + NavMeshFile.Extension);

            NavMeshExporter.Write(file, path);
            NavMeshFile read;
            using (var stream = File.OpenRead(path))
            {
                read = NavMeshFile.Read(stream);
            }

            Assert.That(read.Vertices, Is.EqualTo(file.Vertices));
            Assert.That(read.Triangles, Is.EqualTo(file.Triangles));
            Assert.That(read.AreaCosts, Is.EqualTo(file.AreaCosts));
            Assert.That(read.Links, Is.EqualTo(file.Links));
            Assert.Throws<ArgumentNullException>(() => NavMeshExporter.Write(null, path));
        }

        [Test]
        public void CoreFindsTheSamePathsAsUnityOnTheFloor()
        {
            _walkLink.enabled = false;
            _kitPart.SetActive(false);
            var file = NavMeshExporter.Capture(_scene, new INavMeshLinkSource[0]);

            var report = NavMeshParity.Compare(file, PairCount, Seed, LengthRatio, LengthSlack);

            TestContext.WriteLine(report);
            Assert.That(report.Mismatches, Is.Empty, report.ToString());
            Assert.That(report.Pairs, Is.EqualTo(PairCount));
            Assert.That(report.UnityComplete, Is.EqualTo(PairCount), "the floor is one piece");
            Assert.Throws<ArgumentOutOfRangeException>(() => NavMeshParity.Compare(file, 0, Seed, LengthRatio, LengthSlack));
        }

        [Test]
        public void APathOffTheFloorDoesNotStayOnTheNavMesh()
        {
            var across = new NavPath();
            across.Add(new NumericsVector3(-10f, 0f, -10f));
            across.Add(new NumericsVector3(10f, 0f, 10f));
            var outside = new NavPath();
            outside.Add(new NumericsVector3(0f, 0f, 0f));
            outside.Add(new NumericsVector3(40f, 0f, 0f));

            Assert.That(NavMeshParity.StaysOnNavMesh(across), Is.True);
            Assert.That(NavMeshParity.StaysOnNavMesh(outside), Is.False);
        }

        [Test]
        public void ATriangulationWhoseArraysDisagreeIsRejected()
        {
            var vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward };

            Assert.That(() => NavMeshExporter.FromTriangulation(vertices, new[] { 0, 1 }, new int[0], null, null), Throws.ArgumentException);
            Assert.That(() => NavMeshExporter.FromTriangulation(vertices, new[] { 0, 1, 2 }, new[] { 0, 0 }, null, null), Throws.ArgumentException);
            Assert.That(() => NavMeshExporter.FromTriangulation(vertices, new[] { 0, 1, 3 }, new[] { 0 }, null, null), Throws.ArgumentException);
            Assert.That(NavMeshExporter.FromTriangulation(vertices, new[] { 0, 1, 2 }, new[] { 3 }, null, null).Triangles[0].Area, Is.EqualTo(3));
        }

        [Test]
        public void AnUnloadedSceneOrMissingSourcesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => NavMeshExporter.Capture(default(Scene), new INavMeshLinkSource[0]));
            Assert.Throws<ArgumentNullException>(() => NavMeshExporter.CollectLinks(_scene, 0, null));
        }

        private static void AssertNear(NumericsVector3 actual, NumericsVector3 expected)
        {
            Assert.That(NumericsVector3.Distance(actual, expected), Is.LessThan(1e-4f), $"{actual} is not {expected}");
        }

        // private にして、書き出しのときに ExtensionPoints が拾わないようにする。
        private sealed class PartLinks : INavMeshLinkSource
        {
            public static readonly NumericsVector3 Bottom = new NumericsVector3(-12f, 0f, 3f);
            public static readonly NumericsVector3 Top = new NumericsVector3(-12f, 3f, 5f);

            private readonly GameObject _part;

            public PartLinks(GameObject part)
            {
                _part = part;
            }

            public float AgentRadius { get; private set; } = -1f;

            public int Order => 0;

            public bool TryGetKind(NavMeshLink link, out NavLinkKind kind)
            {
                kind = NavLinkKind.Ladder;
                return link.transform.IsChildOf(_part.transform);
            }

            public void CollectLinks(Scene scene, float agentRadius, ICollection<NavLink> links)
            {
                AgentRadius = agentRadius;
                if (_part.activeInHierarchy)
                {
                    links.Add(new NavLink(Bottom, Top, true, 0, NavLinkKind.Ladder));
                }
            }
        }
    }
}
