using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NoiseImageTests
    {
        [TestCase(-1f, (byte)0)]
        [TestCase(1f, (byte)255)]
        [TestCase(0f, (byte)128)]
        [TestCase(-3f, (byte)0)]
        [TestCase(2.5f, (byte)255)]
        [TestCase(float.NaN, (byte)0)]
        public void ValuesMapFromLowToHigh(float value, byte expected)
        {
            Assert.That(NoiseImage.ToByte(value, -1f, 1f), Is.EqualTo(expected));
        }

        [Test]
        public void TheRowsGoUpFromTheOrigin()
        {
            var field = new NoiseField(new NoiseSpec(4, new NoiseBasisSpec(NoiseType.Perlin, 0.05f)));
            var area = new NoisePreviewArea(3, 2, 10f, -20f, 2.5f);

            var pixels = NoiseImage.Gray(field, area);

            Assert.That(pixels.Length, Is.EqualTo(6));
            for (var row = 0; row < 2; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    var expected = NoiseImage.ToByte(field.Sample(10f + (column * 2.5f), -20f + (row * 2.5f)), -1f, 1f);
                    Assert.That(pixels[(row * 3) + column], Is.EqualTo(expected));
                }
            }
        }

        [Test]
        public void ASliceSamplesTheNoiseIn3D()
        {
            var field = new NoiseField(new NoiseSpec(4, new NoiseBasisSpec(NoiseType.OpenSimplex2, 0.05f)));
            var area = new NoisePreviewArea(2, 1, 0f, 0f, 7f, true, 13f, -0.5f, 0.5f);

            var pixels = NoiseImage.Gray(field, area);

            Assert.That(pixels[1], Is.EqualTo(NoiseImage.ToByte(field.Sample(7f, 0f, 13f), -0.5f, 0.5f)));
        }

        [Test]
        public void TheValueAtTheOriginIsTheValueNoiseOfTheOriginal()
        {
            // 元の Value ノイズのシード 1 の原点の値 0.4988906 は (0.4988906 + 1) / 2 * 255 = 191.1 なので 191。
            var field = new NoiseField(new NoiseSpec(1, new NoiseBasisSpec(NoiseType.Value)));

            Assert.That(NoiseImage.Gray(field, new NoisePreviewArea(1, 1))[0], Is.EqualTo((byte)191));
        }

        [Test]
        public void TheDefaultAreaIsA256SquareFromMinusOneToOne()
        {
            var area = NoisePreviewArea.Default;

            Assert.That(area.Width, Is.EqualTo(256));
            Assert.That(area.Height, Is.EqualTo(256));
            Assert.That(area.OriginX, Is.EqualTo(0f));
            Assert.That(area.OriginY, Is.EqualTo(0f));
            Assert.That(area.UnitsPerPixel, Is.EqualTo(1f));
            Assert.That(area.Slice3D, Is.False);
            Assert.That(area.Low, Is.EqualTo(-1f));
            Assert.That(area.High, Is.EqualTo(1f));
        }

        [Test]
        public void AWrongAreaIsRejected()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NoisePreviewArea(0, 4)).ParamName, Is.EqualTo("width"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NoisePreviewArea(4, NoisePreviewArea.MaxSize + 1)).ParamName, Is.EqualTo("height"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NoisePreviewArea(unitsPerPixel: 0f)).ParamName, Is.EqualTo("unitsPerPixel"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NoisePreviewArea(low: 1f, high: 1f)).ParamName, Is.EqualTo("high"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NoisePreviewArea(originX: float.NaN)).ParamName, Is.EqualTo("originX"));
        }

        [Test]
        public void NullsAreRejected()
        {
            var field = new NoiseField(NoiseSpec.Default);

            Assert.Throws<ArgumentNullException>(() => NoiseImage.Gray(null, NoisePreviewArea.Default));
            Assert.Throws<ArgumentNullException>(() => NoiseImage.Gray(field, null));
        }
    }
}
