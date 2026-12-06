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
    public sealed class ScreenEffectsTests
    {
        private GameObject _host;
        private ScreenEffects _effects;
        private FakeSink _sink;
        private IScreenEffectSink _previousSink;

        [SetUp]
        public void SetUp()
        {
            _previousSink = ScreenEffects.Sink;
            _sink = new FakeSink();
            ScreenEffects.Sink = _sink;
            _host = new GameObject("ScreenEffectsTests");
            _effects = _host.AddComponent<ScreenEffects>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }

            ScreenEffects.Sink = _previousSink;
        }

        [Test]
        public void APulseReachesTheSink()
        {
            _effects.Use(ScreenEffectSpec.Default);

            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=hit");
            Assert.That(_effects.Pulse(ScreenEffectSpec.HitId), Is.True);
            _effects.Step(0f);

            Assert.That(_sink.Received, Has.Count.EqualTo(1));
            Assert.That(_sink.Received[0], Is.EqualTo(new ScreenEffectWeights(0f, 0f, 0.6f, 0.4f, 0f, 0f, 0f)));
            Assert.That(_effects.Current, Is.EqualTo(_sink.Received[0]));
        }

        [Test]
        public void APulseFadesAtTheDecayOfTheSpec()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.Pulse(ScreenEffectSpec.HitId);

            _effects.Step(0.1f);

            // 0.6 - 2.5 * 0.1 と 0.4 - 1.5 * 0.1。
            Assert.That(_sink.Received[0].ChromaticAberration, Is.EqualTo(0.35f).Within(1e-5f));
            Assert.That(_sink.Received[0].Vignette, Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void TheSinkHearsZeroOnceWhenThePulseIsOver()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.Pulse(ScreenEffectSpec.HitId);
            _effects.Step(0f);

            _effects.Step(10f);
            _effects.Step(10f);

            Assert.That(_sink.Received, Has.Count.EqualTo(2));
            Assert.That(_sink.Received[1].IsZero, Is.True);
        }

        [Test]
        public void NothingIsSentWhileNoEffectIsShown()
        {
            _effects.Use(ScreenEffectSpec.Default);

            _effects.Step(0.1f);

            Assert.That(_sink.Received, Is.Empty);
        }

        [Test]
        public void AnUnknownIdIsLoggedAndShowsNothing()
        {
            _effects.Use(ScreenEffectSpec.Default);

            LogAssert.Expect(LogType.Warning, "[ScreenEffects] unknown pulse id 'no-such-pulse'; no screen effect for it");
            Assert.That(_effects.Pulse("no-such-pulse"), Is.False);
            _effects.Step(0f);

            Assert.That(_sink.Received, Is.Empty);
        }

        [Test]
        public void ReducingMotionTakesOutOnlyTheBlurAndTheDistortion()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.Accessibility = AccessibilitySettings.Default
                .WithReduceMotion(true)
                .With(AccessibilityValue.ReducedMotionScale, 0);

            _effects.Pulse(ScreenEffectSpec.ExplosionId);
            _effects.Step(0f);

            Assert.That(_sink.Received[0], Is.EqualTo(new ScreenEffectWeights(0f, 0f, 0.5f, 0f, 0f, 0.8f, 0f)));
        }

        [Test]
        public void TheFlashScaleTurnsTheFlashDown()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.FlashScale = 0.5f;

            _effects.Pulse(ScreenEffectSpec.ExplosionId);
            _effects.Step(0f);

            Assert.That(_sink.Received[0].Flash, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _effects.FlashScale = 1.5f);
        }

        [Test]
        public void ALevelStaysUntilItIsSetBack()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.SetLevel(ScreenEffectKind.DepthOfField, 0.5f);

            _effects.Step(10f);
            _effects.SetLevel(ScreenEffectKind.DepthOfField, 0f);
            _effects.Step(0f);

            Assert.That(_sink.Received, Has.Count.EqualTo(2));
            Assert.That(_sink.Received[0], Is.EqualTo(new ScreenEffectWeights(0f, 0f, 0f, 0f, 0f, 0f, 0.5f)));
            Assert.That(_sink.Received[1].IsZero, Is.True);
        }

        [Test]
        public void ANewSpecKeepsTheLevels()
        {
            _effects.Use(ScreenEffectSpec.Default);
            _effects.SetLevel(ScreenEffectKind.Vignette, 0.3f);

            var spec = new ScreenEffectSpec(new[] { new ScreenEffectPulse("only", flash: 1f) });
            _effects.Use(spec);

            Assert.That(_effects.Spec, Is.SameAs(spec));
            Assert.That(_effects.Model.LevelOf(ScreenEffectKind.Vignette), Is.EqualTo(0.3f));
        }

        [Test]
        public void WithoutDataTheDefaultsAreUsed()
        {
            Assert.That(ScreenEffects.ReadSpec(null, ScreenEffectJson.ResourcePath), Is.SameAs(ScreenEffectSpec.Default));

            if (Resources.Load<TextAsset>(ScreenEffectJson.ResourcePath) != null)
            {
                Assert.Ignore("this project has Resources/" + ScreenEffectJson.ResourcePath + ", so the component reads it instead of the defaults");
            }

            Assert.That(_effects.Spec, Is.SameAs(ScreenEffectSpec.Default));
            Assert.That(_effects.Spec.Find(ScreenEffectSpec.HitId), Is.Not.Null);
        }

        [Test]
        public void BrokenDataIsLoggedAndTheDefaultsAreUsed()
        {
            var fellBack = new Regex(@"^\[ScreenEffects\] .*; using the built-in defaults$", RegexOptions.Singleline);
            LogAssert.Expect(LogType.Error, fellBack);
            LogAssert.Expect(LogType.Error, fellBack);

            Assert.That(ScreenEffects.ReadSpec("{\"pulses\": [", "broken"), Is.SameAs(ScreenEffectSpec.Default));
            Assert.That(ScreenEffects.ReadSpec("{\"flashDecay\": 0}", "zero decay"), Is.SameAs(ScreenEffectSpec.Default));
        }

        [Test]
        public void DataFromJsonIsUsed()
        {
            var spec = ScreenEffects.ReadSpec("{\"pulses\":[{\"id\":\"boom\",\"flash\":0.25}],\"flashDecay\":2}", "test");

            Assert.That(spec.Find("boom").Strength(ScreenEffectKind.Flash), Is.EqualTo(0.25f));
            Assert.That(spec.DecayPerSecond(ScreenEffectKind.Flash), Is.EqualTo(2f));
            Assert.That(spec.Find(ScreenEffectSpec.HitId), Is.Null);
        }

        [Test]
        public void WithoutASinkItWarnsOnce()
        {
            ScreenEffects.Sink = null;
            _effects.Use(ScreenEffectSpec.Default);
            _effects.Pulse(ScreenEffectSpec.HitId);

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[ScreenEffects\] no IScreenEffectSink is installed"));
            _effects.Step(0f);
            _effects.Step(0f);

            Assert.That(_effects.Current.ChromaticAberration, Is.EqualTo(0.6f));
        }

        [Test]
        public void ASinkThatThrowsIsLoggedOnceAndDoesNotStopTheGame()
        {
            ScreenEffects.Sink = new ThrowingSink();
            _effects.Use(ScreenEffectSpec.Default);
            _effects.Pulse(ScreenEffectSpec.HitId);

            LogAssert.Expect(LogType.Error, "[ScreenEffects] the screen effect sink threw: broken sink");
            LogAssert.Expect(LogType.Exception, new Regex("broken sink"));
            Assert.DoesNotThrow(() => _effects.Step(0f));
            Assert.DoesNotThrow(() => _effects.Step(0f));
        }

        [Test]
        public void WithNothingInTheFieldTheTuningIsEmpty()
        {
            Assert.That(_effects.Tuning, Is.Null, "a game can tell that it may Use its own data");
        }

        [Test]
        public void TheConsoleSendsThePulseNamedInTheLine()
        {
            _effects.Use(ScreenEffectSpec.Default);
            var console = AddConsole();

            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=explosion");
            LogAssert.Expect(LogType.Log, "[Console] ran id=pulse refusal=None");
            var outcomes = console.Submit("pulse explosion");
            _effects.Step(0f);

            Assert.That(outcomes, Has.Count.EqualTo(1));
            Assert.That(outcomes[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
            Assert.That(_sink.Received[0], Is.EqualTo(new ScreenEffectWeights(0f, 0.5f, 0.5f, 0f, 0.4f, 0.8f, 0f)));
        }

        [Test]
        public void TheConsoleWithoutAnIdSendsTheMenuPulse()
        {
            _effects.Use(ScreenEffectSpec.Default);
            var console = AddConsole();

            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=hit");
            LogAssert.Expect(LogType.Log, "[Console] ran id=pulse refusal=None");
            console.Submit("pulse");
            _effects.Step(0f);

            Assert.That(_sink.Received[0], Is.EqualTo(new ScreenEffectWeights(0f, 0f, 0.6f, 0.4f, 0f, 0f, 0f)));
        }

        [Test]
        public void TheConsoleFailsOnAnUnknownPulseWithTheKeyAndTheId()
        {
            _effects.Use(ScreenEffectSpec.Default);
            var console = AddConsole();

            LogAssert.Expect(LogType.Warning, "[ScreenEffects] unknown pulse id 'no-such-pulse'; no screen effect for it");
            LogAssert.Expect(LogType.Log, "[Console] ran id=pulse refusal=Failed");
            var outcomes = console.Submit("pulse no-such-pulse");
            _effects.Step(0f);

            Assert.That(outcomes[0].Refusal, Is.EqualTo(ConsoleRefusal.Failed));
            Assert.That(outcomes[0].Result.MessageKey, Is.EqualTo("console.screenEffects.unknownPulse"));
            Assert.That(outcomes[0].Result.Arguments, Is.EqualTo(new[] { "no-such-pulse" }));
            Assert.That(_sink.Received, Is.Empty);
        }

        [Test]
        public void ThePulseCommandRefusesNoInvocation()
        {
            Assert.Throws<ArgumentNullException>(() => _effects.PulseCommand(null));
        }

        [Test]
        public void TheLogTagIsScreenEffects()
        {
            Assert.That(ScreenEffects.LogTag, Is.EqualTo("[ScreenEffects]"));
        }

        private CommandConsoleHost AddConsole()
        {
            var console = _host.AddComponent<CommandConsoleHost>();
            console.Use(new CommandConsoleSpec(commands: new[] { new ConsoleCommandDefinition("pulse", maxArguments: 1, cheat: false) }));
            console.Register("pulse", _effects.PulseCommand);
            return console;
        }

        private sealed class FakeSink : IScreenEffectSink
        {
            public List<ScreenEffectWeights> Received { get; } = new List<ScreenEffectWeights>();

            public void Apply(ScreenEffectWeights weights)
            {
                Received.Add(weights);
            }
        }

        private sealed class ThrowingSink : IScreenEffectSink
        {
            public void Apply(ScreenEffectWeights weights)
            {
                throw new InvalidOperationException("broken sink");
            }
        }
    }
}
