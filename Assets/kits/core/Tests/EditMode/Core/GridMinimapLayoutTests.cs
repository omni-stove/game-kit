using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GridMinimapLayoutTests
    {
        private const string _source = "grid-minimap.json";
        private static readonly string[] _itemNames = { "size", "margin" };

        [Test]
        public void TheItemNamesThePathAndTheDefaultsAreFixed()
        {
            Assert.That(GridMinimapJson.ItemNames, Is.EqualTo(_itemNames));
            Assert.That(GridMinimapJson.ResourcePath, Is.EqualTo("Tuning/grid-minimap"));
            Assert.That(GridMinimapSpec.Default.Size, Is.EqualTo(0.28f));
            Assert.That(GridMinimapSpec.Default.Margin, Is.EqualTo(12f));
        }

        [Test]
        public void ReadsTheSizeAndTheMargin()
        {
            var spec = GridMinimapJson.Parse("{\"size\": 0.4, \"margin\": 0}", _source);
            var partial = GridMinimapJson.Parse("{\"margin\": 30}", _source);

            Assert.That(spec.Size, Is.EqualTo(0.4f));
            Assert.That(spec.Margin, Is.EqualTo(0f));
            Assert.That(partial.Size, Is.EqualTo(GridMinimapSpec.DefaultSize));
            Assert.That(partial.Margin, Is.EqualTo(30f));
        }

        [TestCase("{\"size\": 1.5}", "size")]
        [TestCase("{\"size\": -0.1}", "size")]
        [TestCase("{\"margin\": -1}", "margin")]
        [TestCase("{\"scale\": 2}", "scale")]
        public void ABadValueNamesItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => GridMinimapJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void TheSizeKeepsTheMapShapeAlongTheLongerSide()
        {
            var wide = GridMinimapLayout.Size(GridMinimapSpec.Default, 600f, 16, 8);
            Assert.That(wide.X, Is.EqualTo(168f).Within(1e-3f));
            Assert.That(wide.Y, Is.EqualTo(84f).Within(1e-3f));
            Assert.That(GridMinimapLayout.Size(new GridMinimapSpec(0.5f), 600f, 8, 16), Is.EqualTo(new Vector2(150f, 300f)));
            Assert.That(GridMinimapLayout.Size(new GridMinimapSpec(0f), 600f, 8, 8), Is.EqualTo(Vector2.Zero));
            Assert.Throws<ArgumentNullException>(() => GridMinimapLayout.Size(null, 600f, 8, 8));
            Assert.Throws<ArgumentOutOfRangeException>(() => GridMinimapLayout.Size(GridMinimapSpec.Default, 600f, 0, 8));
        }

        [Test]
        public void APointInTheRectPointsAtTheMapWithTheTopRowAtTheTop()
        {
            var min = new Vector2(10f, 10f);
            var size = new Vector2(160f, 80f);

            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(90f, 50f), out var center), Is.True);
            Assert.That(center, Is.EqualTo(new Vector2(8f, 4f)));
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(10f, 10f), out var bottomLeft), Is.True);
            Assert.That(bottomLeft, Is.EqualTo(new Vector2(0f, 8f)));
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(10f, 89.9f), out var topLeft), Is.True);
            Assert.That(topLeft.Y, Is.EqualTo(0.01f).Within(1e-3f));
        }

        [Test]
        public void APointOutsideTheRectOrAnEmptyRectPointsAtNothing()
        {
            var min = new Vector2(10f, 10f);
            var size = new Vector2(160f, 80f);

            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(300f, 50f), out var outside), Is.False);
            Assert.That(outside, Is.EqualTo(Vector2.Zero));
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(170f, 50f), out _), Is.False);
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(50f, 90f), out _), Is.False);
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(9.9f, 50f), out _), Is.False);
            Assert.That(GridMinimapLayout.TryMapPoint(min, Vector2.Zero, 16, 8, min, out _), Is.False);
            Assert.That(GridMinimapLayout.TryMapPoint(min, size, 16, 8, new Vector2(float.NaN, 50f), out _), Is.False);
        }

        [Test]
        public void PixelsRunFromTheBottomRowUp()
        {
            Assert.That(GridMinimapLayout.PixelIndex(16, 8, 0, 0), Is.EqualTo(7 * 16));
            Assert.That(GridMinimapLayout.PixelIndex(16, 8, 15, 7), Is.EqualTo(15));
            Assert.That(GridMinimapLayout.PixelIndex(16, 8, 3, 6), Is.EqualTo(16 + 3));
        }

        [Test]
        public void APixelOutsideTheMapIsRefused()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => GridMinimapLayout.PixelIndex(16, 8, 16, 0)).ParamName, Is.EqualTo("x"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => GridMinimapLayout.PixelIndex(16, 8, 0, -1)).ParamName, Is.EqualTo("y"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => GridMinimapLayout.PixelIndex(0, 8, 0, 0)).ParamName, Is.EqualTo("mapWidth"));
        }
    }
}
