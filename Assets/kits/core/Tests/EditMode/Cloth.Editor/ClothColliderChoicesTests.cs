using System;
using NUnit.Framework;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothColliderChoicesTests
    {
        [Test]
        public void SceneIdsComeSortedOnceAndUsedIdsMissingFromTheSceneFollow()
        {
            var choices = ClothColliderChoices.Build(new[] { "thigh_r", "hips", "thigh_r", "", "thigh_l" }, new[] { "hips", "chest" });

            Assert.That(choices.Count, Is.EqualTo(4));
            Assert.That(choices[0].Id, Is.EqualTo("hips"));
            Assert.That(choices[0].Used, Is.True);
            Assert.That(choices[0].InScene, Is.True);
            Assert.That(choices[1].Id, Is.EqualTo("thigh_l"));
            Assert.That(choices[1].Used, Is.False);
            Assert.That(choices[2].Id, Is.EqualTo("thigh_r"));
            Assert.That(choices[3].Id, Is.EqualTo("chest"));
            Assert.That(choices[3].Used, Is.True);
            Assert.That(choices[3].InScene, Is.False);
        }

        [Test]
        public void TogglingOnAppendsAndTogglingOffRemovesWithoutDuplicates()
        {
            Assert.That(ClothColliderChoices.Toggle(new[] { "hips" }, "thigh_l", true), Is.EqualTo(new[] { "hips", "thigh_l" }));
            Assert.That(ClothColliderChoices.Toggle(new[] { "hips", "thigh_l" }, "hips", false), Is.EqualTo(new[] { "thigh_l" }));
            Assert.That(ClothColliderChoices.Toggle(new[] { "hips" }, "hips", true), Is.EqualTo(new[] { "hips" }));
        }

        [Test]
        public void TogglingAnEmptyIdIsRejected()
        {
            Assert.Throws<ArgumentException>(() => ClothColliderChoices.Toggle(Array.Empty<string>(), string.Empty, true));
        }
    }
}
