using System;
using System.IO;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class TelemetryHostTests
    {
        private ControlSettings _appliedBefore;
        private string _folder;
        private int _made;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedControlSettings.Current;
            // 記録がテストの外に書かれないよう、同意を外し、置き場所も一時フォルダにする
            AppliedControlSettings.Apply(_appliedBefore.WithTelemetryConsent(false));
            _folder = Path.Combine(Path.GetTempPath(), "gamekit-telemetry-host-" + Guid.NewGuid().ToString("N"));
            _made = 0;
            DestroyHosts();
        }

        [TearDown]
        public void TearDown()
        {
            DestroyHosts();
            AppliedControlSettings.Apply(_appliedBefore);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void InstallingTwiceLeavesOneAttachedHost()
        {
            var first = TelemetryHost.Install(Create);
            var second = TelemetryHost.Install(Create);

            Assert.That(second, Is.SameAs(first));
            Assert.That(_made, Is.EqualTo(1), "the second install keeps the first telemetry");
            Assert.That(Object.FindObjectsByType<TelemetryHost>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(TelemetryHost.Instance, Is.SameAs(first));
            Assert.That(first.gameObject.name, Is.EqualTo(TelemetryHost.ObjectName));
            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(first.Telemetry, Is.Not.Null);
            Assert.That(first.Telemetry.IsAttached, Is.True);
        }

        [Test]
        public void TheHostFollowsTheConsentInTheSettings()
        {
            var host = TelemetryHost.Install(Create);

            Assert.That(host.Telemetry.Recorder.Consent, Is.False);
            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithTelemetryConsent(true));
            Assert.That(host.Telemetry.Recorder.Consent, Is.True);
            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithTelemetryConsent(false));
            Assert.That(host.Telemetry.Recorder.Consent, Is.False);
        }

        [Test]
        public void AfterTheHostIsGoneInstallMakesANewOne()
        {
            var first = TelemetryHost.Install(Create);
            DestroyHosts();

            var second = TelemetryHost.Install(Create);

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(_made, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<TelemetryHost>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(second.Telemetry.IsAttached, Is.True);
        }

        [Test]
        public void InstallNeedsAWayToMakeTheTelemetry()
        {
            Assert.Throws<ArgumentNullException>(() => TelemetryHost.Install(null));
            Assert.That(TelemetryHost.Instance, Is.Null);
        }

        [Test]
        public void AHostThatWasNotInstalledRecordsNothing()
        {
            var go = new GameObject("PlacedHost");
            var host = go.AddComponent<TelemetryHost>();
            LogAssert.Expect(LogType.Warning, TelemetryHostLog.NoFactory("PlacedHost"));

            // Edit Mode では OnEnable が走らないので、Play で置いたときと同じ入口を呼ぶ
            typeof(TelemetryHost).GetMethod("Begin", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);

            Assert.That(host.Telemetry, Is.Null);
        }

        [Test]
        public void TheLogKeepsTheTelemetryTag()
        {
            Assert.That(TelemetryHostLog.LogTag, Is.EqualTo("[Telemetry]"));
        }

        private ClientTelemetry Create()
        {
            _made++;
            return ClientTelemetry.Create(TelemetrySpec.Default, _folder, AppliedControlSettings.Current.TelemetryConsent);
        }

        // Edit Mode では OnDestroy が呼ばれないので、ログの購読を残さないよう記録を先に閉じる
        private static void DestroyHosts()
        {
            foreach (var host in Object.FindObjectsByType<TelemetryHost>(FindObjectsInactive.Include))
            {
                host.Telemetry?.Dispose();
                Object.DestroyImmediate(host.gameObject);
            }
        }
    }
}
