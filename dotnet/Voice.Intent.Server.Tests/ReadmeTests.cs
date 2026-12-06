using System.IO;
using GameKit.Core;
using NUnit.Framework;
using JsonNode = System.Text.Json.Nodes.JsonNode;

namespace Voice.Intent.Server.Tests
{
    // README の手順が名指すものが、コードと設定に実際にあるかだけを見る。
    public sealed class ReadmeTests
    {
        private static string RepositoryRoot()
        {
            for (var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "dotnet", "GameKit.slnx")))
                {
                    return directory.FullName;
                }
            }

            Assert.Fail("dotnet/GameKit.slnx is not above " + TestContext.CurrentContext.TestDirectory);
            return null;
        }

        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Join(RepositoryRoot(), string.Join('/', parts)));
        }

        [Test]
        public void TheStepsNameWhatTheServerReads()
        {
            var readme = Read("dotnet", "Voice.Intent.Server", "README.md");
            var settings = JsonNode.Parse(Read("dotnet", "Voice.Intent.Server", "appsettings.json"));

            Assert.That(readme, Does.Contain(VoiceIntentOptions.ApiKeyVariable));
            Assert.That(readme, Does.Contain("`" + VoiceIntentOptions.ModelKey + "`"));
            Assert.That(readme, Does.Contain("`" + VoiceIntentOptions.TimeoutSecondsKey + "`"));
            Assert.That(readme, Does.Contain("`" + VoiceIntentOptions.RequestsPerMinuteKey + "`"));
            Assert.That(readme, Does.Contain(VoiceIntentApp.HealthPath));
            Assert.That(settings[VoiceIntentOptions.SectionName][VoiceIntentOptions.ModelKey], Is.Not.Null);
            Assert.That(settings[VoiceIntentOptions.SectionName][VoiceIntentOptions.TimeoutSecondsKey], Is.Not.Null);
            Assert.That(readme, Does.Contain(settings["Urls"].GetValue<string>()));
        }

        [Test]
        public void TheStepsNameTheTaskAndTheGamesData()
        {
            var readme = Read("dotnet", "Voice.Intent.Server", "README.md");

            Assert.That(readme, Does.Contain("make voice-intent-server"));
            Assert.That(Read(".mise", "tasks.toml"), Does.Contain("[voice-intent-server]"));
            Assert.That(readme, Does.Contain("Resources/" + VoiceLlmRelayJson.ResourcePath + ".json"));
            Assert.That(readme, Does.Contain(VoiceLlmRelaySpec.DefaultEndpoint));
            Assert.That(readme, Does.Contain(nameof(VoiceRefusal.LlmFailed)));
            Assert.That(readme, Does.Contain(nameof(VoiceRefusal.LlmTimeout)));
            Assert.That(VoiceLlmRelayJson.Parse("{ \"enabled\": true, \"endpoint\": \"" + VoiceLlmRelaySpec.DefaultEndpoint + "\", \"timeoutSeconds\": 6 }", "README").Enabled, Is.True);
        }
    }
}
