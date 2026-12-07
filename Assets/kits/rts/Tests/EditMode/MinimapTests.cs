using GameKit.Navigation;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Tests
{
    public sealed class MinimapTests
    {
        [Test]
        public void TheTopRowOfTheMapIsTheTopRowOfPixels()
        {
            Assert.That(Minimap.PixelIndex(16, 8, new Cell(0, 0)), Is.EqualTo(7 * 16));
            Assert.That(Minimap.PixelIndex(16, 8, new Cell(15, 7)), Is.EqualTo(15));
        }

        [Test]
        public void TheMinimapSitsInTheLowerLeftAndKeepsTheMapShape()
        {
            var rect = Minimap.Place(ViewSpec.Default, new Vector2(800f, 600f), new MapFrame(16, 8));
            var side = 600f * ViewSpec.DefaultMinimapSize;

            Assert.That(rect.x, Is.EqualTo(ViewSpec.DefaultMinimapMargin));
            Assert.That(rect.y, Is.EqualTo(ViewSpec.DefaultMinimapMargin));
            Assert.That(rect.width, Is.EqualTo(side).Within(1e-3f));
            Assert.That(rect.height, Is.EqualTo(side * 0.5f).Within(1e-3f));
        }

        [Test]
        public void AClickOnTheMinimapPointsAtTheMap()
        {
            var rect = new Rect(10f, 10f, 160f, 80f);
            var frame = new MapFrame(16, 8);

            Assert.That(Minimap.TryPointAt(rect, frame, new Vector2(90f, 50f), out var center), Is.True);
            Assert.That(center, Is.EqualTo(new MapPoint(8f, 4f)));
            Assert.That(Minimap.TryPointAt(rect, frame, new Vector2(10f, 10f), out var bottomLeft), Is.True);
            Assert.That(bottomLeft, Is.EqualTo(new MapPoint(0f, 8f)));
            Assert.That(Minimap.TryPointAt(rect, frame, new Vector2(300f, 50f), out _), Is.False);
            Assert.That(Minimap.TryPointAt(new Rect(0f, 0f, 0f, 0f), frame, Vector2.zero, out _), Is.False);
        }

        [Test]
        public void ThePictureShowsFactionsSitesAndFogButNoHiddenEnemies()
        {
            var match = TestMatches.NewMatch(new[] { new LandmarkSpec("mark", new Cell(10, 0), "まーく") });
            var minimap = new Minimap(TestMatches.Width, TestMatches.Height);
            try
            {
                minimap.Repaint(match, FactionSpec.BlueId);

                Color32 blue = Palette.FactionColors[0];
                Color32 red = Palette.FactionColors[1];
                Color32 fog = Palette.FogColor;
                Assert.That(minimap.PixelAt(new Cell(1, 1)), Is.EqualTo(blue));
                Assert.That(minimap.PixelAt(new Cell(4, 2)), Is.EqualTo(blue));
                Assert.That(minimap.PixelAt(new Cell(8, 4)), Is.EqualTo(red));
                Assert.That(minimap.PixelAt(TestMatches.SiteCell), Is.EqualTo((Color32)Palette.SiteColor));
                Assert.That(minimap.PixelAt(new Cell(14, 1)), Is.EqualTo(fog));
                Assert.That(minimap.PixelAt(new Cell(14, 6)), Is.EqualTo(fog));
                Assert.That(minimap.PixelAt(new Cell(10, 0)), Is.EqualTo((Color32)Palette.LandmarkColor));
                Assert.That(minimap.Texture.width, Is.EqualTo(TestMatches.Width));
            }
            finally
            {
                minimap.Dispose();
            }

            Assert.That(minimap.Texture, Is.Null);
        }
    }
}
