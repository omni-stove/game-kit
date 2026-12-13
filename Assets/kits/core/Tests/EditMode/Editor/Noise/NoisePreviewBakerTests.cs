using System;
using System.IO;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Editor.Tests
{
    public sealed class NoisePreviewBakerTests
    {
        private NoiseSetting _setting;
        private TextAsset _json;
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _setting = ScriptableObject.CreateInstance<NoiseSetting>();
            _setting.PreviewWidth = 8;
            _setting.PreviewHeight = 4;
            _directory = Path.Combine(Path.GetTempPath(), "NoisePreviewBakerTests-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_setting);
            if (_json != null)
            {
                Object.DestroyImmediate(_json);
            }

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void TheMenuAndTheLogTagKeepTheirNames()
        {
            Assert.That(NoisePreviewBaker.MenuPath, Is.EqualTo("Tools/Game Kit/Noise/Bake Preview"));
            Assert.That(NoisePreviewBaker.LogTag, Is.EqualTo("[Noise]"));
            Assert.That(NoisePreviewBaker.SettingArgument, Is.EqualTo("-noiseSetting"));
            Assert.That(NoisePreviewBaker.OutArgument, Is.EqualTo("-noiseOut"));
        }

        [Test]
        public void BakeWritesAPngOfThePreviewSizeAndLogsThePath()
        {
            var path = Path.Combine(_directory, "nested", "preview.png").Replace('\\', '/');

            LogAssert.Expect(LogType.Log, new Regex(@"^\[Noise\] Wrote .*preview\.png \(8x4\)"));
            Assert.That(NoisePreviewBaker.Bake(_setting, path), Is.EqualTo(path));

            var png = File.ReadAllBytes(path);
            var texture = new Texture2D(1, 1);
            try
            {
                Assert.That(texture.LoadImage(png), Is.True);
                Assert.That(texture.width, Is.EqualTo(8));
                Assert.That(texture.height, Is.EqualTo(4));

                var expected = NoiseImage.Gray(new NoiseField(NoiseSpec.Default), _setting.PreviewArea);
                var pixels = texture.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                {
                    Assert.That(pixels[i].r, Is.EqualTo(expected[i]), "pixel " + i);
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ChangingTheJsonChangesThePicture()
        {
            var path = Path.Combine(_directory, "preview.png").Replace('\\', '/');
            _setting.PreviewWidth = 32;
            _setting.PreviewHeight = 32;

            LogAssert.Expect(LogType.Log, new Regex(@"^\[Noise\] Wrote "));
            NoisePreviewBaker.Bake(_setting, path);
            var before = File.ReadAllBytes(path);

            _json = new TextAsset("{\"root\": {\"type\": \"Ridged\", \"source\": {\"type\": \"Cellular\", \"frequency\": 0.1}}}") { name = "ridged" };
            _setting.SpecJson = _json;
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Noise\] Wrote "));
            NoisePreviewBaker.Bake(_setting, path);

            Assert.That(File.ReadAllBytes(path), Is.Not.EqualTo(before));
        }

        [Test]
        public void WrongJsonStopsTheBakeWithoutWriting()
        {
            var path = Path.Combine(_directory, "preview.png").Replace('\\', '/');
            _json = new TextAsset("{\"root\": {\"type\": \"Perlin\", \"octaves\": 3}}") { name = "wrong" };
            _setting.SpecJson = _json;

            var e = Assert.Throws<TuningJsonException>(() => NoisePreviewBaker.Bake(_setting, path));

            Assert.That(e.Item, Is.EqualTo("root.octaves"));
            Assert.That(File.Exists(path), Is.False);
        }

        [TestCase("Assets/Noise/Mountains.asset", "Assets/Noise/Mountains.png")]
        [TestCase("Assets/Noise.v2/Mountains", "Assets/Noise.v2/Mountains.png")]
        [TestCase("Assets/a.b.asset", "Assets/a.b.png")]
        public void ThePreviewGoesNextToTheSetting(string assetPath, string expected)
        {
            Assert.That(NoisePreviewBaker.OutPathFor(assetPath), Is.EqualTo(expected));
        }

        [Test]
        public void AnUnsavedSettingHasNoDefaultPlace()
        {
            Assert.Throws<ArgumentException>(() => NoisePreviewBaker.DefaultOutPath(_setting));
        }

        [TestCase("")]
        [TestCase("Assets/preview.jpg")]
        [TestCase("Assets/../preview.png")]
        public void AWrongOutPathIsRejected(string path)
        {
            Assert.Throws<ArgumentException>(() => NoisePreviewBaker.ValidateOutPath(path));
        }

        [Test]
        public void TheCommandLineOptionsAreRead()
        {
            var args = new[] { "Unity", "-batchmode", "-noiseSetting", "Assets\\Noise\\Mountains.asset", "-noiseOut", "Builds/m.png" };

            Assert.That(NoisePreviewBaker.ReadOption(args, NoisePreviewBaker.SettingArgument), Is.EqualTo("Assets/Noise/Mountains.asset"));
            Assert.That(NoisePreviewBaker.ReadOption(args, NoisePreviewBaker.OutArgument), Is.EqualTo("Builds/m.png"));
            Assert.That(NoisePreviewBaker.ReadOption(new[] { "Unity" }, NoisePreviewBaker.OutArgument), Is.Null);
            Assert.Throws<ArgumentException>(() => NoisePreviewBaker.ReadOption(new[] { "-noiseSetting", "-quit" }, NoisePreviewBaker.SettingArgument));
            Assert.Throws<ArgumentException>(
                () => NoisePreviewBaker.ReadOption(new[] { "-noiseSetting", "a.asset", "-noiseSetting", "b.asset" }, NoisePreviewBaker.SettingArgument));
        }

        [Test]
        public void OnlyNoiseSettingsInTheSelectionAreBaked()
        {
            var other = ScriptableObject.CreateInstance<NoiseSetting>();
            try
            {
                var selected = NoisePreviewBaker.SelectedSettings(new Object[] { _setting, null, other, _setting });

                Assert.That(selected, Is.EqualTo(new[] { _setting, other }));
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void EncodePngChecksThePixelCount()
        {
            Assert.Throws<ArgumentException>(() => NoisePreviewBaker.EncodePng(new byte[3], 2, 2));
        }
    }
}
