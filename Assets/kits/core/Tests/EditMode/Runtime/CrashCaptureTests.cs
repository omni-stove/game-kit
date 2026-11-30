using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class CrashCaptureTests
    {
        private static readonly DateTime _time = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);
        private static readonly TelemetryOrigin _origin = new TelemetryOrigin("client", "session-1", "1.0.0", "Test");

        private readonly List<CrashCapture> _captures = new List<CrashCapture>();
        private readonly List<TelemetryRecorder> _recorders = new List<TelemetryRecorder>();
        private List<RecordingSink> _sinks;
        private List<string> _log;
        private bool _refuse;

        [SetUp]
        public void SetUp()
        {
            _sinks = new List<RecordingSink>();
            _log = new List<string>();
            _refuse = false;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var capture in _captures)
            {
                capture.Dispose();
            }

            foreach (var recorder in _recorders)
            {
                recorder.Dispose();
            }

            _captures.Clear();
            _recorders.Clear();
        }

        [Test]
        public void AnUnhandledExceptionBecomesOneCrashEvent()
        {
            var capture = Attached(consent: true);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));

            Assert.That(_sinks, Has.Count.EqualTo(1));
            Assert.That(_sinks[0].Lines, Has.Count.EqualTo(1));
            Assert.That(FlatJsonObject.TryParse(_sinks[0].Lines[0], out var values, out _), Is.True);
            Assert.That(values["type"], Is.EqualTo("crash"));
            Assert.That(values["time"], Is.EqualTo("2026-11-29T09:00:00.000Z"));
            Assert.That(values["source"], Is.EqualTo("client"));
            Assert.That(values["exception"], Is.EqualTo("InvalidOperationException"));
            Assert.That(values["message"], Is.EqualTo("boom"));
            Assert.That(_sinks[0].Flushes, Is.EqualTo(new[] { false }), "a crash is sent at once");
            Assert.That(capture.IsAttached, Is.True);
        }

        [Test]
        public void TheSameExceptionTwiceIsStillOneEvent()
        {
            Attached(consent: true);
            var exception = Thrown();

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(exception);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(exception);

            Assert.That(_sinks[0].Lines, Has.Count.EqualTo(1), string.Join("\n", _sinks[0].Lines));
        }

        [Test]
        public void OnlyTheFramesBeforeTheLogCallTellExceptionsApart()
        {
            const string thrown = "Game.Thrower.Throw () (at Assets/Game/Thrower.cs:10)\n";

            Assert.That(CrashCapture.ThrownFrames(thrown + "UnityEngine.Debug:LogException(Exception)\nGame.Caller:A() (at Assets/Game/Caller.cs:5)\n"), Is.EqualTo(thrown));
            Assert.That(CrashCapture.ThrownFrames(thrown), Is.EqualTo(thrown), "a trace without the log call is kept whole");
            Assert.That(CrashCapture.ThrownFrames("UnityEngine.Debug:LogException(Exception)\nGame.Caller:A()\n"), Is.EqualTo("UnityEngine.Debug:LogException(Exception)\nGame.Caller:A()\n"), "an exception that was never thrown keeps where it was logged");
            Assert.That(CrashCapture.ThrownFrames(null), Is.Null);
        }

        [Test]
        public void WithoutConsentNothingIsWrittenAndNoSinkIsMade()
        {
            Attached(consent: false);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));

            Assert.That(_sinks, Is.Empty);
        }

        [Test]
        public void LogsAndWarningsAndErrorsAreNotCrashes()
        {
            var capture = Created(consent: true);

            Assert.That(capture.Capture("something", "at A()", LogType.Log), Is.False);
            Assert.That(capture.Capture("something odd", "at A()", LogType.Warning), Is.False);
            Assert.That(capture.Capture("something wrong", "at A()", LogType.Error), Is.False);
            Assert.That(capture.Capture("something asserted", "at A()", LogType.Assert), Is.False);
            Assert.That(_sinks, Is.Empty);

            Assert.That(capture.Capture("NullReferenceException: x", "at A()", LogType.Exception), Is.True);
            Assert.That(_sinks[0].Lines, Has.Count.EqualTo(1));
        }

        [Test]
        public void DetachingStopsCapturing()
        {
            var capture = Attached(consent: true);
            capture.Detach();

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));

            Assert.That(capture.IsAttached, Is.False);
            Assert.That(_sinks, Is.Empty);
        }

        [Test]
        public void AttachingTwiceStillWritesOneEvent()
        {
            var capture = Attached(consent: true);
            capture.Attach();

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            Debug.LogException(new InvalidOperationException("boom"));

            Assert.That(_sinks[0].Lines, Has.Count.EqualTo(1));
        }

        [Test]
        public void ACaughtExceptionKeepsItsFullTypeAndIsWrittenOnce()
        {
            var capture = Created(consent: true);
            var exception = Thrown();

            Assert.That(capture.Capture(exception), Is.True);
            Assert.That(capture.Capture(exception), Is.False);

            Assert.That(_sinks[0].Lines, Has.Count.EqualTo(1));
            Assert.That(FlatJsonObject.TryParse(_sinks[0].Lines[0], out var values, out _), Is.True);
            Assert.That(values["exception"], Is.EqualTo("System.InvalidOperationException"));
            Assert.That(values["message"], Is.EqualTo("boom"));
        }

        [Test]
        public void ASinkThatRefusesTheLineLeavesNoEventAndDoesNotThrow()
        {
            var capture = Created(consent: true);
            _refuse = true;

            Assert.That(capture.Capture("InvalidOperationException: boom", "at A()", LogType.Exception), Is.False);
            Assert.That(_sinks, Has.Count.EqualTo(1));
            Assert.That(_sinks[0].Lines, Is.Empty);

            _sinks[0].Refuse = false;
            Assert.That(capture.Capture("InvalidOperationException: boom", "at A()", LogType.Exception), Is.True, "a crash that could not be written is not counted as seen");
        }

        [Test]
        public void RejectsMissingArguments()
        {
            var capture = Created(consent: true);

            Assert.Throws<ArgumentNullException>(() => new CrashCapture(null));
            Assert.Throws<ArgumentNullException>(() => capture.Capture(null));
        }

        [TestCase("InvalidOperationException: boom", "InvalidOperationException", "boom")]
        [TestCase("GameKit.Core.TuningJsonException: a: b", "GameKit.Core.TuningJsonException", "a: b")]
        [TestCase("NullReferenceException", "NullReferenceException", "")]
        [TestCase("Something failed: badly", "", "Something failed: badly")]
        [TestCase("", "", "")]
        [TestCase(null, "", "")]
        public void TheConditionSplitsIntoTypeAndMessage(string condition, string type, string message)
        {
            CrashCapture.SplitCondition(condition, out var actualType, out var actualMessage);

            Assert.That(actualType, Is.EqualTo(type));
            Assert.That(actualMessage, Is.EqualTo(message));
        }

        // 同じ形の例外として間引かれるよう、スタックを持たせるために一度投げる。
        private static InvalidOperationException Thrown()
        {
            try
            {
                throw new InvalidOperationException("boom");
            }
            catch (InvalidOperationException e)
            {
                return e;
            }
        }

        private CrashCapture Attached(bool consent)
        {
            var capture = Created(consent);
            capture.Attach();
            return capture;
        }

        private CrashCapture Created(bool consent)
        {
            var recorder = new TelemetryRecorder(
                TelemetrySpec.Default,
                _origin,
                consent,
                () =>
                {
                    var sink = new RecordingSink { Refuse = _refuse };
                    _sinks.Add(sink);
                    return sink;
                },
                () => _time,
                () => 0d,
                _log.Add);
            _recorders.Add(recorder);
            var capture = new CrashCapture(recorder);
            _captures.Add(capture);
            return capture;
        }

        private sealed class RecordingSink : ITelemetrySink
        {
            public List<string> Lines { get; } = new List<string>();

            public List<bool> Flushes { get; } = new List<bool>();

            public bool Refuse { get; set; }

            public string Target => "memory";

            public bool Write(string line)
            {
                if (Refuse)
                {
                    return false;
                }

                Lines.Add(line);
                return true;
            }

            public void Flush(bool wait)
            {
                Flushes.Add(wait);
            }

            public void Dispose()
            {
            }
        }
    }
}
