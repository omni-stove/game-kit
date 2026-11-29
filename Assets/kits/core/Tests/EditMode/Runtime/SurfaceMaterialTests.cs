using System.Collections.Generic;
using GameKit.Core.Surfaces;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SurfaceMaterialTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void NullColliderIsTheDefaultMaterial()
        {
            Assert.That(SurfaceMaterial.IdOf(null), Is.EqualTo("default"));
        }

        [Test]
        public void ColliderWithoutTheComponentIsTheDefaultMaterial()
        {
            var wall = CreateCube("wall");

            Assert.That(SurfaceMaterial.IdOf(wall.GetComponent<Collider>()), Is.EqualTo("default"));
        }

        [Test]
        public void ColliderWithTheComponentIsItsMaterial()
        {
            var wall = CreateCube("wall");
            wall.AddComponent<SurfaceMaterial>().Id = "concrete";

            Assert.That(SurfaceMaterial.IdOf(wall.GetComponent<Collider>()), Is.EqualTo("concrete"));
        }

        [Test]
        public void ParentMaterialAppliesToChildCollidersAndTheNearestOneWins()
        {
            var building = new GameObject("building");
            _created.Add(building);
            building.AddComponent<SurfaceMaterial>().Id = "concrete";
            var wall = CreateCube("wall");
            wall.transform.SetParent(building.transform, false);
            var door = CreateCube("door");
            door.transform.SetParent(building.transform, false);
            door.AddComponent<SurfaceMaterial>().Id = "wood";

            Assert.That(SurfaceMaterial.IdOf(wall.GetComponent<Collider>()), Is.EqualTo("concrete"));
            Assert.That(SurfaceMaterial.IdOf(door.GetComponent<Collider>()), Is.EqualTo("wood"));
        }

        [Test]
        public void AnInactiveParentStillGivesItsMaterial()
        {
            var building = new GameObject("building");
            _created.Add(building);
            building.AddComponent<SurfaceMaterial>().Id = "metal";
            var wall = CreateCube("wall");
            wall.transform.SetParent(building.transform, false);
            building.SetActive(false);

            Assert.That(SurfaceMaterial.IdOf(wall.GetComponent<Collider>()), Is.EqualTo("metal"));
        }

        [Test]
        public void DestroyedColliderIsTheDefaultMaterial()
        {
            var wall = CreateCube("wall");
            wall.AddComponent<SurfaceMaterial>().Id = "metal";
            var collider = wall.GetComponent<Collider>();
            Object.DestroyImmediate(wall);

            Assert.That(SurfaceMaterial.IdOf(collider), Is.EqualTo("default"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void BlankIdBecomesTheDefault(string id)
        {
            var material = CreateCube("wall").AddComponent<SurfaceMaterial>();

            material.Id = id;

            Assert.That(material.Id, Is.EqualTo("default"));
        }

        [Test]
        public void IdIsTrimmedAndKeepsItsCase()
        {
            var material = CreateCube("wall").AddComponent<SurfaceMaterial>();

            material.Id = "  Glass ";

            Assert.That(material.Id, Is.EqualTo("Glass"));
        }

        [Test]
        public void NewComponentStartsAsTheDefaultMaterial()
        {
            Assert.That(CreateCube("wall").AddComponent<SurfaceMaterial>().Id, Is.EqualTo(SurfaceMaterialId.DefaultId));
        }

        // シーンに保存したときに Id が残るよう、Inspector で書く欄が直列化されることを確かめる。
        [Test]
        public void TheIdIsSerialized()
        {
            var material = CreateCube("wall").AddComponent<SurfaceMaterial>();
            material.Id = "wood";

            var serialized = new SerializedObject(material);
            var field = serialized.FindProperty("_id");

            Assert.That(field, Is.Not.Null);
            Assert.That(field.stringValue, Is.EqualTo("wood"));

            field.stringValue = " metal ";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(material.Id, Is.EqualTo("metal"));

            var copy = Object.Instantiate(material.gameObject);
            _created.Add(copy);
            Assert.That(copy.GetComponent<SurfaceMaterial>().Id, Is.EqualTo("metal"));
        }

        private GameObject CreateCube(string name)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            _created.Add(cube);
            return cube;
        }
    }
}
