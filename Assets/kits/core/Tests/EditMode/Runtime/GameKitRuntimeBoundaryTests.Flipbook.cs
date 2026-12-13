using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] FlipbookTypes =
        {
            typeof(SpriteFlipbook),
            typeof(FlipbookFrames),
        };

        [Test]
        public void TheSpriteFlipbookIsAComponentWithItsOwnTag()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(SpriteFlipbook)), Is.True);
            Assert.That(typeof(SpriteFlipbook).IsDefined(typeof(DisallowMultipleComponent), false), Is.True);
            Assert.That(typeof(FlipbookFrames).IsSerializable, Is.True);
            Assert.That(SpriteFlipbook.LogTag, Is.EqualTo("[Flipbook]"));
        }
    }
}
