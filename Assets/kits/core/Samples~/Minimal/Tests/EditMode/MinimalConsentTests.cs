using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalConsentTests
    {
        private static readonly string[] _documentIds = { MinimalConsent.EulaId, MinimalConsent.TelemetryId, MinimalConsent.CloudSaveId };

        private MemoryStorage _storage;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _folder = Path.Combine(Path.GetTempPath(), "minimal-telemetry-tests-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void TheSampleAsksForTheEulaThenTelemetryThenTheCloudSave()
        {
            var spec = Spec();

            Assert.That(spec.Documents.Select(d => d.Id), Is.EqualTo(_documentIds));
            Assert.That(spec.Documents.Select(d => d.Required), Is.EqualTo(new[] { true, false, false }));
            foreach (var language in new[] { GameLanguage.English, GameLanguage.Japanese })
            {
                var table = MinimalTestData.Table(language);
                foreach (var document in spec.Documents)
                {
                    Assert.That(table.Contains(document.TitleKey), Is.True, language.Code + ": " + document.TitleKey);
                    Assert.That(table.Contains(document.BodyKey), Is.True, language.Code + ": " + document.BodyKey);
                }
            }
        }

        [Test]
        public void NothingIsAllowedUntilEveryDocumentIsAnswered()
        {
            var consent = Consent();

            Assert.That(consent.IsAsking, Is.True);
            Assert.That(consent.Current.Id, Is.EqualTo(MinimalConsent.EulaId));
            Assert.That(consent.CurrentNumber, Is.EqualTo(1));
            Assert.That(consent.DocumentCount, Is.EqualTo(3));
            Assert.That(consent.TelemetryAllowed, Is.False);
            Assert.That(consent.CloudSaveAllowed, Is.False);

            Assert.That(consent.Answer(true), Is.True);
            Assert.That(consent.Current.Id, Is.EqualTo(MinimalConsent.TelemetryId));
            Assert.That(consent.CurrentNumber, Is.EqualTo(2));
            Assert.That(consent.Answer(true), Is.True);
            Assert.That(consent.TelemetryAllowed, Is.True);
            Assert.That(consent.Answer(false), Is.True);

            Assert.That(consent.IsAsking, Is.False);
            Assert.That(consent.Current, Is.Null);
            Assert.That(consent.Answer(true), Is.False, "nothing is left to answer");
            Assert.That(consent.CloudSaveAllowed, Is.False);
            Assert.That(Consent().IsAsking, Is.False, "the answers are kept for the next start");
            Assert.That(Consent().TelemetryAllowed, Is.True);
        }

        [Test]
        public void DecliningTheEulaKeepsAskingForIt()
        {
            var consent = Consent();
            var changes = 0;
            consent.Changed += () => changes++;

            consent.Answer(false);

            Assert.That(consent.IsAsking, Is.True);
            Assert.That(consent.Current.Id, Is.EqualTo(MinimalConsent.EulaId), "the game cannot start without it");
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void ConsentingToTelemetryWithoutTheEulaSendsNothing()
        {
            var consent = Consent();
            consent.Store.Accept(MinimalConsent.TelemetryId);
            consent.Store.Accept(MinimalConsent.CloudSaveId);

            Assert.That(consent.TelemetryAllowed, Is.False);
            Assert.That(consent.CloudSaveAllowed, Is.False);
        }

        [Test]
        public void NoTelemetryIsSentBeforeTheConsentAndARoundIsSentAfterIt()
        {
            var consent = Consent();
            using (var handler = new RecordingHandler())
            using (var telemetry = new MinimalTelemetry(HttpSpec(), _folder, consent, handler, _ => { }))
            {
                Assert.That(telemetry.Recorder.Consent, Is.False);
                Assert.That(telemetry.RecordRound(12.5, "Minimal"), Is.False);
                telemetry.Recorder.Flush(true);
                Assert.That(handler.Bodies, Is.Empty, "nothing is sent while the player is still asked");
                Assert.That(telemetry.Recorder.HasSink, Is.False, "no sink is made before the consent");

                consent.Answer(true);
                consent.Answer(true);
                Assert.That(telemetry.Recorder.Consent, Is.True, "answering hands the consent to the recorder");

                Assert.That(telemetry.RecordRound(12.5, "Minimal"), Is.True);
                telemetry.Recorder.Flush(true);

                Assert.That(handler.Bodies, Has.Count.EqualTo(1));
                Assert.That(handler.Bodies[0], Does.Contain("\"type\":\"matchSummary\""));
                Assert.That(handler.Bodies[0], Does.Contain("\"mode\":\"minimal\""));
                Assert.That(handler.Bodies[0], Does.Contain("\"durationSeconds\":\"12.5\""));
            }
        }

        [Test]
        public void RevokingTheTelemetryConsentStopsTheSending()
        {
            var consent = Consent();
            consent.Answer(true);
            consent.Answer(true);
            consent.Answer(true);
            using (var handler = new RecordingHandler())
            using (var telemetry = new MinimalTelemetry(HttpSpec(), _folder, consent, handler, _ => { }))
            {
                Assert.That(telemetry.Recorder.Consent, Is.True, "a consent from an earlier start is used at once");

                consent.Store.Revoke(MinimalConsent.TelemetryId);

                Assert.That(consent.TelemetryAllowed, Is.False);
                Assert.That(telemetry.Recorder.Consent, Is.False);
                Assert.That(telemetry.RecordRound(3, "Minimal"), Is.False);
                telemetry.Recorder.Flush(true);
                Assert.That(handler.Bodies, Is.Empty);
            }
        }

        [Test]
        public void TheSampleTelemetryWritesToALocalFileOnlyAfterTheConsent()
        {
            var spec = MinimalData.ReadTelemetry(MinimalTestData.Text(MinimalResources.TelemetryPath), MinimalResources.TelemetryPath);
            Assert.That(spec.Sink, Is.EqualTo(TelemetrySink.LocalFile));
            Assert.That(spec.FileName, Is.EqualTo("minimal-telemetry.jsonl"));

            var consent = Consent();
            using (var telemetry = new MinimalTelemetry(spec, _folder, consent, null, _ => { }))
            {
                telemetry.RecordRound(1, "Minimal");
                Assert.That(File.Exists(Path.Combine(_folder, spec.FileName)), Is.False, "no trace is left before the consent");

                consent.Answer(true);
                consent.Answer(true);
                telemetry.RecordRound(1, "Minimal");
            }

            Assert.That(File.Exists(Path.Combine(_folder, spec.FileName)), Is.True);
        }

        [Test]
        public void TheSampleSavesWaitForTheCloudSaveConsent()
        {
            var consent = Consent();
            var backend = new RecordingBackend { SignedInAccount = "player" };
            var sync = new CloudSaveSync(
                _storage, backend, MinimalBootstrap.Syncs, MinimalBootstrap.StartupSlots, () => 1000L, () => consent.CloudSaveAllowed);
            var records = new MinimalRecordStore(sync);
            records.Save(MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, 10d, 1));

            sync.Tick(0d);
            consent.Answer(true);
            consent.Answer(true);
            consent.Answer(false);
            sync.Tick(1d);

            Assert.That(backend.Calls, Is.Empty, "declining the cloud save keeps every save on the device");
            Assert.That(_storage.Slots.ContainsKey(MinimalRecordStore.DefaultSlot), Is.True);

            consent.Store.Accept(MinimalConsent.CloudSaveId);
            sync.Tick(2d);

            Assert.That(backend.Calls, Is.EqualTo(new[] { "list" }));
        }

        [Test]
        public void OnlyTheSampleSavesAreSynced()
        {
            Assert.That(MinimalBootstrap.Syncs(MinimalRecordStore.DefaultSlot), Is.True);
            Assert.That(MinimalBootstrap.Syncs(MinimalChallenges.ProfileSlot), Is.True);
            Assert.That(MinimalBootstrap.Syncs(MinimalChallenges.ChallengesSlot), Is.True);
            Assert.That(MinimalBootstrap.Syncs(MinimalConsent.Slot), Is.False, "the consent itself stays on the device");
            Assert.That(MinimalBootstrap.Syncs(CloudSaveSync.StampsSlot), Is.False);
        }

        private static ConsentSpec Spec()
        {
            return MinimalData.ReadConsent(MinimalTestData.Text(MinimalResources.ConsentPath), MinimalResources.ConsentPath);
        }

        private static TelemetrySpec HttpSpec()
        {
            return new TelemetrySpec(sink: TelemetrySink.Http, endpoint: "https://telemetry.example.com/ingest");
        }

        private MinimalConsent Consent()
        {
            return new MinimalConsent(Spec(), _storage, () => 1700000000L);
        }

        private sealed class RecordingHandler : HttpMessageHandler
        {
            public List<string> Bodies { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                lock (Bodies)
                {
                    // Unity の .NET Standard 2.1 には CancellationToken を取る ReadAsStringAsync がない。
#pragma warning disable CA2016
                    Bodies.Add(request.Content.ReadAsStringAsync().GetAwaiter().GetResult());
#pragma warning restore CA2016
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }
        }

        private sealed class RecordingBackend : ICloudSaveBackend
        {
            public string SignedInAccount { get; set; }

            public int MaxFileNameLength => 64;

            public List<string> Calls { get; } = new List<string>();

            public void Tick()
            {
            }

            public void List(Action<IReadOnlyList<string>, string> done)
            {
                Calls.Add("list");
            }

            public void Read(string fileName, Action<string, string> done)
            {
                Calls.Add("read " + fileName);
            }

            public void Write(string fileName, string text, Action<string> done)
            {
                Calls.Add("write " + fileName);
            }
        }
    }
}
