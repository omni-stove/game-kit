using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class TutorialTuningFileTests
    {
        private GameObject _host;
        private GameContent _content;
        private TextAsset _asset;

        [SetUp]
        public void SetUp()
        {
            KitTuning.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }

            if (_asset != null)
            {
                Object.DestroyImmediate(_asset);
            }

            if (_content != null)
            {
                Object.DestroyImmediate(_content);
            }

            KitTuning.Reload();
        }

        private TutorialPresenter Presenter()
        {
            _host = new GameObject("Tutorial");
            return _host.AddComponent<TutorialPresenter>();
        }

        private void UseContent(string name, string json)
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = name;
            _asset = new TextAsset(json) { name = "tutorial" };
            _content.TutorialTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();
        }

        [Test]
        public void TheBundledFileHoldsTheDefaults()
        {
            var asset = Resources.Load<TextAsset>(TutorialStepsJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/tutorial.json");

            var spec = TutorialStepsJson.Parse(asset.text, "Resources/Tuning/tutorial.json");

            Assert.That(spec.MoveMeters, Is.EqualTo(TutorialStepsSpec.DefaultMoveMeters));
            Assert.That(spec.AimSeconds, Is.EqualTo(TutorialStepsSpec.DefaultAimSeconds));
            Assert.That(spec.HitsRequired, Is.EqualTo(TutorialStepsSpec.DefaultHitsRequired));
            Assert.That(spec.TeleportMeters, Is.EqualTo(TutorialStepsSpec.DefaultTeleportMeters));
            Assert.That(spec.CompletedDisplaySeconds, Is.EqualTo(TutorialStepsSpec.DefaultCompletedDisplaySeconds));
        }

        [Test]
        public void TheGameContentSlotAndTheReaderUseOnePath()
        {
            Assert.That(KitTuning.TutorialResourcePath, Is.EqualTo(TutorialStepsJson.ResourcePath));
        }

        [Test]
        public void ThePresenterReadsTheBundledFile()
        {
            LogAssert.Expect(LogType.Log, "[Tuning] read Resources/Tuning/tutorial.json");
            var presenter = Presenter();

            Assert.That(presenter.Spec.HitsRequired, Is.EqualTo(3));
            Assert.That(presenter.Steps.HitsRequired, Is.EqualTo(3));
            Assert.That(presenter.CompletedDisplaySeconds, Is.EqualTo(4f));
        }

        [Test]
        public void TheGameContentFileIsReadBeforeResources()
        {
            UseContent("Tutorial", "{\"hitsRequired\": 5, \"completedDisplaySeconds\": 1.5}");

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Tutorial' (tutorial)");
            var presenter = Presenter();

            Assert.That(presenter.Steps.HitsRequired, Is.EqualTo(5));
            Assert.That(presenter.CompletedDisplaySeconds, Is.EqualTo(1.5f));
            Assert.That(presenter.Spec.MoveMeters, Is.EqualTo(TutorialStepsSpec.DefaultMoveMeters), "left out items keep their defaults");
        }

        [Test]
        public void ABrokenFileFallsBackToTheDefaults()
        {
            UseContent("Broken", "{\"hitsRequired\": 0}");

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Broken' (tutorial)");
            LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex(@"(?s)^\[Tuning\] tutorial JSON .* item 'hitsRequired' is invalid: .*; using the default values instead$"));
            var presenter = Presenter();

            Assert.That(presenter.Spec, Is.SameAs(TutorialStepsSpec.Default));
            Assert.That(presenter.Steps.HitsRequired, Is.EqualTo(TutorialStepsSpec.DefaultHitsRequired));
        }
    }
}
