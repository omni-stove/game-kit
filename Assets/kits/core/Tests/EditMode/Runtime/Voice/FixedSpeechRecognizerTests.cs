using System;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class FixedSpeechRecognizerTests
    {
        private GameObject _host;
        private FixedSpeechRecognizer _recognizer;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("FixedSpeechRecognizerTests");
            _recognizer = _host.AddComponent<FixedSpeechRecognizer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        private SpeechRecognition Recognize(GameLanguage language)
        {
            var task = _recognizer.RecognizeAsync(VoiceRuntimeTestGrammar.Utterance(), language, CancellationToken.None);
            Assert.That(task.IsCompleted, Is.True);
            return task.Result;
        }

        [Test]
        public void TheTextsComeBackInTurnAndWrapAround()
        {
            _recognizer.Use("一", "二");

            Assert.That(Recognize(GameLanguage.Japanese).Text, Is.EqualTo("一"));
            Assert.That(Recognize(GameLanguage.Japanese).Text, Is.EqualTo("二"));
            Assert.That(Recognize(GameLanguage.Japanese).Text, Is.EqualTo("一"));
            Assert.That(_recognizer.Calls, Is.EqualTo(3));
        }

        [Test]
        public void WithoutTextsNothingIsHeard()
        {
            var result = Recognize(GameLanguage.Japanese);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Text, Is.Empty);
        }

        [Test]
        public void TheAskedLanguageIsKeptUnlessOneIsSet()
        {
            _recognizer.Use("x");

            Assert.That(Recognize(GameLanguage.Japanese).Language, Is.EqualTo(GameLanguage.Japanese));
            _recognizer.UseLanguage("en");
            Assert.That(Recognize(GameLanguage.Japanese).Language, Is.EqualTo(GameLanguage.English));
        }

        [Test]
        public void AnUnavailableRecognizerSaysWhy()
        {
            _recognizer.MakeUnavailable("no model");

            Assert.That(_recognizer.IsAvailable, Is.False);
            Assert.That(_recognizer.UnavailableReason, Is.EqualTo("no model"));
            Assert.That(Recognize(GameLanguage.Japanese).Failure, Is.EqualTo("no model"));

            _recognizer.MakeUnavailable(null);
            Assert.That(_recognizer.IsAvailable, Is.True);
            Assert.That(_recognizer.UnavailableReason, Is.Null);
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            Assert.Throws<ArgumentNullException>(() => _recognizer.Use(null));
            Assert.Throws<ArgumentException>(() => _recognizer.UseLanguage("日本語"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _recognizer.UseDelay(-1f));
            var noUtterance = _recognizer.RecognizeAsync(null, GameLanguage.Japanese, CancellationToken.None);
            Assert.That(noUtterance.IsFaulted, Is.True);
            Assert.That(noUtterance.Exception.InnerException, Is.TypeOf<ArgumentNullException>());
        }
    }
}
