using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class WhisperPathsTests
    {
        private static readonly string _root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperPathsTests"));

        [TestCase(RuntimePlatform.WindowsEditor, WhisperPlatform.Windows)]
        [TestCase(RuntimePlatform.WindowsPlayer, WhisperPlatform.Windows)]
        [TestCase(RuntimePlatform.OSXEditor, WhisperPlatform.MacOS)]
        [TestCase(RuntimePlatform.OSXPlayer, WhisperPlatform.MacOS)]
        [TestCase(RuntimePlatform.LinuxEditor, WhisperPlatform.Linux)]
        [TestCase(RuntimePlatform.LinuxPlayer, WhisperPlatform.Linux)]
        [TestCase(RuntimePlatform.Android, WhisperPlatform.Unsupported)]
        [TestCase(RuntimePlatform.IPhonePlayer, WhisperPlatform.Unsupported)]
        [TestCase(RuntimePlatform.WebGLPlayer, WhisperPlatform.Unsupported)]
        public void EachUnityPlatformMapsToAWhisperPlatform(RuntimePlatform platform, WhisperPlatform expected)
        {
            Assert.That(WhisperPaths.Of(platform), Is.EqualTo(expected));
        }

        // whisper.sh と同じフォルダー名とファイル名にそろえる。
        [TestCase(WhisperPlatform.Windows, "Windows", "gamekit_whisper.dll")]
        [TestCase(WhisperPlatform.MacOS, "macOS", "libgamekit_whisper.dylib")]
        [TestCase(WhisperPlatform.Linux, "Linux", "libgamekit_whisper.so")]
        public void TheNamesMatchWhatTheSetupScriptPlaces(WhisperPlatform platform, string folder, string file)
        {
            Assert.That(WhisperPaths.FolderName(platform), Is.EqualTo(folder));
            Assert.That(WhisperPaths.LibraryFileName(WhisperSpec.DefaultLibrary, platform), Is.EqualTo(file));
        }

        [Test]
        public void AnUnsupportedPlatformHasNoLibrary()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WhisperPaths.FolderName(WhisperPlatform.Unsupported));
            Assert.Throws<ArgumentOutOfRangeException>(() => WhisperPaths.LibraryFileName("x", WhisperPlatform.Unsupported));
        }

        [Test]
        public void TheEditorLooksOnlyUnderAssets()
        {
            var assets = Path.Combine(_root, "Assets");

            var candidates = WhisperPaths.LibraryCandidates(WhisperSpec.Default, WhisperPlatform.Linux, assets, true);

            Assert.That(candidates, Is.EqualTo(new[] { Path.Combine(assets, "Plugins", "Whisper", "Linux", "libgamekit_whisper.so") }));
        }

        [Test]
        public void ABuildAlsoLooksWhereUnityGathersPlugins()
        {
            var data = Path.Combine(_root, "Game_Data");

            var windows = WhisperPaths.LibraryCandidates(WhisperSpec.Default, WhisperPlatform.Windows, data, false);
            var mac = WhisperPaths.LibraryCandidates(WhisperSpec.Default, WhisperPlatform.MacOS, data, false);

            Assert.That(windows, Is.EqualTo(new[]
            {
                Path.Combine(data, "Plugins", "Whisper", "Windows", "gamekit_whisper.dll"),
                Path.Combine(data, "Plugins", "x86_64", "gamekit_whisper.dll"),
                Path.Combine(data, "Plugins", "gamekit_whisper.dll"),
            }));
            Assert.That(mac, Is.EqualTo(new[]
            {
                Path.Combine(data, "Plugins", "Whisper", "macOS", "libgamekit_whisper.dylib"),
                Path.Combine(data, "PlugIns", "libgamekit_whisper.dylib"),
            }));
        }

        [Test]
        public void AnAbsoluteFolderIsUsedAsItIs()
        {
            var elsewhere = Path.Combine(_root, "elsewhere");
            var spec = new WhisperSpec(libraryFolder: elsewhere, library: "mine", modelFolder: elsewhere, model: "ggml-tiny.bin");

            var candidates = WhisperPaths.LibraryCandidates(spec, WhisperPlatform.MacOS, Path.Combine(_root, "Assets"), true);

            Assert.That(candidates, Is.EqualTo(new[] { Path.Combine(elsewhere, "macOS", "libmine.dylib") }));
            Assert.That(WhisperPaths.ModelPath(spec, Path.Combine(_root, "StreamingAssets")), Is.EqualTo(Path.Combine(elsewhere, "ggml-tiny.bin")));
        }

        [Test]
        public void TheModelIsUnderStreamingAssetsByDefault()
        {
            var streaming = Path.Combine(_root, "StreamingAssets");

            Assert.That(WhisperPaths.ModelPath(WhisperSpec.Default, streaming), Is.EqualTo(Path.Combine(streaming, "Whisper", "ggml-small.bin")));
        }
    }
}
