using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.World;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Editor.Tests
{
    public sealed class WorldMapExporterTests
    {
        private const int _propLayer = 9;
        private const int _probeCount = 3000;

        // 他のテストが残した物に光線が当たらないよう、原点から離れた所に組む
        private static readonly Vector3 _origin = new Vector3(-700f, 40f, 700f);

        private GameObject _root;
        private Collider _trigger;
        private Collider _disabled;
        private Collider _inactive;
        private Collider _character;
        private Collider _bodyCollider;
        private Collider _secondBodyCollider;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("WorldMapExporterTests");
            _root.transform.position = _origin;

            Box("Floor", new Vector3(0f, -0.5f, 0f), Quaternion.identity, Vector3.one, new Vector3(20f, 1f, 20f), Vector3.zero);
            Box("TiltedBox", new Vector3(-4f, 1f, 3f), Quaternion.Euler(10f, 35f, 5f), new Vector3(2f, 1f, 3f), new Vector3(1f, 2f, 1f), new Vector3(0.2f, 0f, -0.1f));
            Box("MirroredBox", new Vector3(6f, 1f, -6f), Quaternion.Euler(0f, -20f, 0f), new Vector3(-1.5f, 2f, 1f), Vector3.one, Vector3.zero);

            var sphere = Primitive(PrimitiveType.Sphere, "Sphere", new Vector3(3f, 2f, 4f), Quaternion.Euler(0f, 30f, 0f), new Vector3(1f, 2f, 1.5f));
            sphere.GetComponent<SphereCollider>().radius = 0.7f;

            for (var axis = 0; axis < 3; axis++)
            {
                var capsule = Primitive(
                    PrimitiveType.Capsule, "Capsule" + axis, new Vector3(-6f + (axis * 3f), 1.5f, -3f), Quaternion.Euler(15f * axis, 40f, 20f), new Vector3(1f + (0.3f * axis), 1.2f, 0.8f));
                var capsuleCollider = capsule.GetComponent<CapsuleCollider>();
                capsuleCollider.direction = axis;
                capsuleCollider.height = 2.5f;
                capsuleCollider.radius = 0.4f;
            }

            var mirroredSphere = new GameObject("MirroredMeshSphere");
            Place(mirroredSphere, new Vector3(-7f, 2f, 6f), Quaternion.Euler(0f, 25f, 0f), new Vector3(-2f, 1.5f, 2f));
            mirroredSphere.AddComponent<MeshCollider>().sharedMesh = MeshOf(PrimitiveType.Sphere);

            Primitive(PrimitiveType.Cube, "Prop", new Vector3(1f, 0.5f, 7f), Quaternion.identity, Vector3.one).layer = _propLayer;

            _trigger = Primitive(PrimitiveType.Cube, "Trigger", new Vector3(0f, 1f, 0f), Quaternion.identity, new Vector3(3f, 2f, 3f)).GetComponent<Collider>();
            _trigger.isTrigger = true;
            _disabled = Primitive(PrimitiveType.Cube, "Disabled", new Vector3(2f, 1f, -2f), Quaternion.identity, Vector3.one).GetComponent<Collider>();
            _disabled.enabled = false;
            var inactive = Primitive(PrimitiveType.Cube, "Inactive", new Vector3(-2f, 1f, 2f), Quaternion.identity, Vector3.one);
            _inactive = inactive.GetComponent<Collider>();
            inactive.SetActive(false);
            var character = new GameObject("Character");
            Place(character, new Vector3(8f, 1f, 8f), Quaternion.identity, Vector3.one);
            _character = character.AddComponent<CharacterController>();

            var first = Primitive(PrimitiveType.Cube, "FirstBody", new Vector3(-9f, 0.5f, 0f), Quaternion.identity, Vector3.one);
            first.AddComponent<Rigidbody>().isKinematic = true;
            _bodyCollider = first.GetComponent<Collider>();
            var body = Primitive(PrimitiveType.Cube, "Body", new Vector3(9f, 0.5f, 0f), Quaternion.identity, Vector3.one);
            body.AddComponent<Rigidbody>().isKinematic = true;
            var child = Primitive(PrimitiveType.Cube, "BodyPart", Vector3.zero, Quaternion.identity, Vector3.one);
            child.transform.SetParent(body.transform, false);
            child.transform.localPosition = Vector3.up;
            _secondBodyCollider = child.GetComponent<Collider>();

            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void ReadBackMapRaycastsLikePhysics()
        {
            // Physics はキャラクターの体にも当たるが、マップには書かないので比べる前に外す
            Object.DestroyImmediate(_character.gameObject);
            Physics.SyncTransforms();
            var sources = new List<Collider>();
            var world = new BvhWorldCollision(ReadBack(WorldMapExporter.Collect(new[] { _root }, sources)));
            var probes = MapCollisionCheck.SampleProbes(MapCollisionCheck.BoundsOf(sources), _probeCount, 917);

            var everything = MapCollisionCheck.CompareRaycasts(world, probes, ~0, sources);
            Assert.That(everything, Is.Empty, string.Join("\n", everything.Take(20)));

            var withoutProps = MapCollisionCheck.CompareRaycasts(world, probes, ~(1 << _propLayer), sources);
            Assert.That(withoutProps, Is.Empty, string.Join("\n", withoutProps.Take(20)));
        }

        [Test]
        public void SkipsTriggersDisabledInactiveAndCharacterColliders()
        {
            var sources = new List<Collider> { _trigger };
            var map = WorldMapExporter.Collect(new[] { _root }, sources);

            Assert.That(sources, Has.No.Member(_trigger), "the list is cleared first");
            Assert.That(sources, Has.No.Member(_disabled));
            Assert.That(sources, Has.No.Member(_inactive));
            Assert.That(sources, Has.No.Member(_character));
            Assert.That(map.Colliders.Count, Is.EqualTo(sources.Count));
            Assert.That(map.Colliders.Select(c => c.Id), Is.EqualTo(Enumerable.Range(0, sources.Count)));
        }

        [Test]
        public void ByDefaultCollidersOnARigidbodyAreInItsGroup()
        {
            var sources = new List<Collider>();
            var map = WorldMapExporter.Collect(new[] { _root }, sources);

            for (var i = 0; i < sources.Count; i++)
            {
                var expected = sources[i] == _bodyCollider ? MapColliderGroups.Body(0)
                    : sources[i] == _secondBodyCollider || sources[i].name == "Body" ? MapColliderGroups.Body(1)
                    : MapColliderGroups.Static;
                Assert.That(map.Colliders[i].Group, Is.EqualTo(expected), sources[i].name);
            }

            Assert.That(new RigidbodyColliderGroups(new[] { _root }).Count, Is.EqualTo(2));
            Assert.Throws<ArgumentNullException>(() => new RigidbodyColliderGroups(null));
        }

        [Test]
        public void TheKitChoosesWhichCollidersToWriteAndTheirGroups()
        {
            var sources = new List<Collider>();
            var map = WorldMapExporter.Collect(
                new[] { _root }, c => c.gameObject.layer != _propLayer, c => c.name == "Floor" ? MapColliderGroups.Door(0) : MapColliderGroups.Static, sources);

            Assert.That(sources.Select(c => c.name), Has.No.Member("Prop"));
            Assert.That(sources.Select(c => c.name), Has.No.Member("Trigger"), "the kit's filter only narrows the default one");
            Assert.That(map.Colliders[sources.FindIndex(c => c.name == "Floor")].Group, Is.EqualTo(MapColliderGroups.Door(0)));
            Assert.That(map.Colliders.Count(c => c.Group != MapColliderGroups.Static), Is.EqualTo(1));
        }

        [Test]
        public void ThrowsOnCollidersItCannotExport()
        {
            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(_root.transform, false);
            terrain.AddComponent<TerrainCollider>();

            var error = Assert.Throws<InvalidOperationException>(() => WorldMapExporter.Collect(new[] { _root }));
            Assert.That(error.Message, Does.StartWith(WorldMapExporter.LogTag));
            Assert.That(error.Message, Does.Contain("WorldMapExporterTests/Terrain (TerrainCollider)"));
            Assert.Throws<ArgumentNullException>(() => WorldMapExporter.Collect(null));
        }

        [Test]
        public void ShapelessCollidersAreLeftOutWithoutAnError()
        {
            var empty = new GameObject("EmptyMesh");
            empty.transform.SetParent(_root.transform, false);
            var meshCollider = empty.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = null;

            Assert.That(WorldMapExporter.IsSupported(meshCollider), Is.True);
            Assert.That(WorldMapExporter.ToWorldCollider(meshCollider, 0, MapColliderGroups.Static), Is.Null);
            var sources = new List<Collider>();
            WorldMapExporter.Collect(new[] { _root }, sources);
            Assert.That(sources, Has.No.Member(meshCollider));
        }

        [Test]
        public void WritesFilesThatReadBackAndReplacesTheOldOnes()
        {
            var directory = Path.Combine(Path.GetTempPath(), "WorldMapExporterTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var map = WorldMapExporter.Collect(new[] { _root });
                var path = Path.Combine(directory, "Arena" + WorldMapExporter.FileExtension);
                File.WriteAllText(path, "old");
                var text = Path.Combine(directory, "Arena.notes.json");
                File.WriteAllText(text, "old");

                WorldMapExporter.WriteFile(path, map);
                WorldMapExporter.WriteText(text, "{}");

                Assert.That(Bytes(WorldMapExporter.ReadFile(path)), Is.EqualTo(Bytes(map)));
                Assert.That(File.ReadAllText(text), Is.EqualTo("{}"));
                Assert.That(File.Exists(path + ".tmp"), Is.False);
                Assert.That(File.Exists(text + ".tmp"), Is.False);
                Assert.Throws<ArgumentNullException>(() => WorldMapExporter.WriteFile(path, null));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void WritesFilesThatDoNotExistYet()
        {
            var directory = Path.Combine(Path.GetTempPath(), "WorldMapExporterTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var map = WorldMapExporter.Collect(new[] { _root });
                var path = Path.Combine(directory, "Arena" + WorldMapExporter.FileExtension);
                var text = Path.Combine(directory, "Arena.notes.json");

                WorldMapExporter.WriteFile(path, map);
                WorldMapExporter.WriteText(text, "{}");

                Assert.That(Bytes(WorldMapExporter.ReadFile(path)), Is.EqualTo(Bytes(map)));
                Assert.That(File.ReadAllText(text), Is.EqualTo("{}"));
                Assert.That(File.Exists(path + ".tmp"), Is.False);
                Assert.That(File.Exists(text + ".tmp"), Is.False);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void DescribesTheGroupsOfTheMap()
        {
            var map = new WorldMap(new[]
            {
                WorldCollider.Sphere(0, 0, MapColliderGroups.Static, System.Numerics.Vector3.Zero, 1f),
                WorldCollider.Sphere(1, 0, MapColliderGroups.Body(0), System.Numerics.Vector3.Zero, 1f),
                WorldCollider.Sphere(2, 0, MapColliderGroups.Piece(0, 0), System.Numerics.Vector3.Zero, 1f),
                WorldCollider.Sphere(3, 0, MapColliderGroups.Piece(0, 1), System.Numerics.Vector3.Zero, 1f),
                WorldCollider.Sphere(4, 0, MapColliderGroups.Door(0), System.Numerics.Vector3.Zero, 1f),
            });

            Assert.That(
                WorldMapExporter.Describe(map),
                Is.EqualTo("5 colliders: 1 static, 2 destructible pieces, 1 on rigidbodies, 1 on door panels"));
            Assert.That(WorldMapExporter.PathOf(_secondBodyCollider.transform), Is.EqualTo("WorldMapExporterTests/Body/BodyPart"));
        }

        private void Box(string name, Vector3 position, Quaternion rotation, Vector3 scale, Vector3 size, Vector3 center)
        {
            var collider = Primitive(PrimitiveType.Cube, name, position, rotation, scale).GetComponent<BoxCollider>();
            collider.size = size;
            collider.center = center;
        }

        private GameObject Primitive(PrimitiveType type, string name, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            Place(primitive, position, rotation, scale);
            return primitive;
        }

        private void Place(GameObject gameObject, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            gameObject.transform.SetParent(_root.transform, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localRotation = rotation;
            gameObject.transform.localScale = scale;
        }

        private static Mesh MeshOf(PrimitiveType type)
        {
            var source = GameObject.CreatePrimitive(type);
            var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(source);
            return mesh;
        }

        private static WorldMap ReadBack(WorldMap map)
        {
            using (var stream = new MemoryStream(Bytes(map)))
            {
                return WorldMapFile.Read(stream);
            }
        }

        private static byte[] Bytes(WorldMap map)
        {
            using (var stream = new MemoryStream())
            {
                WorldMapFile.Write(stream, map);
                return stream.ToArray();
            }
        }
    }
}
