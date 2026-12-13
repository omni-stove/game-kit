using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothLinearTexelLayoutTests
    {
        [Test]
        public void ItIsTheLinearLayout()
        {
            Assert.That(new ClothLinearTexelLayout().Kind, Is.EqualTo(ClothTexelLayoutKind.Linear));
        }

        [Test]
        public void OneVertexTakesOneTexel()
        {
            var placement = new ClothLinearTexelLayout().Place(1);

            Assert.That(placement.Width, Is.EqualTo(1));
            Assert.That(placement.Height, Is.EqualTo(1));
            Assert.That(placement.Texels, Is.EqualTo(new[] { new int2(0, 0) }));
        }

        [Test]
        public void VerticesFillRowsInOrderFromTheFirstTexel()
        {
            var placement = new ClothLinearTexelLayout().Place(4);

            Assert.That(placement.Width, Is.EqualTo(2));
            Assert.That(placement.Height, Is.EqualTo(2));
            Assert.That(placement.Texels, Is.EqualTo(new[] { new int2(0, 0), new int2(1, 0), new int2(0, 1), new int2(1, 1) }));
        }

        [TestCase(2, 2, 1)]
        [TestCase(5, 3, 2)]
        [TestCase(10, 4, 3)]
        [TestCase(12, 4, 3)]
        [TestCase(17, 5, 4)]
        public void TheTextureIsNearlySquare(int vertices, int width, int height)
        {
            var placement = new ClothLinearTexelLayout().Place(vertices);

            Assert.That(placement.Width, Is.EqualTo(width));
            Assert.That(placement.Height, Is.EqualTo(height));
            Assert.That(placement.VertexCount, Is.EqualTo(vertices));
        }

        [Test]
        public void ALeftoverRowIsFilledFromItsStart()
        {
            var placement = new ClothLinearTexelLayout().Place(5);

            Assert.That(placement.Texels[3], Is.EqualTo(new int2(0, 1)));
            Assert.That(placement.Texels[4], Is.EqualTo(new int2(1, 1)));
        }

        [Test]
        public void EveryVertexGetsItsOwnTexelInsideTheTexture()
        {
            var placement = new ClothLinearTexelLayout().Place(1000);
            var seen = new HashSet<int2>();

            foreach (var texel in placement.Texels)
            {
                Assert.That(texel.x, Is.InRange(0, placement.Width - 1));
                Assert.That(texel.y, Is.InRange(0, placement.Height - 1));
                Assert.That(seen.Add(texel), Is.True, $"texel {texel} is used twice");
            }

            Assert.That(seen.Count, Is.EqualTo(1000));
        }

        [Test]
        public void PlacingAMeshUsesItsVertexCount()
        {
            var mesh = new Mesh { vertices = new Vector3[6] };
            try
            {
                var placement = new ClothLinearTexelLayout().Place(mesh);

                Assert.That(placement.Width, Is.EqualTo(3));
                Assert.That(placement.Height, Is.EqualTo(2));
                Assert.That(placement.VertexCount, Is.EqualTo(6));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ThroughTheInterfaceItPlacesTheSameWay()
        {
            var mesh = new Mesh { vertices = new Vector3[5] };
            try
            {
                IClothTexelLayout layout = new ClothLinearTexelLayout();

                Assert.That(layout.Place(mesh).Texels, Is.EqualTo(new ClothLinearTexelLayout().Place(5).Texels));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void MissingOrEmptyMeshesAreRejected()
        {
            var layout = new ClothLinearTexelLayout();
            var empty = new Mesh();
            try
            {
                Assert.Throws<ArgumentNullException>(() => layout.Place(null));
                Assert.Throws<ArgumentOutOfRangeException>(() => layout.Place(empty));
                Assert.Throws<ArgumentOutOfRangeException>(() => layout.Place(0));
                Assert.Throws<ArgumentOutOfRangeException>(() => layout.Place(-1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void MoreVerticesThanTheLargestTextureAreRejected()
        {
            var largest = ClothLinearTexelLayout.MaxTextureSize;

            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothLinearTexelLayout().Place(largest * largest + 1));
        }

        [Test]
        public void APlacementRejectsTexelsOutsideItsTexture()
        {
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, new[] { new int2(2, 0) }));
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, new[] { new int2(0, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothTexelPlacement(0, 2, Array.Empty<int2>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothTexelPlacement(2, 0, Array.Empty<int2>()));
            Assert.Throws<ArgumentNullException>(() => new ClothTexelPlacement(2, 2, null));
        }

        [Test]
        public void APlacementCopiesItsTexels()
        {
            var texels = new[] { new int2(1, 1) };
            var placement = new ClothTexelPlacement(2, 2, texels);

            texels[0] = new int2(0, 0);

            Assert.That(placement.Texels[0], Is.EqualTo(new int2(1, 1)));
        }
    }
}
