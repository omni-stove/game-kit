using System;
using System.Text.RegularExpressions;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class SaveThumbnailCaptureTests
    {
        [Test]
        public void ShrinksByAveragingEachBlock()
        {
            var source = new[]
            {
                new Color32(10, 0, 0, 255), new Color32(20, 0, 0, 255), new Color32(100, 0, 0, 255), new Color32(200, 0, 0, 255),
                new Color32(30, 0, 0, 255), new Color32(41, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(100, 0, 0, 255),
            };

            var shrunk = SaveThumbnailCapture.Shrink(source, 4, 2, 2, 1);

            Assert.That(shrunk.Length, Is.EqualTo(2));
            Assert.That(shrunk[0].r, Is.EqualTo(25));
            Assert.That(shrunk[1].r, Is.EqualTo(100));
            Assert.That(shrunk[0].a, Is.EqualTo(255));
        }

        [Test]
        public void CropsTheCenterOfAWiderScreen()
        {
            var source = new[]
            {
                new Color32(255, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(255, 0, 0, 255),
                new Color32(255, 0, 0, 255), new Color32(0, 0, 40, 255), new Color32(0, 0, 0, 255), new Color32(255, 0, 0, 255),
            };

            var shrunk = SaveThumbnailCapture.Shrink(source, 4, 2, 1, 1);

            Assert.That(shrunk.Length, Is.EqualTo(1));
            Assert.That(shrunk[0].r, Is.EqualTo(0));
            Assert.That(shrunk[0].b, Is.EqualTo(10));
        }

        [Test]
        public void CropsTheCenterOfATallerScreen()
        {
            var source = new[]
            {
                new Color32(255, 0, 0, 255),
                new Color32(0, 60, 0, 255),
                new Color32(255, 0, 0, 255),
            };

            var shrunk = SaveThumbnailCapture.Shrink(source, 1, 3, 1, 1);

            Assert.That(shrunk[0].r, Is.EqualTo(0));
            Assert.That(shrunk[0].g, Is.EqualTo(60));
        }

        [Test]
        public void ASmallerScreenIsEnlargedWithoutBlending()
        {
            var source = new[] { new Color32(1, 2, 3, 4) };

            var shrunk = SaveThumbnailCapture.Shrink(source, 1, 1, 2, 2);

            Assert.That(shrunk, Is.EqualTo(new[] { source[0], source[0], source[0], source[0] }));
        }

        [Test]
        public void RefusesSizesThatDoNotMatch()
        {
            var source = new Color32[4];

            Assert.Throws<ArgumentException>(() => SaveThumbnailCapture.Shrink(source, 3, 2, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveThumbnailCapture.Shrink(source, 2, 2, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveThumbnailCapture.Shrink(source, 2, 2, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveThumbnailCapture.Shrink(Array.Empty<Color32>(), 0, 0, 1, 1));
            Assert.Throws<ArgumentNullException>(() => SaveThumbnailCapture.Shrink(null, 1, 1, 1, 1));
        }

        [Test]
        public void EncodesAPngOfTheGivenSizeThatTheSlotInfoTakes()
        {
            var source = new Texture2D(8, 4, TextureFormat.RGBA32, false);
            var decoded = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[8 * 4];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(200, 100, 50, 255);
                }

                source.SetPixels32(pixels);
                source.Apply(false);

                var png = SaveThumbnailCapture.EncodePng(source, 4, 2);

                Assert.That(SaveSlotInfo.IsPng(png), Is.True);
                Assert.That(decoded.LoadImage(png), Is.True);
                Assert.That(decoded.width, Is.EqualTo(4));
                Assert.That(decoded.height, Is.EqualTo(2));
                Assert.That(decoded.GetPixels32()[0], Is.EqualTo(new Color32(200, 100, 50, 255)));

                var info = new SaveSlotInfo(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc), 0, string.Empty, png);
                var read = SaveSlotInfoJson.FromJson(SaveSlotInfoJson.ToJson(info));
                Assert.That(read.CopyThumbnailPng(), Is.EqualTo(png));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(decoded);
            }
        }

        [Test]
        public void ReadsTheSizeFromTuning()
        {
            var spec = SaveThumbnailCapture.ReadSpec("{\"width\": 160, \"height\": 90}", "save-thumbnail");

            Assert.That(spec.Width, Is.EqualTo(160));
            Assert.That(spec.Height, Is.EqualTo(90));
            Assert.That(new SaveThumbnailCapture(spec).Spec, Is.SameAs(spec));
        }

        [Test]
        public void ACancelledCaptureTakesNoPicture()
        {
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();

            var capture = new SaveThumbnailCapture().CaptureAsync(cancel.Token);

            Assert.That(capture.GetAwaiter().IsCompleted, Is.True);
            Assert.Catch<OperationCanceledException>(() => capture.GetAwaiter().GetResult());
        }

        [Test]
        public void NoTuningUsesTheDefaultSize()
        {
            Assert.That(SaveThumbnailCapture.ReadSpec(null, "save-thumbnail"), Is.SameAs(SaveThumbnailSpec.Default));
            Assert.That(new SaveThumbnailCapture().Spec, Is.SameAs(SaveThumbnailSpec.Default));
        }

        [Test]
        public void BrokenTuningLogsAndUsesTheDefaultSize()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[SaveThumbnail\] .*; using the built-in defaults$", RegexOptions.Singleline));

            var spec = SaveThumbnailCapture.ReadSpec("{\"width\": 0}", "save-thumbnail");

            Assert.That(spec, Is.SameAs(SaveThumbnailSpec.Default));
        }
    }
}
