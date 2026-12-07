using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class ClientTelemetryTests
    {
        private const string FileName = "crash-test.jsonl";

        private readonly List<ClientTelemetry> _created = new List<ClientTelemetry>();
        private GameSignal<ModeStatus> _status;
        private ControlSettings _appliedBefore;
        private string _folder;

        private string FilePath => Path.Combine(_folder, FileName);

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedControlSettings.Current;
            _folder = Path.Combine(Path.GetTempPath(), "gamekit-client-telemetry-" + Guid.NewGuid().ToString("N"));
            _status = new GameSignal<ModeStatus>("ClientTelemetryTests.ModeStatus");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var telemetry in _created)
            {
                telemetry.Dispose();
            }

            _created.Clear();
            _status.Reset();
            AppliedControlSettings.Apply(_appliedBefore);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void ALoggedExceptionWithConsentLeavesOneLine()
        {
            var telemetry = Attached(consent: true);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));
            telemetry.Dispose();

            var lines = ReadLines();
            Assert.That(lines, Has.Length.EqualTo(1));
            var values = Parse(lines[0]);
            Assert.That(values["type"], Is.EqualTo("crash"));
            Assert.That(values["source"], Is.EqualTo("client"));
            Assert.That(values["exception"], Is.EqualTo("InvalidOperationException"));
            Assert.That(values["message"], Is.EqualTo("boom"));
            Assert.That(values.TryGetValue("version", out var version) ? version : string.Empty, Is.EqualTo(Application.version.Trim()));
            Assert.That(values["session"], Does.Match("^[0-9a-f]{32}$"));
        }

        [Test]
        public void ALoggedExceptionWithoutConsentLeavesNothing()
        {
            var telemetry = Attached(consent: false);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));
            telemetry.Dispose();

            Assert.That(File.Exists(FilePath), Is.False);
            Assert.That(Directory.Exists(_folder), Is.False, "not even the folder is made");
        }

        [Test]
        public void WithdrawingConsentInTheSettingsStopsTheNextCrash()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithTelemetryConsent(true));
            var telemetry = Attached(consent: true);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: first");
            Debug.LogException(new InvalidOperationException("first"));
            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithTelemetryConsent(false));
            LogAssert.Expect(LogType.Exception, "FormatException: second");
            Debug.LogException(new FormatException("second"));
            telemetry.Dispose();

            Assert.That(telemetry.Recorder.Consent, Is.False);
            var lines = ReadLines();
            Assert.That(lines, Has.Length.EqualTo(1));
            Assert.That(Parse(lines[0])["message"], Is.EqualTo("first"));
        }

        [Test]
        public void GivingConsentInTheSettingsStartsRecording()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithTelemetryConsent(false));
            var telemetry = Attached(consent: false);

            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithTelemetryConsent(true));
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));
            telemetry.Dispose();

            Assert.That(ReadLines(), Has.Length.EqualTo(1));
        }

        [Test]
        public void WarningsAndErrorsAreNotCrashes()
        {
            var telemetry = Created(consent: true);

            Assert.That(telemetry.Crashes.Capture("something odd", "at A()", LogType.Warning), Is.False);
            Assert.That(telemetry.Crashes.Capture("something wrong", "at A()", LogType.Error), Is.False);
            Assert.That(telemetry.Crashes.Capture("NullReferenceException: x", "at A()", LogType.Exception), Is.True);
        }

        [Test]
        public void DetachingStopsCapturing()
        {
            var telemetry = Attached(consent: true);
            telemetry.Detach();

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));
            telemetry.Dispose();

            Assert.That(File.Exists(FilePath), Is.False);
            Assert.That(telemetry.Crashes.IsAttached, Is.False);
            Assert.That(telemetry.Matches.IsAttached, Is.False);
        }

        [Test]
        public void AttachingADisposedTelemetryThrows()
        {
            var telemetry = Created(consent: false);
            telemetry.Dispose();

            Assert.Throws<InvalidOperationException>(() => telemetry.Attach());
        }

        [Test]
        public void TheEndOfAMatchWritesOneSummary()
        {
            var now = 10f;
            var telemetry = Created(consent: true);
            var reporter = new MatchSummaryReporter(telemetry.Recorder, () => now, _status, () => "Domination", () => "Yard", () => "local-1");
            reporter.Attach();
            try
            {
                _status.Publish(Status(ended: false, winner: null));
                now = 95.5f;
                _status.Publish(Status(ended: true, winner: Side.Bravo));
                _status.Publish(Status(ended: true, winner: Side.Bravo));
            }
            finally
            {
                reporter.Dispose();
            }

            telemetry.Dispose();

            Assert.That(reporter.Reported, Is.EqualTo(1));
            var lines = ReadLines();
            Assert.That(lines, Has.Length.EqualTo(1));
            var values = Parse(lines[0]);
            Assert.That(values["type"], Is.EqualTo("matchSummary"));
            Assert.That(values["matchId"], Is.EqualTo("local-1"));
            Assert.That(values["mode"], Is.EqualTo("Domination"));
            Assert.That(values["map"], Is.EqualTo("Yard"));
            Assert.That(values["durationSeconds"], Is.EqualTo("85.5"));
            Assert.That(values["winner"], Is.EqualTo("1"));
            Assert.That(values["ownSide"], Is.EqualTo("0"));
            Assert.That(values["result"], Is.EqualTo("lost"));
            Assert.That(values["score0"], Is.EqualTo("40"));
            Assert.That(values["score1"], Is.EqualTo("100"));
        }

        [Test]
        public void TheClientTelemetrySummarizesTheMatchOfTheGivenSignal()
        {
            var telemetry = Created(consent: true, _status);
            telemetry.Attach();

            _status.Publish(Status(ended: false, winner: null));
            _status.Publish(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(telemetry.Matches.Status, Is.SameAs(_status));
            Assert.That(telemetry.Matches.Reported, Is.EqualTo(1));
            var values = Parse(ReadLines()[0]);
            Assert.That(values["type"], Is.EqualTo("matchSummary"));
            Assert.That(values["result"], Is.EqualTo("won"));
        }

        [Test]
        public void WithoutASignalTheClientTelemetryWritesNoSummary()
        {
            var telemetry = Created(consent: true);
            telemetry.Attach();

            _status.Publish(Status(ended: false, winner: null));
            _status.Publish(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(telemetry.Matches.Status, Is.Null);
            Assert.That(telemetry.Matches.Reported, Is.Zero);
            Assert.That(File.Exists(FilePath), Is.False);
        }

        [Test]
        public void DetachingTheReporterStopsWatchingTheSignal()
        {
            var telemetry = Created(consent: true);
            var reporter = new MatchSummaryReporter(telemetry.Recorder, () => 0f, _status);
            reporter.Attach();
            reporter.Detach();

            _status.Publish(Status(ended: false, winner: null));
            _status.Publish(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(reporter.IsAttached, Is.False);
            Assert.That(reporter.Reported, Is.Zero);
        }

        [Test]
        public void AMatchWhoseStartWasNotSeenIsNotSummarized()
        {
            var telemetry = Created(consent: true);
            var reporter = new MatchSummaryReporter(telemetry.Recorder, () => 0f);

            reporter.Observe(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(reporter.Reported, Is.Zero);
            Assert.That(File.Exists(FilePath), Is.False);
        }

        [Test]
        public void ARematchAfterTheEndIsSummarizedAgain()
        {
            var now = 0f;
            var telemetry = Created(consent: true);
            var reporter = new MatchSummaryReporter(telemetry.Recorder, () => now);

            reporter.Observe(Status(ended: false, winner: null));
            now = 30f;
            reporter.Observe(Status(ended: true, winner: null));
            now = 40f;
            reporter.Observe(Status(ended: false, winner: null));
            now = 100f;
            reporter.Observe(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(reporter.Reported, Is.EqualTo(2));
            var lines = ReadLines();
            Assert.That(Parse(lines[0])["durationSeconds"], Is.EqualTo("30"));
            Assert.That(Parse(lines[0])["result"], Is.EqualTo("draw"));
            Assert.That(Parse(lines[1])["durationSeconds"], Is.EqualTo("60"));
            Assert.That(Parse(lines[1])["result"], Is.EqualTo("won"));
        }

        [Test]
        public void WithoutConsentTheSummaryIsNotWritten()
        {
            var now = 0f;
            var telemetry = Created(consent: false);
            var reporter = new MatchSummaryReporter(telemetry.Recorder, () => now);

            reporter.Observe(Status(ended: false, winner: null));
            now = 30f;
            reporter.Observe(Status(ended: true, winner: Side.Alpha));
            telemetry.Dispose();

            Assert.That(reporter.Reported, Is.Zero);
            Assert.That(File.Exists(FilePath), Is.False);
        }

        [Test]
        public void RejectsMissingParts()
        {
            var telemetry = Created(consent: false);

            Assert.Throws<ArgumentNullException>(() => ClientTelemetry.Create(null, _folder, false));
            Assert.Throws<ArgumentNullException>(() => new ClientTelemetry(null, () => 0f));
            Assert.Throws<ArgumentNullException>(() => new MatchSummaryReporter(null, () => 0f));
            Assert.Throws<ArgumentNullException>(() => new MatchSummaryReporter(telemetry.Recorder, null));
        }

        private ClientTelemetry Created(bool consent, GameSignal<ModeStatus> status = null)
        {
            var telemetry = ClientTelemetry.Create(new TelemetrySpec(fileName: FileName), _folder, consent, status);
            _created.Add(telemetry);
            return telemetry;
        }

        private ClientTelemetry Attached(bool consent)
        {
            var telemetry = Created(consent);
            telemetry.Attach();
            return telemetry;
        }

        private static ModeStatus Status(bool ended, Side? winner)
        {
            var scores = new[] { new SideScore(Side.Alpha, 40), new SideScore(Side.Bravo, 100) };
            return new ModeStatus(null, scores, Side.Alpha, null, ended, winner, null);
        }

        private string[] ReadLines()
        {
            using (var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
            {
                var text = reader.ReadToEnd();
                return text.Length == 0 ? Array.Empty<string>() : text.TrimEnd('\n').Split('\n');
            }
        }

        private static IReadOnlyDictionary<string, string> Parse(string line)
        {
            Assert.That(FlatJsonObject.TryParse(line, out var values, out var error), Is.True, error);
            return values;
        }
    }
}
