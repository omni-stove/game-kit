using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class UnityObjectsTests
    {
        [Test]
        public void OutsidePlayModeTheObjectIsGoneAtOnce()
        {
            var host = new GameObject("UnityObjectsTests");

            UnityObjects.DestroySafely(host);

            Assert.That(host == null, Is.True);
        }

        [Test]
        public void AnAssetIsDestroyedToo()
        {
            var asset = new TextAsset("{}");

            UnityObjects.DestroySafely(asset);

            Assert.That(asset == null, Is.True);
        }

        [Test]
        public void NullAndDestroyedObjectsAreIgnored()
        {
            var host = new GameObject("UnityObjectsTests.Twice");
            UnityObjects.DestroySafely(host);

            Assert.DoesNotThrow(() => UnityObjects.DestroySafely(host));
            Assert.DoesNotThrow(() => UnityObjects.DestroySafely(null));
        }

        [Test]
        public void AComponentIsDestroyedWithoutItsObject()
        {
            var host = new GameObject("UnityObjectsTests.Component");
            var source = host.AddComponent<AudioSource>();

            UnityObjects.DestroySafely(source);

            Assert.That(source == null, Is.True);
            Assert.That(host == null, Is.False);
            Object.DestroyImmediate(host);
        }
    }
}
