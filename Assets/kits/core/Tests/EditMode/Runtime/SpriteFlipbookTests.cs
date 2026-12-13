using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が走らないので、SpriteFlipbook.Advance に秒を渡して進める。
    public sealed class SpriteFlipbookTests
    {
        private const string _clipsJson =
            "{\"clips\": ["
            + "{\"id\": \"run\", \"framesPerSecond\": 10, \"wrap\": \"Repeat\"},"
            + "{\"id\": \"die\", \"framesPerSecond\": 10, \"wrap\": \"Once\"},"
            + "{\"id\": \"idle\", \"framesPerSecond\": 10, \"wrap\": \"PingPong\"},"
            + "{\"id\": \"blank\", \"framesPerSecond\": 10}]}";

        private readonly List<Object> _created = new List<Object>();

        private SpriteFlipbook _flipbook;
        private SpriteRenderer _renderer;
        private Sprite[] _run;
        private Sprite[] _die;
        private Sprite[] _idle;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("Flipbook");
            _created.Add(go);
            _renderer = go.AddComponent<SpriteRenderer>();
            _flipbook = go.AddComponent<SpriteFlipbook>();
            _flipbook.Clips = Json("Clips", _clipsJson);
            _run = Sprites("run", 4);
            _die = Sprites("die", 4);
            _idle = Sprites("idle", 4);
            _flipbook.SetFrames("run", _run);
            _flipbook.SetFrames("die", _die);
            _flipbook.SetFrames("idle", _idle);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void PlayShowsTheFirstFrameAndAdvanceStepsThroughTheClip()
        {
            Assert.That(_flipbook.Play("run"), Is.True);

            Assert.That(_flipbook.ClipId, Is.EqualTo("run"));
            Assert.That(_renderer.sprite, Is.SameAs(_run[0]));

            _flipbook.Advance(0.25f);
            Assert.That(_flipbook.Frame, Is.EqualTo(2));
            Assert.That(_renderer.sprite, Is.SameAs(_run[2]));

            _flipbook.Advance(0.2f);
            Assert.That(_flipbook.Frame, Is.EqualTo(0), "0.45 s wraps back to the first frame");
            Assert.That(_renderer.sprite, Is.SameAs(_run[0]));
        }

        [Test]
        public void PlayingTheSameIdAgainDoesNotStartOver()
        {
            _flipbook.Play("run");
            _flipbook.Advance(0.25f);

            Assert.That(_flipbook.Play("run"), Is.True);
            Assert.That(_flipbook.Play(" run "), Is.True);

            Assert.That(_flipbook.Frame, Is.EqualTo(2));
            Assert.That(_flipbook.Seconds, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(_renderer.sprite, Is.SameAs(_run[2]));
        }

        [Test]
        public void SwitchingClipsStartsTheNewOneFromItsFirstFrame()
        {
            _flipbook.Play("run");
            _flipbook.Advance(0.25f);

            Assert.That(_flipbook.Play("idle"), Is.True);
            Assert.That(_renderer.sprite, Is.SameAs(_idle[0]));

            _flipbook.Advance(0.45f);
            Assert.That(_renderer.sprite, Is.SameAs(_idle[2]));
        }

        [Test]
        public void AOnceClipStopsOnItsLastFrame()
        {
            _flipbook.Play("die");
            _flipbook.Advance(0.35f);

            Assert.That(_renderer.sprite, Is.SameAs(_die[3]));
            Assert.That(_flipbook.IsDone, Is.False);

            for (var i = 0; i < 100; i++)
            {
                _flipbook.Advance(0.1f);
            }

            Assert.That(_renderer.sprite, Is.SameAs(_die[3]));
            Assert.That(_flipbook.IsDone, Is.True);
        }

        [Test]
        public void AnUnknownIdKeepsTheCurrentClipAndLogsOnce()
        {
            _flipbook.Play("run");
            _flipbook.Advance(0.15f);

            LogAssert.Expect(LogType.Warning, "[Flipbook] no clip 'jump' was found; keeping the current one");
            Assert.That(_flipbook.Play("jump"), Is.False);
            Assert.That(_flipbook.Play("jump"), Is.False);

            Assert.That(_flipbook.ClipId, Is.EqualTo("run"));
            Assert.That(_renderer.sprite, Is.SameAs(_run[1]));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AClipWithFramesButNoDataRepeatsAtTheDefaultPace()
        {
            var walk = Sprites("walk", 4);
            _flipbook.SetFrames("walk", walk);

            Assert.That(_flipbook.Play("walk"), Is.True);
            Assert.That(_flipbook.Clip.FramesPerSecond, Is.EqualTo(12f));

            // 12 コマ毎秒で 0.5 秒は 6 コマ目、4 コマの繰り返しで 2 番。
            _flipbook.Advance(0.5f);
            Assert.That(_renderer.sprite, Is.SameAs(walk[2]));
        }

        [Test]
        public void AnEmptyClipLeavesTheSpriteAlone()
        {
            _flipbook.Play("run");

            Assert.That(_flipbook.Play("blank"), Is.True, "the clip is in the data even without frames");
            _flipbook.Advance(0.3f);

            Assert.That(_renderer.sprite, Is.SameAs(_run[0]));
            Assert.That(_flipbook.Frame, Is.EqualTo(-1));
            Assert.That(_flipbook.IsDone, Is.False);
        }

        [Test]
        public void WithoutASpriteRendererNothingHappens()
        {
            var go = new GameObject("NoRenderer");
            _created.Add(go);
            var bare = go.AddComponent<SpriteFlipbook>();
            bare.SetFrames("run", _run);

            Assert.That(bare.Play("run"), Is.True);
            Assert.DoesNotThrow(() => bare.Advance(0.3f));
            Assert.That(bare.Frame, Is.EqualTo(-1));
        }

        [Test]
        public void ReplacingTheFramesOfTheCurrentClipShowsThemAtOnce()
        {
            _flipbook.Play("run");
            _flipbook.Advance(0.15f);
            var other = Sprites("run2", 4);

            _flipbook.SetFrames("run", other);

            Assert.That(_renderer.sprite, Is.SameAs(other[1]));
            Assert.That(_flipbook.Frames.Count, Is.EqualTo(3));
        }

        [Test]
        public void BrokenClipDataFallsBackToTheDefaultsWithAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Flipbook\] flipbook JSON 'Broken' .*; using the built-in defaults$"));
            _flipbook.Clips = Json("Broken", "{\"clips\": [{\"id\": \"run\", \"framesPerSecond\": 0}]}");

            Assert.That(_flipbook.Specs, Is.Empty);
            Assert.That(_flipbook.Play("run"), Is.True);
            Assert.That(_flipbook.Clip.FramesPerSecond, Is.EqualTo(12f));
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _flipbook.Advance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _flipbook.Advance(float.NaN));
            Assert.Throws<ArgumentException>(() => _flipbook.SetFrames(" ", _run));
            Assert.Throws<ArgumentNullException>(() => _flipbook.SetFrames("run", null));
        }

        private TextAsset Json(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _created.Add(asset);
            return asset;
        }

        private Sprite[] Sprites(string name, int count)
        {
            var sprites = new Sprite[count];
            for (var i = 0; i < count; i++)
            {
                var texture = new Texture2D(2, 2);
                _created.Add(texture);
                sprites[i] = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
                sprites[i].name = name + i;
                _created.Add(sprites[i]);
            }

            return sprites;
        }
    }
}
