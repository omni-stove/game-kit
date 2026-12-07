using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace GameKit.Runtime.Tests
{
    public sealed class GridMinimapTests
    {
        [Test]
        public void TheMinimapSitsInTheLowerLeftAndKeepsTheMapShape()
        {
            var rect = GridMinimap.Place(GridMinimapSpec.Default, new Vector2(800f, 600f), new MapFrame(16, 8));

            Assert.That(rect.x, Is.EqualTo(12f));
            Assert.That(rect.y, Is.EqualTo(12f));
            Assert.That(rect.width, Is.EqualTo(168f).Within(1e-3f));
            Assert.That(rect.height, Is.EqualTo(84f).Within(1e-3f));
        }

        [Test]
        public void TheConfiguredSizeAndMarginAreRead()
        {
            var rect = GridMinimap.Place(new GridMinimapSpec(0.5f, 20f), new Vector2(800f, 600f), new MapFrame(8, 16));

            Assert.That(rect.x, Is.EqualTo(20f));
            Assert.That(rect.y, Is.EqualTo(20f));
            Assert.That(rect.width, Is.EqualTo(150f).Within(1e-3f));
            Assert.That(rect.height, Is.EqualTo(300f).Within(1e-3f));
        }

        [Test]
        public void ASizeOfZeroHidesTheMinimap()
        {
            var rect = GridMinimap.Place(new GridMinimapSpec(0f), new Vector2(800f, 600f), new MapFrame(16, 8));

            Assert.That(rect.width, Is.EqualTo(0f));
            Assert.That(GridMinimap.TryPointAt(rect, new MapFrame(16, 8), new Vector2(12f, 12f), out _), Is.False);
        }

        [Test]
        public void AClickOnTheMinimapPointsAtTheMap()
        {
            var rect = new Rect(10f, 10f, 160f, 80f);
            var frame = new MapFrame(16, 8);

            Assert.That(GridMinimap.TryPointAt(rect, frame, new Vector2(90f, 50f), out var center), Is.True);
            Assert.That(center, Is.EqualTo(new MapPoint(8f, 4f)));
            Assert.That(GridMinimap.TryPointAt(rect, frame, new Vector2(10f, 10f), out var bottomLeft), Is.True);
            Assert.That(bottomLeft, Is.EqualTo(new MapPoint(0f, 8f)));
            Assert.That(GridMinimap.TryPointAt(rect, frame, new Vector2(300f, 50f), out _), Is.False);
            Assert.That(GridMinimap.TryPointAt(rect, frame, new Vector2(170f, 50f), out _), Is.False, "the right edge is outside");
            Assert.That(GridMinimap.TryPointAt(new Rect(0f, 0f, 0f, 0f), frame, Vector2.zero, out _), Is.False);
        }

        [Test]
        public void TheTopRowOfTheMapIsTheTopRowOfPixels()
        {
            Assert.That(GridMinimap.PixelIndex(16, 8, 0, 0), Is.EqualTo(7 * 16));
            Assert.That(GridMinimap.PixelIndex(16, 8, 15, 7), Is.EqualTo(15));
        }

        [Test]
        public void PixelsGoToTheTextureOnApply()
        {
            var minimap = new GridMinimap(4, 2);
            try
            {
                Color32 red = Color.red;
                minimap.SetPixel(3, 0, red);
                Assert.That(minimap.PixelAt(3, 0), Is.EqualTo(red));
                Assert.That(minimap.Pixels[GridMinimap.PixelIndex(4, 2, 3, 0)], Is.EqualTo(red));

                minimap.Apply();

                Assert.That(minimap.Texture.width, Is.EqualTo(4));
                Assert.That(minimap.Texture.height, Is.EqualTo(2));
                Assert.That(minimap.Texture.name, Is.EqualTo(GridMinimap.TextureName));
                Assert.That(minimap.Texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(minimap.Texture.GetPixels32()[7], Is.EqualTo(red));
                Assert.That(minimap.Frame.Width, Is.EqualTo(4));
            }
            finally
            {
                minimap.Dispose();
            }

            Assert.That(minimap.Texture, Is.Null);
            Assert.Throws<ObjectDisposedException>(() => minimap.Apply());
            Assert.DoesNotThrow(() => minimap.Dispose());
        }

        [Test]
        public void APixelOutsideTheMapIsRefused()
        {
            var minimap = new GridMinimap(4, 2);
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => minimap.SetPixel(4, 0, Color.red));
                Assert.Throws<ArgumentOutOfRangeException>(() => minimap.PixelAt(0, -1));
            }
            finally
            {
                minimap.Dispose();
            }
        }
    }
}
