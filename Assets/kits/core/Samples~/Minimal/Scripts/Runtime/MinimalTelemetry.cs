using System;
using System.Net.Http;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 同意は 2 か所で効かせる。記録係 (TelemetryRecorder) は同意が無いうちは送り先を作らず、送り先 (TelemetrySinks) は同意が無いうちは端末の外へ送らない。
    // 送り先が作られた後で同意を外しても、記録係が送り先を閉じる前の Flush で送らないようにするため。
    public sealed class MinimalTelemetry : IDisposable
    {
        public const string Mode = "minimal";

        private readonly MinimalConsent _consent;
        private bool _disposed;

        public MinimalTelemetry(TelemetrySpec spec, string folder, MinimalConsent consent, HttpMessageHandler handler = null, Action<string> log = null)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _consent = consent ?? throw new ArgumentNullException(nameof(consent));
            log ??= Debug.Log;
            var origin = new TelemetryOrigin(
                TelemetryOrigin.ClientSource, TelemetryOrigin.NewSession(), Application.version, Application.platform.ToString());

            // ゲームの乱数 (UnityEngine.Random) の並びを変えないよう、別の乱数で選ぶ。
            var random = new System.Random();
            Recorder = new TelemetryRecorder(
                spec,
                origin,
                consent.TelemetryAllowed,
                () => TelemetrySinks.Create(spec, folder, log, handler, () => _consent.TelemetryAllowed),
                () => DateTime.UtcNow,
                random.NextDouble,
                log);
            Crashes = new CrashCapture(Recorder);
            Crashes.Attach();
            _consent.Changed += OnConsentChanged;
        }

        public TelemetryRecorder Recorder { get; }

        public CrashCapture Crashes { get; }

        // 勝ち負けを陣営で持たないサンプルなので、勝った陣営は書かず、終わり方は試合の型 (mode) に含めない。
        public bool RecordRound(double elapsedSeconds, string map)
        {
            var summary = new TelemetryMatchSummary(
                Guid.NewGuid().ToString("N"),
                Mode,
                map,
                (float)Math.Max(0d, elapsedSeconds),
                Array.Empty<SideScore>(),
                null);
            return Recorder.RecordMatchSummary(summary);
        }

        public void Tick(float deltaSeconds)
        {
            Recorder.Tick(deltaSeconds);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _consent.Changed -= OnConsentChanged;
            Crashes.Dispose();
            Recorder.Dispose();
        }

        private void OnConsentChanged()
        {
            Recorder.SetConsent(_consent.TelemetryAllowed);
        }
    }
}
