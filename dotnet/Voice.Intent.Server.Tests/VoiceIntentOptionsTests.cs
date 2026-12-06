using System;
using NUnit.Framework;

namespace Voice.Intent.Server.Tests
{
    public sealed class VoiceIntentOptionsTests
    {
        [Test]
        public void WithoutSettingsTheDefaultsAreUsed()
        {
            var options = TestSettings.Options();

            Assert.That(options.Model, Is.EqualTo("claude-haiku-5-5"));
            Assert.That(options.TimeoutSeconds, Is.EqualTo(5d));
            Assert.That(options.MaxTokens, Is.EqualTo(512));
            Assert.That(options.ApiBase, Is.EqualTo(new Uri("https://api.anthropic.com/")));
            Assert.That(options.Path, Is.EqualTo("/voice/intent"));
            Assert.That(options.RequestsPerMinute, Is.EqualTo(60));
            Assert.That(options.MaxRequestBytes, Is.EqualTo(65536));
        }

        [Test]
        public void TheModelAndTimeoutComeFromTheSettings()
        {
            var options = TestSettings.Options(("Model", " claude-sonnet-5-5 "), ("TimeoutSeconds", "2.5"), ("RequestsPerMinute", "0"), ("Path", "/intent"));

            Assert.That(options.Model, Is.EqualTo("claude-sonnet-5-5"));
            Assert.That(options.TimeoutSeconds, Is.EqualTo(2.5d));
            Assert.That(options.RequestsPerMinute, Is.EqualTo(0));
            Assert.That(options.Path, Is.EqualTo("/intent"));
            Assert.That(options.ToString(), Is.EqualTo("model=claude-sonnet-5-5 timeout=2.5s maxTokens=512 path=/intent requestsPerMinute=off maxRequestBytes=65536"));
        }

        [TestCase("Model", " ", "VoiceIntent:Model")]
        [TestCase("TimeoutSeconds", "0", "VoiceIntent:TimeoutSeconds")]
        [TestCase("TimeoutSeconds", "61", "VoiceIntent:TimeoutSeconds")]
        [TestCase("TimeoutSeconds", "five", "VoiceIntent:TimeoutSeconds")]
        [TestCase("MaxTokens", "0", "VoiceIntent:MaxTokens")]
        [TestCase("ApiBase", "ftp://api.example.com", "VoiceIntent:ApiBase")]
        [TestCase("RequestsPerMinute", "-1", "VoiceIntent:RequestsPerMinute")]
        [TestCase("MaxRequestBytes", "10", "VoiceIntent:MaxRequestBytes")]
        [TestCase("Path", "intent", "VoiceIntent:Path")]
        public void AWrongSettingIsNamedInTheProblem(string key, string value, string named)
        {
            var read = VoiceIntentOptions.TryRead(TestSettings.Configuration((key, value)), out var options, out var problem);

            Assert.That(read, Is.False);
            Assert.That(options, Is.Null);
            Assert.That(problem, Does.StartWith(named + " "));
        }

        [Test]
        public void TheApiKeyIsNotASetting()
        {
            Assert.That(typeof(VoiceIntentOptions).GetProperty("ApiKey"), Is.Null);
            Assert.That(VoiceIntentOptions.ApiKeyVariable, Is.EqualTo("ANTHROPIC_API_KEY"));
        }
    }
}
