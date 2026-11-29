using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SceneTransitionJsonTests
    {
        private const string _source = "scene-transition.json";

        private static readonly string[] _expectedItemNames = { "fadeOutSeconds", "fadeInSeconds", "minimumLoadingSeconds", "scenes" };
        private static readonly string[] _expectedSceneItemNames = { "id", "scenePath" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = SceneTransitionJson.Parse(
                "{\"fadeOutSeconds\": 0.5, \"fadeInSeconds\": 0.25, \"minimumLoadingSeconds\": 2,"
                + " \"scenes\": [{\"id\": \"title\", \"scenePath\": \"Assets/Scenes/Title.unity\"},"
                + " {\"id\": \"arena\", \"scenePath\": \"Assets/Scenes/Arena.unity\"}]}",
                _source);

            Assert.That(spec.FadeOutSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.FadeInSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.MinimumLoadingSeconds, Is.EqualTo(2f));
            Assert.That(spec.Scenes.Count, Is.EqualTo(2));
            Assert.That(spec.Scenes[0].Id, Is.EqualTo("title"));
            Assert.That(spec.Scenes[0].ScenePath, Is.EqualTo("Assets/Scenes/Title.unity"));
            Assert.That(spec.Find("arena").ScenePath, Is.EqualTo("Assets/Scenes/Arena.unity"));
            Assert.That(spec.Find("Arena"), Is.Null, "ids are matched exactly");
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = SceneTransitionJson.Parse("{}", _source);
            var noScenes = SceneTransitionJson.Parse("{\"scenes\": []}", _source);
            var partial = SceneTransitionJson.Parse("{\"minimumLoadingSeconds\": 0}", _source);

            Assert.That(empty.FadeOutSeconds, Is.EqualTo(0.3f));
            Assert.That(empty.FadeInSeconds, Is.EqualTo(0.3f));
            Assert.That(empty.MinimumLoadingSeconds, Is.EqualTo(1f));
            Assert.That(empty.Scenes, Is.Empty);
            Assert.That(noScenes.Scenes, Is.Empty);
            Assert.That(partial.MinimumLoadingSeconds, Is.EqualTo(0f));
            Assert.That(partial.FadeOutSeconds, Is.EqualTo(0.3f));
        }

        [Test]
        public void TheDefaultSpecHoldsTheDefaultConstants()
        {
            var spec = SceneTransitionSpec.Default;

            Assert.That(spec.FadeOutSeconds, Is.EqualTo(SceneTransitionSpec.DefaultFadeOutSeconds));
            Assert.That(spec.FadeInSeconds, Is.EqualTo(SceneTransitionSpec.DefaultFadeInSeconds));
            Assert.That(spec.MinimumLoadingSeconds, Is.EqualTo(SceneTransitionSpec.DefaultMinimumLoadingSeconds));
            Assert.That(spec.Scenes, Is.SameAs(SceneTransitionSpec.DefaultScenes));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(SceneTransitionJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(SceneTransitionJson.SceneItemNames, Is.EqualTo(_expectedSceneItemNames));
            Assert.That(SceneTransitionJson.ResourcePath, Is.EqualTo("Tuning/scene-transition"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var fadeOut = Reject("{\"fadeOutSeconds\": -0.1}");
            var fadeIn = Reject("{\"fadeInSeconds\": -1}");
            var minimum = Reject("{\"minimumLoadingSeconds\": -2}");
            var noId = Reject("{\"scenes\": [{\"scenePath\": \"Assets/Scenes/Arena.unity\"}]}");
            var blankId = Reject("{\"scenes\": [{\"id\": \" \", \"scenePath\": \"Assets/Scenes/Arena.unity\"}]}");
            var noPath = Reject("{\"scenes\": [{\"id\": \"arena\"}]}");
            var blankPath = Reject("{\"scenes\": [{\"id\": \"arena\", \"scenePath\": \"\"}]}");
            var twice = Reject(
                "{\"scenes\": [{\"id\": \"arena\", \"scenePath\": \"Assets/Scenes/Arena.unity\"},"
                + " {\"id\": \"arena\", \"scenePath\": \"Assets/Scenes/Arena2.unity\"}]}");

            Assert.That(fadeOut.SourceName, Is.EqualTo(_source));
            Assert.That(fadeOut.Item, Is.EqualTo("fadeOutSeconds"));
            Assert.That(fadeOut.Message, Does.StartWith("scene transition JSON 'scene-transition.json' item 'fadeOutSeconds' is invalid: "));
            Assert.That(fadeOut.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(fadeIn.Item, Is.EqualTo("fadeInSeconds"));
            Assert.That(minimum.Item, Is.EqualTo("minimumLoadingSeconds"));
            Assert.That(noId.Item, Is.EqualTo("scenes[0].id"));
            Assert.That(blankId.Item, Is.EqualTo("scenes[0].id"));
            Assert.That(noPath.Item, Is.EqualTo("scenes[0].scenePath"));
            Assert.That(blankPath.Item, Is.EqualTo("scenes[0].scenePath"));
            Assert.That(twice.Item, Is.EqualTo("scenes"));
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Reject("{\"fadeSeconds\": 0.5}");
            var unknownInScene = Reject("{\"scenes\": [{\"id\": \"arena\", \"scenePath\": \"Assets/Scenes/Arena.unity\", \"name\": \"Arena\"}]}");
            var wrongType = Reject("{\"fadeInSeconds\": \"slow\"}");
            var notAList = Reject("{\"scenes\": {\"id\": \"arena\"}}");
            var nullItem = Reject("{\"minimumLoadingSeconds\": null}");
            var broken = Reject("{\"fadeInSeconds\": ");
            var notObject = Reject("[1]");

            Assert.That(unknown.Item, Is.EqualTo("fadeSeconds"));
            Assert.That(unknown.Message, Does.Contain("minimumLoadingSeconds"), "lists the known items");
            Assert.That(unknownInScene.Item, Is.EqualTo("scenes[0].name"));
            Assert.That(wrongType.Item, Is.EqualTo("fadeInSeconds"));
            Assert.That(notAList.Item, Is.EqualTo("scenes"));
            Assert.That(nullItem.Item, Is.EqualTo("minimumLoadingSeconds"));
            Assert.That(broken.Item, Is.Null);
            Assert.That(broken.SourceName, Is.EqualTo(_source));
            Assert.That(notObject.Item, Is.Null);
            Assert.That(
                Assert.Throws<TuningJsonException>(() => SceneTransitionJson.Parse("{\"x\": 1}", null)).SourceName,
                Is.EqualTo("(unnamed scene transition JSON)"));
            Assert.Throws<ArgumentNullException>(() => SceneTransitionJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SceneTransitionSpec(fadeOutSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SceneTransitionSpec(fadeInSeconds: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SceneTransitionSpec(minimumLoadingSeconds: -1f));
            Assert.Throws<ArgumentException>(() => _ = new SceneTransitionSpec(scenes: new SceneEntry[] { null }));
            Assert.Throws<ArgumentException>(() => _ = new SceneEntry("arena", " "));
            Assert.Throws<ArgumentException>(() => _ = new SceneEntry(null, "Assets/Scenes/Arena.unity"));
        }

        [Test]
        public void TheSpecKeepsItsOwnCopyOfTheScenes()
        {
            var scenes = new[] { new SceneEntry(" arena ", " Assets/Scenes/Arena.unity ") };
            var spec = new SceneTransitionSpec(scenes: scenes);

            scenes[0] = new SceneEntry("title", "Assets/Scenes/Title.unity");

            Assert.That(spec.Scenes.Count, Is.EqualTo(1));
            Assert.That(spec.Scenes[0].Id, Is.EqualTo("arena"));
            Assert.That(spec.Scenes[0].ScenePath, Is.EqualTo("Assets/Scenes/Arena.unity"));
        }

        [Test]
        public void WithoutAScreenNothingIsWaitedFor()
        {
            var spec = new SceneTransitionSpec(0.5f, 0.5f, 2f, new[] { new SceneEntry("arena", "Assets/Scenes/Arena.unity") });

            var instant = spec.WithoutScreen();

            Assert.That(instant.FadeOutSeconds, Is.EqualTo(0f));
            Assert.That(instant.FadeInSeconds, Is.EqualTo(0f));
            Assert.That(instant.MinimumLoadingSeconds, Is.EqualTo(0f));
            Assert.That(instant.Find("arena").ScenePath, Is.EqualTo("Assets/Scenes/Arena.unity"));
            Assert.That(spec.MinimumLoadingSeconds, Is.EqualTo(2f), "the spec itself is left as it was");
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => SceneTransitionJson.Parse(json, _source));
        }
    }
}
