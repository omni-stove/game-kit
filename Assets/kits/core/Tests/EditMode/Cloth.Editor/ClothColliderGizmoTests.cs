using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothColliderGizmoTests
    {
        private const float _tolerance = 1e-4f;

        [Test]
        public void ClothCollidersAreDrawnInTheSceneView()
        {
            var drawers = typeof(ClothColliderGizmo)
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(method => method.GetCustomAttribute<DrawGizmo>() != null)
                .ToArray();

            Assert.That(drawers.Length, Is.EqualTo(1));
            Assert.That(drawers[0].GetParameters()[0].ParameterType, Is.EqualTo(typeof(ClothCollider)));
        }

        [Test]
        public void CapsuleSideLinesRunFromEndToEndAtTheRadius()
        {
            var shape = ClothColliderShape.Capsule(new float3(0f, 0f, 0f), new float3(0f, 1f, 0f), 0.25f);

            var points = ClothColliderGizmo.CapsuleSideLinePoints(shape);

            Assert.That(points.Length, Is.EqualTo(ClothColliderGizmo.CapsuleSideLines * 2));
            for (var i = 0; i < points.Length; i += 2)
            {
                Assert.That(points[i].y, Is.EqualTo(0f).Within(_tolerance));
                Assert.That(points[i + 1].y, Is.EqualTo(1f).Within(_tolerance));
                Assert.That(new Vector2(points[i].x, points[i].z).magnitude, Is.EqualTo(0.25f).Within(_tolerance));
            }
        }

        [Test]
        public void ASphereHasNoCapsuleSideLines()
        {
            Assert.That(ClothColliderGizmo.CapsuleSideLinePoints(ClothColliderShape.Sphere(float3.zero, 1f)), Is.Empty);
        }
    }
}
