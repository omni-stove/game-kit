using System;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class ShooterTelemetryTests
    {
        private const string FileName = "shooter-telemetry-test.jsonl";

        private ControlSettings _appliedBefore;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedControlSettings.Current;
            // 既定の置き場所は persistentDataPath なので、テストの間に記録が書かれないよう同意を外しておく
            AppliedControlSettings.Apply(_appliedBefore.WithTelemetryConsent(false));
            _folder = Path.Combine(Path.GetTempPath(), "shooter-telemetry-" + Guid.NewGuid().ToString("N"));
            GameSignals.ModeStatus.Clear();
            DestroyHosts();
        }

        [TearDown]
        public void TearDown()
        {
            DestroyHosts();
            GameSignals.ModeStatus.Clear();
            AppliedControlSettings.Apply(_appliedBefore);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void InstallPutsTheCoreHostOnTheModeStatusOfTheShooter()
        {
            var host = ShooterTelemetry.Install();

            Assert.That(host, Is.SameAs(TelemetryHost.Instance));
            Assert.That(host.Telemetry.IsAttached, Is.True);
            Assert.That(host.Telemetry.Matches.Status, Is.SameAs(GameSignals.ModeStatus));
            Assert.That(ShooterTelemetry.Install(), Is.SameAs(host));
        }

        [Test]
        public void TheBundledSpecIsReadThroughKitTuning()
        {
            KitTuning.Reload();
            try
            {
                var spec = ShooterTelemetry.LoadSpec();

                Assert.That(spec.Sink, Is.EqualTo(TelemetrySpec.DefaultSink));
                Assert.That(spec.FileName, Is.EqualTo(TelemetrySpec.DefaultFileName));
            }
            finally
            {
                KitTuning.Reload();
            }
        }

        [Test]
        public void TheEndOfAShooterMatchIsSummarized()
        {
            var telemetry = ClientTelemetry.Create(new TelemetrySpec(fileName: FileName), _folder, true, GameSignals.ModeStatus);
            try
            {
                telemetry.Attach();
                GameSignals.ModeStatus.Publish(Status(ended: false));
                GameSignals.ModeStatus.Publish(Status(ended: true));
            }
            finally
            {
                telemetry.Dispose();
            }

            Assert.That(telemetry.Matches.Reported, Is.EqualTo(1));
            var line = File.ReadAllText(Path.Combine(_folder, FileName)).TrimEnd('\n');
            Assert.That(FlatJsonObject.TryParse(line, out var values, out var error), Is.True, error);
            Assert.That(values["type"], Is.EqualTo("matchSummary"));
            Assert.That(values["result"], Is.EqualTo("won"));
        }

        private static ModeStatus Status(bool ended)
        {
            var scores = new[] { new SideScore(Side.Alpha, 3), new SideScore(Side.Bravo, 1) };
            return new ModeStatus(null, scores, Side.Alpha, null, ended, ended ? Side.Alpha : (Side?)null, null);
        }

        // Edit Mode では OnDestroy が呼ばれないので、ログの購読を残さないよう記録を先に閉じる
        private static void DestroyHosts()
        {
            foreach (var host in UnityEngine.Object.FindObjectsByType<TelemetryHost>(FindObjectsInactive.Include))
            {
                host.Telemetry?.Dispose();
                UnityEngine.Object.DestroyImmediate(host.gameObject);
            }
        }
    }
}
