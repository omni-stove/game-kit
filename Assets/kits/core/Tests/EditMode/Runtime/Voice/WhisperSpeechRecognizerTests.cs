using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class WhisperSpeechRecognizerTests
    {
        private GameObject _host;
        private WhisperSpeechRecognizer _recognizer;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("WhisperSpeechRecognizerTests");
            _recognizer = _host.AddComponent<WhisperSpeechRecognizer>();
            _folder = Path.Combine(Path.GetTempPath(), "WhisperSpeechRecognizerTests-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static bool Supported => WhisperPaths.Current != WhisperPlatform.Unsupported;

        private string LibraryPath => Path.Combine(_folder, WhisperPaths.FolderName(WhisperPaths.Current), WhisperPaths.LibraryFileName(WhisperSpec.DefaultLibrary, WhisperPaths.Current));

        private void UseFolder()
        {
            _recognizer.Use(new WhisperSpec(libraryFolder: _folder, modelFolder: _folder));
        }

        [Test]
        public void WithoutTheLibraryItIsUnavailableAndSaysWhere()
        {
            Assume.That(Supported, Is.True);
            UseFolder();

            Assert.That(_recognizer.IsAvailable, Is.False);
            Assert.That(_recognizer.UnavailableReason, Does.Contain(LibraryPath));
            Assert.That(_recognizer.UnavailableReason, Does.Contain("make whisper"));
            Assert.That(_recognizer.LibraryPath, Is.Null);
        }

        [Test]
        public void WithoutTheModelItIsUnavailableAndSaysWhere()
        {
            Assume.That(Supported, Is.True);
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            File.WriteAllText(LibraryPath, "not a library");
            UseFolder();

            Assert.That(_recognizer.IsAvailable, Is.False);
            Assert.That(_recognizer.UnavailableReason, Does.Contain(Path.Combine(_folder, WhisperSpec.DefaultModel)));
            Assert.That(_recognizer.LibraryPath, Is.EqualTo(Path.GetFullPath(LibraryPath)));
        }

        [Test]
        public void AFileThatIsNoLibraryIsUnavailable()
        {
            Assume.That(Supported, Is.True);
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            File.WriteAllText(LibraryPath, "not a library");
            File.WriteAllText(Path.Combine(_folder, WhisperSpec.DefaultModel), "not a model");
            UseFolder();

            Assert.That(_recognizer.IsAvailable, Is.False);
            Assert.That(_recognizer.UnavailableReason, Does.StartWith("could not load " + Path.GetFullPath(LibraryPath)));
            Assert.That(_recognizer.IsModelLoaded, Is.False);
        }

        [Test]
        public void AnUnavailableRecognizerAnswersWithItsReason()
        {
            Assume.That(Supported, Is.True);
            UseFolder();

            var result = Done.Result(_recognizer.RecognizeAsync(VoiceRuntimeTestGrammar.Utterance(), GameLanguage.Japanese, CancellationToken.None));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Failure, Is.EqualTo(_recognizer.UnavailableReason));
            Assert.That(result.Language, Is.EqualTo(GameLanguage.Japanese));
        }

        [Test]
        public void TheSpecCannotChangeAfterLookingForWhisper()
        {
            UseFolder();
            _ = _recognizer.IsAvailable;

            Assert.Throws<InvalidOperationException>(() => _recognizer.Use(WhisperSpec.Default));
        }

        [Test]
        public void IsModelLoadedDoesNotWaitForATranscription()
        {
            UseFolder();
            _ = _recognizer.IsAvailable;

            // 書き起こしは _gate を持ったまま続くので、別のスレッドで同じロックを持って書き起こし中を作る。
            var gate = typeof(WhisperSpeechRecognizer).GetField("_gate", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_recognizer);
            using var held = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var holder = new Thread(() =>
            {
                lock (gate)
                {
                    held.Set();
                    release.Wait();
                }
            });
            holder.Start();
            try
            {
                held.Wait();
                var read = Task.Run(() => _recognizer.IsModelLoaded);

                Assert.That(read.Wait(TimeSpan.FromSeconds(5)), Is.True);
                Assert.That(read.Result, Is.False);
            }
            finally
            {
                release.Set();
                holder.Join();
            }
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            Assert.Throws<ArgumentNullException>(() => _recognizer.Use(null));
            var noUtterance = _recognizer.RecognizeAsync(null, GameLanguage.Japanese, CancellationToken.None);
            Assert.Throws<ArgumentNullException>(() => Done.Result(noUtterance));
        }

        [Test]
        public void AShortUtteranceIsPaddedPastOneSecond()
        {
            var samples = new[] { 0.5f, -0.5f };

            var padded = WhisperSpeechRecognizer.Padded(samples);

            Assert.That(padded.Length, Is.EqualTo(WhisperSpeechRecognizer.MinimumSamples));
            Assert.That(padded.Length, Is.GreaterThan(VoiceUtterance.SampleRate));
            Assert.That(padded[0], Is.EqualTo(0.5f));
            Assert.That(padded[1], Is.EqualTo(-0.5f));
            Assert.That(padded[2], Is.EqualTo(0f));
        }

        [Test]
        public void ALongUtteranceIsPassedAsItIs()
        {
            var samples = new float[VoiceUtterance.SampleRate * 2];

            Assert.That(WhisperSpeechRecognizer.Padded(samples), Is.SameAs(samples));
        }

        [TestCase("[BLANK_AUDIO]", true)]
        [TestCase("(音楽)", true)]
        [TestCase("（拍手）", true)]
        [TestCase("", true)]
        [TestCase("アルファ、北の橋へ", false)]
        [TestCase("Alpha, go to the north bridge.", false)]
        [TestCase("a", false)]
        public void MarksForNoSpeechAreDropped(string segment, bool dropped)
        {
            Assert.That(WhisperSpeechRecognizer.IsNonSpeech(segment), Is.EqualTo(dropped));
        }

        [Test]
        public void TheLoadAndTheTimeAreLoggedUnderTheVoiceTag()
        {
            Assert.That(
                VoiceCommandLog.WhisperLibraryLoaded("/p/libgamekit_whisper.so", " AVX = 1 \n", 0.0123),
                Is.EqualTo("[Voice] whisper library /p/libgamekit_whisper.so loaded in 12ms (AVX = 1)"));
            Assert.That(VoiceCommandLog.WhisperLibraryLoaded("/p/l.so", "", 0.001), Is.EqualTo("[Voice] whisper library /p/l.so loaded in 1ms"));
            Assert.That(VoiceCommandLog.WhisperModelLoaded("/m/ggml-small.bin", 1.25), Is.EqualTo("[Voice] whisper model /m/ggml-small.bin loaded in 1250ms"));
            Assert.That(VoiceCommandLog.WhisperModelFailed("bad"), Is.EqualTo("[Voice] whisper model unavailable: bad"));
            Assert.That(
                VoiceCommandLog.WhisperTranscribed(1.5, "ja", false, 4, 0.8),
                Is.EqualTo("[Voice] whisper transcribed 1.50s of audio as ja in 800ms with 4 thread(s)"));
            Assert.That(
                VoiceCommandLog.WhisperTranscribed(2, "en", true, 1, 0.25),
                Is.EqualTo("[Voice] whisper transcribed 2.00s of audio as en (detected) in 250ms with 1 thread(s)"));
        }

        [Test]
        public void TextCrossesToTheLibraryAsNulTerminatedUtf8()
        {
            var bytes = WhisperNative.Utf8.Bytes("北の橋");

            Assert.That(bytes, Is.EqualTo(new byte[] { 0xE5, 0x8C, 0x97, 0xE3, 0x81, 0xAE, 0xE6, 0xA9, 0x8B, 0 }));
            var pointer = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                Assert.That(WhisperNative.Utf8.Read(pointer), Is.EqualTo("北の橋"));
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }

            Assert.That(WhisperNative.Utf8.Read(IntPtr.Zero), Is.Null);
            Assert.That(Encoding.UTF8.GetString(WhisperNative.Utf8.Bytes(string.Empty)), Is.EqualTo("\0"));
        }
    }
}
