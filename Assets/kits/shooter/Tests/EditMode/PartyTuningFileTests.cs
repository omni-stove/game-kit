using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class PartyTuningFileTests
    {
        private GameContent _content;
        private TextAsset _asset;

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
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

        [Test]
        public void TheBundledPartyFileKeepsTheExistingValues()
        {
            var asset = Resources.Load<TextAsset>(PartyJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/party.json");

            var spec = PartyJson.Parse(asset.text, "Resources/Tuning/party.json");

            Assert.That(spec.MaxMembers, Is.EqualTo(PartyLobby.DefaultMaxMembers));
            Assert.That(spec.PollIntervalSeconds, Is.EqualTo(PartyLobby.DefaultPollIntervalSeconds));
            Assert.That(spec.BucketPrefix, Is.EqualTo(Party.BucketPrefix));
        }

        [Test]
        public void TheBundledLobbySearchFileKeepsTheExistingValues()
        {
            var asset = Resources.Load<TextAsset>(LobbySearchJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/lobby-search.json");

            var spec = LobbySearchJson.Parse(asset.text, "Resources/Tuning/lobby-search.json");

            Assert.That(spec.QuickMatchIntervalSeconds, Is.EqualTo(LobbySearchSpec.DefaultQuickMatchIntervalSeconds));
            Assert.That(spec.QuickMatchTimeoutSeconds, Is.EqualTo(LobbySearchSpec.DefaultQuickMatchTimeoutSeconds));
            Assert.That(spec.JoinCodeTimeoutSeconds, Is.EqualTo(LobbySearchSpec.DefaultJoinCodeTimeoutSeconds));
            Assert.That(spec.ServerBrowserTimeoutSeconds, Is.EqualTo(LobbySearchSpec.DefaultServerBrowserTimeoutSeconds));
            Assert.That(spec.MaxSearchResults, Is.EqualTo(LobbySearchSpec.DefaultMaxSearchResults));
            Assert.That(spec.MaxBrowserResults, Is.EqualTo(LobbySearchSpec.DefaultMaxBrowserResults));
            Assert.That(spec.ServerPingTimeoutSeconds, Is.EqualTo(LobbySearchSpec.DefaultServerPingTimeoutSeconds));
        }

        [Test]
        public void KitTuningReadsTheBundledFiles()
        {
            KitTuning.Reload();

            Assert.That(KitTuning.PartyResourcePath, Is.EqualTo("Tuning/party"));
            Assert.That(KitTuning.LobbySearchResourcePath, Is.EqualTo("Tuning/lobby-search"));

            var party = KitTuning.Party;
            var search = KitTuning.LobbySearch;

            Assert.That(party.MaxMembers, Is.EqualTo(4));
            Assert.That(party.PollIntervalSeconds, Is.EqualTo(1f));
            Assert.That(party.BucketPrefix, Is.EqualTo("shooter-party:"));
            Assert.That(search.QuickMatchIntervalSeconds, Is.EqualTo(5f));
            Assert.That(search.QuickMatchTimeoutSeconds, Is.EqualTo(30f));
            Assert.That(search.JoinCodeTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(search.ServerBrowserTimeoutSeconds, Is.EqualTo(15f));
            Assert.That(KitTuning.Party, Is.SameAs(party), "the file is read once until Reload");
        }

        [Test]
        public void TheGameContentPartyFileIsReadBeforeResources()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Arena";
            _asset = new TextAsset("{\"maxMembers\": 6}") { name = "party" };
            _content.PartyTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Arena' (party)");
            var spec = KitTuning.Party;

            Assert.That(spec.MaxMembers, Is.EqualTo(6));
            Assert.That(spec.BucketPrefix, Is.EqualTo("shooter-party:"), "a left-out item keeps the kit value");
        }

        [Test]
        public void TheGameContentLobbySearchFileIsReadBeforeResources()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Arena";
            _asset = new TextAsset("{\"quickMatchTimeoutSeconds\": 60}") { name = "lobby-search" };
            _content.LobbySearchTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Arena' (lobby-search)");
            var spec = KitTuning.LobbySearch;

            Assert.That(spec.QuickMatchTimeoutSeconds, Is.EqualTo(60f));
            Assert.That(spec.QuickMatchIntervalSeconds, Is.EqualTo(5f), "a left-out item keeps the default");
        }

        [Test]
        public void ABrokenPartyFileFallsBackToTheKitValues()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Broken";
            _asset = new TextAsset("{\"maxMembers\": 1}") { name = "party" };
            _content.PartyTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Broken' (party)");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"(?s)^\[Tuning\] party JSON .* item 'maxMembers' .*; using the default values instead$"));
            var spec = KitTuning.Party;

            Assert.That(spec, Is.SameAs(Party.Default));
        }

        [Test]
        public void ABrokenLobbySearchFileFallsBackToTheDefaults()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Broken";
            _asset = new TextAsset("{\"joinCodeTimeoutSeconds\": 0}") { name = "lobby-search" };
            _content.LobbySearchTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Broken' (lobby-search)");
            LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex(@"(?s)^\[Tuning\] lobby search JSON .* item 'joinCodeTimeoutSeconds' .*; using the default values instead$"));
            var spec = KitTuning.LobbySearch;

            Assert.That(spec, Is.SameAs(LobbySearchSpec.Default));
        }
    }
}
