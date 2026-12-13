using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class NoiseSettingTests
    {
        private const string _ridgedWarp =
            "{\"seed\": 21, \"root\": {\"type\": \"DomainWarp\", \"amplitude\": 40, \"frequency\": 0.004,"
            + " \"source\": {\"type\": \"Ridged\", \"octaves\": 5, \"source\": {\"type\": \"OpenSimplex2\", \"frequency\": 0.008}}}}";

        private readonly List<Object> _objects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }

            _objects.Clear();
        }

        [Test]
        public void WithoutJsonTheDefaultSpecIsUsed()
        {
            var setting = Setting(null);

            Assert.That(setting.SpecJson, Is.Null);
            Assert.That(setting.Spec, Is.SameAs(NoiseSpec.Default));
            Assert.That(setting.ReadSpec(), Is.SameAs(NoiseSpec.Default));
            Assert.That(setting.CreateField().Sample(10f, 20f), Is.EqualTo(new NoiseField(NoiseSpec.Default).Sample(10f, 20f)));
        }

        [Test]
        public void TheJsonDecidesTheCombination()
        {
            var setting = Setting(Json("ridged-warp", _ridgedWarp));

            var spec = setting.Spec;
            Assert.That(spec.Seed, Is.EqualTo(21));
            Assert.That(spec.Root.Kind, Is.EqualTo(NoiseNodeKind.DomainWarp));
            Assert.That(((NoiseWarpSpec)spec.Root).Source.Kind, Is.EqualTo(NoiseNodeKind.Ridged));
            Assert.That(setting.Spec, Is.SameAs(spec), "the spec is read once");

            var expected = new NoiseField(NoiseJson.Parse(_ridgedWarp, "ridged-warp"));
            var field = setting.CreateField();
            Assert.That(field.Sample(123f, -45f), Is.EqualTo(expected.Sample(123f, -45f)));
            Assert.That(field.Sample(123f, -45f, 6f), Is.EqualTo(expected.Sample(123f, -45f, 6f)));
        }

        [Test]
        public void ReplacingTheJsonReadsItAgain()
        {
            var setting = Setting(Json("first", _ridgedWarp));
            Assert.That(setting.Spec.Seed, Is.EqualTo(21));

            setting.SpecJson = Json("second", "{\"seed\": 5, \"root\": {\"type\": \"Perlin\"}}");

            Assert.That(setting.Spec.Seed, Is.EqualTo(5));
            Assert.That(setting.Spec.Root.Kind, Is.EqualTo(NoiseNodeKind.Perlin));
        }

        [Test]
        public void WrongJsonIsLoggedAndTheDefaultIsUsed()
        {
            var setting = Setting(Json("broken", "{\"root\": {\"type\": \"Ridged\"}}"));

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Noise\] .*broken.*root\.source.*using the built-in defaults"));
            Assert.That(setting.Spec, Is.SameAs(NoiseSpec.Default));
        }

        [Test]
        public void ReadSpecThrowsOnWrongJsonSoABakeStops()
        {
            var setting = Setting(Json("broken", "{\"root\": {\"type\": \"FBm\", \"octaves\": 0, \"source\": {\"type\": \"Value\"}}}"));

            var e = Assert.Throws<TuningJsonException>(() => setting.ReadSpec());

            Assert.That(e.SourceName, Is.EqualTo("broken"));
            Assert.That(e.Item, Is.EqualTo("root.octaves"));
        }

        [Test]
        public void ReadSpecReadsTheCurrentText()
        {
            var setting = Setting(Json("ridged-warp", _ridgedWarp));

            var first = setting.ReadSpec();
            var second = setting.ReadSpec();

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.Seed, Is.EqualTo(first.Seed));
        }

        [Test]
        public void ThePreviewAreaStartsAsTheDefault()
        {
            var area = Setting(null).PreviewArea;

            Assert.That(area.Width, Is.EqualTo(NoisePreviewArea.DefaultSize));
            Assert.That(area.Height, Is.EqualTo(NoisePreviewArea.DefaultSize));
            Assert.That(area.OriginX, Is.EqualTo(0f));
            Assert.That(area.OriginY, Is.EqualTo(0f));
            Assert.That(area.UnitsPerPixel, Is.EqualTo(NoisePreviewArea.DefaultUnitsPerPixel));
            Assert.That(area.Slice3D, Is.False);
            Assert.That(area.Depth, Is.EqualTo(0f));
            Assert.That(area.Low, Is.EqualTo(-1f));
            Assert.That(area.High, Is.EqualTo(1f));
        }

        [Test]
        public void ThePreviewAreaFollowsTheSetting()
        {
            var setting = Setting(null);
            setting.PreviewWidth = 64;
            setting.PreviewHeight = 32;
            setting.PreviewOrigin = new Vector2(100f, -50f);
            setting.PreviewUnitsPerPixel = 4f;
            setting.PreviewSlice3D = true;
            setting.PreviewDepth = 12f;
            setting.PreviewRange = new Vector2(-0.5f, 0.75f);

            var area = setting.PreviewArea;

            Assert.That(area.Width, Is.EqualTo(64));
            Assert.That(area.Height, Is.EqualTo(32));
            Assert.That(area.OriginX, Is.EqualTo(100f));
            Assert.That(area.OriginY, Is.EqualTo(-50f));
            Assert.That(area.UnitsPerPixel, Is.EqualTo(4f));
            Assert.That(area.Slice3D, Is.True);
            Assert.That(area.Depth, Is.EqualTo(12f));
            Assert.That(area.Low, Is.EqualTo(-0.5f));
            Assert.That(area.High, Is.EqualTo(0.75f));
        }

        [Test]
        public void AWrongPreviewAreaIsRejected()
        {
            var setting = Setting(null);
            setting.PreviewRange = new Vector2(1f, -1f);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = setting.PreviewArea);
        }

        [Test]
        public void TheLogTagIsNoise()
        {
            Assert.That(NoiseSetting.LogTag, Is.EqualTo("[Noise]"));
        }

        private NoiseSetting Setting(TextAsset json)
        {
            var setting = ScriptableObject.CreateInstance<NoiseSetting>();
            setting.name = "NoiseSettingTests";
            setting.SpecJson = json;
            _objects.Add(setting);
            return setting;
        }

        private TextAsset Json(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _objects.Add(asset);
            return asset;
        }
    }
}
