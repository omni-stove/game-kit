using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class KitStartupTests
    {
        private const string Tag = "[Kit]";
        private const string InputPath = "Kit/input";

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void TheInputIsLoadedThroughTheGivenReader()
        {
            var input = Text("input", "{ \"maps\": [] }");

            var loaded = KitStartup.TryLoadControls(input, Tag, InputPath, json => new Loaded(json), out var controls);

            Assert.That(loaded, Is.True);
            Assert.That(controls.Json, Is.EqualTo("{ \"maps\": [] }"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AMissingInputIsLoggedWithTheKitTag()
        {
            LogAssert.Expect(LogType.Error, "[Kit] no input actions at Resources/Kit/input.json; the game cannot be played");

            var loaded = KitStartup.TryLoadControls<Loaded>(null, Tag, InputPath, json => throw new InvalidOperationException("not called"), out var controls);

            Assert.That(loaded, Is.False);
            Assert.That(controls, Is.Null);
        }

        [Test]
        public void ARefusedInputIsLoggedWithItsNameAndReason()
        {
            var input = Text("my-input", "{}");
            LogAssert.Expect(LogType.Error, "[Kit] the input actions 'my-input' could not be used: no map");

            var loaded = KitStartup.TryLoadControls<Loaded>(input, Tag, InputPath, json => throw new ArgumentException("no map"), out var controls);

            Assert.That(loaded, Is.False);
            Assert.That(controls, Is.Null);
        }

        [Test]
        public void BrokenJsonIsLoggedToo()
        {
            var input = Text("broken", "not json");
            LogAssert.Expect(LogType.Error, "[Kit] the input actions 'broken' could not be used: bad json");

            Assert.That(KitStartup.TryLoadControls<Loaded>(input, Tag, InputPath, json => throw new FormatException("bad json"), out _), Is.False);
        }

        [Test]
        public void AnyOtherErrorIsNotSwallowed()
        {
            var input = Text("input", "{}");

            Assert.Throws<InvalidOperationException>(
                () => KitStartup.TryLoadControls<Loaded>(input, Tag, InputPath, json => throw new InvalidOperationException("bug"), out _));
        }

        [Test]
        public void AReaderThatGivesNothingIsRefused()
        {
            var input = Text("empty", "{}");
            LogAssert.Expect(LogType.Error, "[Kit] the input actions 'empty' could not be used: nothing was read");

            Assert.That(KitStartup.TryLoadControls<Loaded>(input, Tag, InputPath, json => null, out _), Is.False);
        }

        [Test]
        public void TheTagAndTheReaderAreRequired()
        {
            var input = Text("input", "{}");

            Assert.Throws<ArgumentNullException>(() => KitStartup.TryLoadControls(input, null, InputPath, json => new Loaded(json), out _));
            Assert.Throws<ArgumentNullException>(() => KitStartup.TryLoadControls<Loaded>(input, Tag, InputPath, null, out _));
        }

        [Test]
        public void TheAudioIsAddedOnceAsA2DSourceThatDoesNotPlayOnAwake()
        {
            var host = Track(new GameObject("Host"));

            var audio = KitStartup.EnsureAudio(host);

            Assert.That(audio.gameObject, Is.SameAs(host));
            Assert.That(audio.playOnAwake, Is.False);
            Assert.That(audio.spatialBlend, Is.EqualTo(0f));
            Assert.That(KitStartup.EnsureAudio(host), Is.SameAs(audio));
            Assert.That(host.GetComponents<AudioSource>(), Has.Length.EqualTo(1));
        }

        [Test]
        public void ASourceAlreadyOnTheHostIsKeptAsItIs()
        {
            var host = Track(new GameObject("Host"));
            var placed = host.AddComponent<AudioSource>();
            placed.spatialBlend = 1f;

            Assert.That(KitStartup.EnsureAudio(host), Is.SameAs(placed));
            Assert.That(placed.spatialBlend, Is.EqualTo(1f));
            Assert.Throws<ArgumentNullException>(() => KitStartup.EnsureAudio(null));
        }

        [Test]
        public void AWiredCameraIsUsedAndNotTouched()
        {
            var wired = Track(new GameObject("Wired")).AddComponent<Camera>();
            var created = false;

            var camera = KitStartup.EnsureCamera(wired, _ => created = true);

            Assert.That(camera, Is.SameAs(wired));
            Assert.That(created, Is.False);
        }

        [Test]
        public void WithoutAnyCameraOneIsMadeAndHandedToTheCaller()
        {
            if (Camera.main != null)
            {
                Assert.Ignore("the open scene has a main camera");
            }

            Camera handed = null;

            var camera = KitStartup.EnsureCamera(null, made => handed = made);
            Track(camera.gameObject);

            Assert.That(camera, Is.Not.Null);
            Assert.That(handed, Is.SameAs(camera));
            Assert.That(camera.name, Is.EqualTo(SceneCamera.DefaultObjectName));
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private GameObject Track(GameObject made)
        {
            _made.Add(made);
            return made;
        }

        private sealed class Loaded
        {
            public Loaded(string json)
            {
                Json = json;
            }

            public string Json { get; }
        }
    }
}
