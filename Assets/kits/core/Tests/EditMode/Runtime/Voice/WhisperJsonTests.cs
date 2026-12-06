using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class WhisperJsonTests
    {
        [Test]
        public void AnEmptyObjectKeepsTheDefaults()
        {
            var spec = WhisperJson.Parse("{}", "test");

            Assert.That(spec.LibraryFolder, Is.EqualTo("Plugins/Whisper"));
            Assert.That(spec.Library, Is.EqualTo("gamekit_whisper"));
            Assert.That(spec.ModelFolder, Is.EqualTo("Whisper"));
            Assert.That(spec.Model, Is.EqualTo("ggml-small.bin"));
            Assert.That(spec.Languages, Is.EqualTo(new[] { "ja", "en" }));
            Assert.That(spec.DetectLanguage, Is.False);
            Assert.That(spec.Threads, Is.EqualTo(0));
            Assert.That(spec.UseGpu, Is.True);
            Assert.That(spec.Prompts, Is.Empty);
        }

        [Test]
        public void EveryItemIsRead()
        {
            const string json = @"{
  ""libraryFolder"": ""/opt/whisper"",
  ""library"": ""my_whisper"",
  ""modelFolder"": ""Models"",
  ""model"": ""ggml-base.bin"",
  ""languages"": [""en""],
  ""detectLanguage"": true,
  ""threads"": 2,
  ""useGpu"": false,
  ""prompts"": [ { ""language"": ""en"", ""text"": ""Alpha, Bravo, north bridge"" } ]
}";

            var spec = WhisperJson.Parse(json, "test");

            Assert.That(spec.LibraryFolder, Is.EqualTo("/opt/whisper"));
            Assert.That(spec.Library, Is.EqualTo("my_whisper"));
            Assert.That(spec.ModelFolder, Is.EqualTo("Models"));
            Assert.That(spec.Model, Is.EqualTo("ggml-base.bin"));
            Assert.That(spec.Languages, Is.EqualTo(new[] { "en" }));
            Assert.That(spec.DetectLanguage, Is.True);
            Assert.That(spec.Threads, Is.EqualTo(2));
            Assert.That(spec.UseGpu, Is.False);
            Assert.That(spec.PromptFor(GameLanguage.English), Is.EqualTo("Alpha, Bravo, north bridge"));
            Assert.That(spec.PromptFor(GameLanguage.Japanese), Is.Null);
        }

        [TestCase("{\"languages\": []}", "languages")]
        [TestCase("{\"languages\": [\"ja\", \"ja\"]}", "languages")]
        [TestCase("{\"languages\": [\"日本語\"]}", "languages")]
        [TestCase("{\"threads\": -1}", "threads")]
        [TestCase("{\"threads\": 65}", "threads")]
        [TestCase("{\"model\": \"models/ggml-small.bin\"}", "model")]
        [TestCase("{\"library\": \" \"}", "library")]
        [TestCase("{\"modelFolder\": \"\"}", "modelFolder")]
        [TestCase("{\"useGpu\": 1}", "useGpu")]
        [TestCase("{\"prompts\": [ { \"language\": \"fr\", \"text\": \"x\" } ]}", "prompts")]
        [TestCase("{\"prompts\": [ { \"language\": \"ja\", \"text\": \" \" } ]}", "text")]
        [TestCase("{\"prompts\": [ { \"language\": \"ja\" } ]}", "text")]
        [TestCase("{\"unknown\": 1}", "unknown")]
        public void ABadValueNamesItsItem(string json, string item)
        {
            var error = Assert.Throws<TuningJsonException>(() => WhisperJson.Parse(json, "test"));

            Assert.That(error.Message, Does.Contain(item));
        }

        [Test]
        public void ABrokenTuningFallsBackToTheDefaultsWithAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Voice\] .*threads.*using the built-in defaults$", RegexOptions.Singleline));

            var spec = WhisperSpeechRecognizer.ReadSpec("{\"threads\": 999}", "broken");

            Assert.That(spec, Is.SameAs(WhisperSpec.Default));
        }

        [Test]
        public void NoTuningIsTheDefaults()
        {
            Assert.That(WhisperSpeechRecognizer.ReadSpec(null, "none"), Is.SameAs(WhisperSpec.Default));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheSpecAcceptsItsLanguagesOnly()
        {
            var spec = new WhisperSpec();

            Assert.That(spec.Accepts(GameLanguage.Japanese), Is.True);
            Assert.That(spec.Accepts(GameLanguage.English), Is.True);
            Assert.That(spec.Accepts(new GameLanguage("fr")), Is.False);
            Assert.That(spec.Accepts(default), Is.False);
        }

        [Test]
        public void TheSpecChecksItsValues()
        {
            Assert.Throws<ArgumentException>(() => new WhisperSpec(library: "../evil"));
            Assert.Throws<ArgumentException>(() => new WhisperSpec(prompts: new[] { new WhisperPrompt("ja", "a"), new WhisperPrompt("ja", "b") }));
            Assert.Throws<ArgumentException>(() => new WhisperPrompt("日本語", "a"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WhisperSpec(threads: WhisperSpec.MaxThreads + 1));
        }
    }
}
