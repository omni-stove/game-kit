using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothConstraintColoringTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void StretchConstraintsOfTheSameColorShareNoParticle()
        {
            var cooked = CookedPlane();

            var colors = ClothConstraintColoring.Color(cooked.StretchConstraints, cooked.ParticleCount);

            AssertIsPermutation(colors, cooked.StretchConstraints.Count);
            for (var group = 0; group < colors.GroupCount; group++)
            {
                var used = new HashSet<int>();
                for (var k = colors.GroupStart(group); k < colors.GroupStart(group) + colors.GroupLength(group); k++)
                {
                    var c = cooked.StretchConstraints[colors.Order[k]];
                    Assert.That(used.Add(c.ParticleA), Is.True, $"group {group} constraint {colors.Order[k]}");
                    Assert.That(used.Add(c.ParticleB), Is.True, $"group {group} constraint {colors.Order[k]}");
                }
            }
        }

        [Test]
        public void BendConstraintsOfTheSameColorShareNoParticle()
        {
            var cooked = CookedPlane();

            var colors = ClothConstraintColoring.Color(cooked.BendConstraints, cooked.ParticleCount);

            AssertIsPermutation(colors, cooked.BendConstraints.Count);
            for (var group = 0; group < colors.GroupCount; group++)
            {
                var used = new HashSet<int>();
                for (var k = colors.GroupStart(group); k < colors.GroupStart(group) + colors.GroupLength(group); k++)
                {
                    var c = cooked.BendConstraints[colors.Order[k]];
                    foreach (var particle in new[] { c.ParticleA, c.ParticleB, c.ParticleC, c.ParticleD })
                    {
                        Assert.That(used.Add(particle), Is.True, $"group {group} constraint {colors.Order[k]}");
                    }
                }
            }
        }

        [Test]
        public void AGridNeedsFewColors()
        {
            var cooked = CookedPlane();

            var colors = ClothConstraintColoring.Color(cooked.StretchConstraints, cooked.ParticleCount);

            // 格子の粒子は多くても 6 本の辺 (縦横と対角線) を持つので、1 本の辺が当たるのは 10 本までで、貪欲に塗っても 11 色を超えない。
            Assert.That(colors.GroupCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(colors.GroupCount, Is.LessThanOrEqualTo(11));
            for (var group = 0; group < colors.GroupCount; group++)
            {
                Assert.That(colors.GroupLength(group), Is.GreaterThan(0));
            }
        }

        [Test]
        public void AChainAlternatesBetweenTwoColorsInItsOriginalOrder()
        {
            var chain = new[]
            {
                new ClothStretchConstraint(0, 1, 1f),
                new ClothStretchConstraint(1, 2, 1f),
                new ClothStretchConstraint(2, 3, 1f),
                new ClothStretchConstraint(3, 4, 1f),
            };

            var colors = ClothConstraintColoring.Color(chain, 5);

            Assert.That(colors.GroupCount, Is.EqualTo(2));
            Assert.That(colors.Order, Is.EqualTo(new[] { 0, 2, 1, 3 }));
            Assert.That(colors.GroupStart(1), Is.EqualTo(2));
            Assert.That(colors.GroupLength(1), Is.EqualTo(2));
        }

        [Test]
        public void ColoringConstraintsAlreadyInColorOrderKeepsTheirOrder()
        {
            var cooked = CookedPlane();
            var colors = ClothConstraintColoring.Color(cooked.BendConstraints, cooked.ParticleCount);
            var reordered = ClothConstraintColoring.Reorder(cooked.BendConstraints, colors);

            var again = ClothConstraintColoring.Color(reordered, cooked.ParticleCount);

            Assert.That(again.GroupCount, Is.EqualTo(colors.GroupCount));
            for (var k = 0; k < again.ConstraintCount; k++)
            {
                Assert.That(again.Order[k], Is.EqualTo(k));
            }
        }

        [Test]
        public void NoConstraintsMeansNoGroups()
        {
            var colors = ClothConstraintColoring.Color(Array.Empty<ClothStretchConstraint>(), 3);

            Assert.That(colors.GroupCount, Is.EqualTo(0));
            Assert.That(colors.ConstraintCount, Is.EqualTo(0));
            Assert.That(ClothConstraintColoring.Reorder(Array.Empty<ClothStretchConstraint>(), colors), Is.Empty);
        }

        [Test]
        public void BadInputIsRefused()
        {
            var one = new[] { new ClothStretchConstraint(0, 3, 1f) };

            Assert.Throws<ArgumentNullException>(() => ClothConstraintColoring.Color((IReadOnlyList<ClothStretchConstraint>)null, 3));
            Assert.Throws<ArgumentException>(() => ClothConstraintColoring.Color(one, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothConstraintColoring.Color(one, -1));

            var colors = ClothConstraintColoring.Color(one, 4);
            Assert.Throws<ArgumentException>(() => ClothConstraintColoring.Reorder(Array.Empty<ClothStretchConstraint>(), colors));
            Assert.Throws<ArgumentOutOfRangeException>(() => colors.GroupStart(1));
        }

        private ClothCookedData CookedPlane()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            _created.Add(mesh);
            return ClothCooker.CookPart(mesh, new ClothPart("plane"), ClothNoReducer.Instance);
        }

        private static void AssertIsPermutation(ClothConstraintColors colors, int count)
        {
            Assert.That(colors.ConstraintCount, Is.EqualTo(count));
            var seen = new bool[count];
            foreach (var index in colors.Order)
            {
                Assert.That(seen[index], Is.False, $"constraint {index} appears twice");
                seen[index] = true;
            }

            var covered = 0;
            for (var group = 0; group < colors.GroupCount; group++)
            {
                Assert.That(colors.GroupStart(group), Is.EqualTo(covered));
                covered += colors.GroupLength(group);
            }

            Assert.That(covered, Is.EqualTo(count));
        }
    }
}
